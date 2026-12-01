using System;
using System.Collections.Generic;
using System.Linq;

namespace StickCardRoguelike.UnityClient
{
    [Serializable]
    internal sealed class FfbeSpriteCatalog
    {
        public int version;
        public FfbeSpriteUnit[] units;
    }

    [Serializable]
    internal sealed class FfbeSpriteUnit
    {
        public string id;
        public string name;
        public string series;
        public FfbeSpriteAnimation[] animations;
    }

    [Serializable]
    internal sealed class FfbeSpriteAnimation
    {
        public string key;
        public string entry;
    }

    [Serializable]
    internal sealed class FfbeFrameManifest
    {
        public FfbeFrameInfo[] frames;
    }

    [Serializable]
    internal sealed class FfbeFrameInfo
    {
        public string file;
        public int durationMs;
    }

    internal sealed class FfbeSpriteUnitGroup
    {
        public FfbeSpriteUnitGroup(string name, string series, IReadOnlyList<FfbeSpriteUnit> variants)
        {
            Name = name;
            Series = series;
            Variants = variants;
        }

        public string Name { get; }
        public string Series { get; }
        public IReadOnlyList<FfbeSpriteUnit> Variants { get; }
        public string DisplayName => Variants.Count > 1
            ? $"{Name} · {Series} ({Variants.Count})"
            : $"{Name} · {Series}";
    }

    internal static class FfbeCharacterFamilyResolver
    {
        private static readonly char[] CompositeSeparators = { '&', '/', '+' };
        private static readonly IReadOnlyDictionary<string, FamilyIdentity> ExplicitAliases =
            new Dictionary<string, FamilyIdentity>(StringComparer.OrdinalIgnoreCase)
            {
                [AliasKey("FFIII", "Awakened Cloud of Darkness")] = Family("Cloud of Darkness", "FFIII"),
                [AliasKey("Kingdom Hearts", "Cloud (KH)")] = Family("Cloud", "FFVII"),
                [AliasKey("Kingdom Hearts", "Sephiroth (KH)")] = Family("Sephiroth", "FFVII"),
                [AliasKey("Monster Hunter", "Hunter Fina")] = Family("Fina", "FFBE"),
                [AliasKey("Monster Hunter", "Hunter Jake")] = Family("Jake", "FFBE"),
                [AliasKey("Monster Hunter", "Hunter Lasswell")] = Family("Lasswell", "FFBE"),
                [AliasKey("Monster Hunter", "Hunter Lid")] = Family("Lid", "FFBE"),
                [AliasKey("Monster Hunter", "Hunter Nichol")] = Family("Nichol", "FFBE"),
                [AliasKey("Monster Hunter", "Hunter Rain")] = Family("Rain", "FFBE"),
                [AliasKey("Monster Hunter", "Hunter Sakura")] = Family("Sakura", "FFBE")
            };

        public static IReadOnlyList<FfbeSpriteUnitGroup> Group(IEnumerable<FfbeSpriteUnit> units)
        {
            FfbeSpriteUnit[] source = units.ToArray();
            var canonicalNamesBySeries = source
                .GroupBy(unit => unit.series ?? string.Empty, StringComparer.OrdinalIgnoreCase)
                .ToDictionary(
                    group => group.Key,
                    group => FindCanonicalNames(group),
                    StringComparer.OrdinalIgnoreCase);

            return source
                .Select(unit => new FamilyMember(
                    unit,
                    ResolveIdentity(
                        unit.name,
                        unit.series,
                        canonicalNamesBySeries[unit.series ?? string.Empty])))
                .GroupBy(member => member.Identity.Key, StringComparer.OrdinalIgnoreCase)
                .Select(group => new FfbeSpriteUnitGroup(
                    group.First().Identity.Name,
                    group.First().Identity.Series,
                    group.Select(member => member.Unit)
                        .OrderBy(unit => unit.id, StringComparer.Ordinal)
                        .ToArray()))
                .OrderBy(group => group.Name, StringComparer.OrdinalIgnoreCase)
                .ThenBy(group => group.Series, StringComparer.OrdinalIgnoreCase)
                .ToArray();
        }

