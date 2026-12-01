using NUnit.Framework;
using UnityEngine;

namespace StickCardRoguelike.UnityClient.Tests
{
    public sealed class BattleScreenLayoutAssetTests
    {
        [Test]
        public void DefaultLayout_TargetsSmallLandscapeAndAccessibleTouchRows()
        {
            BattleScreenLayoutAsset layout =
                Resources.Load<BattleScreenLayoutAsset>(
                    BattleScreenLayoutCatalog.ResourcePath);

            Assert.That(layout, Is.Not.Null);
            Assert.That(layout.referenceResolution, Is.EqualTo(new Vector2(1280f, 720f)));
            Assert.That(layout.slotRowHeight, Is.GreaterThanOrEqualTo(64f));
            Assert.That(
                layout.attackAreaMinWidth + layout.defenseAreaMinWidth,
                Is.LessThan(1280f));
            Assert.That(layout.planningOpponentHeight, Is.LessThan(80f));
        }
    }
}
