using System;
using System.Collections.Generic;
using System.Linq;
using StickCardRoguelike.Domain;

namespace StickCardRoguelike.UnityClient
{
    internal enum CampaignRouteNodeState
    {
        Locked,
        Available,
        Active,
        Completed,
        Abandoned
    }

    /// <summary>
    /// Projects the persisted run path onto the campaign graph. Abandoned nodes are
    /// presentation state only, so route history does not expand the save format.
    /// </summary>
    internal static class CampaignRouteProgress
    {
        public static IReadOnlyDictionary<string, CampaignRouteNodeState> Build(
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
                throw new ArgumentException(
                    "Campaign run and route blueprint do not match.",
                    nameof(run));
            }

            var states = blueprint.Nodes.ToDictionary(
                node => node.Id,
                _ => CampaignRouteNodeState.Locked,
                StringComparer.Ordinal);
            var completed = new HashSet<string>(
                run.CompletedNodeIds,
                StringComparer.Ordinal);
            var available = new HashSet<string>(
                run.AvailableNodeIds,
                StringComparer.Ordinal);

            MarkAbandonedEntryRoutes(blueprint, run, states);
            for (int index = 0; index < run.CompletedNodeIds.Count; index++)
            {
                CampaignNodeDefinition parent = blueprint.GetRequiredNode(
                    run.CompletedNodeIds[index]);
                if (parent.NextNodeIds.Count < 2)
                {
                    continue;
                }

                string chosenNodeId = FindChosenSuccessor(run, parent, index);
                if (chosenNodeId != null)
                {
                    MarkAbandonedAlternatives(
                        blueprint,
                        parent.NextNodeIds,
                        chosenNodeId,
                        states);
                }
            }

            // Persisted facts always win over the derived abandoned projection.
            foreach (string nodeId in completed)
            {
                states[nodeId] = CampaignRouteNodeState.Completed;
            }

            foreach (string nodeId in available)
            {
                states[nodeId] = CampaignRouteNodeState.Available;
            }

            if (!string.IsNullOrWhiteSpace(run.CurrentNodeId))
            {
                states[run.CurrentNodeId] = CampaignRouteNodeState.Active;
            }

            return states;
        }

        private static void MarkAbandonedEntryRoutes(
            CampaignBlueprint blueprint,
            CampaignRun run,
            IDictionary<string, CampaignRouteNodeState> states)
        {
            if (blueprint.EntryNodeIds.Count < 2)
            {
                return;
            }

            string chosenEntry = run.CompletedNodeIds.FirstOrDefault();
            if (chosenEntry == null &&
                !string.IsNullOrWhiteSpace(run.CurrentNodeId) &&
                blueprint.EntryNodeIds.Contains(run.CurrentNodeId, StringComparer.Ordinal))
            {
                chosenEntry = run.CurrentNodeId;
            }

            if (chosenEntry != null)
            {
                MarkAbandonedAlternatives(
                    blueprint,
                    blueprint.EntryNodeIds,
                    chosenEntry,
                    states);
            }
        }

        private static string FindChosenSuccessor(
            CampaignRun run,
            CampaignNodeDefinition parent,
            int completedParentIndex)
        {
            int successorIndex = completedParentIndex + 1;
            if (successorIndex < run.CompletedNodeIds.Count)
            {
                string completedSuccessor = run.CompletedNodeIds[successorIndex];
                return parent.NextNodeIds.Contains(
                    completedSuccessor,
                    StringComparer.Ordinal)
                    ? completedSuccessor
                    : null;
            }

            return !string.IsNullOrWhiteSpace(run.CurrentNodeId) &&
                parent.NextNodeIds.Contains(run.CurrentNodeId, StringComparer.Ordinal)
                ? run.CurrentNodeId
                : null;
        }

        private static void MarkAbandonedAlternatives(
            CampaignBlueprint blueprint,
            IReadOnlyList<string> alternatives,
            string chosenNodeId,
            IDictionary<string, CampaignRouteNodeState> states)
        {
            HashSet<string> chosenReachable = FindReachableNodes(blueprint, chosenNodeId);
            foreach (string alternative in alternatives)
            {
                if (string.Equals(alternative, chosenNodeId, StringComparison.Ordinal))
                {
                    continue;
                }

                foreach (string nodeId in FindReachableNodes(blueprint, alternative))
                {
                    // Shared merge nodes still belong to the active route.
                    if (!chosenReachable.Contains(nodeId))
                    {
                        states[nodeId] = CampaignRouteNodeState.Abandoned;
                    }
                }
            }
        }

        private static HashSet<string> FindReachableNodes(
            CampaignBlueprint blueprint,
            string startNodeId)
        {
            var visited = new HashSet<string>(StringComparer.Ordinal);
            var pending = new Stack<string>();
            pending.Push(startNodeId);
            while (pending.Count > 0)
            {
                string nodeId = pending.Pop();
                if (!visited.Add(nodeId))
                {
                    continue;
                }

                foreach (string nextNodeId in blueprint.GetRequiredNode(nodeId).NextNodeIds)
                {
                    pending.Push(nextNodeId);
                }
            }

            return visited;
        }
    }
}
