using System;
using System.Threading;
using System.Threading.Tasks;
using StickCardRoguelike.Content;
using StickCardRoguelike.Domain;

namespace StickCardRoguelike.Generation;

/// <summary>
/// Bounded campaign generation with one repair attempt and a guaranteed static fallback.
/// Cancellation requested by the caller is never converted into a fallback result.
/// </summary>
public sealed class CampaignGenerationWorkflow
{
    private readonly ICampaignDraftProvider provider;
    private readonly CampaignDraftCompiler compiler;
    private readonly CampaignBlueprint fallback;
    private readonly TimeSpan providerTimeout;

    public CampaignGenerationWorkflow(
        ICampaignDraftProvider provider,
        CampaignDraftCompiler compiler,
        CampaignBlueprint fallback,
        TimeSpan providerTimeout)
    {
        this.provider = provider ?? throw new ArgumentNullException(nameof(provider));
        this.compiler = compiler ?? throw new ArgumentNullException(nameof(compiler));
        this.fallback = fallback ?? throw new ArgumentNullException(nameof(fallback));
        if (!fallback.ContentVersion.Equals(compiler.ContentVersion))
        {
            throw new ArgumentException(
                "Fallback and generation catalog must use the same content version.",
                nameof(fallback));
        }

        if (providerTimeout <= TimeSpan.Zero || providerTimeout > TimeSpan.FromMinutes(5))
        {
            throw new ArgumentOutOfRangeException(nameof(providerTimeout));
        }

        this.providerTimeout = providerTimeout;
    }

    public async Task<CampaignGenerationResult> GenerateAsync(
        CampaignGenerationRequest request,
        CancellationToken cancellationToken = default)
    {
        if (request is null)
        {
            throw new ArgumentNullException(nameof(request));
        }

        GeneratedCampaignDraft initial;
        try
        {
            initial = await CallWithTimeoutAsync(
                token => provider.GenerateAsync(request, token),
                cancellationToken).ConfigureAwait(false);
        }
        catch (TimeoutException)
        {
            return Fallback(CampaignGenerationFailureCode.ProviderTimeout, 1);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception)
        {
            return Fallback(CampaignGenerationFailureCode.ProviderFailure, 1);
        }

        CampaignDraftValidationResult validation = compiler.Compile(request, initial);
        if (validation.IsValid)
        {
            return Success(
                validation.Blueprint!,
                CampaignGenerationSource.Generated,
                initial,
                1);
        }

        GeneratedCampaignDraft repaired;
        try
        {
            repaired = await CallWithTimeoutAsync(
                token => provider.RepairAsync(request, initial, validation.Issues, token),
                cancellationToken).ConfigureAwait(false);
        }
        catch (TimeoutException)
        {
            return Fallback(
                CampaignGenerationFailureCode.ProviderTimeout,
                2,
                initial);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception)
        {
            return Fallback(
                CampaignGenerationFailureCode.ProviderFailure,
                2,
                initial);
        }

        CampaignDraftValidationResult repairedValidation = compiler.Compile(request, repaired);
        if (repairedValidation.IsValid)
        {
            return Success(
                repairedValidation.Blueprint!,
                CampaignGenerationSource.Repaired,
                repaired,
                2);
        }

        return Fallback(
            CampaignGenerationFailureCode.InvalidOutput,
            2,
            repaired);
    }

    private async Task<GeneratedCampaignDraft> CallWithTimeoutAsync(
        Func<CancellationToken, Task<GeneratedCampaignDraft>> operation,
        CancellationToken cancellationToken)
    {
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeout.CancelAfter(providerTimeout);
        try
        {
            return await operation(timeout.Token).ConfigureAwait(false) ??
                throw new InvalidOperationException("Campaign provider returned no draft.");
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            throw new TimeoutException("Campaign provider timed out.");
        }
    }

    private static CampaignGenerationResult Success(
        CampaignBlueprint blueprint,
        CampaignGenerationSource source,
        GeneratedCampaignDraft draft,
        int attempts)
    {
        return new CampaignGenerationResult(
            blueprint,
            source,
            CampaignGenerationFailureCode.None,
            attempts,
            draft.Provider,
            draft.Model,
            draft.ProviderRequestId);
    }

    private CampaignGenerationResult Fallback(
        CampaignGenerationFailureCode failureCode,
        int attempts,
        GeneratedCampaignDraft? lastDraft = null)
    {
        return new CampaignGenerationResult(
            fallback,
            CampaignGenerationSource.Fallback,
            failureCode,
            attempts,
            lastDraft?.Provider,
            lastDraft?.Model,
            lastDraft?.ProviderRequestId);
    }
}
