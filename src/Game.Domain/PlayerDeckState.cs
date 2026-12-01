using System;
using System.Collections.Generic;
using System.Linq;

namespace StickCardRoguelike.Domain;

public sealed class PlayerDeckState
{
    private readonly Queue<CardInstance> _drawPile;
    private readonly List<CardInstance> _hand;
    private readonly List<CardInstance> _discardPile;
    private int _shuffleState;

    internal PlayerDeckState(IEnumerable<CardInstance> orderedDeck)
    {
        if (orderedDeck is null)
        {
            throw new ArgumentNullException(nameof(orderedDeck));
        }

        CardInstance[] cards = orderedDeck.ToArray();
        if (cards.Any(card => card is null))
        {
            throw new ArgumentException("A deck cannot contain empty cards.", nameof(orderedDeck));
        }

        int uniqueIds = cards
            .Select(card => card.InstanceId)
            .Distinct(StringComparer.Ordinal)
            .Count();

        if (uniqueIds != cards.Length)
        {
            throw new ArgumentException("Every card instance id in a deck must be unique.", nameof(orderedDeck));
        }

        _drawPile = new Queue<CardInstance>(cards);
        _hand = new List<CardInstance>();
        _discardPile = new List<CardInstance>();
        _shuffleState = CreateShuffleSeed(cards);
    }

    private PlayerDeckState(
        IEnumerable<CardInstance> drawPile,
        IEnumerable<CardInstance> hand,
        IEnumerable<CardInstance> discardPile,
        int shuffleState)
    {
        _drawPile = new Queue<CardInstance>(drawPile);
        _hand = new List<CardInstance>(hand);
        _discardPile = new List<CardInstance>(discardPile);
        _shuffleState = shuffleState;
    }

    public IReadOnlyList<CardInstance> Hand => _hand.AsReadOnly();
    public IReadOnlyList<CardInstance> DiscardPile => _discardPile.AsReadOnly();
    public int DrawPileCount => _drawPile.Count;

    internal PlayerDeckSnapshot CreateSnapshot()
    {
        return new PlayerDeckSnapshot(
            _drawPile.Select(CreateCardSnapshot),
            _hand.Select(CreateCardSnapshot),
            _discardPile.Select(CreateCardSnapshot),
            _shuffleState);
    }

    internal static PlayerDeckState Restore(
        PlayerDeckSnapshot snapshot,
        Func<string, CardDefinition> definitionResolver)
    {
        if (snapshot is null)
        {
            throw new ArgumentNullException(nameof(snapshot));
        }

        if (definitionResolver is null)
        {
            throw new ArgumentNullException(nameof(definitionResolver));
        }

        return new PlayerDeckState(
            snapshot.DrawPile.Select(CreateCard),
            snapshot.Hand.Select(CreateCard),
            snapshot.DiscardPile.Select(CreateCard),
            snapshot.ShuffleState);

        CardInstance CreateCard(CardInstanceSnapshot card)
        {
            CardDefinition definition = definitionResolver(card.DefinitionId)
                ?? throw new InvalidOperationException(
                    $"Card definition resolver returned null for '{card.DefinitionId}'.");
            return new CardInstance(card.InstanceId, definition);
        }
    }

    internal void Draw(int amount, int maximumHandSize)
    {
        if (amount < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(amount));
        }

        if (maximumHandSize < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(maximumHandSize));
        }

        if (_hand.Count > maximumHandSize)
        {
            throw new InvalidOperationException("The hand already exceeds its maximum size.");
        }

        int availableSlots = maximumHandSize - _hand.Count;
        int cardsToDraw = Math.Min(amount, availableSlots);
        for (int index = 0; index < cardsToDraw; index++)
        {
            if (_drawPile.Count == 0)
            {
                RefillFromDiscardPile();
            }

            if (_drawPile.Count == 0)
            {
                break;
            }

            _hand.Add(_drawPile.Dequeue());
        }
    }

    internal CardInstance GetCardInHand(string instanceId)
    {
        CardInstance? card = _hand.Find(item =>
            string.Equals(item.InstanceId, instanceId, StringComparison.Ordinal));

        return card ?? throw new InvalidOperationException(
            $"Card instance '{instanceId}' is not in the player's hand.");
    }

    internal CardInstance GetCard(string instanceId)
    {
        CardInstance? card = _hand
            .Concat(_drawPile)
            .Concat(_discardPile)
            .FirstOrDefault(item => string.Equals(
                item.InstanceId,
                instanceId,
                StringComparison.Ordinal));

        return card ?? throw new InvalidOperationException(
            $"Card instance '{instanceId}' is not part of the player's deck.");
    }

    internal void DiscardFromHand(string instanceId)
    {
        CardInstance card = GetCardInHand(instanceId);
        _hand.Remove(card);
        _discardPile.Add(card);
    }

    private static CardInstanceSnapshot CreateCardSnapshot(CardInstance card)
    {
        return new CardInstanceSnapshot(card.InstanceId, card.Definition.Id);
    }

    private void RefillFromDiscardPile()
    {
        if (_discardPile.Count == 0)
        {
            return;
        }

        CardInstance[] cards = _discardPile.ToArray();
        _discardPile.Clear();

        for (int index = cards.Length - 1; index > 0; index--)
        {
            int swapIndex = (int)(NextRandom() % (uint)(index + 1));
            (cards[index], cards[swapIndex]) = (cards[swapIndex], cards[index]);
        }

        foreach (CardInstance card in cards)
        {
            _drawPile.Enqueue(card);
        }
    }

    private uint NextRandom()
    {
        uint value = unchecked((uint)_shuffleState);
        value ^= value << 13;
        value ^= value >> 17;
        value ^= value << 5;
        _shuffleState = unchecked((int)value);
        return value;
    }

    private static int CreateShuffleSeed(IEnumerable<CardInstance> cards)
    {
        const uint offsetBasis = 2166136261;
        const uint prime = 16777619;
        uint hash = offsetBasis;

        foreach (CardInstance card in cards)
        {
            foreach (char character in card.InstanceId)
            {
                hash ^= character;
                hash *= prime;
            }
        }

        if (hash == 0)
        {
            hash = 0x9E3779B9;
        }

        return unchecked((int)hash);
    }
}
