using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using StickCardRoguelike.Domain;

namespace StickCardRoguelike.Application;

public sealed class EnemyPlanningContext
{
    public EnemyPlanningContext(
        int roundNumber,
        IEnumerable<AttackType> opponentRevealedAttacks)
    {
        if (roundNumber < 1)
        {
            throw new ArgumentOutOfRangeException(nameof(roundNumber));
        }

        if (opponentRevealedAttacks is null)
        {
            throw new ArgumentNullException(nameof(opponentRevealedAttacks));
        }

        AttackType[] history = opponentRevealedAttacks.ToArray();
        if (history.Any(attack => !Enum.IsDefined(typeof(AttackType), attack)))
        {
            throw new ArgumentOutOfRangeException(nameof(opponentRevealedAttacks));
        }

        RoundNumber = roundNumber;
        OpponentRevealedAttacks = new ReadOnlyCollection<AttackType>(history);
    }

    public int RoundNumber { get; }
    public IReadOnlyList<AttackType> OpponentRevealedAttacks { get; }

    public static EnemyPlanningContext FromReplay(
        int roundNumber,
        PlayerId opponentId,
        IEnumerable<RecordedResolutionStep> replay)
    {
        if (!Enum.IsDefined(typeof(PlayerId), opponentId))
        {
            throw new ArgumentOutOfRangeException(nameof(opponentId));
        }

        if (replay is null)
        {
            throw new ArgumentNullException(nameof(replay));
        }

        AttackType[] history = replay
            .Where(recorded => recorded.RoundNumber < roundNumber)
            .SelectMany(recorded => recorded.RestoreStep().Events)
            .OfType<AttackRevealed>()
            .Where(revealed => revealed.PlayerId == opponentId)
            .Select(revealed => revealed.Attack.Type)
            .ToArray();
        return new EnemyPlanningContext(roundNumber, history);
    }
}

public interface IEnemyPlanStrategy
{
    PlayerPlanSubmission CreatePlan(EnemyPlanningContext context);
}

public static class EnemyPlanStrategyFactory
{
    public static IEnemyPlanStrategy Create(EnemyPlanStyle style)
    {
        return style switch
        {
            EnemyPlanStyle.Training => new TrainingEnemyPlanStrategy(),
            EnemyPlanStyle.Adaptive => new AdaptiveEnemyPlanStrategy(),
            EnemyPlanStyle.Combo => new ComboEnemyPlanStrategy(),
            _ => throw new ArgumentOutOfRangeException(nameof(style))
        };
    }
}

internal sealed class TrainingEnemyPlanStrategy : IEnemyPlanStrategy
{
    public PlayerPlanSubmission CreatePlan(EnemyPlanningContext context)
    {
        _ = context ?? throw new ArgumentNullException(nameof(context));
        return EnemyPlanPatterns.Create(
            new[]
            {
                AttackType.Light,
                AttackType.Light,
                AttackType.Heavy,
                AttackType.Light,
                AttackType.Class
            },
            new[]
            {
                DefenseType.Parry,
                DefenseType.Parry,
                DefenseType.Block,
                DefenseType.Parry,
                DefenseType.Dodge
            });
    }
}

internal sealed class AdaptiveEnemyPlanStrategy : IEnemyPlanStrategy
{
    public PlayerPlanSubmission CreatePlan(EnemyPlanningContext context)
    {
        if (context is null)
        {
            throw new ArgumentNullException(nameof(context));
        }

        AttackType[] attackCycle =
        {
            AttackType.Light,
            AttackType.Heavy,
            AttackType.Class
        };
        int attackOffset = (context.RoundNumber - 1 +
            context.OpponentRevealedAttacks.Count) % attackCycle.Length;
        AttackType[] attacks = Enumerable.Range(0, BattleRules.SlotsPerQueue)
            .Select(index => attackCycle[(index + attackOffset) % attackCycle.Length])
            .ToArray();

        AttackType expectedAttack = context.OpponentRevealedAttacks.Count == 0
            ? AttackType.Light
            : context.OpponentRevealedAttacks
                .GroupBy(attack => attack)
                .OrderByDescending(group => group.Count())
                .ThenBy(group => group.Key)
                .First()
                .Key;
        DefenseType preferredDefense = CounterFor(expectedAttack);
        DefenseType[] defenses =
        {
            preferredDefense,
            DefenseType.Block,
            preferredDefense,
            DefenseType.Dodge,
            preferredDefense
        };
        return EnemyPlanPatterns.Create(attacks, defenses);
    }

    private static DefenseType CounterFor(AttackType attack)
    {
        return attack switch
        {
            AttackType.Light => DefenseType.Parry,
            AttackType.Heavy => DefenseType.Block,
            AttackType.Class => DefenseType.Dodge,
            _ => throw new ArgumentOutOfRangeException(nameof(attack))
        };
    }
}

internal sealed class ComboEnemyPlanStrategy : IEnemyPlanStrategy
{
    public PlayerPlanSubmission CreatePlan(EnemyPlanningContext context)
    {
        _ = context ?? throw new ArgumentNullException(nameof(context));
        return EnemyPlanPatterns.Create(
            new[]
            {
                AttackType.Heavy,
                AttackType.Light,
                AttackType.Heavy,
                AttackType.Class,
                AttackType.Heavy
            },
            new[]
            {
                DefenseType.Block,
                DefenseType.Dodge,
                DefenseType.Parry,
                DefenseType.Block,
                DefenseType.Dodge
            });
    }
}

internal static class EnemyPlanPatterns
{
    public static PlayerPlanSubmission Create(
        AttackType[] attacks,
        DefenseType[] defenses)
    {
        return new PlayerPlanSubmission(
            attacks.Select(AttackSelection.Basic).ToArray(),
            defenses);
    }
}
