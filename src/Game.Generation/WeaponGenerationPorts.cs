using System;
using System.Threading;
using System.Threading.Tasks;
using StickCardRoguelike.Content;

namespace StickCardRoguelike.Generation;

public sealed class WeaponGenerationDecision
{
    public const int MaximumDiagnosticLength = 256;

    private WeaponGenerationDecision(bool allowed, string diagnostic)
    {
        Allowed = allowed;
        Diagnostic = diagnostic ?? string.Empty;
    }

    public bool Allowed { get; }
    public string Diagnostic { get; }

    public static WeaponGenerationDecision Allow()
    {
        return new WeaponGenerationDecision(true, string.Empty);
    }

    public static WeaponGenerationDecision Reject(string diagnostic)
    {
        if (string.IsNullOrWhiteSpace(diagnostic) ||
            diagnostic.Length > MaximumDiagnosticLength ||
            ContainsControlCharacter(diagnostic))
        {
            throw new ArgumentException("A rejection requires a diagnostic.", nameof(diagnostic));
        }

        return new WeaponGenerationDecision(false, diagnostic);
    }

    private static bool ContainsControlCharacter(string value)
    {
        foreach (char character in value)
        {
            if (char.IsControl(character))
            {
                return true;
            }
        }

        return false;
    }
}

public sealed class GeneratedWeaponImage
{
    public const int MaximumImageBytes = 8 * 1024 * 1024;
    public const int MaximumMetadataLength = 200;

    private readonly byte[] bytes;

    public GeneratedWeaponImage(
        byte[] bytes,
        string provider,
        string model,
        string providerRequestId)
    {
        if (bytes is null || bytes.Length == 0 || bytes.Length > MaximumImageBytes)
        {
            throw new ArgumentException("A provider result requires image bytes.", nameof(bytes));
        }

        this.bytes = (byte[])bytes.Clone();
        Provider = RequireText(provider, nameof(provider));
        Model = RequireText(model, nameof(model));
        ProviderRequestId = RequireText(providerRequestId, nameof(providerRequestId));
    }

    public ReadOnlyMemory<byte> Bytes => bytes;
    public string Provider { get; }
    public string Model { get; }
    public string ProviderRequestId { get; }

    private static string RequireText(string value, string parameterName)
    {
        if (string.IsNullOrWhiteSpace(value) || value.Length > MaximumMetadataLength)
        {
            throw new ArgumentException("A provider metadata value is required.", parameterName);
        }

        foreach (char character in value)
        {
            if (char.IsControl(character))
            {
                throw new ArgumentException("Provider metadata cannot contain control characters.", parameterName);
            }
        }

        return value;
    }
}

/// <summary>
/// Durable job store and queue boundary. AddQueuedAsync must persist and enqueue atomically.
/// ClaimNextQueuedAsync must use an expiring lease so concurrent workers never process the
/// same job and abandoned claims can be recovered after a worker crash.
/// </summary>
public interface IWeaponGenerationJobStore
{
    Task<WeaponGenerationJob?> FindAsync(string jobId, CancellationToken cancellationToken);
    Task AddQueuedAsync(WeaponGenerationJob job, CancellationToken cancellationToken);
    Task<WeaponGenerationJob?> ClaimNextQueuedAsync(CancellationToken cancellationToken);
    Task SaveAsync(
        WeaponGenerationJob job,
        int expectedRevision,
        CancellationToken cancellationToken);
}

public interface IWeaponContentModerator
{
    Task<WeaponGenerationDecision> ModerateAsync(
        WeaponGenerationRequest request,
        CancellationToken cancellationToken);
}

/// <summary>
/// Implementations must reserve the estimated budget atomically so concurrent workers
/// cannot approve more spend than the configured limit.
/// </summary>
public interface IWeaponGenerationBudgetGate
{
    Task<WeaponGenerationDecision> TryReserveAsync(
        WeaponGenerationRequest request,
        CancellationToken cancellationToken);
}

public interface IWeaponImageProvider
{
    Task<GeneratedWeaponImage> GenerateAsync(
        WeaponGenerationRequest request,
        CancellationToken cancellationToken);
}

public interface IGeneratedWeaponImageValidator
{
    Task<WeaponGenerationDecision> ValidateAsync(
        WeaponGenerationRequest request,
        GeneratedWeaponImage image,
        CancellationToken cancellationToken);
}

public interface IGeneratedWeaponAssetStore
{
    Task<string> SaveAsync(
        WeaponGenerationRequest request,
        GeneratedWeaponImage image,
        CancellationToken cancellationToken);
}
