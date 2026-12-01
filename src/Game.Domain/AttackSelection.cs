using System;

namespace StickCardRoguelike.Domain;

public sealed class AttackSelection
{
    private AttackSelection(
        AttackSelectionKind kind,
        AttackType basicAttackType,
        string? cardInstanceId)
    {
        Kind = kind;
        BasicAttackType = basicAttackType;
        CardInstanceId = cardInstanceId;
    }

    public AttackSelectionKind Kind { get; }
    public AttackType BasicAttackType { get; }
    public string? CardInstanceId { get; }

    public static AttackSelection Basic(AttackType attackType)
    {
        return new AttackSelection(AttackSelectionKind.Basic, attackType, null);
    }

    public static AttackSelection Card(string cardInstanceId)
    {
        if (string.IsNullOrWhiteSpace(cardInstanceId))
        {
            throw new ArgumentException("A card selection requires an instance id.", nameof(cardInstanceId));
        }

        return new AttackSelection(AttackSelectionKind.Card, default, cardInstanceId);
    }
}
