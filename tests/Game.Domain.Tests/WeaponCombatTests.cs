using System.Linq;
using StickCardRoguelike.Domain;
using Xunit;

namespace Game.Domain.Tests;

public sealed class WeaponCombatTests
{
    [Theory]
    [InlineData(WeaponEffectType.BonusDamage, 2, 1, 3)]
    [InlineData(WeaponEffectType.CriticalDamage, 2, 2, 4)]
    [InlineData(WeaponEffectType.ApplyBleed, 1, 1, 2)]
    [InlineData(WeaponEffectType.ApplyPoison, 1, 1, 2)]
    [InlineData(WeaponEffectType.LifeSteal, 25, 25, 50)]
    public void TaggedCardAmplifiesEverySupportedBuildEffect(
        WeaponEffectType effectType,
        int baseAmount,
        int bonusAmount,
        int expectedAmount)
    {
        var effect = new WeaponEffectDefinition(
            "test.build",
            effectType,
            WeaponEffectTrigger.EveryHit,
            baseAmount);
        var weapon = new WeaponCombatProfile(
            "test-weapon",
            "Testwaffe",
            new[] { effect },
            new[]
            {
                new WeaponCardSynergyDefinition(
                    "test.synergy",
                    CardTags.Forceful,
                    effect.Id,
                    bonusAmount)
            });
        CardInstance[] deck = TaggedDeck(CardTags.Forceful);
        MatchState match = new(
            new ContentVersion("synergy-test-1"),
            CharacterId.Rain,
            deck,
            CharacterId.Lasswell,
            TestData.CreateDeck("p2", 20, AttackType.Light),
            PlayerId.PlayerOne,
            weapon,
            WeaponCombatProfile.Neutral);
        TestData.SubmitBoth(
            match,
            TestData.PlanWithCard(deck[0].InstanceId, 0, AttackType.Light, DefenseType.Block),
            TestData.BasicPlan(AttackType.Heavy, DefenseType.Block));

        ResolutionStep result = new CombatResolver().ResolveNext(match);

        Assert.Equal(expectedAmount, Assert.Single(result.Events.OfType<WeaponEffectApplied>()).Amount);
    }

    [Fact]
    public void TaggedCardAmplifiesItsMatchingWeaponEffect()
    {
        var effect = new WeaponEffectDefinition(
            "test.power",
            WeaponEffectType.BonusDamage,
            WeaponEffectTrigger.EveryHit,
            2);
        var synergy = new WeaponCardSynergyDefinition(
            "test.forceful",
            CardTags.Forceful,
            effect.Id,
            1);
        WeaponCombatProfile weapon = new(
            "test-weapon",
            "Testwaffe",
            new[] { effect },
            new[] { synergy });
        CardInstance[] deck = TaggedDeck(CardTags.Forceful);
        MatchState match = new(
            new ContentVersion("synergy-test-1"),
            CharacterId.Rain,
            deck,
            CharacterId.Lasswell,
            TestData.CreateDeck("p2", 20, AttackType.Light),
            PlayerId.PlayerOne,
            weapon,
            WeaponCombatProfile.Neutral);
        TestData.SubmitBoth(
            match,
            TestData.PlanWithCard(deck[0].InstanceId, 0, AttackType.Light, DefenseType.Block),
            TestData.BasicPlan(AttackType.Heavy, DefenseType.Block));

        ResolutionStep result = new CombatResolver().ResolveNext(match);

        Assert.Equal(95, match.PlayerTwo.Health);
        Assert.Equal(3, Assert.Single(result.Events.OfType<WeaponEffectApplied>()).Amount);
    }

