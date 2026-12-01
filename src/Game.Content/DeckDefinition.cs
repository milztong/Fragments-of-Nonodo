using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;

namespace StickCardRoguelike.Content;

public sealed class DeckCardEntry
{
    public DeckCardEntry(string cardDefinitionId, int copies)
    {
        if (string.IsNullOrWhiteSpace(cardDefinitionId))
        {
            throw new ArgumentException("A deck entry requires a card definition id.", nameof(cardDefinitionId));
        }

        if (copies <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(copies), "A deck entry requires at least one copy.");
        }

        CardDefinitionId = cardDefinitionId;
        Copies = copies;
    }

    public string CardDefinitionId { get; }

    public int Copies { get; }
}

public sealed class DeckDefinition
{
    public DeckDefinition(string id, IEnumerable<DeckCardEntry> entries)
    {
        if (string.IsNullOrWhiteSpace(id))
        {
            throw new ArgumentException("A deck definition requires an id.", nameof(id));
        }

        if (entries is null)
        {
            throw new ArgumentNullException(nameof(entries));
        }

        var entryList = new List<DeckCardEntry>();
        var cardIds = new HashSet<string>(StringComparer.Ordinal);
        int totalCards = 0;
        foreach (DeckCardEntry entry in entries)
        {
            if (entry is null)
            {
                throw new ArgumentException("A deck definition cannot contain a null entry.", nameof(entries));
            }

            if (!cardIds.Add(entry.CardDefinitionId))
            {
                throw new ArgumentException(
                    $"Card definition '{entry.CardDefinitionId}' occurs in more than one deck entry.",
                    nameof(entries));
            }

            totalCards = checked(totalCards + entry.Copies);
            entryList.Add(entry);
        }

        if (entryList.Count == 0)
        {
            throw new ArgumentException("A deck definition requires at least one entry.", nameof(entries));
        }

        Id = id;
        Entries = new ReadOnlyCollection<DeckCardEntry>(entryList);
        TotalCards = totalCards;
    }

    public string Id { get; }

    public IReadOnlyList<DeckCardEntry> Entries { get; }

    public int TotalCards { get; }
}
