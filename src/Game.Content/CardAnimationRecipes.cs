using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using StickCardRoguelike.Domain;

namespace StickCardRoguelike.Content;

public enum CardAnimationRecipeStatus
{
    SourceSelected,
    PreviewApproved
}

public sealed class CardAnimationClipReference
{
    public CardAnimationClipReference(
        string sourceUnitId,
        string sourceFormName,
        string animationKey)
    {
        SourceUnitId = RequireText(sourceUnitId, nameof(sourceUnitId));
        SourceFormName = RequireText(sourceFormName, nameof(sourceFormName));
        AnimationKey = RequireText(animationKey, nameof(animationKey));
    }

    public string SourceUnitId { get; }
    public string SourceFormName { get; }
    public string AnimationKey { get; }

    private static string RequireText(string value, string parameterName)
    {
        if (string.IsNullOrWhiteSpace(value) || value.Any(char.IsControl))
        {
            throw new ArgumentException("A clip reference requires valid text.", parameterName);
        }

        return value.Trim();
    }
}

public sealed class CardAnimationRecipe
{
    public const int RequiredClipCount = 3;

    public CardAnimationRecipe(
        string cardDefinitionId,
        CharacterId characterId,
        CardAnimationRecipeStatus status,
        IEnumerable<CardAnimationClipReference> clips,
        IEnumerable<float>? contactTimes = null,
        float? contactSpacing = null)
    {
        if (string.IsNullOrWhiteSpace(cardDefinitionId))
        {
            throw new ArgumentException("A card definition id is required.", nameof(cardDefinitionId));
        }

        if (!Enum.IsDefined(typeof(CharacterId), characterId))
        {
            throw new ArgumentOutOfRangeException(nameof(characterId));
        }

        if (!Enum.IsDefined(typeof(CardAnimationRecipeStatus), status))
        {
            throw new ArgumentOutOfRangeException(nameof(status));
        }

        if (clips is null)
        {
            throw new ArgumentNullException(nameof(clips));
        }

        CardAnimationClipReference[] clipCopy = clips.ToArray();
        if (clipCopy.Length != RequiredClipCount || clipCopy.Any(clip => clip is null))
        {
            throw new ArgumentException(
                "A card animation recipe requires exactly three valid clips.",
                nameof(clips));
        }

        CardDefinitionId = cardDefinitionId.Trim();
        CharacterId = characterId;
        Status = status;
        Clips = new ReadOnlyCollection<CardAnimationClipReference>(clipCopy);

        float[] contactCopy = contactTimes?.ToArray() ?? Array.Empty<float>();
        float previousContact = -1f;
        foreach (float contact in contactCopy)
        {
            if (float.IsNaN(contact) || float.IsInfinity(contact) ||
                contact <= 0f || contact >= 1f || contact <= previousContact)
            {
                throw new ArgumentException(
                    "Animation contact times must be strictly increasing values between zero and one.",
                    nameof(contactTimes));
            }

            previousContact = contact;
        }

        if (contactSpacing.HasValue &&
            (float.IsNaN(contactSpacing.Value) ||
             float.IsInfinity(contactSpacing.Value) ||
             contactSpacing.Value <= 0f))
        {
            throw new ArgumentOutOfRangeException(nameof(contactSpacing));
        }

        ContactTimes = new ReadOnlyCollection<float>(contactCopy);
        ContactSpacing = contactSpacing;
    }

    public string CardDefinitionId { get; }
    public CharacterId CharacterId { get; }
    public CardAnimationRecipeStatus Status { get; }
    public IReadOnlyList<CardAnimationClipReference> Clips { get; }
    public IReadOnlyList<float> ContactTimes { get; }
    public float? ContactSpacing { get; }
}

public sealed class CardAnimationRecipeCatalog
{
    private readonly IReadOnlyDictionary<string, CardAnimationRecipe> recipesByCardId;

    public CardAnimationRecipeCatalog(IEnumerable<CardAnimationRecipe> recipes)
    {
        if (recipes is null)
        {
            throw new ArgumentNullException(nameof(recipes));
        }

        CardAnimationRecipe[] entries = recipes.ToArray();
        if (entries.Any(recipe => recipe is null) ||
            entries.Select(recipe => recipe.CardDefinitionId)
                .Distinct(StringComparer.Ordinal)
                .Count() != entries.Length)
        {
            throw new ArgumentException(
                "Animation recipes must be valid and use unique card ids.",
                nameof(recipes));
        }

        All = new ReadOnlyCollection<CardAnimationRecipe>(entries);
        recipesByCardId = new ReadOnlyDictionary<string, CardAnimationRecipe>(
            entries.ToDictionary(recipe => recipe.CardDefinitionId, StringComparer.Ordinal));
    }

    public static CardAnimationRecipeCatalog Empty { get; } =
        new(Array.Empty<CardAnimationRecipe>());

    public IReadOnlyList<CardAnimationRecipe> All { get; }

    public bool TryGet(string cardDefinitionId, out CardAnimationRecipe recipe)
    {
        if (cardDefinitionId is not null &&
            recipesByCardId.TryGetValue(cardDefinitionId, out CardAnimationRecipe? found))
        {
            recipe = found;
            return true;
        }

        recipe = null!;
        return false;
    }

    public CardAnimationRecipe GetRequired(string cardDefinitionId)
    {
        if (!TryGet(cardDefinitionId, out CardAnimationRecipe recipe))
        {
            throw new KeyNotFoundException(
                $"Card animation recipe '{cardDefinitionId}' does not exist.");
        }

        return recipe;
    }
}
