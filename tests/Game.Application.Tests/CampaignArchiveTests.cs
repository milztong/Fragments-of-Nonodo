using StickCardRoguelike.Application;
using StickCardRoguelike.Domain;
using Xunit;

namespace Game.Application.Tests;

public sealed class CampaignArchiveTests
{
    [Fact]
    public void BattlePhaseRequiresActiveMatch()
    {
        CampaignRunSnapshot snapshot = CreateBattleSnapshot();

        Assert.Throws<ArgumentException>(() => new CampaignArchive(
            CampaignArchive.CurrentFormatVersion,
            snapshot,
            null));
    }

    [Fact]
    public void MapPhaseRejectsActiveMatch()
    {
        CampaignRunSnapshot battle = CreateBattleSnapshot();
        var map = new CampaignRunSnapshot(
            CampaignRunSnapshot.CurrentFormatVersion,
            battle.RunId,
            battle.BlueprintId,
            battle.ContentVersion.Value,
            CampaignRunPhase.Map,
            null,
            Array.Empty<string>(),
            new[] { "battle" },
            battle.Deck,
            battle.Weapons,
            battle.EquippedWeaponInstanceId);

        Assert.Throws<ArgumentException>(() => new CampaignArchive(
            CampaignArchive.CurrentFormatVersion,
            map,
            CreateMatchArchive()));
    }

    private static CampaignRunSnapshot CreateBattleSnapshot()
    {
        return new CampaignRunSnapshot(
            CampaignRunSnapshot.CurrentFormatVersion,
            "run",
            "campaign",
            "content",
            CampaignRunPhase.Battle,
            "battle",
            Array.Empty<string>(),
            Array.Empty<string>(),
            new[] { new CardInstanceSnapshot("card-001", "card.light") },
            new[]
            {
                new CampaignWeaponSnapshot(
                    "weapon-001",
                    "weapon.one-handed-sword",
                    "default.training-sword",
                    "Training Sword")
            },
            "weapon-001");
    }

    private static MatchArchive CreateMatchArchive()
    {
        var card = new CardDefinition("card.light", "Light", AttackType.Light, 2);
        var deck = Enumerable.Range(1, 10)
            .Select(index => new CardInstance("card-" + index, card))
            .ToArray();
        var match = new MatchState(
            new ContentVersion("content"),
            CharacterId.Rain,
            deck,
            CharacterId.Lasswell,
            Enumerable.Range(1, 10)
                .Select(index => new CardInstance("enemy-" + index, card))
                .ToArray(),
            PlayerId.PlayerOne);
        return new MatchArchive(
            MatchArchive.CurrentFormatVersion,
            "match",
            match.CreateSnapshot(),
            Array.Empty<RecordedResolutionStep>());
    }
}
