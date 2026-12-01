using System;

namespace StickCardRoguelike.Domain;

public enum StatusEffectType
{
    Bleed,
    Poison
}

public sealed class StatusEffectSnapshot
{
    public StatusEffectSnapshot(StatusEffectType type, int stacks)
    {
        if (!Enum.IsDefined(typeof(StatusEffectType), type))
        {
            throw new ArgumentOutOfRangeException(nameof(type));
        }

        if (stacks <= 0 || stacks > BattleRules.MaximumStatusStacks)
        {
            throw new ArgumentOutOfRangeException(nameof(stacks));
        }

        Type = type;
        Stacks = stacks;
    }

    public StatusEffectType Type { get; }
    public int Stacks { get; }
}
