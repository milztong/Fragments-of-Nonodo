using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using StickCardRoguelike.Domain;

namespace StickCardRoguelike.Content;

public sealed class CardCatalog
{
    private readonly IReadOnlyDictionary<string, CardDefinition> definitionsById;

    public CardCatalog(IEnumerable<CardDefinition> definitions)
    {
        if (definitions is null)
        {
            throw new ArgumentNullException(nameof(definitions));
        }

        var orderedDefinitions = new List<CardDefinition>();
        var indexedDefinitions = new Dictionary<string, CardDefinition>(StringComparer.Ordinal);
        foreach (CardDefinition definition in definitions)
        {
            if (definition is null)
            {
                throw new ArgumentException("A card catalog cannot contain null definitions.", nameof(definitions));
            }

            if (!indexedDefinitions.TryAdd(definition.Id, definition))
            {
                throw new ArgumentException(
                    $"Card definition id '{definition.Id}' occurs more than once.",
                    nameof(definitions));
            }

            orderedDefinitions.Add(definition);
        }

        if (orderedDefinitions.Count == 0)
        {
            throw new ArgumentException("A card catalog requires at least one definition.", nameof(definitions));
        }

        Definitions = new ReadOnlyCollection<CardDefinition>(orderedDefinitions);
        definitionsById = new ReadOnlyDictionary<string, CardDefinition>(indexedDefinitions);
    }

    public IReadOnlyList<CardDefinition> Definitions { get; }

    public bool Contains(string definitionId)
    {
        return !string.IsNullOrWhiteSpace(definitionId) && definitionsById.ContainsKey(definitionId);
    }

    public CardDefinition GetRequired(string definitionId)
    {
        if (string.IsNullOrWhiteSpace(definitionId))
        {
            throw new ArgumentException("A card definition id is required.", nameof(definitionId));
        }

        if (!definitionsById.TryGetValue(definitionId, out CardDefinition? definition))
        {
            throw new KeyNotFoundException($"Card definition '{definitionId}' does not exist in this catalog.");
        }

        return definition;
    }
}
