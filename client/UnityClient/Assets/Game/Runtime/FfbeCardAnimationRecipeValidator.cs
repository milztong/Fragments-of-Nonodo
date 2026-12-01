using System;
using System.Linq;
using StickCardRoguelike.Content;

namespace StickCardRoguelike.UnityClient
{
    /// <summary>
    /// Development-time validation boundary for proprietary prototype sources. The game
    /// content itself remains usable when the FFBE reference archive is not shipped.
    /// </summary>
    internal static class FfbeCardAnimationRecipeValidator
    {
        public static void Validate(
            CardAnimationRecipeCatalog recipes,
            FfbeSpriteCatalog sourceCatalog)
        {
            if (recipes == null)
            {
                throw new ArgumentNullException(nameof(recipes));
            }

            if (sourceCatalog?.units == null)
            {
                throw new ArgumentException("The FFBE source catalog is incomplete.", nameof(sourceCatalog));
            }

            foreach (CardAnimationRecipe recipe in recipes.All)
            {
                foreach (CardAnimationClipReference clip in recipe.Clips)
                {
                    FfbeSpriteUnit unit = sourceCatalog.units.SingleOrDefault(candidate =>
                        string.Equals(candidate.id, clip.SourceUnitId, StringComparison.Ordinal));
                    if (unit == null)
                    {
                        throw new InvalidOperationException(
                            "Card '" + recipe.CardDefinitionId + "' references missing unit '" +
                            clip.SourceUnitId + "'.");
                    }

                    if (!string.Equals(unit.name, clip.SourceFormName, StringComparison.Ordinal))
                    {
                        throw new InvalidOperationException(
                            "Card '" + recipe.CardDefinitionId + "' expects form '" +
                            clip.SourceFormName + "' for unit '" + clip.SourceUnitId + "'.");
                    }

                    if (unit.animations == null || !unit.animations.Any(animation =>
                            string.Equals(
                                animation.key,
                                clip.AnimationKey,
                                StringComparison.Ordinal)))
                    {
                        throw new InvalidOperationException(
                            "Card '" + recipe.CardDefinitionId + "' references missing animation '" +
                            clip.AnimationKey + "' on unit '" + clip.SourceUnitId + "'.");
                    }
                }
            }
        }
    }
}