    [Fact]
    public void UntaggedAttackKeepsTheBaseWeaponEffectAmount()
    {
        var effect = new WeaponEffectDefinition(
            "test.power",
            WeaponEffectType.BonusDamage,
            WeaponEffectTrigger.EveryHit,
            2);
        WeaponCombatProfile weapon = new(
            "test-weapon",
            "Testwaffe",
            new[] { effect },
            new[]
            {
                new WeaponCardSynergyDefinition(
                    "test.forceful",
                    CardTags.Forceful,
                    effect.Id,
                    1)
            });
        MatchState match = CreateMatch(weapon);
        TestData.SubmitBoth(
            match,
            TestData.BasicPlan(AttackType.Light, DefenseType.Block),
            TestData.BasicPlan(AttackType.Heavy, DefenseType.Block));

        ResolutionStep result = new CombatResolver().ResolveNext(match);

        Assert.Equal(97, match.PlayerTwo.Health);
        Assert.Equal(2, Assert.Single(result.Events.OfType<WeaponEffectApplied>()).Amount);
    }

    [Fact]
    public void MatchingBonusDamageAppliesAfterTheAttack()
    {
        WeaponCombatProfile weapon = Profile(
            new WeaponEffectDefinition(
                "test.light-damage",
                WeaponEffectType.BonusDamage,
                WeaponEffectTrigger.LightHit,
                1));
        MatchState match = CreateMatch(weapon);
        TestData.SubmitBoth(
            match,
            TestData.BasicPlan(AttackType.Light, DefenseType.Block),
            TestData.BasicPlan(AttackType.Heavy, DefenseType.Block));

        ResolutionStep result = new CombatResolver().ResolveNext(match);

        Assert.Equal(98, match.PlayerTwo.Health);
        WeaponEffectApplied effect = Assert.Single(result.Events.OfType<WeaponEffectApplied>());
        Assert.Equal("test.light-damage", effect.EffectId);
        Assert.Equal(1, effect.Amount);
        Assert.Equal(2, result.Events.OfType<DamageDealt>().Sum(item => item.Amount));
    }

    [Fact]
    public void ConditionalEffectDoesNotApplyToAnotherAttackType()
    {
        WeaponCombatProfile weapon = Profile(
            new WeaponEffectDefinition(
                "test.light-damage",
                WeaponEffectType.BonusDamage,
                WeaponEffectTrigger.LightHit,
                1));
        MatchState match = CreateMatch(weapon);
        TestData.SubmitBoth(
            match,
            TestData.BasicPlan(AttackType.Heavy, DefenseType.Block),
            TestData.BasicPlan(AttackType.Light, DefenseType.Dodge));

        ResolutionStep result = new CombatResolver().ResolveNext(match);

        Assert.Equal(99, match.PlayerTwo.Health);
        Assert.Empty(result.Events.OfType<WeaponEffectApplied>());
    }

    [Fact]
    public void CounteredAttackCannotTriggerAWeaponEffect()
    {
        WeaponCombatProfile weapon = Profile(
            new WeaponEffectDefinition(
                "test.all-damage",
                WeaponEffectType.BonusDamage,
                WeaponEffectTrigger.EveryHit,
                3));
        MatchState match = CreateMatch(weapon);
        TestData.SubmitBoth(
            match,
            TestData.BasicPlan(AttackType.Light, DefenseType.Block),
            TestData.BasicPlan(AttackType.Heavy, DefenseType.Parry));

        ResolutionStep result = new CombatResolver().ResolveNext(match);

        Assert.Equal(100, match.PlayerTwo.Health);
        Assert.Empty(result.Events.OfType<WeaponEffectApplied>());
    }

