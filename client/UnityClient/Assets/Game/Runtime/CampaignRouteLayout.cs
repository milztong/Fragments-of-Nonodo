using System;
using System.Collections.Generic;
using System.Linq;

namespace StickCardRoguelike.UnityClient
{
    internal sealed class CampaignRoutePlacement
    {
        public CampaignRoutePlacement(string id, int depth, float x, float y)
        {
            Id = id;
            Depth = depth;
            X = x;
            Y = y;
        }

        public string Id { get; }
        public int Depth { get; }
        public float X { get; }
        public float Y { get; }
    }

    /// <summary>
    /// Produces normalized positions for a validated campaign DAG. The layout is
    /// presentation-only: entry nodes are placed at the top and progression moves down.
    /// </summary>
    internal static class CampaignRouteLayout
    {
        private const float MinimumLane = 0.14f;
        private const float MaximumLane = 0.86f;
        private const float Top = 0.9f;
        private const float Bottom = 0.1f;

        public static IReadOnlyDictionary<string, CampaignRoutePlacement> Build(
            IReadOnlyList<CampaignNodeViewModel> nodes)
        {
            if (nodes == null || nodes.Count == 0)
            {
                throw new ArgumentException("A route layout requires nodes.", nameof(nodes));
            }

            var nodesById = nodes.ToDictionary(node => node.Id, StringComparer.Ordinal);
            var indegree = nodes.ToDictionary(node => node.Id, _ => 0, StringComparer.Ordinal);
            var depth = nodes.ToDictionary(node => node.Id, _ => 0, StringComparer.Ordinal);
            foreach (CampaignNodeViewModel node in nodes)
            {
                foreach (string nextId in node.NextNodeIds)
                {
                    if (!nodesById.ContainsKey(nextId))
                    {
                        throw new ArgumentException("A route edge references an unknown node.", nameof(nodes));
                    }

                    indegree[nextId]++;
                }
            }

            var ready = new Queue<string>(nodes
                .Where(node => indegree[node.Id] == 0)
                .Select(node => node.Id));
            int visited = 0;
            while (ready.Count > 0)
            {
                string id = ready.Dequeue();
                visited++;
                foreach (string nextId in nodesById[id].NextNodeIds)
                {
                    depth[nextId] = Math.Max(depth[nextId], depth[id] + 1);
                    indegree[nextId]--;
                    if (indegree[nextId] == 0)
                    {
                        ready.Enqueue(nextId);
                    }
                }
            }

            if (visited != nodes.Count)
            {
                throw new ArgumentException("A route layout cannot contain cycles.", nameof(nodes));
            }

            int maximumDepth = depth.Values.Max();
            var result = new Dictionary<string, CampaignRoutePlacement>(StringComparer.Ordinal);
            foreach (IGrouping<int, CampaignNodeViewModel> layer in nodes
                .GroupBy(node => depth[node.Id])
                .OrderBy(group => group.Key))
            {
                CampaignNodeViewModel[] layerNodes = layer.ToArray();
                for (int index = 0; index < layerNodes.Length; index++)
                {
                    float x = layerNodes.Length == 1
                        ? 0.5f
                        : MinimumLane +
                            ((MaximumLane - MinimumLane) * index / (layerNodes.Length - 1));
                    float progress = maximumDepth == 0 ? 0.5f : (float)layer.Key / maximumDepth;
                    float y = Top + ((Bottom - Top) * progress);
                    result.Add(
                        layerNodes[index].Id,
                        new CampaignRoutePlacement(layerNodes[index].Id, layer.Key, x, y));
                }
            }

            return result;
        }
    }
}
