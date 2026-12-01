using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Globalization;
using System.Linq;
using StickCardRoguelike.Domain;

namespace StickCardRoguelike.Content;

public sealed class GameContentCatalog
{
    private readonly IReadOnlyDictionary<string, DeckDefinition> decksById;
    private readonly IReadOnlyDictionary<string, CampaignBlueprint> campaignsById;
    private readonly IReadOnlyDictionary<string, EncounterDefinition> encountersById;

    public GameContentCatalog(
        ContentVersion version,
        IEnumerable<CardDefinition> cards,
        IEnumerable<DeckDefinition> decks,
        IEnumerable<CampaignBlueprint>? campaigns = null,
        IEnumerable<EncounterDefinition>? encounters = null,
        WeaponClassCatalog? weaponClasses = null,
        CardAnimationRecipeCatalog? cardAnimationRecipes = null)
    {
        if (decks is null)
        {
            throw new ArgumentNullException(nameof(decks));
        }

        Version = version ?? throw new ArgumentNullException(nameof(version));
        Cards = new CardCatalog(cards);
        WeaponClasses = weaponClasses ?? WeaponClassCatalog.BuiltIn;
        CardAnimationRecipes = cardAnimationRecipes ?? CardAnimationRecipeCatalog.Empty;
        foreach (CardAnimationRecipe recipe in CardAnimationRecipes.All)
        {
            if (!Cards.Contains(recipe.CardDefinitionId))
            {
                throw new ArgumentException(
                    $"Animation recipe references unknown card '{recipe.CardDefinitionId}'.",
                    nameof(cardAnimationRecipes));
            }
        }

        var orderedDecks = new List<DeckDefinition>();
        var indexedDecks = new Dictionary<string, DeckDefinition>(StringComparer.Ordinal);
        foreach (DeckDefinition deck in decks)
        {
            if (deck is null)
            {
                throw new ArgumentException("A content catalog cannot contain a null deck.", nameof(decks));
            }

            if (!indexedDecks.TryAdd(deck.Id, deck))
            {
                throw new ArgumentException(
                    $"Deck definition id '{deck.Id}' occurs more than once.",
                    nameof(decks));
            }

            foreach (DeckCardEntry entry in deck.Entries)
            {
                if (!Cards.Contains(entry.CardDefinitionId))
                {
                    throw new ArgumentException(
                        $"Deck '{deck.Id}' references unknown card '{entry.CardDefinitionId}'.",
                        nameof(decks));
                }
            }

            orderedDecks.Add(deck);
        }

        if (orderedDecks.Count == 0)
        {
            throw new ArgumentException("A content catalog requires at least one deck.", nameof(decks));
        }

        Decks = new ReadOnlyCollection<DeckDefinition>(orderedDecks);
        decksById = new ReadOnlyDictionary<string, DeckDefinition>(indexedDecks);

        var orderedEncounters = new List<EncounterDefinition>();
        var indexedEncounters = new Dictionary<string, EncounterDefinition>(StringComparer.Ordinal);
        foreach (EncounterDefinition encounter in encounters ?? Array.Empty<EncounterDefinition>())
        {
            if (encounter is null)
            {
                throw new ArgumentException(
                    "A content catalog cannot contain a null encounter.",
                    nameof(encounters));
            }

            if (!indexedEncounters.TryAdd(encounter.Id, encounter))
            {
                throw new ArgumentException(
                    $"Encounter definition id '{encounter.Id}' occurs more than once.",
                    nameof(encounters));
            }

            if (!indexedDecks.ContainsKey(encounter.EnemyDeckId))
            {
                throw new ArgumentException(
                    $"Encounter '{encounter.Id}' references unknown deck '{encounter.EnemyDeckId}'.",
                    nameof(encounters));
            }

            orderedEncounters.Add(encounter);
        }

        Encounters = new ReadOnlyCollection<EncounterDefinition>(orderedEncounters);
        encountersById = new ReadOnlyDictionary<string, EncounterDefinition>(indexedEncounters);

        var orderedCampaigns = new List<CampaignBlueprint>();
        var indexedCampaigns = new Dictionary<string, CampaignBlueprint>(StringComparer.Ordinal);
        foreach (CampaignBlueprint campaign in campaigns ?? Array.Empty<CampaignBlueprint>())
        {
            if (campaign is null)
            {
                throw new ArgumentException(
                    "A content catalog cannot contain a null campaign.",
                    nameof(campaigns));
            }

            if (!campaign.ContentVersion.Equals(Version))
            {
                throw new ArgumentException(
                    $"Campaign '{campaign.Id}' uses a different content version.",
                    nameof(campaigns));
            }

            if (!indexedCampaigns.TryAdd(campaign.Id, campaign))
            {
                throw new ArgumentException(
                    $"Campaign blueprint id '{campaign.Id}' occurs more than once.",
                    nameof(campaigns));
            }

            foreach (CampaignCardReward reward in campaign.Nodes.SelectMany(node => node.CardRewards))
            {
                if (!Cards.Contains(reward.CardDefinitionId))
                {
                    throw new ArgumentException(
                        $"Campaign '{campaign.Id}' references unknown reward card '{reward.CardDefinitionId}'.",
                        nameof(campaigns));
                }
            }

            foreach (CampaignWeaponReward reward in campaign.Nodes.SelectMany(
                node => node.WeaponRewards))
            {
                var weaponClassId = new WeaponClassId(reward.WeaponClassId);
                if (!WeaponClasses.TryGet(weaponClassId, out WeaponClassDefinition weaponClass))
                {
                    throw new ArgumentException(
                        $"Campaign '{campaign.Id}' references unknown reward weapon class " +
                        $"'{reward.WeaponClassId}'.",
                        nameof(campaigns));
                }

                if (!weaponClass.Supports(CharacterId.Rain))
                {
                    throw new ArgumentException(
                        $"Campaign '{campaign.Id}' rewards weapon class '{reward.WeaponClassId}' " +
                        "which Rain cannot equip.",
                        nameof(campaigns));
                }
            }

            foreach (CampaignNodeDefinition node in campaign.Nodes.Where(node => node.IsBattle))
            {
                if (!encountersById.ContainsKey(node.EncounterId!))
                {
                    throw new ArgumentException(
                        $"Campaign '{campaign.Id}' references unknown encounter '{node.EncounterId}'.",
                        nameof(campaigns));
                }
            }

            orderedCampaigns.Add(campaign);
        }

        Campaigns = new ReadOnlyCollection<CampaignBlueprint>(orderedCampaigns);
        campaignsById = new ReadOnlyDictionary<string, CampaignBlueprint>(indexedCampaigns);
    }

