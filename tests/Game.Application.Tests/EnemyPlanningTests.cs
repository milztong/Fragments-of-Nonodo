using StickCardRoguelike.Application;
using StickCardRoguelike.Domain;
using Xunit;

namespace Game.Application.Tests;

public sealed class EnemyPlanningTests
{
    [Fact]
    public void TrainingStyleUsesReadableFixedPattern()
    {
        IEnemyPlanStrategy strategy = EnemyPlanStrategyFactory.Create(EnemyPlanStyle.Training);

        PlayerPlanSubmission plan = strategy.CreatePlan(
            new EnemyPlanningContext(1, Array.Empty<AttackType>()));

        Assert.Equal(
            new[]
            {
                AttackType.Light,
                AttackType.Light,
                AttackType.Heavy,
                AttackType.Light,
                AttackType.Class
            },
            plan.Attacks.Select(attack => attack.BasicAttackType));
        Assert.Equal(
            new[]
            {
                DefenseType.Parry,
                DefenseType.Parry,
                DefenseType.Block,
                DefenseType.Parry,
                DefenseType.Dodge
            },
            plan.Defenses.Select(defense => defense.BasicDefenseType));
    }

    [Fact]
    public void AdaptiveStyleCountersOnlyPreviouslyRevealedPlayerPreference()
    {
        IEnemyPlanStrategy strategy = EnemyPlanStrategyFactory.Create(EnemyPlanStyle.Adaptive);
        var context = new EnemyPlanningContext(
            2,
            new[]
            {
                AttackType.Heavy,
                AttackType.Light,
                AttackType.Heavy
            });

        PlayerPlanSubmission plan = strategy.CreatePlan(context);

        Assert.Equal(DefenseType.Block, plan.Defenses[0].BasicDefenseType);
        Assert.Equal(DefenseType.Block, plan.Defenses[2].BasicDefenseType);
        Assert.Equal(DefenseType.Block, plan.Defenses[4].BasicDefenseType);
    }

    [Fact]
    public void StrategiesAreDeterministicForSameContext()
    {
        IEnemyPlanStrategy strategy = EnemyPlanStrategyFactory.Create(EnemyPlanStyle.Combo);
        var context = new EnemyPlanningContext(3, new[] { AttackType.Class });

        PlayerPlanSubmission first = strategy.CreatePlan(context);
        PlayerPlanSubmission second = strategy.CreatePlan(context);

        Assert.Equal(
            first.Attacks.Select(attack => attack.BasicAttackType),
            second.Attacks.Select(attack => attack.BasicAttackType));
        Assert.Equal(
            first.Defenses.Select(defense => defense.BasicDefenseType),
            second.Defenses.Select(defense => defense.BasicDefenseType));
    }

    [Fact]
    public void ReplayContextIgnoresCurrentRound()
    {
        ResolutionStep previousStep = ResolveSingleExchange(AttackType.Heavy);
        ResolutionStep currentStep = ResolveSingleExchange(AttackType.Class);
        var replay = new[]
        {
            new RecordedResolutionStep(1, previousStep.CreateSnapshot()),
            new RecordedResolutionStep(2, currentStep.CreateSnapshot())
        };

        EnemyPlanningContext context = EnemyPlanningContext.FromReplay(
            2,
            PlayerId.PlayerOne,
            replay);

        Assert.Equal(new[] { AttackType.Heavy }, context.OpponentRevealedAttacks);
    }

    private static ResolutionStep ResolveSingleExchange(AttackType playerAttack)
    {
        var match = new MatchState(
            new ContentVersion("test"),
            CharacterId.Rain,
            CreateDeck("p1"),
            CharacterId.Lasswell,
            CreateDeck("p2"),
            PlayerId.PlayerOne);
        match.SubmitPlan(PlayerId.PlayerOne, CreatePlan(playerAttack));
        match.SubmitPlan(PlayerId.PlayerTwo, CreatePlan(AttackType.Light));
        return new CombatResolver().ResolveNext(match);
    }

    private static PlayerPlanSubmission CreatePlan(AttackType attack)
    {
        return new PlayerPlanSubmission(
            Enumerable.Repeat(AttackSelection.Basic(attack), BattleRules.SlotsPerQueue).ToArray(),
            Enumerable.Repeat(DefenseType.Dodge, BattleRules.SlotsPerQueue).ToArray());
    }

    private static CardInstance[] CreateDeck(string prefix)
    {
        var card = new CardDefinition("card", "Card", AttackType.Light, 2);
        return Enumerable.Range(1, 20)
            .Select(index => new CardInstance(prefix + "-" + index, card))
            .ToArray();
    }
}
