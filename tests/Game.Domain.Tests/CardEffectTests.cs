using StickCardRoguelike.Domain;
using Xunit;

namespace Game.Domain.Tests;

public sealed class CardEffectTests
{
    [Fact]
    public void ResolutionStagesHaveOneExplicitStableOrder()
    {
        CombatResolutionStage[] expected =
        {
            CombatResolutionStage.AttackTypeModification,
            CombatResolutionStage.DefenseTypeModification,
            CombatResolutionStage.CounterPrevention,
            CombatResolutionStage.CounterCheck,
            CombatResolutionStage.InitiativeChange,
            CombatResolutionStage.ArmorBreak,
            CombatResolutionStage.Shield,
            CombatResolutionStage.DirectDamage,
            CombatResolutionStage.BonusDamage,
            CombatResolutionStage.LifeSteal,
            CombatResolutionStage.ReflectionDamage,
            CombatResolutionStage.SelfDamage,
            CombatResolutionStage.Status,
            CombatResolutionStage.Healing,
            CombatResolutionStage.DeathCheck,
            CombatResolutionStage.CardDiscard,
            CombatResolutionStage.CardDraw,
            CombatResolutionStage.RoundEnd
        };

        Assert.Equal(expected, CombatResolutionOrder.Stages);
    }

    [Fact]
    public void DirectDamageUsesItsReservedResolutionStage()
    {
        Assert.Equal(CombatResolutionStage.DirectDamage,
            CombatResolutionOrder.GetStage(CardEffectType.DirectDamage));
        Assert.Equal(CombatResolutionStage.BonusDamage,
            CombatResolutionOrder.GetStage(CardEffectType.BonusDamage));
        Assert.Equal(CombatResolutionStage.LifeSteal,
            CombatResolutionOrder.GetStage(CardEffectType.LifeSteal));
        Assert.Equal(CombatResolutionStage.Healing,
            CombatResolutionOrder.GetStage(CardEffectType.Healing));
        Assert.Equal(CombatResolutionStage.Shield,
            CombatResolutionOrder.GetStage(CardEffectType.Shield));
    }

    [Fact]
    public void LegacyDamageConstructorCreatesDirectDamageEffect()
    {
        var card = new CardDefinition("light-2", "Light Strike", AttackType.Light, 2);

        CardEffectDefinition effect = Assert.Single(card.Effects);
        Assert.Equal(CardEffectType.DirectDamage, effect.Type);
        Assert.Equal(2, effect.Amount);
        Assert.Equal(2, card.Damage);
    }

    [Fact]
    public void EffectCollectionIsCopiedAndExposedAsReadOnly()
    {
        var source = new List<CardEffectDefinition>
        {
            CardEffectDefinition.DirectDamage(2)
        };
        var card = new CardDefinition("light-2", "Light Strike", AttackType.Light, source);

        source.Add(CardEffectDefinition.DirectDamage(5));

        Assert.Single(card.Effects);
        Assert.Equal(2, card.Damage);
        Assert.IsAssignableFrom<IReadOnlyList<CardEffectDefinition>>(card.Effects);
    }

    [Fact]
    public void MultipleDamageEffectsAreResolvedInOrder()
    {
        var effects = new[]
        {
            CardEffectDefinition.DirectDamage(2),
            CardEffectDefinition.DirectDamage(3)
        };
        var definition = new CardDefinition("combo", "Combo", AttackType.Light, effects);
        CardInstance[] playerOneDeck = TestData.CreateDeck("p1");
        playerOneDeck[0] = new CardInstance("combo-01", definition);
        var match = new MatchState(
            new ContentVersion("test-content-1"),
            CharacterId.Rain,
            playerOneDeck,
            CharacterId.Lasswell,
            TestData.CreateDeck("p2"),
            PlayerId.PlayerOne);

        TestData.SubmitBoth(
            match,
            TestData.PlanWithCard("combo-01", 0, AttackType.Heavy, DefenseType.Block),
            TestData.BasicPlan(AttackType.Heavy, DefenseType.Block));

        ResolutionStep result = new CombatResolver().ResolveNext(match);

        Assert.Equal(95, match.PlayerTwo.Health);
        CardEffectApplied[] appliedEffects = result.Events
            .OfType<CardEffectApplied>()
            .ToArray();
        DamageDealt[] damageEvents = result.Events
            .OfType<DamageDealt>()
            .ToArray();

        Assert.Equal(new[] { 2, 3 }, appliedEffects.Select(item => item.Amount));
        Assert.Equal(new[] { 2, 3 }, damageEvents.Select(item => item.Amount));
    }

    [Fact]
    public void CardRequiresAtLeastOneEffect()
    {
        Assert.Throws<ArgumentException>(() =>
            new CardDefinition(
                "empty",
                "Empty",
                AttackType.Light,
                Array.Empty<CardEffectDefinition>()));
    }