    [Fact]
    public void LifeStealUsesActualDamageAndSurvivesSnapshotRestore()
    {
        WeaponCombatProfile weapon = Profile(
            new WeaponEffectDefinition(
                "test.life-steal",
                WeaponEffectType.LifeSteal,
                WeaponEffectTrigger.ClassHit,
                100));
        MatchState original = CreateMatch(weapon);
        MatchSnapshot snapshot = original.CreateSnapshot();
        var woundedPlayer = new PlayerStateSnapshot(
            snapshot.PlayerOne.Id,
            snapshot.PlayerOne.CharacterId,
            90,
            snapshot.PlayerOne.AttackCursor,
            snapshot.PlayerOne.DefenseCursor,
            snapshot.PlayerOne.Cards,
            snapshot.PlayerOne.Plan,
            snapshot.PlayerOne.EquippedWeapon);
        var woundedSnapshot = new MatchSnapshot(
            MatchSnapshot.CurrentFormatVersion,
            snapshot.ContentVersion.Value,
            snapshot.RoundNumber,
            snapshot.Phase,
            snapshot.ActiveAttacker,
            snapshot.RoundStartingAttacker,
            woundedPlayer,
            snapshot.PlayerTwo);
        MatchState match = MatchState.Restore(
            woundedSnapshot,
            definitionId => new CardDefinition(
                definitionId,
                definitionId,
                AttackType.Light,
                BattleRules.StandardCardDamage));
        TestData.SubmitBoth(
            match,
            TestData.BasicPlan(AttackType.Class, DefenseType.Block),
            TestData.BasicPlan(AttackType.Light, DefenseType.Block));

        ResolutionStep result = new CombatResolver().ResolveNext(match);

        Assert.Equal(91, match.PlayerOne.Health);
        Assert.Equal(99, match.PlayerTwo.Health);
        Assert.Contains(result.Events, item => item is WeaponEffectApplied);
        Assert.Contains(result.Events, item =>
            item is HealthRestored restored && restored.Amount == 1);
        Assert.Equal(
            "test.life-steal",
            match.PlayerOne.EquippedWeapon.Effects.Single().Id);
    }

    [Fact]
    public void PercentageLifeStealRoundsARealHitUpToOneHealth()
    {
        WeaponCombatProfile weapon = Profile(new WeaponEffectDefinition(
            "test.life-drain",
            WeaponEffectType.LifeSteal,
            WeaponEffectTrigger.EveryHit,
            25));
        MatchState original = CreateMatch(weapon);
        MatchSnapshot snapshot = original.CreateSnapshot();
        var woundedPlayer = new PlayerStateSnapshot(
            snapshot.PlayerOne.Id,
            snapshot.PlayerOne.CharacterId,
            90,
            0,
            0,
            snapshot.PlayerOne.Cards,
            null,
            snapshot.PlayerOne.EquippedWeapon);
        MatchState match = MatchState.Restore(
            new MatchSnapshot(
                MatchSnapshot.CurrentFormatVersion,
                snapshot.ContentVersion.Value,
                1,
                MatchPhase.Planning,
                PlayerId.PlayerOne,
                PlayerId.PlayerOne,
                woundedPlayer,
                snapshot.PlayerTwo),
            definitionId => new CardDefinition(
                definitionId,
                definitionId,
                AttackType.Light,
                BattleRules.StandardCardDamage));
        TestData.SubmitBoth(
            match,
            TestData.BasicPlan(AttackType.Light, DefenseType.Block),
            TestData.BasicPlan(AttackType.Heavy, DefenseType.Block));

        new CombatResolver().ResolveNext(match);

        Assert.Equal(91, match.PlayerOne.Health);
    }

    [Fact]
    public void CriticalDamageTriggersOnEveryThirdSuccessfulHit()
    {
        MatchState match = CreateMatch(Profile(new WeaponEffectDefinition(
            "test.critical",
            WeaponEffectType.CriticalDamage,
            WeaponEffectTrigger.EveryHit,
            4,
            3)));
        TestData.SubmitBoth(
            match,
            TestData.BasicPlan(AttackType.Light, DefenseType.Block),
            TestData.BasicPlan(AttackType.Heavy, DefenseType.Block));
        var resolver = new CombatResolver();

        ResolutionStep first = resolver.ResolveNext(match);
        ResolutionStep second = resolver.ResolveNext(match);
        ResolutionStep third = resolver.ResolveNext(match);

        Assert.Empty(first.Events.OfType<WeaponEffectApplied>());
        Assert.Empty(second.Events.OfType<WeaponEffectApplied>());
        Assert.Single(third.Events.OfType<WeaponEffectApplied>());
        Assert.Equal(93, match.PlayerTwo.Health);
        Assert.Equal(3, match.PlayerOne.SuccessfulWeaponHits);
    }

