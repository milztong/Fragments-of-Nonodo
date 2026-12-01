using System;
using System.Threading;
using System.Threading.Tasks;
using StickCardRoguelike.Content;

namespace StickCardRoguelike.Generation;

/// <summary>
/// Provider-neutral application workflow. A server worker calls ProcessNextAsync;
/// concrete queue, moderation, budget, provider, validation and storage live outside.
/// </summary>
public sealed class WeaponGenerationWorkflow
{
    private readonly IWeaponGenerationJobStore jobStore;
    private readonly IWeaponContentModerator moderator;
    private readonly IWeaponGenerationBudgetGate budgetGate;
    private readonly IWeaponImageProvider provider;
    private readonly IGeneratedWeaponImageValidator validator;
    private readonly IGeneratedWeaponAssetStore assetStore;
    private readonly TimeSpan providerTimeout;

    public WeaponGenerationWorkflow(
        IWeaponGenerationJobStore jobStore,
        IWeaponContentModerator moderator,
        IWeaponGenerationBudgetGate budgetGate,
        IWeaponImageProvider provider,
        IGeneratedWeaponImageValidator validator,
        IGeneratedWeaponAssetStore assetStore,
        TimeSpan providerTimeout)
    {
        this.jobStore = jobStore ?? throw new ArgumentNullException(nameof(jobStore));
        this.moderator = moderator ?? throw new ArgumentNullException(nameof(moderator));
        this.budgetGate = budgetGate ?? throw new ArgumentNullException(nameof(budgetGate));
        this.provider = provider ?? throw new ArgumentNullException(nameof(provider));
        this.validator = validator ?? throw new ArgumentNullException(nameof(validator));
        this.assetStore = assetStore ?? throw new ArgumentNullException(nameof(assetStore));
        if (providerTimeout <= TimeSpan.Zero || providerTimeout > TimeSpan.FromMinutes(5))
        {
            throw new ArgumentOutOfRangeException(nameof(providerTimeout));
        }

        this.providerTimeout = providerTimeout;
    }

    public async Task<WeaponGenerationJob> EnqueueAsync(
        WeaponGenerationRequest request,
        CancellationToken cancellationToken = default)
    {
        if (request is null)
        {
            throw new ArgumentNullException(nameof(request));
        }

        WeaponGenerationJob? existing = await jobStore
            .FindAsync(request.RequestId, cancellationToken)
            .ConfigureAwait(false);
        if (existing is not null)
        {
            throw new InvalidOperationException(
                $"Weapon generation job '{request.RequestId}' already exists.");
        }

        WeaponGenerationJob job = WeaponGenerationJob.Queue(request);
        await jobStore.AddQueuedAsync(job, cancellationToken).ConfigureAwait(false);
        return job;
    }