    public ContentVersion Version { get; }

    public CardCatalog Cards { get; }

    public WeaponClassCatalog WeaponClasses { get; }

    public CardAnimationRecipeCatalog CardAnimationRecipes { get; }

    public IReadOnlyList<DeckDefinition> Decks { get; }

    public IReadOnlyList<CampaignBlueprint> Campaigns { get; }

    public IReadOnlyList<EncounterDefinition> Encounters { get; }

    public DeckDefinition GetRequiredDeck(string deckId)
    {
        if (string.IsNullOrWhiteSpace(deckId))
        {
            throw new ArgumentException("A deck definition id is required.", nameof(deckId));
        }

        if (!decksById.TryGetValue(deckId, out DeckDefinition? deck))
        {
            throw new KeyNotFoundException($"Deck definition '{deckId}' does not exist in this catalog.");
        }

        return deck;
    }

    public IReadOnlyList<CardInstance> CreateDeck(string deckId, string instancePrefix)
    {
        if (string.IsNullOrWhiteSpace(instancePrefix))
        {
            throw new ArgumentException("A deck instance prefix is required.", nameof(instancePrefix));
        }

        DeckDefinition deck = GetRequiredDeck(deckId);
        var instances = new List<CardInstance>(deck.TotalCards);
        int instanceNumber = 1;

        foreach (DeckCardEntry entry in deck.Entries)
        {
            CardDefinition definition = Cards.GetRequired(entry.CardDefinitionId);
            for (int copy = 0; copy < entry.Copies; copy++)
            {
                string instanceId = string.Concat(
                    instancePrefix,
                    "-",
                    instanceNumber.ToString("D3", CultureInfo.InvariantCulture));
                instances.Add(new CardInstance(instanceId, definition));
                instanceNumber++;
            }
        }

        return new ReadOnlyCollection<CardInstance>(instances);
    }

    public CampaignBlueprint GetRequiredCampaign(string campaignId)
    {
        if (string.IsNullOrWhiteSpace(campaignId))
        {
            throw new ArgumentException("A campaign blueprint id is required.", nameof(campaignId));
        }

        if (!campaignsById.TryGetValue(campaignId, out CampaignBlueprint? campaign))
        {
            throw new KeyNotFoundException(
                $"Campaign blueprint '{campaignId}' does not exist in this catalog.");
        }

        return campaign;
    }

    public EncounterDefinition GetRequiredEncounter(string encounterId)
    {
        if (string.IsNullOrWhiteSpace(encounterId))
        {
            throw new ArgumentException("An encounter definition id is required.", nameof(encounterId));
        }

        if (!encountersById.TryGetValue(encounterId, out EncounterDefinition? encounter))
        {
            throw new KeyNotFoundException(
                $"Encounter definition '{encounterId}' does not exist in this catalog.");
        }

        return encounter;
    }

    public IReadOnlyList<CardInstanceSnapshot> CreateCampaignDeck(
        string deckId,
        string instancePrefix)
    {
        return new ReadOnlyCollection<CardInstanceSnapshot>(
            CreateDeck(deckId, instancePrefix)
                .Select(card => new CardInstanceSnapshot(
                    card.InstanceId,
                    card.Definition.Id))
                .ToArray());
    }

    public MatchState RestoreMatch(MatchSnapshot snapshot)
    {
        if (snapshot is null)
        {
            throw new ArgumentNullException(nameof(snapshot));
        }

        if (!Version.Equals(snapshot.ContentVersion))
        {
            throw new InvalidOperationException(
                $"Snapshot content version '{snapshot.ContentVersion}' does not match catalog version '{Version}'.");
        }

        return MatchState.Restore(snapshot, Cards.GetRequired);
    }

    public CampaignRun RestoreCampaignRun(CampaignRunSnapshot snapshot)
    {
        if (snapshot is null)
        {
            throw new ArgumentNullException(nameof(snapshot));
        }

        if (!Version.Equals(snapshot.ContentVersion))
        {
            throw new InvalidOperationException(
                $"Snapshot content version '{snapshot.ContentVersion}' does not match catalog version '{Version}'.");
        }

        foreach (CardInstanceSnapshot card in snapshot.Deck)
        {
            Cards.GetRequired(card.DefinitionId);
        }

        return CampaignRun.Restore(
            snapshot,
            GetRequiredCampaign(snapshot.BlueprintId));
    }
}