    [Fact]
    public void BonusDamageRunsAfterDirectDamageRegardlessOfDeclarationOrder()
    {
        var definition = new CardDefinition(
            "bonus",
            "Bonus",
            AttackType.Light,
            new[]
            {
                CardEffectDefinition.BonusDamage(3),
                CardEffectDefinition.DirectDamage(2)
            });
        MatchState match = CreateMatchWithPlayerOneCard(definition);

        ResolutionStep result = ResolvePlayerOneCard(match);

        Assert.Equal(95, match.PlayerTwo.Health);
        Assert.Equal(
            new[] { CardEffectType.DirectDamage, CardEffectType.BonusDamage },
            result.Events.OfType<CardEffectApplied>().Select(item => item.EffectType));
    }

    [Fact]
    public void HealingIsCappedAtStartingHealth()
    {
        var definition = new CardDefinition(
            "healing",
            "Healing",
            AttackType.Light,
            new[]
            {
                CardEffectDefinition.DirectDamage(1),
                CardEffectDefinition.Healing(2)
            });
        MatchState match = CreateDamagedPlayerOneMatch(definition);

        ResolutionStep result = new CombatResolver().ResolveNext(match);

        Assert.Equal(BattleRules.StartingHealth, match.PlayerOne.Health);
        HealthRestored healing = Assert.Single(result.Events.OfType<HealthRestored>());
        Assert.Equal(1, healing.Amount);
        Assert.Equal(BattleRules.StartingHealth, healing.RemainingHealth);
    }

    [Fact]
    public void LifeStealUsesActualDamageAndIsCappedAtStartingHealth()
    {
        var definition = new CardDefinition(
            "life-steal",
            "Life Steal",
            AttackType.Light,
            new[]
            {
                CardEffectDefinition.DirectDamage(2),
                CardEffectDefinition.LifeSteal()
            });
        MatchState match = CreateDamagedPlayerOneMatch(definition);

        ResolutionStep result = new CombatResolver().ResolveNext(match);

        Assert.Equal(98, match.PlayerTwo.Health);
        Assert.Equal(BattleRules.StartingHealth, match.PlayerOne.Health);
        HealthRestored healing = Assert.Single(result.Events.OfType<HealthRestored>());
        Assert.Equal(1, healing.Amount);
    }

    private static MatchState CreateMatchWithPlayerOneCard(CardDefinition definition)
    {
        CardInstance[] playerOneDeck = TestData.CreateDeck("p1");
        playerOneDeck[0] = new CardInstance("special-01", definition);
        return new MatchState(
            new ContentVersion("test-content-1"),
            CharacterId.Rain,
            playerOneDeck,
            CharacterId.Lasswell,
            TestData.CreateDeck("p2"),
            PlayerId.PlayerOne);
    }

    private static ResolutionStep ResolvePlayerOneCard(MatchState match)
    {
        TestData.SubmitBoth(
            match,
            TestData.PlanWithCard("special-01", 0, AttackType.Heavy, DefenseType.Block),
            TestData.BasicPlan(AttackType.Heavy, DefenseType.Block));
        return new CombatResolver().ResolveNext(match);
    }

    private static MatchState CreateDamagedPlayerOneMatch(CardDefinition definition)
    {
        CardInstance[] playerOneDeck = TestData.CreateDeck("p1");
        playerOneDeck[0] = new CardInstance("special-01", definition);
        var match = new MatchState(
            new ContentVersion("test-content-1"),
            CharacterId.Rain,
            playerOneDeck,
            CharacterId.Lasswell,
            TestData.CreateDeck("p2"),
            PlayerId.PlayerTwo);

        AttackSelection[] playerOneAttacks = Enumerable
            .Repeat(AttackSelection.Basic(AttackType.Heavy), BattleRules.SlotsPerQueue)
            .ToArray();
        playerOneAttacks[0] = AttackSelection.Card("special-01");
        var playerOnePlan = new PlayerPlanSubmission(
            playerOneAttacks,
            new[]
            {
                DefenseType.Parry,
                DefenseType.Block,
                DefenseType.Block,
                DefenseType.Block,
                DefenseType.Block
            });
        TestData.SubmitBoth(
            match,
            playerOnePlan,
            new PlayerPlanSubmission(
                Enumerable.Repeat(
                    AttackSelection.Basic(AttackType.Heavy),
                    BattleRules.SlotsPerQueue).ToArray(),
                new[]
                {
                    DefenseType.Block,
                    DefenseType.Block,
                    DefenseType.Block,
                    DefenseType.Block,
                    DefenseType.Block
                }));

        var resolver = new CombatResolver();
        resolver.ResolveNext(match);
        Assert.Equal(99, match.PlayerOne.Health);
        Assert.Equal(PlayerId.PlayerTwo, match.ActiveAttacker);
        resolver.ResolveNext(match);
        Assert.Equal(PlayerId.PlayerOne, match.ActiveAttacker);

        return match;
    }
}