    public async Task<bool> ProcessNextAsync(CancellationToken cancellationToken = default)
    {
        WeaponGenerationJob? job = await jobStore
            .ClaimNextQueuedAsync(cancellationToken)
            .ConfigureAwait(false);
        if (job is null)
        {
            return false;
        }

        if (job.Status != WeaponGenerationJobStatus.Queued)
        {
            return true;
        }

        job = await PersistAsync(job.BeginModeration(), job, cancellationToken)
            .ConfigureAwait(false);

        WeaponGenerationDecision moderation;
        try
        {
            moderation = await moderator
                .ModerateAsync(job.Request, cancellationToken)
                .ConfigureAwait(false) ?? throw new InvalidOperationException(
                    "Moderation returned no decision.");
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            await PersistCancellationAsync(job).ConfigureAwait(false);
            throw;
        }
        catch (Exception)
        {
            await PersistFailureAsync(
                job,
                WeaponGenerationFailureCode.ModerationFailure,
                "Moderation service failed.").ConfigureAwait(false);
            return true;
        }

        if (!moderation.Allowed)
        {
            await PersistAsync(
                job.Reject(
                    WeaponGenerationFailureCode.ModerationRejected,
                    moderation.Diagnostic),
                job,
                cancellationToken).ConfigureAwait(false);
            return true;
        }

        job = await PersistAsync(job.BeginBudgetCheck(), job, cancellationToken)
            .ConfigureAwait(false);
        WeaponGenerationDecision budget;
        try
        {
            budget = await budgetGate
                .TryReserveAsync(job.Request, cancellationToken)
                .ConfigureAwait(false) ?? throw new InvalidOperationException(
                    "Budget gate returned no decision.");
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            await PersistCancellationAsync(job).ConfigureAwait(false);
            throw;
        }
        catch (Exception)
        {
            await PersistFailureAsync(
                job,
                WeaponGenerationFailureCode.BudgetServiceFailure,
                "Budget service failed.").ConfigureAwait(false);
            return true;
        }

        if (!budget.Allowed)
        {
            await PersistAsync(
                job.Reject(
                    WeaponGenerationFailureCode.BudgetExceeded,
                    budget.Diagnostic),
                job,
                cancellationToken).ConfigureAwait(false);
            return true;
        }

        job = await PersistAsync(job.BeginGeneration(), job, cancellationToken)
            .ConfigureAwait(false);

        GeneratedWeaponImage image;
        using (var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken))
        {
            timeout.CancelAfter(providerTimeout);
            try
            {
                image = await provider
                    .GenerateAsync(job.Request, timeout.Token)
                    .ConfigureAwait(false) ?? throw new InvalidOperationException(
                        "Weapon provider returned no image.");
            }
            catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
            {
                await PersistFailureAsync(
                    job,
                    WeaponGenerationFailureCode.ProviderTimeout,
                    "Weapon provider timed out.").ConfigureAwait(false);
                return true;
            }
            catch (OperationCanceledException)
            {
                await PersistCancellationAsync(job).ConfigureAwait(false);
                throw;
            }
            catch (Exception)
            {
                await PersistFailureAsync(
                    job,
                    WeaponGenerationFailureCode.ProviderFailure,
                    "Weapon provider failed.").ConfigureAwait(false);
                return true;
            }
        }

        job = await PersistAsync(job.BeginValidation(), job, cancellationToken)
            .ConfigureAwait(false);
        WeaponGenerationDecision validation;
        try
        {
            validation = await validator
                .ValidateAsync(job.Request, image, cancellationToken)
                .ConfigureAwait(false) ?? throw new InvalidOperationException(
                    "Weapon validator returned no decision.");
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            await PersistCancellationAsync(job).ConfigureAwait(false);
            throw;
        }
        catch (Exception)
        {
            await PersistFailureAsync(
                job,
                WeaponGenerationFailureCode.InvalidOutput,
                "Weapon output validation failed.").ConfigureAwait(false);
            return true;
        }

        if (!validation.Allowed)
        {
            await PersistFailureAsync(
                job,
                WeaponGenerationFailureCode.InvalidOutput,
                validation.Diagnostic).ConfigureAwait(false);
            return true;
        }

        WeaponGenerationJob completed;
        try
        {
            string assetReference = await assetStore
                .SaveAsync(job.Request, image, cancellationToken)
                .ConfigureAwait(false);
            completed = job.Complete(assetReference);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            await PersistCancellationAsync(job).ConfigureAwait(false);
            throw;
        }
        catch (Exception)
        {
            await PersistFailureAsync(
                job,
                WeaponGenerationFailureCode.StorageFailure,
                "Weapon asset storage failed.").ConfigureAwait(false);
            return true;
        }

        await PersistAsync(completed, job, cancellationToken)
            .ConfigureAwait(false);
        return true;
    }

    private async Task<WeaponGenerationJob> PersistAsync(
        WeaponGenerationJob updated,
        WeaponGenerationJob previous,
        CancellationToken cancellationToken)
    {
        await jobStore
            .SaveAsync(updated, previous.Revision, cancellationToken)
            .ConfigureAwait(false);
        return updated;
    }

    private Task PersistFailureAsync(
        WeaponGenerationJob job,
        WeaponGenerationFailureCode failureCode,
        string diagnostic)
    {
        return jobStore.SaveAsync(
            job.Fail(failureCode, diagnostic),
            job.Revision,
            CancellationToken.None);
    }

    private Task PersistCancellationAsync(WeaponGenerationJob job)
    {
        return PersistFailureAsync(
            job,
            WeaponGenerationFailureCode.WorkerCancelled,
            "Weapon generation worker was cancelled.");
    }
}
