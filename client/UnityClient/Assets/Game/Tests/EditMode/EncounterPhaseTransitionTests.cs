using System.Linq;
using NUnit.Framework;
using StickCardRoguelike.Content;
using StickCardRoguelike.Domain;

namespace StickCardRoguelike.UnityClient.Tests
{
    public sealed class EncounterPhaseTransitionTests
    {
        [Test]
        public void Catalog_CreatesDarkAwakeningForComboBossPhase()
        {
            EncounterDefinition boss = PrototypeEncounterContent.Create()
                .Single(item => item.Id == PrototypeEncounterIds.BossBattle);
            EncounterPhaseDefinition unleashed = boss.GetPhase(50);

            EncounterPhaseTransition transition = EncounterPhaseTransitionCatalog.Create(
                boss,
                unleashed);

            Assert.That(transition.EncounterName, Is.EqualTo("Meister der Finsternis"));
            Assert.That(transition.PhaseName, Is.EqualTo("Entfesselte Finsternis"));
            Assert.That(unleashed.PlanStyle, Is.EqualTo(EnemyPlanStyle.Combo));
            Assert.That(transition.Profile.EyePulseCount, Is.EqualTo(3));
            Assert.That(transition.Profile.FocusZoom, Is.GreaterThan(1.2f));
            Assert.That(transition.Profile.AccentColor.a, Is.EqualTo(1f));
        }

        [Test]
        public void BossMotionCatalog_UsesSignatureComboFinisherWithoutChangingBeat()
        {
            CombatPreview preview = CombatPreviewScenarioFactory.Create(
                CharacterId.Lasswell,
                CombatPreviewScenario.FiveHitCombo);
            CombatBeat finisher = preview.Sequence.Beats.Last();

            CombatMotionProfile motion = BossMotionCatalog.Resolve(finisher);

            Assert.That(motion.DisplayName, Is.EqualTo("Weltenfinsternis"));
            Assert.That(motion.Motion, Is.EqualTo(CombatMotion.MagicFinisher));
            Assert.That(finisher.Choreography.Damage, Is.EqualTo(BattleRules.BaseAttackDamage));
        }
    }
}
