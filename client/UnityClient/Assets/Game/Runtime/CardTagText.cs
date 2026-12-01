using System;
using System.Collections.Generic;
using System.Linq;
using StickCardRoguelike.Domain;

namespace StickCardRoguelike.UnityClient
{
    internal static class CardTagText
    {
        public static string Describe(IReadOnlyList<CardTag> tags)
        {
            if (tags == null)
            {
                throw new ArgumentNullException(nameof(tags));
            }

            return tags.Count == 0
                ? string.Empty
                : string.Join(" + ", tags.Select(Label));
        }

        public static string Label(CardTag tag)
        {
            if (tag == CardTags.Precision)
            {
                return "PRÄZISION";
            }

            if (tag == CardTags.Forceful)
            {
                return "WUCHT";
            }

            if (tag == CardTags.MultiHit)
            {
                return "MEHRSCHLAG";
            }

            if (tag == CardTags.Toxic)
            {
                return "TOXISCH";
            }

            if (tag == CardTags.Vampiric)
            {
                return "VAMPIRISCH";
            }

            if (tag == CardTags.Recovery)
            {
                return "ERHOLUNG";
            }

            return tag.Value.ToUpperInvariant();
        }
    }
}
