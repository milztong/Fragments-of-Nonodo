using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using StickCardRoguelike.Domain;

namespace StickCardRoguelike.UnityClient
{
    internal sealed class CampaignRunSummaryStepViewModel
    {
        public CampaignRunSummaryStepViewModel(
            string title,
            CampaignNodeKind kind,
            bool completed)
        {
            if (string.IsNullOrWhiteSpace(title))
            {
                throw new ArgumentException("A summary step title is required.", nameof(title));
            }

            Title = title;
            Kind = kind;
            Completed = completed;
        }

        public string Title { get; }
        public CampaignNodeKind Kind { get; }
        public bool Completed { get; }
    }

    internal sealed class CampaignRunSummaryViewModel
    {
        public CampaignRunSummaryViewModel(
            bool victory,
            int completedNodeCount,
            int deckSize,
            int weaponCount,
            string equippedWeaponName,
            IEnumerable<CampaignRunSummaryStepViewModel> steps)
        {
            if (completedNodeCount < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(completedNodeCount));
            }

            if (deckSize < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(deckSize));
            }

            if (weaponCount < 1)
            {
                throw new ArgumentOutOfRangeException(nameof(weaponCount));
            }

            if (string.IsNullOrWhiteSpace(equippedWeaponName))
            {
                throw new ArgumentException(
                    "An equipped weapon name is required.",
                    nameof(equippedWeaponName));
            }

            CampaignRunSummaryStepViewModel[] stepCopy = steps?.ToArray()
                ?? throw new ArgumentNullException(nameof(steps));
            if (stepCopy.Any(step => step == null))
            {
                throw new ArgumentException("Summary steps cannot contain null.", nameof(steps));
            }

            Victory = victory;
            CompletedNodeCount = completedNodeCount;
            DeckSize = deckSize;
            WeaponCount = weaponCount;
            EquippedWeaponName = equippedWeaponName;
            Steps = new ReadOnlyCollection<CampaignRunSummaryStepViewModel>(stepCopy);
        }

        public bool Victory { get; }
        public int CompletedNodeCount { get; }
        public int DeckSize { get; }
        public int WeaponCount { get; }
        public string EquippedWeaponName { get; }
        public IReadOnlyList<CampaignRunSummaryStepViewModel> Steps { get; }
    }

    internal static class CampaignRunSummaryProjection
    {
        public static CampaignRunSummaryViewModel Build(
            CampaignBlueprint blueprint,
            CampaignRun run)
        {
            if (blueprint == null)
            {
                throw new ArgumentNullException(nameof(blueprint));
            }

            if (run == null)
            {
                throw new ArgumentNullException(nameof(run));
            }

            if (!string.Equals(blueprint.Id, run.BlueprintId, StringComparison.Ordinal))
            {
                throw new InvalidOperationException(
                    "Campaign run and summary blueprint ids do not match.");
            }

            if (run.Phase != CampaignRunPhase.Completed &&
                run.Phase != CampaignRunPhase.Failed)
            {
                throw new InvalidOperationException(
                    "A campaign summary requires a finished run.");
            }

            var steps = run.CompletedNodeIds
                .Select(nodeId => ToStep(blueprint.GetRequiredNode(nodeId), true))
                .ToList();
            if (run.Phase == CampaignRunPhase.Failed)
            {
                steps.Add(ToStep(run.GetCurrentNode(), false));
            }

            return new CampaignRunSummaryViewModel(
                run.Phase == CampaignRunPhase.Completed,
                run.CompletedNodeIds.Count,
                run.Deck.Count,
                run.Weapons.Count,
                run.EquippedWeapon.DisplayName,
                steps);
        }

        private static CampaignRunSummaryStepViewModel ToStep(
            CampaignNodeDefinition node,
            bool completed)
        {
            return new CampaignRunSummaryStepViewModel(
                node.DisplayName,
                node.Kind,
                completed);
        }
    }
}
