using System;
using System.Linq;

namespace StickCardRoguelike.Content;

public enum CampaignLength
{
    Short,
    Standard,
    Long
}

public enum CampaignDifficulty
{
    Relaxed,
    Standard,
    Brutal
}

/// <summary>
/// Provider-neutral input for campaign composition. Difficulty is only a composition
/// hint: generated content may select existing encounters but never alter their values.
/// </summary>
public sealed class CampaignGenerationRequest
{
    public const int CurrentFormatVersion = 2;
    public const int MaximumIdLength = 64;
    public const int MaximumThemeLength = 120;
    public const int MaximumLanguageCodeLength = 16;

    public CampaignGenerationRequest(
        string requestId,
        string theme,
        CampaignLength length,
        CampaignDifficulty difficulty,
        int seed,
        string languageCode = "de")
    {
        RequestId = RequireIdentifier(requestId, nameof(requestId));
        Theme = RequireTheme(theme);
        RequireEnum(length, nameof(length));
        RequireEnum(difficulty, nameof(difficulty));
        if (seed < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(seed));
        }

        Length = length;
        Difficulty = difficulty;
        Seed = seed;
        LanguageCode = RequireLanguageCode(languageCode);
    }

    public int FormatVersion => CurrentFormatVersion;
    public string RequestId { get; }
    public string Theme { get; }
    public CampaignLength Length { get; }
    public CampaignDifficulty Difficulty { get; }
    public int Seed { get; }
    public string LanguageCode { get; }

    private static string RequireLanguageCode(string value)
    {
        if (string.IsNullOrWhiteSpace(value) || value.Length > MaximumLanguageCodeLength ||
            value.Any(character => !(char.IsLetterOrDigit(character) || character == '-')))
        {
            throw new ArgumentException("A valid campaign language code is required.", nameof(value));
        }

        return value.Trim();
    }

    private static string RequireIdentifier(string value, string parameterName)
    {
        if (string.IsNullOrWhiteSpace(value) || value.Length > MaximumIdLength ||
            value[0] is < 'a' or > 'z')
        {
            throw new ArgumentException(
                "A campaign request id must be a lower-case identifier.",
                parameterName);
        }

        bool previousWasSeparator = false;
        foreach (char character in value)
        {
            bool separator = character is '.' or '-';
            bool supported = separator ||
                character is >= 'a' and <= 'z' ||
                character is >= '0' and <= '9';
            if (!supported || (separator && previousWasSeparator))
            {
                throw new ArgumentException(
                    "A campaign request id must be a lower-case identifier.",
                    parameterName);
            }

            previousWasSeparator = separator;
        }

        if (previousWasSeparator)
        {
            throw new ArgumentException(
                "A campaign request id must be a lower-case identifier.",
                parameterName);
        }

        return value;
    }

    private static string RequireTheme(string value)
    {
        if (string.IsNullOrWhiteSpace(value) || value.Length > MaximumThemeLength ||
            value.Any(char.IsControl))
        {
            throw new ArgumentException(
                "A campaign theme must contain visible text within the supported limit.",
                nameof(value));
        }

        return value.Trim();
    }

    private static void RequireEnum<T>(T value, string parameterName)
        where T : struct, Enum
    {
        if (!Enum.IsDefined(typeof(T), value))
        {
            throw new ArgumentOutOfRangeException(parameterName);
        }
    }
}
