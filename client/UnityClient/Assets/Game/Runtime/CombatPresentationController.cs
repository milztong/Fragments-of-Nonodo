using System;
using System.Collections.Generic;
using System.Linq;
using StickCardRoguelike.Domain;
using UnityEngine;

namespace StickCardRoguelike.UnityClient
{
    /// <summary>
    /// Plays an already resolved and choreographed round at a presentation-friendly pace.
    /// Gameplay is completed before playback starts, so animation timing can never alter rules.
    /// </summary>
    internal sealed class CombatPresentationController : MonoBehaviour
    {
        private DuelSpritePreviewPlayer spritePlayer;
        private DuelSpriteStageView stageView;
        private CharacterId playerOneCharacterId = CharacterId.Rain;
        private CharacterId playerTwoCharacterId = CharacterId.Lasswell;
        private WeaponVisualSpec playerOneWeapon;
        private WeaponVisualSpec playerTwoWeapon;
        private EncounterPhaseTransition configuredEnemyPhase;

        public event Action<ResolutionStep> StepPresented;
        public event Action SequenceFinished;

        public ComparisonViewModel CurrentComparison { get; private set; }
        public bool IsPlaying { get; private set; }
        public bool IsPaused => spritePlayer != null && spritePlayer.IsPaused;
        public float PlaybackSpeed => spritePlayer == null ? 1f : spritePlayer.PlaybackSpeed;

        private void Awake()
        {
            var playerObject = new GameObject("Combat Sprite Sequence Player");
            playerObject.transform.SetParent(transform, false);
            spritePlayer = playerObject.AddComponent<DuelSpritePreviewPlayer>();
            spritePlayer.Finished += OnSpriteSequenceFinished;
            spritePlayer.SetVisible(false);
            stageView = gameObject.AddComponent<DuelSpriteStageView>();
        }

        private void OnDestroy()
        {
            if (spritePlayer != null)
            {
                spritePlayer.Finished -= OnSpriteSequenceFinished;
            }
        }

        public void ConfigureFighters(
            CharacterId playerOneCharacterId,
            CharacterId playerTwoCharacterId)
        {
            this.playerOneCharacterId = playerOneCharacterId;
            this.playerTwoCharacterId = playerTwoCharacterId;
        }

        public void ConfigureEnemyPhase(EncounterPhaseTransition transition)
        {
            configuredEnemyPhase = transition;
        }

        public void ConfigureWeapons(
            WeaponVisualSpec playerOneWeapon,
            WeaponVisualSpec playerTwoWeapon)
        {
            this.playerOneWeapon = playerOneWeapon;
            this.playerTwoWeapon = playerTwoWeapon;
            spritePlayer.ConfigureWeapons(playerOneWeapon, playerTwoWeapon);
        }

        public void ConfigureWeaponMechanics(
            WeaponCombatProfile playerOneWeapon,
            WeaponCombatProfile playerTwoWeapon)
        {
            // Mechanics are already resolved before presentation starts. Sprite selection
            // will use these profiles once weapon-specific clip libraries are authored.
        }

        public void SetPlaybackSpeed(float speed)
        {
            spritePlayer.SetPlaybackSpeed(speed);
        }

        public void SetPaused(bool paused)
        {
            spritePlayer.SetPaused(paused);
        }

        public void Play(CombatSequence combatSequence)
        {
            Play(combatSequence, BattleRules.StartingHealth, BattleRules.StartingHealth);
        }

        public void Play(
            CombatSequence combatSequence,
            int initialPlayerOneHealth,
            int initialPlayerTwoHealth)
        {
            Play(
                combatSequence,
                initialPlayerOneHealth,
                initialPlayerTwoHealth,
                null);
        }

        public void Play(
            CombatSequence combatSequence,
            int initialPlayerOneHealth,
            int initialPlayerTwoHealth,
            EncounterPhaseTransition phaseTransition)
        {
            Play(
                combatSequence,
                initialPlayerOneHealth,
                initialPlayerTwoHealth,
                CombatStatusState.Empty,
                CombatStatusState.Empty,
                phaseTransition);
        }

