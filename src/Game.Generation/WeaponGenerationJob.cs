using System;
using StickCardRoguelike.Content;

namespace StickCardRoguelike.Generation;

public enum WeaponGenerationJobStatus
{
    Queued,
    Moderating,
    CheckingBudget,
    Generating,
    Validating,
    Completed,
    Rejected,
    Failed
}

public enum WeaponGenerationFailureCode
{
    None,
    ModerationRejected,
    ModerationFailure,
    BudgetExceeded,
    BudgetServiceFailure,
    ProviderTimeout,
    ProviderFailure,
    InvalidOutput,
    StorageFailure,
    WorkerCancelled
}

/// <summary>
/// Immutable persisted state for one weapon generation attempt.
/// Every transition increments Revision so repositories can reject stale writes.
/// </summary>
public sealed class WeaponGenerationJob
{
    public const int MaximumDiagnosticLength = 256;
    public const int MaximumAssetReferenceLength = 512;

    private WeaponGenerationJob(
        WeaponGenerationRequest request,
        WeaponGenerationJobStatus status,
        int revision,
        WeaponGenerationFailureCode failureCode,
        string diagnostic,
        string? assetReference)
    {
        Request = request ?? throw new ArgumentNullException(nameof(request));
        if (!Enum.IsDefined(typeof(WeaponGenerationJobStatus), status))
        {
            throw new ArgumentOutOfRangeException(nameof(status));
        }

        if (!Enum.IsDefined(typeof(WeaponGenerationFailureCode), failureCode))
        {
            throw new ArgumentOutOfRangeException(nameof(failureCode));
        }

        if (revision < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(revision));
        }

        Status = status;
        Revision = revision;
        FailureCode = failureCode;
        Diagnostic = diagnostic ?? string.Empty;
        AssetReference = assetReference;
    }

    public string Id => Request.RequestId;
    public WeaponGenerationRequest Request { get; }
    public WeaponGenerationJobStatus Status { get; }
    public int Revision { get; }
    public WeaponGenerationFailureCode FailureCode { get; }
    public string Diagnostic { get; }
    public string? AssetReference { get; }
    public bool IsTerminal =>
        Status == WeaponGenerationJobStatus.Completed ||
        Status == WeaponGenerationJobStatus.Rejected ||
        Status == WeaponGenerationJobStatus.Failed;

    public static WeaponGenerationJob Queue(WeaponGenerationRequest request)
    {
        return new WeaponGenerationJob(
            request,
            WeaponGenerationJobStatus.Queued,
            0,
            WeaponGenerationFailureCode.None,
            string.Empty,
            null);
    }

    public WeaponGenerationJob BeginModeration()
    {
        return Transition(WeaponGenerationJobStatus.Queued, WeaponGenerationJobStatus.Moderating);
    }

    public WeaponGenerationJob BeginBudgetCheck()
    {
        return Transition(
            WeaponGenerationJobStatus.Moderating,
            WeaponGenerationJobStatus.CheckingBudget);
    }

    public WeaponGenerationJob BeginGeneration()
    {
        return Transition(
            WeaponGenerationJobStatus.CheckingBudget,
            WeaponGenerationJobStatus.Generating);
    }

    public WeaponGenerationJob BeginValidation()
    {
        return Transition(
            WeaponGenerationJobStatus.Generating,
            WeaponGenerationJobStatus.Validating);
    }

    public WeaponGenerationJob Complete(string assetReference)
    {
        if (Status != WeaponGenerationJobStatus.Validating)
        {
            throw InvalidTransition(WeaponGenerationJobStatus.Completed);
        }

        if (!IsBoundedText(assetReference, MaximumAssetReferenceLength))
        {
            throw new ArgumentException("A completed job requires an asset reference.", nameof(assetReference));
        }

        return new WeaponGenerationJob(
            Request,
            WeaponGenerationJobStatus.Completed,
            checked(Revision + 1),
            WeaponGenerationFailureCode.None,
            string.Empty,
            assetReference);
    }

    public WeaponGenerationJob Reject(
        WeaponGenerationFailureCode failureCode,
        string diagnostic)
    {
        if (Status != WeaponGenerationJobStatus.Moderating &&
            Status != WeaponGenerationJobStatus.CheckingBudget)
        {
            throw InvalidTransition(WeaponGenerationJobStatus.Rejected);
        }

        if (failureCode != WeaponGenerationFailureCode.ModerationRejected &&
            failureCode != WeaponGenerationFailureCode.BudgetExceeded)
        {
            throw new ArgumentOutOfRangeException(nameof(failureCode));
        }

        return Terminal(
            WeaponGenerationJobStatus.Rejected,
            failureCode,
            diagnostic);
    }

    public WeaponGenerationJob Fail(
        WeaponGenerationFailureCode failureCode,
        string diagnostic)
    {
        if (IsTerminal || !Enum.IsDefined(typeof(WeaponGenerationFailureCode), failureCode) ||
            failureCode == WeaponGenerationFailureCode.None ||
            failureCode == WeaponGenerationFailureCode.ModerationRejected ||
            failureCode == WeaponGenerationFailureCode.BudgetExceeded)
        {
            throw new InvalidOperationException("The job cannot enter the requested failure state.");
        }

        return Terminal(
            WeaponGenerationJobStatus.Failed,
            failureCode,
            diagnostic);
    }

    private WeaponGenerationJob Transition(
        WeaponGenerationJobStatus required,
        WeaponGenerationJobStatus next)
    {
        if (Status != required)
        {
            throw InvalidTransition(next);
        }

        return new WeaponGenerationJob(
            Request,
            next,
            checked(Revision + 1),
            WeaponGenerationFailureCode.None,
            string.Empty,
            null);
    }

    private WeaponGenerationJob Terminal(
        WeaponGenerationJobStatus status,
        WeaponGenerationFailureCode failureCode,
        string diagnostic)
    {
        if (!IsBoundedText(diagnostic, MaximumDiagnosticLength))
        {
            throw new ArgumentException("A terminal failure requires a diagnostic.", nameof(diagnostic));
        }

        return new WeaponGenerationJob(
            Request,
            status,
            checked(Revision + 1),
            failureCode,
            diagnostic,
            null);
    }

    private InvalidOperationException InvalidTransition(WeaponGenerationJobStatus next)
    {
        return new InvalidOperationException($"Cannot move a weapon job from {Status} to {next}.");
    }

    private static bool IsBoundedText(string value, int maximumLength)
    {
        if (string.IsNullOrWhiteSpace(value) || value.Length > maximumLength)
        {
            return false;
        }

        foreach (char character in value)
        {
            if (char.IsControl(character))
            {
                return false;
            }
        }

        return true;
    }
}
