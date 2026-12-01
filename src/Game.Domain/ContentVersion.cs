using System;

namespace StickCardRoguelike.Domain;

public sealed class ContentVersion : IEquatable<ContentVersion>
{
    public ContentVersion(string value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            throw new ArgumentException("A content version is required.", nameof(value));
        }

        if (value.Length > 64)
        {
            throw new ArgumentException("A content version cannot exceed 64 characters.", nameof(value));
        }

        Value = value;
    }

    public string Value { get; }

    public bool Equals(ContentVersion? other)
    {
        return other is not null && string.Equals(Value, other.Value, StringComparison.Ordinal);
    }

    public override bool Equals(object? obj)
    {
        return Equals(obj as ContentVersion);
    }

    public override int GetHashCode()
    {
        return StringComparer.Ordinal.GetHashCode(Value);
    }

    public override string ToString()
    {
        return Value;
    }
}