        public void Play(
            CombatSequence combatSequence,
            int initialPlayerOneHealth,
            int initialPlayerTwoHealth,
            CombatStatusState initialPlayerOneStatus,
            CombatStatusState initialPlayerTwoStatus,
            EncounterPhaseTransition phaseTransition)
        {
            if (combatSequence == null)
            {
                throw new ArgumentNullException(nameof(combatSequence));
            }

            if (initialPlayerOneStatus == null)
            {
                throw new ArgumentNullException(nameof(initialPlayerOneStatus));
            }

            if (initialPlayerTwoStatus == null)
            {
                throw new ArgumentNullException(nameof(initialPlayerTwoStatus));
            }

            StopSequence();
            IsPlaying = true;
            CurrentComparison = null;
            foreach (CombatBeat beat in combatSequence.Beats)
            {
                CurrentComparison = CreateComparison(beat.Step.Events);
                StepPresented?.Invoke(beat.Step);
            }

            spritePlayer.ConfigureWeapons(playerOneWeapon, playerTwoWeapon);
            stageView.Show(spritePlayer.PreviewTexture);
            spritePlayer.Play(
                combatSequence,
                playerOneCharacterId,
                playerTwoCharacterId,
                phaseTransition,
                configuredEnemyPhase);
        }

        public void StopSequence()
        {
            IsPlaying = false;
            if (spritePlayer != null)
            {
                spritePlayer.Stop();
                spritePlayer.SetVisible(false);
            }

            if (stageView != null)
            {
                stageView.Hide();
            }
        }

        public void Clear()
        {
            CurrentComparison = null;
            if (spritePlayer != null)
            {
                spritePlayer.SetVisible(false);
            }

            if (stageView != null)
            {
                stageView.Hide();
            }
        }

        private void OnSpriteSequenceFinished()
        {
            IsPlaying = false;
            spritePlayer.SetVisible(false);
            stageView.Hide();
            SequenceFinished?.Invoke();
        }

        private static ComparisonViewModel CreateComparison(IReadOnlyList<CombatEvent> events)
        {
            AttackRevealed attack = events.OfType<AttackRevealed>().FirstOrDefault();
            DefenseRevealed defense = events.OfType<DefenseRevealed>().FirstOrDefault();
            if (attack == null || defense == null)
            {
                return null;
            }

            AttackCountered counter = events.OfType<AttackCountered>().FirstOrDefault();
            AttackBlocked blocked = events.OfType<AttackBlocked>().FirstOrDefault();
            DamageDealt[] damageEvents = events.OfType<DamageDealt>().ToArray();
            DamageDealt finalDamage = damageEvents.LastOrDefault();
            int totalDamage = damageEvents.Sum(item => item.Amount);
            bool wasCountered = counter != null;
            string outcome = wasCountered
                ? "GEKONTERT · Initiative: " + BattleText.PlayerName(counter.DefenderId)
                : blocked != null
                    ? "GEBLOCKT · Schild verbraucht"
                : finalDamage != null
                    ? "TREFFER · " + totalDamage + " Schaden · " + finalDamage.RemainingHealth + " LP"
                    : "Vergleich abgeschlossen";

            return new ComparisonViewModel(
                BattleText.PlayerName(attack.PlayerId) + " · A" + attack.Position,
                attack.Attack.DisplayName,
                BattleText.AttackLabel(attack.Attack.Type) + " · " + attack.Attack.Damage + " Schaden",
                BattleText.PlayerName(defense.PlayerId) + " · V" + defense.Position,
                defense.Defense.DisplayName,
                defense.Defense.Source == ActionSource.StandardCard
                    ? "blockt 1 Angriff"
                    : BattleText.CounteredAttackLabel(defense.Defense.Type),
                outcome,
                wasCountered);
        }
    }
}
