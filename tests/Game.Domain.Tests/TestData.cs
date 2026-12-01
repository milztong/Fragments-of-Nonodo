using StickCardRoguelike.Domain;

namespace Game.Domain.Tests;

internal static class TestData
{
    public static MatchState CreateMatch(PlayerId initialAttacker = PlayerId.PlayerOne)
    {
        return new MatchState(
            new ContentVersion("test-content-1"),
            CharacterId.Rain,
            CreateDeck("p1"),
            CharacterId.Lasswell,
            CreateDeck("p2"),
            initialAttacker);
    }

    public static CardInstance[] CreateDeck(
        string prefix,
        int count = 20,
        AttackType? fixedAttackType = null)
    {
        var cards = new CardInstance[count];
        for (int index = 0; index < count; index++)
        {
            AttackType type = fixedAttackType ?? (AttackType)(index % 3);
            var definition = new CardDefinition(
                $"{prefix}.{type.ToString().ToLowerInvariant()}",
                $"{prefix} {type}",
                type,
                BattleRules.StandardCardDamage);
            cards[index] = new CardInstance($"{prefix}-{index + 1:00}", definition);
        }

        return cards;
    }

    public static PlayerPlanSubmission BasicPlan(
        AttackType attackType,
        DefenseType defenseType)
    {
        AttackSelection[] attacks = Enumerable
            .Range(0, BattleRules.SlotsPerQueue)
            .Select(_ => AttackSelection.Basic(attackType))
            .ToArray();
        DefenseType[] defenses = Enumerable
            .Repeat(defenseType, BattleRules.SlotsPerQueue)
            .ToArray();

        return new PlayerPlanSubmission(attacks, defenses);
    }

    public static PlayerPlanSubmission Plan(
        AttackType attackType,
        IReadOnlyList<DefenseType> defenses)
    {
        AttackSelection[] attacks = Enumerable
            .Range(0, BattleRules.SlotsPerQueue)
            .Select(_ => AttackSelection.Basic(attackType))
            .ToArray();

        return new PlayerPlanSubmission(attacks, defenses.ToArray());
    }

    public static PlayerPlanSubmission PlanWithCard(
        string cardInstanceId,
        int cardPosition,
        AttackType otherAttackType,
        DefenseType defenseType)
    {
        AttackSelection[] attacks = Enumerable
            .Range(0, BattleRules.SlotsPerQueue)
            .Select(_ => AttackSelection.Basic(otherAttackType))
            .ToArray();
        attacks[cardPosition] = AttackSelection.Card(cardInstanceId);

        DefenseType[] defenses = Enumerable
            .Repeat(defenseType, BattleRules.SlotsPerQueue)
            .ToArray();

        return new PlayerPlanSubmission(attacks, defenses);
    }

    public static PlayerPlanSubmission PlanWithHandCards(
        IReadOnlyList<CardInstance> hand,
        DefenseType defenseType)
    {
        if (hand.Count < BattleRules.SlotsPerQueue)
        {
            throw new ArgumentException("Five hand cards are required.", nameof(hand));
        }

        AttackSelection[] attacks = hand
            .Take(BattleRules.SlotsPerQueue)
            .Select(card => AttackSelection.Card(card.InstanceId))
            .ToArray();
        DefenseType[] defenses = Enumerable
            .Repeat(defenseType, BattleRules.SlotsPerQueue)
            .ToArray();
        return new PlayerPlanSubmission(attacks, defenses);
    }

    public static PlayerPlanSubmission PlanWithDefenseCard(
        string cardInstanceId,
        int cardPosition,
        AttackType attackType,
        DefenseType otherDefenseType)
    {
        AttackSelection[] attacks = Enumerable
            .Repeat(AttackSelection.Basic(attackType), BattleRules.SlotsPerQueue)
            .ToArray();
        DefenseSelection[] defenses = Enumerable
            .Repeat(DefenseSelection.Basic(otherDefenseType), BattleRules.SlotsPerQueue)
            .ToArray();
        defenses[cardPosition] = DefenseSelection.Card(cardInstanceId);
        return new PlayerPlanSubmission(attacks, defenses);
    }

    public static void SubmitBoth(
        MatchState match,
        PlayerPlanSubmission playerOnePlan,
        PlayerPlanSubmission playerTwoPlan)
    {
        match.SubmitPlan(PlayerId.PlayerOne, playerOnePlan);
        match.SubmitPlan(PlayerId.PlayerTwo, playerTwoPlan);
    }
}
