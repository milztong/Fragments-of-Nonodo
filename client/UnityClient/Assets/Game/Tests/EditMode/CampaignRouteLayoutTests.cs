using System;
using System.Collections.Generic;
using NUnit.Framework;
using StickCardRoguelike.Domain;

namespace StickCardRoguelike.UnityClient.Tests
{
    public sealed class CampaignRouteLayoutTests
    {
        [Test]
        public void Build_PlacesLinearRouteFromTopToBottom()
        {
            CampaignNodeViewModel[] nodes =
            {
                Node("start", new[] { "middle" }),
                Node("middle", new[] { "boss" }),
                Node("boss", Array.Empty<string>())
            };

            IReadOnlyDictionary<string, CampaignRoutePlacement> result =
                CampaignRouteLayout.Build(nodes);

            Assert.That(result["start"].Depth, Is.EqualTo(0));
            Assert.That(result["middle"].Depth, Is.EqualTo(1));
            Assert.That(result["boss"].Depth, Is.EqualTo(2));
            Assert.That(result["start"].Y, Is.GreaterThan(result["middle"].Y));
            Assert.That(result["middle"].Y, Is.GreaterThan(result["boss"].Y));
        }

        [Test]
        public void Build_SpreadsBranchesAcrossOneLayer()
        {
            CampaignNodeViewModel[] nodes =
            {
                Node("start", new[] { "left", "right" }),
                Node("left", new[] { "boss" }),
                Node("right", new[] { "boss" }),
                Node("boss", Array.Empty<string>())
            };

            IReadOnlyDictionary<string, CampaignRoutePlacement> result =
                CampaignRouteLayout.Build(nodes);

            Assert.That(result["left"].Depth, Is.EqualTo(result["right"].Depth));
            Assert.That(result["left"].X, Is.LessThan(result["right"].X));
            Assert.That(result["boss"].Depth, Is.EqualTo(2));
        }

        [Test]
        public void Build_RejectsUnknownEdgesAndCycles()
        {
            Assert.That(
                () => CampaignRouteLayout.Build(new[]
                {
                    Node("start", new[] { "missing" })
                }),
                Throws.ArgumentException);
            Assert.That(
                () => CampaignRouteLayout.Build(new[]
                {
                    Node("one", new[] { "two" }),
                    Node("two", new[] { "one" })
                }),
                Throws.ArgumentException);
        }

        private static CampaignNodeViewModel Node(string id, IReadOnlyList<string> next)
        {
            return new CampaignNodeViewModel(
                id,
                id,
                "state",
                CampaignNodeKind.Battle,
                next,
                CampaignRouteNodeState.Available,
                false);
        }
    }
}
