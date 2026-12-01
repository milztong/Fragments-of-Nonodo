using NUnit.Framework;

namespace StickCardRoguelike.UnityClient.Tests.EditMode
{
    public sealed class FfbeCharacterFamilyResolverTests
    {
        [Test]
        public void Resolve_GroupsNamedFormsUnderCanonicalCharacter()
        {
            var units = new[]
            {
                Unit("Rain"),
                Unit("King"),
                Unit("Chocobo"),
                Unit("Dark Rain"),
                Unit("Aldore King Rain"),
                Unit("Chocobo Rain"),
                Unit("Rain -Neo Vision-")
            };
            var canonicalNames = FfbeCharacterFamilyResolver.FindCanonicalNames(units);

            Assert.That(FfbeCharacterFamilyResolver.Resolve("Dark Rain", canonicalNames), Is.EqualTo("Rain"));
            Assert.That(FfbeCharacterFamilyResolver.Resolve("Aldore King Rain", canonicalNames), Is.EqualTo("Rain"));
            Assert.That(FfbeCharacterFamilyResolver.Resolve("Chocobo Rain", canonicalNames), Is.EqualTo("Rain"));
            Assert.That(FfbeCharacterFamilyResolver.Resolve("Rain -Neo Vision-", canonicalNames), Is.EqualTo("Rain"));
        }

        [Test]
        public void Resolve_KeepsCompositeCharactersSeparate()
        {
            var units = new[] { Unit("Rain"), Unit("Fina"), Unit("Rain & Fina") };
            var canonicalNames = FfbeCharacterFamilyResolver.FindCanonicalNames(units);

            Assert.That(
                FfbeCharacterFamilyResolver.Resolve("Rain & Fina", canonicalNames),
                Is.EqualTo("Rain & Fina"));
        }

        [Test]
        public void Resolve_RequiresWholeNameBoundary()
        {
            var units = new[] { Unit("Rain"), Unit("Brain") };
            var canonicalNames = FfbeCharacterFamilyResolver.FindCanonicalNames(units);

            Assert.That(FfbeCharacterFamilyResolver.Resolve("Brain Armor", canonicalNames), Is.EqualTo("Brain"));
        }

        [Test]
        public void Group_DoesNotCombineMatchingNamesFromDifferentSeries()
        {
            var units = new[]
            {
                Unit("Adam", "NieR"),
                Unit("Adam Jensen", "Deus Ex"),
                Unit("Edward", "FFIV"),
                Unit("Edward Elric", "Fullmetal Alchemist"),
                Unit("Roy", "FFBE"),
                Unit("Roy Mustang", "Fullmetal Alchemist")
            };

            var groups = FfbeCharacterFamilyResolver.Group(units);

            Assert.That(groups.Count, Is.EqualTo(6));
        }

        [Test]
        public void Group_CombinesMultiwordFamilyOnlyInsideItsSeries()
        {
            var units = new[]
            {
                Unit("Cloud", "FFVII"),
                Unit("Cloud (FFVII REMAKE)", "FFVII"),
                Unit("Cloud of Darkness", "FFIII"),
                Unit("Awakened Cloud of Darkness", "FFIII")
            };

            var groups = FfbeCharacterFamilyResolver.Group(units);

            Assert.That(groups.Count, Is.EqualTo(2));
            Assert.That(groups[0].Name, Is.EqualTo("Cloud"));
            Assert.That(groups[0].Variants.Count, Is.EqualTo(2));
            Assert.That(groups[1].Name, Is.EqualTo("Cloud of Darkness"));
            Assert.That(groups[1].Variants.Count, Is.EqualTo(2));
        }

        [Test]
        public void Group_CombinesCuratedCrossoverCostumesWithTheirMainFamily()
        {
            var units = new[]
            {
                Unit("Rain", "FFBE"),
                Unit("Dark Rain", "FFBE"),
                Unit("Hunter Rain", "Monster Hunter"),
                Unit("Fina", "FFBE"),
                Unit("Hunter Fina", "Monster Hunter")
            };

            var groups = FfbeCharacterFamilyResolver.Group(units);

            Assert.That(groups.Count, Is.EqualTo(2));
            Assert.That(groups[0].Name, Is.EqualTo("Fina"));
            Assert.That(groups[0].Series, Is.EqualTo("FFBE"));
            Assert.That(groups[0].Variants.Count, Is.EqualTo(2));
            Assert.That(groups[1].Name, Is.EqualTo("Rain"));
            Assert.That(groups[1].Series, Is.EqualTo("FFBE"));
            Assert.That(groups[1].Variants.Count, Is.EqualTo(3));
        }

        [Test]
        public void Group_CombinesCuratedKingdomHeartsAppearancesWithOriginalFamilies()
        {
            var units = new[]
            {
                Unit("Cloud", "FFVII"),
                Unit("Cloud (KH)", "Kingdom Hearts"),
                Unit("Sephiroth", "FFVII"),
                Unit("Sephiroth (KH)", "Kingdom Hearts")
            };

            var groups = FfbeCharacterFamilyResolver.Group(units);

            Assert.That(groups.Count, Is.EqualTo(2));
            Assert.That(groups[0].Name, Is.EqualTo("Cloud"));
            Assert.That(groups[0].Variants.Count, Is.EqualTo(2));
            Assert.That(groups[1].Name, Is.EqualTo("Sephiroth"));
            Assert.That(groups[1].Variants.Count, Is.EqualTo(2));
        }

        private static FfbeSpriteUnit Unit(string name)
        {
            return Unit(name, "Test");
        }

        private static FfbeSpriteUnit Unit(string name, string series)
        {
            return new FfbeSpriteUnit
            {
                name = name,
                id = name,
                series = series,
                animations = new FfbeSpriteAnimation[0]
            };
        }
    }
}