    [Fact]
    public void BleedDealsStackDamageAtRoundEndThenExpires()
    {
        MatchState match = CreateMatch(Profile(new WeaponEffectDefinition(
            "test.bleed",
            WeaponEffectType.ApplyBleed,
            WeaponEffectTrigger.EveryHit,
            1)));
        TestData.SubmitBoth(
            match,
            TestData.BasicPlan(AttackType.Light, DefenseType.Block),
            TestData.BasicPlan(AttackType.Heavy, DefenseType.Block));
        var resolver = new CombatResolver();
        ResolutionStep result = null!;

        for (int index = 0; index < BattleRules.SlotsPerQueue; index++)
        {
            result = resolver.ResolveNext(match);
        }

        StatusEffectTriggered triggered = Assert.Single(
            result.Events.OfType<StatusEffectTriggered>());
        Assert.Equal(StatusEffectType.Bleed, triggered.StatusType);
        Assert.Equal(5, triggered.Damage);
        Assert.Equal(90, match.PlayerTwo.Health);
        Assert.False(match.PlayerTwo.Statuses.ContainsKey(StatusEffectType.Bleed));
    }

    [Fact]
    public void PoisonDealsStackDamageAndLosesOneStackAtRoundEnd()
    {
        MatchState match = CreateMatch(Profile(new WeaponEffectDefinition(
            "test.poison",
            WeaponEffectType.ApplyPoison,
            WeaponEffectTrigger.EveryHit,
            1)));
        TestData.SubmitBoth(
            match,
            TestData.BasicPlan(AttackType.Light, DefenseType.Block),
            TestData.BasicPlan(AttackType.Heavy, DefenseType.Block));
        var resolver = new CombatResolver();
        ResolutionStep result = null!;

        for (int index = 0; index < BattleRules.SlotsPerQueue; index++)
        {
            result = resolver.ResolveNext(match);
        }

        StatusEffectTriggered triggered = Assert.Single(
            result.Events.OfType<StatusEffectTriggered>());
        Assert.Equal(StatusEffectType.Poison, triggered.StatusType);
        Assert.Equal(5, triggered.Damage);
        Assert.Equal(4, triggered.RemainingStacks);
        Assert.Equal(4, match.PlayerTwo.Statuses[StatusEffectType.Poison]);

        MatchSnapshot snapshot = match.CreateSnapshot();
        Assert.Equal(4, snapshot.PlayerTwo.StatusEffects.Single().Stacks);
        Assert.Equal(5, snapshot.PlayerOne.SuccessfulWeaponHits);
    }

    private static MatchState CreateMatch(WeaponCombatProfile weapon)
    {
        return new MatchState(
            new ContentVersion("weapon-test-1"),
            CharacterId.Rain,
            TestData.CreateDeck("p1", 20, AttackType.Light),
            CharacterId.Lasswell,
            TestData.CreateDeck("p2", 20, AttackType.Light),
            PlayerId.PlayerOne,
            weapon,
            WeaponCombatProfile.Neutral);
    }

    private static WeaponCombatProfile Profile(WeaponEffectDefinition effect)
    {
        return new WeaponCombatProfile("test-weapon", "Testwaffe", new[] { effect });
    }

    private static CardInstance[] TaggedDeck(CardTag tag)
    {
        CardInstance[] deck = TestData.CreateDeck("tagged", 20, AttackType.Light);
        var definition = new CardDefinition(
            "tagged.card",
            "Tagged Card",
            AttackType.Light,
            new[] { CardEffectDefinition.DirectDamage(2) },
            new[] { tag });
        deck[0] = new CardInstance("tagged-01", definition);
        return deck;
    }
}
