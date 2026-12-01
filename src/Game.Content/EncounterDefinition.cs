using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using StickCardRoguelike.Domain;

namespace StickCardRoguelike.Content;

public sealed class EncounterPhaseDefinition
{
    public EncounterPhaseDefinition(
        string id,
        string displayName,
        int activatesAtOrBelowHealth,
        EnemyPlanStyle planStyle)
    {
        Id = RequireText(id, nameof(id));
        DisplayName = RequireText(displayName, nameof(displayName));
        if (activatesAtOrBelowHealth < 1 ||
            activatesAtOrBelowHealth > BattleRules.StartingHealth)
        {
            throw new ArgumentOutOfRangeException(nameof(activatesAtOrBelowHealth));
        }

        if (!Enum.IsDefined(typeof(EnemyPlanStyle), planStyle))
        {
            throw new ArgumentOutOfRangeException(nameof(planStyle));
        }

        ActivatesAtOrBelowHealth = activatesAtOrBelowHealth;
        PlanStyle = planStyle;
    }

    public string Id { get; }
    public string DisplayName { get; }
    public int ActivatesAtOrBelowHealth { get; }
    public EnemyPlanStyle PlanStyle { get; }

    private static string RequireText(string value, string parameterName)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            throw new ArgumentException("A value is required.", parameterName);
        }

        return value;
    }
}

public sealed class EncounterDefinition
{
    public EncounterDefinition(
        string id,
        string displayName,
        CharacterId enemyCharacterId,
        string enemyDeckId,
        EnemyPlanStyle planStyle)
        : this(
            id,
            displayName,
            enemyCharacterId,
            enemyDeckId,
            new[]
            {
                new EncounterPhaseDefinition(
                    "default",
                    displayName,
                    BattleRules.StartingHealth,
                    planStyle)
            })
    {
    }

    public EncounterDefinition(
        string id,
        string displayName,
        CharacterId enemyCharacterId,
        string enemyDeckId,
        IEnumerable<EncounterPhaseDefinition> phases)
    {
        Id = RequireText(id, nameof(id));
        DisplayName = RequireText(displayName, nameof(displayName));
        if (!Enum.IsDefined(typeof(CharacterId), enemyCharacterId))
        {
            throw new ArgumentOutOfRangeException(nameof(enemyCharacterId));
        }

        if (phases is null)
        {
            throw new ArgumentNullException(nameof(phases));
        }

        EncounterPhaseDefinition[] phaseCopy = phases.ToArray();
        if (phaseCopy.Length == 0 || phaseCopy.Any(phase => phase is null))
        {
            throw new ArgumentException(
                "An encounter requires at least one valid phase.",
                nameof(phases));
        }

        if (phaseCopy[0].ActivatesAtOrBelowHealth != BattleRules.StartingHealth)
        {
            throw new ArgumentException(
                "The first encounter phase must be active at starting health.",
                nameof(phases));
        }

        if (phaseCopy.Select(phase => phase.Id).Distinct(StringComparer.Ordinal).Count() !=
            phaseCopy.Length)
        {
            throw new ArgumentException("Encounter phase ids must be unique.", nameof(phases));
        }

        for (int index = 1; index < phaseCopy.Length; index++)
        {
            if (phaseCopy[index - 1].ActivatesAtOrBelowHealth <=
                phaseCopy[index].ActivatesAtOrBelowHealth)
            {
                throw new ArgumentException(
                    "Encounter phase health thresholds must be strictly descending.",
                    nameof(phases));
            }
        }

        EnemyCharacterId = enemyCharacterId;
        EnemyDeckId = RequireText(enemyDeckId, nameof(enemyDeckId));
        Phases = new ReadOnlyCollection<EncounterPhaseDefinition>(phaseCopy);
    }

    public string Id { get; }
    public string DisplayName { get; }
    public CharacterId EnemyCharacterId { get; }
    public string EnemyDeckId { get; }
    public IReadOnlyList<EncounterPhaseDefinition> Phases { get; }
    public EnemyPlanStyle PlanStyle => Phases[0].PlanStyle;

    public EncounterPhaseDefinition GetPhase(int currentHealth)
    {
        if (currentHealth < 0 || currentHealth > BattleRules.StartingHealth)
        {
            throw new ArgumentOutOfRangeException(nameof(currentHealth));
        }

        EncounterPhaseDefinition active = Phases[0];
        foreach (EncounterPhaseDefinition phase in Phases)
        {
            if (currentHealth <= phase.ActivatesAtOrBelowHealth)
            {
                active = phase;
            }
        }

        return active;
    }

    private static string RequireText(string value, string parameterName)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            throw new ArgumentException("A value is required.", parameterName);
        }

        return value;
    }
}