        public static IReadOnlyCollection<string> FindCanonicalNames(IEnumerable<FfbeSpriteUnit> units)
        {
            return new HashSet<string>(units
                .Select(unit => unit.name?.Trim())
                .Where(IsCanonicalName), StringComparer.OrdinalIgnoreCase);
        }

        public static string Resolve(string sourceName, IReadOnlyCollection<string> canonicalNames)
        {
            return Resolve(sourceName, string.Empty, canonicalNames);
        }

        public static string Resolve(
            string sourceName,
            string series,
            IReadOnlyCollection<string> canonicalNames)
        {
            return ResolveIdentity(sourceName, series, canonicalNames).Name;
        }

        private static FamilyIdentity ResolveIdentity(
            string sourceName,
            string series,
            IReadOnlyCollection<string> canonicalNames)
        {
            string normalized = sourceName?.Trim() ?? string.Empty;
            string normalizedSeries = series?.Trim() ?? string.Empty;
            if (ExplicitAliases.TryGetValue(AliasKey(normalizedSeries, normalized), out FamilyIdentity alias))
            {
                return alias;
            }

            if (normalized.Length == 0 || canonicalNames.Contains(normalized) || IsComposite(normalized))
            {
                return Family(normalized, normalizedSeries);
            }

            string familyName = canonicalNames
                .Where(candidate => ContainsWholeName(normalized, candidate))
                .OrderBy(candidate => MatchPriority(normalized, candidate))
                .ThenByDescending(candidate => candidate.Length)
                .ThenBy(candidate => candidate, StringComparer.OrdinalIgnoreCase)
                .FirstOrDefault() ?? normalized;
            return Family(familyName, normalizedSeries);
        }

        private static bool IsCanonicalName(string name)
        {
            return !string.IsNullOrWhiteSpace(name) &&
                   name.Length >= 2 &&
                   name.All(char.IsLetterOrDigit);
        }

        private static bool IsComposite(string name)
        {
            return name.IndexOfAny(CompositeSeparators) >= 0;
        }

        private static bool ContainsWholeName(string source, string candidate)
        {
            int start = 0;
            while (start < source.Length)
            {
                int index = source.IndexOf(candidate, start, StringComparison.OrdinalIgnoreCase);
                if (index < 0)
                {
                    return false;
                }

                int end = index + candidate.Length;
                bool startsAtBoundary = index == 0 || !char.IsLetterOrDigit(source[index - 1]);
                bool endsAtBoundary = end == source.Length || !char.IsLetterOrDigit(source[end]);
                if (startsAtBoundary && endsAtBoundary)
                {
                    return true;
                }

                start = index + 1;
            }

            return false;
        }

        private static int MatchPriority(string source, string candidate)
        {
            if (source.EndsWith(candidate, StringComparison.OrdinalIgnoreCase))
            {
                return 0;
            }

            if (source.StartsWith(candidate, StringComparison.OrdinalIgnoreCase))
            {
                return 1;
            }

            return 2;
        }

        private static string AliasKey(string series, string sourceName)
        {
            return (series ?? string.Empty) + "\u001f" + (sourceName ?? string.Empty);
        }

        private static FamilyIdentity Family(string name, string series)
        {
            return new FamilyIdentity(name, series);
        }

        private sealed class FamilyIdentity
        {
            public FamilyIdentity(string name, string series)
            {
                Name = name;
                Series = series;
                Key = AliasKey(series, name);
            }

            public string Name { get; }
            public string Series { get; }
            public string Key { get; }
        }

        private sealed class FamilyMember
        {
            public FamilyMember(FfbeSpriteUnit unit, FamilyIdentity identity)
            {
                Unit = unit;
                Identity = identity;
            }

            public FfbeSpriteUnit Unit { get; }
            public FamilyIdentity Identity { get; }
        }
    }

    internal sealed class FfbeCharacterAnimationOption
    {
        public FfbeCharacterAnimationOption(
            FfbeSpriteUnit unit,
            FfbeSpriteAnimation animation,
            int variantIndex,
            string displayName)
        {
            Unit = unit;
            Animation = animation;
            VariantIndex = variantIndex;
            DisplayName = displayName;
        }

        public FfbeSpriteUnit Unit { get; }
        public FfbeSpriteAnimation Animation { get; }
        public int VariantIndex { get; }
        public string DisplayName { get; }
    }
}
