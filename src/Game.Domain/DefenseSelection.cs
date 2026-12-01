using System;

namespace StickCardRoguelike.Domain;

public sealed class DefenseSelection
{
    private DefenseSelection(
        DefenseSelectionKind kind,
        DefenseType basicDefenseType,
        string? cardInstanceId)
    {
        Kind = kind;
        BasicDefenseType = basicDefenseType;
        CardInstanceId = cardInstanceId;
    }

    public DefenseSelectionKind Kind { get; }

    public DefenseType BasicDefenseType { get; }

    public string? CardInstanceId { get; }

    public static DefenseSelection Basic(DefenseType defenseType)
    {
        return new DefenseSelection(DefenseSelectionKind.Basic, defenseType, null);
    }

    public static DefenseSelection Card(string cardInstanceId)
    {
        if (string.IsNullOrWhiteSpace(cardInstanceId))
        {
            throw new ArgumentException(
                "A card selection requires an instance id.",
                nameof(cardInstanceId));
        }

        return new DefenseSelection(DefenseSelectionKind.Card, default, cardInstanceId);
    }
}
