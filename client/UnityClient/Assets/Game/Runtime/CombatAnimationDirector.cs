using System;
using System.Collections;
using System.Linq;
using StickCardRoguelike.Content;
using StickCardRoguelike.Domain;
using UnityEngine;
using UnityEngine.UI;

namespace StickCardRoguelike.UnityClient
{
    /// <summary>
    /// Owns the dedicated combat overlay and turns presentation choreography into motion.
    /// Motion profiles control timing and staging, but never gameplay outcomes.
    /// </summary>
    internal sealed class CombatAnimationDirector : MonoBehaviour
    {
        private GameObject overlay;
        private CanvasGroup canvasGroup;
        private CanvasScaler canvasScaler;
        private RectTransform safeAreaRoot;
        private RectTransform horizonRect;
        private RectTransform floorRect;
        private RectTransform enemyStatusAnchor;
        private RectTransform playerStatusAnchor;
        private RectTransform enemyLabel;
        private RectTransform playerLabel;
        private ICombatActorRig playerActor;
        private ICombatActorRig enemyActor;
        private ICombatActorRigFactory actorRigFactory = new StickFigureRigFactory();
        private Text headline;
        private Text actionText;
        private Text outcomeText;
        private Image screenFlash;
        private Image phaseVeil;
        private Image spellProjectile;
        private RectTransform actorLayer;
        private RectTransform cameraStage;
        private CombatCameraRig combatCamera;
        private CombatVfxDirector combatVfx;
        private CombatEffectVfxDirector effectVfx;
        private CombatAudioDirector combatAudio;
        private CombatHudView combatHud;
        private CombatStatusView combatStatus;
        private CombatPlaybackControlsView playbackControls;
        private CombatDirectionSettingsAsset directionSettings;
        private CombatPresentationStyleAsset presentationStyle;
        private CombatAudioSettingsAsset audioSettings;
        private CombatLayoutProfile activeLayout;
        private Rect lastSafeArea;
        private Vector2Int lastScreenSize;
        private CharacterId playerOneCharacterId = CharacterId.Rain;
        private CharacterId playerTwoCharacterId = CharacterId.Lasswell;
        private WeaponVisualSpec playerOneWeapon;
        private WeaponVisualSpec playerTwoWeapon;
        private WeaponCombatProfile playerOneWeaponMechanics = WeaponCombatProfile.Neutral;
        private WeaponCombatProfile playerTwoWeaponMechanics = WeaponCombatProfile.Neutral;
        private PhaseTransitionProfile activeEnemyPhaseProfile;

        public float PlaybackSpeed { get; private set; } = 1f;
        public bool IsPaused { get; private set; }

        private void Awake()
        {
        }

        private void Update()
        {
            if (overlay != null)
            {
                RefreshResponsiveLayout(false);
                playbackControls?.Tick(Time.unscaledDeltaTime, IsPaused);
            }
        }

        internal void ConfigureActorRigFactory(ICombatActorRigFactory factory)
        {
            if (overlay != null)
            {
                throw new InvalidOperationException(
                    "The actor rig factory cannot change after the combat overlay was created.");
            }

            actorRigFactory = factory ?? throw new ArgumentNullException(nameof(factory));
        }

        internal void ConfigureDirectionSettings(CombatDirectionSettingsAsset settings)
        {
            if (overlay != null)
            {
                throw new InvalidOperationException(
                    "Direction settings cannot change after the combat overlay was created.");
            }

            directionSettings = settings ?? throw new ArgumentNullException(nameof(settings));
        }

        internal void ConfigureAudioSettings(CombatAudioSettingsAsset settings)
        {
            if (overlay != null)
            {
                throw new InvalidOperationException(
                    "Audio settings cannot change after the combat overlay was created.");
            }

            audioSettings = settings ?? throw new ArgumentNullException(nameof(settings));
        }

        public void ConfigureFighters(CharacterId firstPlayerCharacterId, CharacterId secondPlayerCharacterId)
        {
            bool changed = playerOneCharacterId != firstPlayerCharacterId || playerTwoCharacterId != secondPlayerCharacterId;
            playerOneCharacterId = firstPlayerCharacterId;
            playerTwoCharacterId = secondPlayerCharacterId;
            if (changed)
            {
                playerOneWeapon = WeaponVisualCatalog.ForCharacter(playerOneCharacterId);
                playerTwoWeapon = WeaponVisualCatalog.ForCharacter(playerTwoCharacterId);
            }

            if (changed && overlay != null)
            {
                Destroy(overlay);
                overlay = null;
                canvasGroup = null;
                playerActor = null;
                enemyActor = null;
                headline = null;
                actionText = null;
                outcomeText = null;
                screenFlash = null;
                phaseVeil = null;
                spellProjectile = null;
                actorLayer = null;
                cameraStage = null;
                combatCamera = null;
                combatVfx = null;
                effectVfx = null;
                combatAudio = null;
                combatHud = null;
                combatStatus = null;
                playbackControls = null;
            }
        }

        public void ConfigureWeapons(
            WeaponVisualSpec firstPlayerWeapon,
            WeaponVisualSpec secondPlayerWeapon)
        {
            playerOneWeapon = firstPlayerWeapon ?? throw new ArgumentNullException(nameof(firstPlayerWeapon));
            playerTwoWeapon = secondPlayerWeapon ?? throw new ArgumentNullException(nameof(secondPlayerWeapon));
            if (playerActor != null)
            {
                playerActor.EquipWeapon(playerOneWeapon);
                enemyActor.EquipWeapon(playerTwoWeapon);
            }
        }

        public void ConfigureWeaponMechanics(
            WeaponCombatProfile firstPlayerWeapon,
            WeaponCombatProfile secondPlayerWeapon)
        {
            playerOneWeaponMechanics = firstPlayerWeapon ??
                throw new ArgumentNullException(nameof(firstPlayerWeapon));
            playerTwoWeaponMechanics = secondPlayerWeapon ??
                throw new ArgumentNullException(nameof(secondPlayerWeapon));
        }

        public void SetPlaybackSpeed(float speed)
        {
            PlaybackSpeed = Mathf.Clamp(speed, 0.25f, 3f);
            if (combatAudio != null)
            {
                combatAudio.SetPlaybackSpeed(PlaybackSpeed);
            }

            playbackControls?.Render(IsPaused, PlaybackSpeed);
        }

        public void SetPaused(bool paused)
        {
            IsPaused = paused;
            combatAudio?.SetPaused(paused);
            playbackControls?.Render(IsPaused, PlaybackSpeed);
            if (paused)
            {
                playbackControls?.KeepVisible();
            }
        }

        public void ConfigureEnemyPhase(EncounterPhaseTransition transition)
        {
            activeEnemyPhaseProfile = transition == null ? null : transition.Profile;
            ApplyEnemyPhaseAppearance();
        }

        private void ApplyEnemyPhaseAppearance()
        {
            if (enemyActor == null)
            {
                return;
            }

            if (activeEnemyPhaseProfile == null)
            {
                enemyActor.ClearPhaseAppearance();
                return;
            }

            enemyActor.ConfigurePhaseAppearance(
                activeEnemyPhaseProfile.AccentColor,
                activeEnemyPhaseProfile.PersistentAuraIntensity,
                activeEnemyPhaseProfile.PersistentEyeIntensity);
        }

        public IEnumerator BeginSequence(
            int initialPlayerOneHealth = BattleRules.StartingHealth,
            int initialPlayerTwoHealth = BattleRules.StartingHealth,
            CombatStatusState initialPlayerOneStatus = null,
            CombatStatusState initialPlayerTwoStatus = null)
        {
            EnsureOverlay();
            SetPaused(false);
            playbackControls.Hide();
            overlay.SetActive(true);
            playerActor.ResetToHome();
            enemyActor.ResetToHome();
            combatCamera.Reset();
            combatVfx.Reset();
            effectVfx.Reset();
            combatAudio.StopAll();
            combatHud.Begin(
                initialPlayerOneHealth,
                initialPlayerTwoHealth,
                BattleRules.StartingHealth,
                playerOneCharacterId,
                playerTwoCharacterId,
                playerOneWeaponMechanics,
                playerTwoWeaponMechanics);
            combatStatus.Begin(
                initialPlayerOneStatus ?? CombatStatusState.Empty,
                initialPlayerTwoStatus ?? CombatStatusState.Empty);
            SetCinematicTextVisible(true);
            headline.text = "KAMPFAUFLÖSUNG";
            actionText.text = "Die Kämpfer beziehen Stellung";
            outcomeText.text = string.Empty;
            canvasGroup.alpha = 0f;

            yield return Animate(directionSettings.camera.introDuration, progress =>
            {
                canvasGroup.alpha = EaseOut(progress);
                playerActor.SetIdle(progress * 0.5f);
                enemyActor.SetIdle(progress * 0.5f + 0.4f);
                combatCamera.SetShot(
                    0f,
                    Mathf.Lerp(
                        directionSettings.camera.introStartZoom,
                        1f,
                        EaseOut(progress)));
            });
        }

        public IEnumerator Play(CombatBeat beat, ComparisonViewModel comparison)
        {
            if (beat == null)
            {
                throw new ArgumentNullException(nameof(beat));
            }

            CombatChoreography choreography = beat.Choreography;
            CombatMotionProfile motion = ResolveMotion(beat);
            CombatAnimationTimingContext timing = CombatAnimationTimingContext.From(beat);
            ICombatActorRig attacker = Actor(choreography.Attacker);
            ICombatActorRig defender = Actor(choreography.Defender);
            attacker.ResetPose();
            defender.ResetPose();
            ApplyDefenderStagingIfNeeded(defender, motion, 0f);
            float engagementFocus = Mathf.Lerp(
                attacker.StagePosition.x,
                defender.StagePosition.x,
                directionSettings.camera.engagementFocusBlend);
            float anticipationZoom = directionSettings.AnticipationZoom(
                motion.ImpactStrength);
            float contactFocus = (attacker.StagePosition.x + defender.StagePosition.x) * 0.5f;
            Vector2 projectileStart = attacker.StagePosition +
                new Vector2(
                    attacker.FacingDirection * directionSettings.projectile.startOffset.x,
                    directionSettings.projectile.startOffset.y);
            Vector2 projectileEnd = defender.StagePosition -
                new Vector2(
                    attacker.FacingDirection * directionSettings.projectile.impactOffset.x,
                    -directionSettings.projectile.impactOffset.y);
            CombatVfxProfile vfxProfile = CombatVfxCatalog.Resolve(beat, motion);
            CombatAudioProfile audioProfile = CombatAudioCatalog.Resolve(beat, motion);
            SetCinematicTextVisible(false);
            combatStatus.HideAll();
            combatHud.ShowBeat(beat);

            headline.text = beat.ComboIndex > 0
                ? "COMBO " + beat.ComboIndex + " / " + beat.ComboLength
                : BattleText.PlayerName(choreography.Attacker).ToUpperInvariant() + " GREIFT AN";
            actionText.text = motion.DisplayName + "  gegen  " +
                BattleText.DefenseLabel(choreography.DefenseType);
            outcomeText.text = string.Empty;
            outcomeText.color = presentationStyle.arena.white;

            float idleDuration = motion.Timeline.ResolveDuration(
                CombatAnimationPhase.Engagement,
                timing);
            yield return Animate(idleDuration, progress =>
            {
                attacker.SetIdle(progress * 0.4f);
                SetDefenderStaging(
                    defender,
                    motion,
                    progress * 0.4f + 0.5f);
                combatCamera.SetShot(
                    engagementFocus,
                    Mathf.Lerp(
                        beat.ContinuesFromPrevious
                            ? directionSettings.camera.chainedEngagementZoom
                            : 1f,
                        anticipationZoom,
                        EaseOut(progress)),
                    attacker.FacingDirection * Mathf.Lerp(
                        0f,
                        directionSettings.camera.engagementTilt,
                        progress));
            });

            combatAudio.PlayAnticipation(audioProfile);
            yield return Animate(motion.Timeline.ResolveDuration(
                CombatAnimationPhase.Anticipation,
                timing), progress =>
            {
                float eased = EaseIn(progress);
                attacker.SetAttackPose(
                    eased * directionSettings.actors.attackWindupPose,
                    motion.PoseProfile);
                defender.SetDefensePose(
                    eased * directionSettings.actors.defenseWindupPose,
                    choreography.DefenseType);
                ApplyDefenderStagingIfNeeded(defender, motion, progress);
                combatVfx.SetAnticipation(vfxProfile, eased, projectileStart);
                if (choreography.HasEffect(CombatEffectCueType.Shield))
                {
                    effectVfx.SetShield(eased, projectileEnd, false);
                }
                combatCamera.SetShot(
                    engagementFocus,
                    Mathf.Lerp(
                        anticipationZoom,
                        anticipationZoom + directionSettings.camera.anticipationZoomPush,
                        eased),
                    attacker.FacingDirection * Mathf.Lerp(
                        directionSettings.camera.engagementTilt,
                        directionSettings.camera.anticipationTilt,
                        eased),
                    Mathf.Lerp(
                        0f,
                        directionSettings.camera.anticipationVerticalOffset,
                        eased));
            });

            if (motion.UsesProjectile)
            {
                spellProjectile.gameObject.SetActive(true);
                spellProjectile.color = SpellColor(motion.Motion, 0.9f);
                spellProjectile.rectTransform.anchoredPosition = projectileStart;
            }

            combatAudio.PlayStrike(audioProfile);
            yield return Animate(motion.Timeline.ResolveDuration(
                CombatAnimationPhase.Strike,
                timing), progress =>
            {
                float eased = EaseInOut(progress);
                CombatDuelFrame duel = CombatDuelTimeline.Sample(
                    progress,
                    motion.VisualSwingCount);
                CombatSwingFrame swing = duel.Swing;
                attacker.SetAdvance(eased, motion.LungeDistance, motion.PoseProfile);
                float windup = directionSettings.actors.attackWindupPose;
                attacker.SetAttackPose(
                    windup + swing.PoseProgress * (1f - windup),
                    motion.PoseProfile);
                attacker.SetWeaponTrail(Mathf.Clamp01(
                    swing.TrailIntensity * directionSettings.actors.weaponTrailRamp));
                defender.SetDefensePose(eased, choreography.DefenseType);
                ApplyDefenderStagingIfNeeded(defender, motion, progress);
                if (choreography.Outcome == CombatOutcome.Hit &&
                    !RequiresDefenderStaging(motion.PhraseRole))
                {
                    defender.SetDuelReaction(duel, motion.ImpactStrength);
                }
                attacker.SetContactGlow(duel.ContactPulse * 0.42f);
                combatVfx.SetStrike(
                    vfxProfile,
                    eased,
                    projectileStart,
                    projectileEnd,
                    attacker.FacingDirection);
                if (choreography.HasEffect(CombatEffectCueType.Shield))
                {
                    effectVfx.SetShield(1f, projectileEnd, false);
                }
                combatCamera.SetShot(
                    Mathf.Lerp(engagementFocus, contactFocus, eased),
                    Mathf.Lerp(
                        anticipationZoom + directionSettings.camera.anticipationZoomPush,
                        directionSettings.camera.strikeZoomBase +
                        motion.ImpactStrength * directionSettings.camera.strikeStrengthScale,
                        eased),
                    attacker.FacingDirection * Mathf.Lerp(
                        directionSettings.camera.anticipationTilt,
                        directionSettings.camera.strikeEndTilt,
                        eased),
                    Mathf.Sin(eased * Mathf.PI) *
                    directionSettings.camera.strikeVerticalArc);
                if (motion.UsesProjectile)
                {
                    float arcHeight = motion.Motion == CombatMotion.MagicBurst
                        ? directionSettings.projectile.burstArcHeight
                        : directionSettings.projectile.standardArcHeight;
                    Vector2 position = Vector2.Lerp(projectileStart, projectileEnd, eased);
                    position.y += Mathf.Sin(eased * Mathf.PI) * arcHeight;
                    spellProjectile.rectTransform.anchoredPosition = position;
                    float scale = Mathf.Lerp(
                        directionSettings.projectile.startScale,
                        directionSettings.projectile.endScale + motion.ImpactStrength *
                        directionSettings.projectile.impactStrengthScale,
                        eased);
                    spellProjectile.rectTransform.localScale = Vector3.one * scale;
                }
            });

            attacker.SetContactGlow(0f);

            spellProjectile.gameObject.SetActive(false);
            yield return PlayContact(
                beat,
                motion,
                attacker,
                defender,
                vfxProfile,
                audioProfile,
                projectileEnd);
            combatStatus.ApplyApplications(beat.Step.Events);

            if (choreography.Outcome == CombatOutcome.Counter)
            {
                outcomeText.text = "GEKONTERT · " + BattleText.PlayerName(choreography.Defender) + " übernimmt";
                yield return Animate(motion.Timeline.ResolveDuration(
                    CombatAnimationPhase.Reaction,
                    timing), progress =>
                {
                    attacker.SetCounterRecoil(progress);
                    attacker.SetAttackPose(
                        1f - progress * directionSettings.actors.counterAttackRewind,
                        motion.PoseProfile);
                    attacker.SetWeaponTrail(1f - progress);
                    defender.SetDefensePose(
                        1f - progress * directionSettings.actors.counterDefenseHold,
                        choreography.DefenseType);
                    combatCamera.SetShot(
                        Mathf.Lerp(contactFocus, defender.StagePosition.x, EaseOut(progress)),
                        Mathf.Lerp(1.16f, 1.08f, EaseOut(progress)),
                        defender.FacingDirection * Mathf.Lerp(1.2f, 0.25f, progress));
                });
            }
            else if (choreography.Outcome == CombatOutcome.Blocked)
            {
                outcomeText.text = "GEBLOCKT · SCHILD ZERBRICHT";
                yield return Animate(motion.Timeline.ResolveDuration(
                    CombatAnimationPhase.Reaction,
                    timing), progress =>
                {
                    float eased = EaseOut(progress);
                    attacker.SetCounterRecoil(
                        progress * directionSettings.actors.blockedRecoil);
                    attacker.SetAttackPose(
                        1f - eased * directionSettings.actors.blockedAttackRewind,
                        motion.PoseProfile);
                    attacker.SetWeaponTrail(1f - eased);
                    defender.SetDefensePose(
                        1f - eased * directionSettings.actors.blockedDefenseHold,
                        choreography.DefenseType);
                    combatCamera.SetShot(
                        Mathf.Lerp(contactFocus, defender.StagePosition.x * 0.25f, eased),
                        Mathf.Lerp(1.14f, 1.045f, eased),
                        defender.FacingDirection * Mathf.Lerp(0.6f, 0f, eased));
                });
            }
            else
            {
                outcomeText.text = HitOutcome(choreography);
                outcomeText.color = ImpactTextColor(
                    CombatEffectVfxPlayback.SelectImpactEffect(choreography));
                float retreatTarget = beat.ContinuesIntoNext
                    ? directionSettings.actors.chainedHitRetreat
                    : directionSettings.actors.finalHitRetreat;
                yield return Animate(motion.Timeline.ResolveDuration(
                    CombatAnimationPhase.Reaction,
                    timing), progress =>
                {
                    float eased = EaseOut(progress);
                    attacker.SetAdvance(
                        Mathf.Lerp(1f, retreatTarget, eased),
                        motion.LungeDistance,
                        motion.PoseProfile);
                    attacker.SetAttackPose(
                        1f - eased * directionSettings.actors.hitAttackRewind,
                        motion.PoseProfile);
                    attacker.SetWeaponTrail(1f - eased);
                    SetDefenderHitReaction(defender, motion, progress);
                    combatCamera.SetShot(
                        Mathf.Lerp(contactFocus, defender.StagePosition.x * 0.35f, eased),
                        Mathf.Lerp(1.14f, beat.ContinuesIntoNext ? 1.085f : 1.035f, eased),
                        attacker.FacingDirection * Mathf.Lerp(0.5f, 0f, eased));
                });
            }

            yield return PlayRecoveryEffects(choreography, attacker, defender);
            yield return PlayStatusTriggers(beat);
            combatStatus.HideAll();

            float recoveryStartFocus = choreography.Outcome == CombatOutcome.Counter
                ? defender.StagePosition.x
                : choreography.Outcome == CombatOutcome.Blocked
                    ? defender.StagePosition.x * 0.25f
                    : defender.StagePosition.x * 0.35f;
            float recoveryStartZoom = choreography.Outcome == CombatOutcome.Counter
                ? 1.08f
                : choreography.Outcome == CombatOutcome.Blocked
                    ? 1.045f
                    : beat.ContinuesIntoNext ? 1.085f : 1.035f;
            yield return Animate(motion.Timeline.ResolveDuration(
                CombatAnimationPhase.Recovery,
                timing), progress =>
            {
                float eased = EaseOut(progress);
                if (choreography.Outcome == CombatOutcome.Counter)
                {
                    attacker.SetAttackPose(Mathf.Lerp(0.3f, 0f, eased), motion.PoseProfile);
                    defender.SetDefensePose(1f - eased, choreography.DefenseType);
                }
                else if (choreography.Outcome == CombatOutcome.Blocked)
                {
                    attacker.SetAdvance(
                        Mathf.Lerp(0.2f, 0f, eased),
                        motion.LungeDistance,
                        motion.PoseProfile);
                    attacker.SetAttackPose(Mathf.Lerp(0.55f, 0f, eased), motion.PoseProfile);
                    defender.SetDefensePose(1f - eased, choreography.DefenseType);
                }
                else if (beat.ContinuesIntoNext)
                {
                    float plantedProgress = motion.StageTravel / motion.LungeDistance;
                    attacker.SetAdvance(
                        Mathf.Lerp(0.72f, plantedProgress, eased),
                        motion.LungeDistance,
                        motion.PoseProfile);
                    attacker.SetAttackPose(Mathf.Lerp(0.65f, 0.12f, eased), motion.PoseProfile);
                    float travel = attacker.FacingDirection * motion.StageTravel;
                    if (RequiresDefenderStaging(beat.NextPhraseRole))
                    {
                        defender.SetPhraseStaging(beat.NextPhraseRole, progress);
                    }
                    else
                    {
                        defender.SetWorldOffset(travel * eased);
                    }
                }
                else
                {
                    attacker.SetAdvance(
                        Mathf.Lerp(0.25f, 0f, eased),
                        motion.LungeDistance,
                        motion.PoseProfile);
                    attacker.SetAttackPose(Mathf.Lerp(0.65f, 0f, eased), motion.PoseProfile);
                    SetDefenderHitReaction(defender, motion, 1f - eased);
                }

                float recoveryFocus = beat.ContinuesIntoNext
                    ? (attacker.StagePosition.x + defender.StagePosition.x) * 0.5f
                    : 0f;
                combatCamera.SetShot(
                    Mathf.Lerp(recoveryStartFocus, recoveryFocus, eased),
                    Mathf.Lerp(recoveryStartZoom, beat.ContinuesIntoNext ? 1.055f : 1f, eased));
            });

            if (beat.ContinuesIntoNext)
            {
                float travel = attacker.FacingDirection * motion.StageTravel;
                attacker.CommitWorldMovement(travel);
                defender.CommitWorldMovement(travel);
            }

            attacker.ResetPose();
            if (beat.ContinuesIntoNext && RequiresDefenderStaging(beat.NextPhraseRole))
            {
                defender.SetPhraseStaging(beat.NextPhraseRole, 0f);
            }
            else
            {
                defender.ResetPose();
            }
            actionText.text = comparison == null ? actionText.text : comparison.Outcome;
            yield return Wait(motion.Timeline.ResolveDuration(
                CombatAnimationPhase.Settle,
                timing));
        }

        public IEnumerator PlayPhaseTransition(EncounterPhaseTransition transition)
        {
            if (transition == null)
            {
                throw new ArgumentNullException(nameof(transition));
            }

            EnsureOverlay();
            SetCinematicTextVisible(true);
            overlay.SetActive(true);
            canvasGroup.alpha = 1f;
            combatVfx.Reset();
            effectVfx.Reset();
            combatAudio.StopAll();
            spellProjectile.gameObject.SetActive(false);
            playerActor.ResetPose();
            enemyActor.ResetPose();

            PhaseTransitionProfile profile = transition.Profile;
            PhaseTransitionMotionProfile phaseMotion = profile.Motion;
            headline.text = transition.EncounterName.ToUpperInvariant();
            actionText.text = "ETWAS ERWACHT ...";
            outcomeText.text = string.Empty;
            phaseVeil.color = Color.clear;
            screenFlash.color = Color.clear;

            yield return Animate(profile.FocusDuration, progress =>
            {
                float eased = EaseInOut(progress);
                Color veil = profile.VeilColor;
                veil.a *= eased;
                phaseVeil.color = veil;
                playerActor.SetIdle(progress * phaseMotion.PlayerFocusIdleSpeed);
                enemyActor.SetIdle(
                    progress * phaseMotion.EnemyFocusIdleSpeed +
                    phaseMotion.EnemyFocusIdleOffset);
                enemyActor.SetPhaseAura(
                    profile.AccentColor,
                    eased * phaseMotion.FocusAuraIntensity);
                combatCamera.SetShot(
                    enemyActor.StagePosition.x,
                    Mathf.Lerp(1f, profile.FocusZoom, eased),
                    Mathf.Lerp(0f, phaseMotion.FocusCameraTilt, eased));
            });

            combatAudio.PlayPhaseTransition();
            actionText.text = "DIE FINSTERNIS BRICHT HERVOR";
            yield return Animate(profile.SurgeDuration, progress =>
            {
                float pulse = Mathf.Abs(Mathf.Sin(
                    progress * Mathf.PI * profile.EyePulseCount));
                float rise = EaseOut(progress);
                enemyActor.SetEyeGlow(Mathf.Clamp01(
                    phaseMotion.EyeBaseIntensity +
                    pulse * phaseMotion.EyePulseIntensity));
                enemyActor.SetPhaseAura(profile.AccentColor, Mathf.Clamp01(
                    phaseMotion.AuraBaseIntensity +
                    pulse * phaseMotion.AuraPulseIntensity));
                enemyActor.SetWeaponTrail(Mathf.Clamp01(
                    rise * phaseMotion.TrailRiseIntensity +
                    pulse * phaseMotion.TrailPulseIntensity));
                enemyActor.SetContactGlow(
                    pulse * phaseMotion.ContactPulseIntensity);

                Color flash = profile.AccentColor;
                flash.a = pulse * phaseMotion.FlashAlpha;
                screenFlash.color = flash;
                float shake = pulse * (1f - progress * phaseMotion.ShakeFade) *
                    phaseMotion.ShakeStrength;
                combatCamera.SetShake(new Vector2(
                    Mathf.Sin(progress * Mathf.PI * phaseMotion.ShakeCycles) * shake,
                    -pulse * phaseMotion.VerticalShake));
            });

            combatCamera.SetShake(Vector2.zero);
            screenFlash.color = Color.clear;
            headline.text = "PHASENWECHSEL";
            actionText.text = transition.EncounterName.ToUpperInvariant();
            outcomeText.text = transition.PhaseName.ToUpperInvariant();
            outcomeText.color = profile.AccentColor;
            yield return Animate(profile.RevealDuration, progress =>
            {
                float breathe = phaseMotion.RevealBaseIntensity +
                    Mathf.Sin(progress * Mathf.PI * phaseMotion.RevealBreathCycles) *
                    phaseMotion.RevealBreathAmplitude;
                enemyActor.SetEyeGlow(breathe);
                enemyActor.SetPhaseAura(profile.AccentColor, breathe);
                enemyActor.SetWeaponTrail(breathe * phaseMotion.RevealTrailScale);
                enemyActor.SetIdle(progress + phaseMotion.RevealEnemyIdleOffset);
                playerActor.SetIdle(progress);
                combatCamera.SetShot(
                    enemyActor.StagePosition.x,
                    Mathf.Lerp(
                        profile.FocusZoom,
                        profile.FocusZoom - phaseMotion.RevealZoomPullback,
                        EaseOut(progress)),
                    Mathf.Lerp(phaseMotion.FocusCameraTilt, 0f, EaseOut(progress)));
            });

            enemyActor.SetEyeGlow(0f);
            enemyActor.SetContactGlow(0f);
            enemyActor.SetWeaponTrail(0f);
            activeEnemyPhaseProfile = profile;
            enemyActor.ConfigurePhaseAppearance(
                profile.AccentColor,
                profile.PersistentAuraIntensity,
                profile.PersistentEyeIntensity);
        }

        public IEnumerator EndSequence()
        {
            SetCinematicTextVisible(true);
            combatStatus.ShowCurrent();
            headline.text = "RUNDE BEENDET";
            actionText.text = "Zurück zur Planung";
            outcomeText.text = string.Empty;
            combatVfx.Reset();
            effectVfx.Reset();
            combatAudio.StopAll();
            combatHud.ShowRoundEnd();
            yield return Animate(presentationStyle.arena.endSequenceDuration, progress =>
            {
                playerActor.SetIdle(progress);
                enemyActor.SetIdle(progress + 0.5f);
                canvasGroup.alpha = 1f - EaseIn(progress);
                combatCamera.SetShot(
                    0f,
                    Mathf.Lerp(
                        1f,
                        presentationStyle.arena.endSequenceZoom,
                        EaseIn(progress)));
                enemyActor.SetPhaseAura(Color.clear, 1f - progress);
                Color veil = phaseVeil.color;
                veil.a *= 1f - progress;
                phaseVeil.color = veil;
            });
            overlay.SetActive(false);
            SetPaused(false);
            playbackControls.Hide();
            canvasGroup.alpha = 1f;
            phaseVeil.color = Color.clear;
            outcomeText.color = presentationStyle.arena.white;
        }

        public void HideImmediately()
        {
            if (overlay != null)
            {
                SetPaused(false);
                playbackControls.Hide();
                combatVfx.Reset();
                effectVfx.Reset();
                combatAudio.StopAll();
                phaseVeil.color = Color.clear;
                screenFlash.color = Color.clear;
                overlay.SetActive(false);
            }
        }

        private IEnumerator PlayContact(
            CombatBeat beat,
            CombatMotionProfile motion,
            ICombatActorRig attacker,
            ICombatActorRig defender,
            CombatVfxProfile vfxProfile,
            CombatAudioProfile audioProfile,
            Vector2 impactPosition)
        {
            CombatChoreography choreography = beat.Choreography;
            CombatAnimationTimingContext timing = CombatAnimationTimingContext.From(beat);
            CombatEffectCueType? impactEffect =
                CombatEffectVfxPlayback.SelectImpactEffect(choreography);
            outcomeText.text = choreography.Outcome == CombatOutcome.Counter
                ? "KONTER!"
                : choreography.Outcome == CombatOutcome.Blocked
                    ? "GEBLOCKT!"
                    : "TREFFER!";
            float flashStrength = Mathf.Clamp01(
                directionSettings.impact.flashBaseAlpha + motion.ImpactStrength *
                directionSettings.impact.flashStrengthScale);
            attacker.SetContactGlow(1f);
            defender.SetContactGlow(1f);
            attacker.SetWeaponTrail(1f);
            Color flashColor = ImpactFlashColor(choreography.Outcome, impactEffect);
            screenFlash.color = new Color(
                flashColor.r,
                flashColor.g,
                flashColor.b,
                flashStrength);
            if (choreography.Outcome == CombatOutcome.Blocked)
            {
                screenFlash.color = new Color(
                    flashColor.r,
                    flashColor.g,
                    flashColor.b,
                    flashStrength * directionSettings.impact.blockedFlashScale);
                effectVfx.SetShield(1f, impactPosition, false);
            }

            if (impactEffect.HasValue)
            {
                CombatEffectVfxPlayback.SetImpactEffect(
                    effectVfx,
                    impactEffect.Value,
                    0f,
                    impactPosition,
                    attacker.FacingDirection);
            }
            float impactZoom = directionSettings.ImpactZoom(motion.ImpactStrength);
            float impactFocus = (attacker.StagePosition.x + defender.StagePosition.x) * 0.5f;
            combatCamera.SetShot(
                impactFocus,
                impactZoom,
                attacker.FacingDirection * (choreography.Outcome == CombatOutcome.Counter
                    ? directionSettings.camera.counterImpactTilt
                    : directionSettings.camera.hitImpactTilt));
            combatVfx.BeginImpact(vfxProfile, impactPosition, attacker.FacingDirection);
            combatAudio.PlayImpact(audioProfile);
            combatHud.BeginImpact(choreography.Outcome);
            if (choreography.Outcome == CombatOutcome.Counter)
            {
                defender.SetEyeGlow(1f);
            }

            yield return Wait(motion.Timeline.ResolveDuration(
                CombatAnimationPhase.HitStop,
                timing));

            float contactDuration = motion.Timeline.ResolveDuration(
                CombatAnimationPhase.Contact,
                timing);
            yield return Animate(contactDuration, progress =>
            {
                float intensity = 1f - EaseOut(progress);
                attacker.SetContactGlow(intensity);
                defender.SetContactGlow(intensity);
                attacker.SetWeaponTrail(intensity);
                screenFlash.color = new Color(
                    flashColor.r,
                    flashColor.g,
                    flashColor.b,
                    intensity * flashStrength);
                combatVfx.SetImpact(progress);
                if (choreography.Outcome == CombatOutcome.Blocked)
                {
                    effectVfx.SetShield(progress, impactPosition, true);
                }

                if (impactEffect.HasValue)
                {
                    CombatEffectVfxPlayback.SetImpactEffect(
                        effectVfx,
                        impactEffect.Value,
                        progress,
                        impactPosition,
                        attacker.FacingDirection);
                }
                combatHud.SetImpactProgress(progress);
                float shake = Mathf.Sin(
                    progress * Mathf.PI * directionSettings.impact.shakeCycles) *
                    motion.ImpactStrength * directionSettings.impact.shakeStrength * intensity;
                combatCamera.SetShake(new Vector2(
                    shake,
                    -Mathf.Abs(shake) * directionSettings.impact.verticalShakeScale));
                if (choreography.Outcome == CombatOutcome.Counter)
                {
                    defender.SetEyeGlow(intensity);
                }
            });

            attacker.SetContactGlow(0f);
            defender.SetContactGlow(0f);
            defender.SetEyeGlow(0f);
            screenFlash.color = Color.clear;
            combatCamera.SetShake(Vector2.zero);
            combatVfx.ClearImpact();
            effectVfx.ClearContact();
            combatHud.CommitBeat();
        }

        private IEnumerator PlayRecoveryEffects(
            CombatChoreography choreography,
            ICombatActorRig attacker,
            ICombatActorRig defender)
        {
            foreach (CombatEffectCue cue in choreography.EffectCues)
            {
                if (cue.Type != CombatEffectCueType.Healing &&
                    cue.Type != CombatEffectCueType.LifeSteal)
                {
                    continue;
                }

                bool lifeSteal = cue.Type == CombatEffectCueType.LifeSteal;
                actionText.text = lifeSteal ? "LEBENSRAUB" : "HEILENDE ENERGIE";
                outcomeText.text = (lifeSteal ? "LEBENSRAUB · +" : "HEILUNG · +") +
                    cue.Amount + " LP";
                outcomeText.color = lifeSteal
                    ? new Color(0.94f, 0.28f, 0.48f)
                    : new Color(0.38f, 1f, 0.58f);

                Vector2 attackerCenter = attacker.StagePosition + new Vector2(0f, 175f);
                Vector2 defenderCenter = defender.StagePosition + new Vector2(0f, 175f);
                combatHud.BeginRestoration(cue);
                yield return Animate(effectVfx.RecoveryDuration, progress =>
                {
                    CombatEffectVfxPlayback.SetRecoveryEffect(
                        effectVfx,
                        cue.Type,
                        progress,
                        defenderCenter,
                        attackerCenter);

                    combatHud.SetRestorationProgress(progress);
                    attacker.SetContactGlow(Mathf.Sin(progress * Mathf.PI) * 0.55f);
                    combatCamera.SetShot(
                        attacker.StagePosition.x,
                        Mathf.Lerp(1.035f, 1.075f, Mathf.Sin(progress * Mathf.PI)));
                });

                attacker.SetContactGlow(0f);
                effectVfx.ClearRecovery();
                combatHud.CommitRestoration();
            }

            outcomeText.color = presentationStyle.arena.white;
        }

        private IEnumerator PlayStatusTriggers(CombatBeat beat)
        {
            foreach (StatusEffectTriggered trigger in beat.Step.Events.OfType<StatusEffectTriggered>())
            {
                ICombatActorRig target = Actor(trigger.TargetId);
                bool bleed = trigger.StatusType == StatusEffectType.Bleed;
                Vector2 targetCenter = target.StagePosition + new Vector2(0f, 175f);
                Color color = bleed
                    ? new Color(1f, 0.25f, 0.28f, 1f)
                    : new Color(0.48f, 1f, 0.3f, 1f);
                actionText.text = bleed ? "BLUTUNG" : "GIFT";
                outcomeText.text = (bleed ? "BLUTUNG" : "GIFT") + " · -" +
                    trigger.Damage + " LP · " + (trigger.RemainingStacks == 0
                        ? "ENTFERNT"
                        : trigger.RemainingStacks + " STAPEL");
                outcomeText.color = color;
                combatHud.BeginStatusDamage(trigger);

                yield return Animate(effectVfx.StatusDuration, progress =>
                {
                    CombatEffectVfxPlayback.SetStatusEffect(
                        effectVfx,
                        trigger.StatusType,
                        progress,
                        targetCenter,
                        target.FacingDirection);

                    combatStatus.SetTriggerProgress(trigger, progress);
                    combatHud.SetStatusDamageProgress(progress);
                    float pulse = Mathf.Sin(progress * Mathf.PI);
                    target.SetContactGlow(pulse * 0.72f);
                    combatCamera.SetShot(
                        target.StagePosition.x,
                        Mathf.Lerp(1.04f, 1.09f, pulse));
                });

                target.SetContactGlow(0f);
                effectVfx.ClearContact();
                combatStatus.CommitTrigger(trigger);
                combatHud.CommitStatusDamage();
            }

            outcomeText.color = presentationStyle.arena.white;
        }

        private static string HitOutcome(CombatChoreography choreography)
        {
            foreach (CombatEffectCue cue in choreography.EffectCues)
            {
                if (cue.Type == CombatEffectCueType.Critical)
                {
                    return "KRIT! · " + choreography.Damage + " SCHADEN · +" +
                        cue.Amount;
                }

                if (cue.Type == CombatEffectCueType.Bleed ||
                    cue.Type == CombatEffectCueType.Poison)
                {
                    return "TREFFER · " + choreography.Damage + " SCHADEN · +" +
                        cue.Amount + (cue.Type == CombatEffectCueType.Bleed
                            ? " BLUTUNG"
                            : " GIFT");
                }

                if (cue.Type == CombatEffectCueType.BonusDamage)
                {
                    return "TREFFER · " + choreography.Damage + " SCHADEN · +" +
                        cue.Amount + " BONUS";
                }
            }

            return "TREFFER · " + choreography.Damage + " SCHADEN";
        }

        private static Color ImpactFlashColor(
            CombatOutcome outcome,
            CombatEffectCueType? effect)
        {
            if (outcome == CombatOutcome.Blocked)
            {
                return new Color(0.22f, 0.9f, 1f, 1f);
            }

            if (effect == CombatEffectCueType.Critical)
            {
                return new Color(1f, 0.94f, 0.62f, 1f);
            }

            if (effect == CombatEffectCueType.Bleed)
            {
                return new Color(0.95f, 0.12f, 0.16f, 1f);
            }

            if (effect == CombatEffectCueType.Poison)
            {
                return new Color(0.42f, 0.95f, 0.24f, 1f);
            }

            return new Color(1f, 0.82f, 0.35f, 1f);
        }

        private Color ImpactTextColor(CombatEffectCueType? effect)
        {
            if (effect == CombatEffectCueType.Critical)
            {
                return new Color(1f, 0.86f, 0.3f, 1f);
            }

            if (effect == CombatEffectCueType.Bleed)
            {
                return new Color(1f, 0.3f, 0.32f, 1f);
            }

            if (effect == CombatEffectCueType.Poison)
            {
                return new Color(0.5f, 1f, 0.34f, 1f);
            }

            return presentationStyle.arena.white;
        }

        private ICombatActorRig Actor(PlayerId player)
        {
            return player == PlayerId.PlayerOne ? playerActor : enemyActor;
        }

        private static void SetDefenderStaging(
            ICombatActorRig defender,
            CombatMotionProfile motion,
            float phase)
        {
            if (RequiresDefenderStaging(motion.PhraseRole))
            {
                defender.SetPhraseStaging(motion.PhraseRole, phase);
                return;
            }

            defender.SetIdle(phase);
        }

        private static void ApplyDefenderStagingIfNeeded(
            ICombatActorRig defender,
            CombatMotionProfile motion,
            float phase)
        {
            if (RequiresDefenderStaging(motion.PhraseRole))
            {
                defender.SetPhraseStaging(motion.PhraseRole, phase);
            }
        }

        private static bool RequiresDefenderStaging(CombatPhraseRole role)
        {
            return role == CombatPhraseRole.AerialFollowUp ||
                role == CombatPhraseRole.GroundFinisher;
        }

        private static void SetDefenderHitReaction(
            ICombatActorRig defender,
            CombatMotionProfile motion,
            float progress)
        {
            if (motion.PhraseRole == CombatPhraseRole.None)
            {
                defender.SetHitReaction(progress, motion.ImpactStrength);
                return;
            }

            defender.SetPhraseHitReaction(
                motion.PhraseRole,
                progress,
                motion.ImpactStrength);
        }

        private CombatMotionProfile ResolveMotion(CombatBeat beat)
        {
            if (beat.Choreography.Attacker == PlayerId.PlayerTwo &&
                activeEnemyPhaseProfile != null &&
                playerTwoCharacterId == CharacterId.Lasswell)
            {
                return BossMotionCatalog.Resolve(beat);
            }

            WeaponVisualSpec weapon = beat.Choreography.Attacker == PlayerId.PlayerOne
                ? playerOneWeapon ?? WeaponVisualCatalog.ForCharacter(playerOneCharacterId)
                : playerTwoWeapon ?? WeaponVisualCatalog.ForCharacter(playerTwoCharacterId);
            return WeaponAnimationProfileCatalog.Resolve(weapon, beat);
        }

        private void EnsureOverlay()
        {
            if (overlay != null)
            {
                return;
            }

            BuildOverlay();
            overlay.SetActive(false);
        }

        private void BuildOverlay()
        {
            directionSettings = directionSettings ?? CombatDirectionSettingsCatalog.LoadDefault();
            presentationStyle = presentationStyle ?? CombatPresentationStyleCatalog.LoadDefault();
            activeLayout = presentationStyle.responsiveLayout.Resolve(
                new Vector2Int(Screen.width, Screen.height));
            overlay = new GameObject("Combat Animation Screen", typeof(RectTransform), typeof(Canvas),
                typeof(CanvasScaler), typeof(GraphicRaycaster), typeof(CanvasGroup));
            overlay.transform.SetParent(transform, false);

            Canvas canvas = overlay.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 200;
            canvasScaler = overlay.GetComponent<CanvasScaler>();
            canvasScaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            canvasScaler.referenceResolution = activeLayout.referenceResolution;
            canvasScaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            canvasScaler.matchWidthOrHeight = activeLayout.screenMatch;
            canvasGroup = overlay.GetComponent<CanvasGroup>();
            canvasGroup.blocksRaycasts = true;
            canvasGroup.interactable = true;

            Image background = CreateImage(
                overlay.transform,
                "Arena Background",
                presentationStyle.arena.background);
            Stretch(background.rectTransform);

            RectTransform farBackground = CreateRect(overlay.transform, "Arena Far Parallax");
            Stretch(farBackground);
            Image horizon = CreateImage(
                farBackground,
                "Arena Horizon",
                presentationStyle.arena.horizon);
            horizonRect = horizon.rectTransform;
            horizon.rectTransform.anchorMin = activeLayout.horizonAnchorMin;
            horizon.rectTransform.anchorMax = activeLayout.horizonAnchorMax;
            horizon.rectTransform.offsetMin = Vector2.zero;
            horizon.rectTransform.offsetMax = Vector2.zero;
            BuildDistantArena(farBackground);

            RectTransform nearBackground = CreateRect(overlay.transform, "Arena Near Parallax");
            Stretch(nearBackground);
            Image floor = CreateImage(
                nearBackground,
                "Arena Floor",
                presentationStyle.arena.floor);
            floorRect = floor.rectTransform;
            floor.rectTransform.anchorMin = activeLayout.floorAnchorMin;
            floor.rectTransform.anchorMax = activeLayout.floorAnchorMax;
            floor.rectTransform.offsetMin = Vector2.zero;
            floor.rectTransform.offsetMax = Vector2.zero;
            BuildFloorDepth(nearBackground);

            phaseVeil = CreateImage(overlay.transform, "Encounter Phase Veil", Color.clear);
            Stretch(phaseVeil.rectTransform);

            safeAreaRoot = CreateRect(overlay.transform, "Combat Safe Area");
            Stretch(safeAreaRoot);

            Font font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            headline = CreateText(
                safeAreaRoot,
                font,
                "",
                presentationStyle.arena.headlineFontSize,
                FontStyle.Bold,
                presentationStyle.arena.gold,
                TextAnchor.MiddleCenter);
            headline.gameObject.name = "Combat Headline";
            headline.rectTransform.anchorMin = activeLayout.headlineAnchorMin;
            headline.rectTransform.anchorMax = activeLayout.headlineAnchorMax;
            headline.rectTransform.offsetMin = Vector2.zero;
            headline.rectTransform.offsetMax = Vector2.zero;

            actionText = CreateText(
                safeAreaRoot,
                font,
                "",
                presentationStyle.arena.actionFontSize,
                FontStyle.Normal,
                presentationStyle.arena.white,
                TextAnchor.MiddleCenter);
            actionText.gameObject.name = "Combat Action Text";
            actionText.rectTransform.anchorMin = activeLayout.actionAnchorMin;
            actionText.rectTransform.anchorMax = activeLayout.actionAnchorMax;
            actionText.rectTransform.offsetMin = Vector2.zero;
            actionText.rectTransform.offsetMax = Vector2.zero;

            outcomeText = CreateText(
                safeAreaRoot,
                font,
                "",
                presentationStyle.arena.outcomeFontSize,
                FontStyle.Bold,
                presentationStyle.arena.white,
                TextAnchor.MiddleCenter);
            outcomeText.gameObject.name = "Combat Outcome Text";
            outcomeText.rectTransform.anchorMin = activeLayout.outcomeAnchorMin;
            outcomeText.rectTransform.anchorMax = activeLayout.outcomeAnchorMax;
            outcomeText.rectTransform.offsetMin = Vector2.zero;
            outcomeText.rectTransform.offsetMax = Vector2.zero;

            cameraStage = CreateRect(safeAreaRoot, "Combat Camera Stage");
            cameraStage.anchorMin = activeLayout.cameraStageAnchorMin;
            cameraStage.anchorMax = activeLayout.cameraStageAnchorMax;
            cameraStage.offsetMin = Vector2.zero;
            cameraStage.offsetMax = Vector2.zero;

            actorLayer = CreateRect(cameraStage, "Actor Layer");
            Stretch(actorLayer);
            combatCamera = new CombatCameraRig(cameraStage, farBackground, nearBackground);

            enemyActor = actorRigFactory.Create(new CombatActorRigRequest(
                actorLayer,
                "Player Two Rig",
                playerTwoCharacterId,
                activeLayout.enemyHome,
                true,
                presentationStyle.arena.enemy,
                playerTwoWeapon ?? WeaponVisualCatalog.ForCharacter(playerTwoCharacterId),
                presentationStyle.stickFigures));
            playerActor = actorRigFactory.Create(new CombatActorRigRequest(
                actorLayer,
                "Player One Rig",
                playerOneCharacterId,
                activeLayout.playerHome,
                false,
                presentationStyle.arena.player,
                playerOneWeapon ?? WeaponVisualCatalog.ForCharacter(playerOneCharacterId),
                presentationStyle.stickFigures));
            playerStatusAnchor = playerActor.CreateUprightAttachment(
                "Status Anchor",
                activeLayout.statusAnchorOffset);
            enemyStatusAnchor = enemyActor.CreateUprightAttachment(
                "Status Anchor",
                activeLayout.statusAnchorOffset);
            combatStatus = new CombatStatusView(
                playerStatusAnchor,
                enemyStatusAnchor,
                presentationStyle);
            ApplyEnemyPhaseAppearance();

            enemyLabel = CreateActorLabel(
                actorLayer,
                font,
                CharacterLabel(playerTwoCharacterId),
                activeLayout.enemyLabelAnchor,
                presentationStyle.arena.enemy,
                presentationStyle.arena.actorLabelFontSize,
                activeLayout.actorLabelSize);
            playerLabel = CreateActorLabel(
                actorLayer,
                font,
                CharacterLabel(playerOneCharacterId),
                activeLayout.playerLabelAnchor,
                presentationStyle.arena.player,
                presentationStyle.arena.actorLabelFontSize,
                activeLayout.actorLabelSize);

            spellProjectile = CreateImage(actorLayer, "Spell Projectile", Color.clear);
            spellProjectile.sprite = RuntimeSpriteCatalog.Circle;
            spellProjectile.rectTransform.sizeDelta = new Vector2(72f, 72f);
            spellProjectile.gameObject.SetActive(false);

            combatVfx = new CombatVfxDirector(actorLayer);
            effectVfx = new CombatEffectVfxDirector(actorLayer);
            combatAudio = new CombatAudioDirector(overlay.transform, audioSettings);
            combatAudio.SetPlaybackSpeed(PlaybackSpeed);

            screenFlash = CreateImage(overlay.transform, "Impact Flash", Color.clear);
            Stretch(screenFlash.rectTransform);
            combatHud = new CombatHudView(safeAreaRoot, presentationStyle, activeLayout);
            playbackControls = new CombatPlaybackControlsView(
                safeAreaRoot,
                presentationStyle.playbackControls,
                () => SetPaused(!IsPaused),
                CyclePlaybackSpeed);
            playbackControls.Render(IsPaused, PlaybackSpeed);
            RefreshResponsiveLayout(true);
        }

        private void CyclePlaybackSpeed()
        {
            float[] speeds = presentationStyle.playbackControls.playbackSpeeds;
            if (speeds == null || speeds.Length == 0)
            {
                return;
            }

            int nextIndex = 0;
            for (int index = 0; index < speeds.Length; index++)
            {
                if (Mathf.Approximately(speeds[index], PlaybackSpeed))
                {
                    nextIndex = (index + 1) % speeds.Length;
                    break;
                }

                if (speeds[index] > PlaybackSpeed)
                {
                    nextIndex = index;
                    break;
                }
            }

            SetPlaybackSpeed(speeds[nextIndex]);
        }

        private void RefreshResponsiveLayout(bool force)
        {
            if (safeAreaRoot == null || presentationStyle == null)
            {
                return;
            }

            var screenSize = new Vector2Int(Screen.width, Screen.height);
            Rect safeArea = Screen.safeArea;
            if (!force && screenSize == lastScreenSize && safeArea == lastSafeArea)
            {
                return;
            }

            lastScreenSize = screenSize;
            lastSafeArea = safeArea;
            CombatLayoutProfile resolved = presentationStyle.responsiveLayout.Resolve(screenSize);
            if (force || !ReferenceEquals(activeLayout, resolved))
            {
                ApplyLayout(resolved);
            }

            Rect normalized = presentationStyle.responsiveLayout.NormalizedSafeArea(
                safeArea,
                screenSize);
            safeAreaRoot.anchorMin = normalized.min;
            safeAreaRoot.anchorMax = normalized.max;
            safeAreaRoot.offsetMin = Vector2.zero;
            safeAreaRoot.offsetMax = Vector2.zero;
        }

        private void ApplyLayout(CombatLayoutProfile layout)
        {
            if (layout == null)
            {
                return;
            }

            activeLayout = layout;
            canvasScaler.referenceResolution = layout.referenceResolution;
            canvasScaler.matchWidthOrHeight = layout.screenMatch;
            ApplyAnchors(horizonRect, layout.horizonAnchorMin, layout.horizonAnchorMax);
            ApplyAnchors(floorRect, layout.floorAnchorMin, layout.floorAnchorMax);
            ApplyAnchors(headline.rectTransform, layout.headlineAnchorMin, layout.headlineAnchorMax);
            ApplyAnchors(actionText.rectTransform, layout.actionAnchorMin, layout.actionAnchorMax);
            ApplyAnchors(outcomeText.rectTransform, layout.outcomeAnchorMin, layout.outcomeAnchorMax);
            ApplyAnchors(cameraStage, layout.cameraStageAnchorMin, layout.cameraStageAnchorMax);
            enemyActor.SetHomePosition(layout.enemyHome);
            playerActor.SetHomePosition(layout.playerHome);
            enemyStatusAnchor.anchoredPosition = layout.statusAnchorOffset;
            playerStatusAnchor.anchoredPosition = layout.statusAnchorOffset;
            ApplyPointAnchor(enemyLabel, layout.enemyLabelAnchor, layout.actorLabelSize);
            ApplyPointAnchor(playerLabel, layout.playerLabelAnchor, layout.actorLabelSize);
            combatHud.ApplyLayout(layout);
        }

        private static void ApplyAnchors(
            RectTransform rect,
            Vector2 anchorMin,
            Vector2 anchorMax)
        {
            rect.anchorMin = anchorMin;
            rect.anchorMax = anchorMax;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
        }

        private static void ApplyPointAnchor(RectTransform rect, Vector2 anchor, Vector2 size)
        {
            rect.anchorMin = anchor;
            rect.anchorMax = anchor;
            rect.sizeDelta = size;
            rect.anchoredPosition = Vector2.zero;
        }

        private static void BuildDistantArena(Transform parent)
        {
            Image moon = CreateImage(parent, "Arena Moon", new Color(0.29f, 0.34f, 0.56f, 0.22f));
            moon.sprite = RuntimeSpriteCatalog.Circle;
            moon.rectTransform.anchorMin = new Vector2(0.5f, 0.64f);
            moon.rectTransform.anchorMax = new Vector2(0.5f, 0.64f);
            moon.rectTransform.sizeDelta = new Vector2(260f, 260f);

            float[] heights = { 160f, 245f, 190f, 305f, 210f, 275f, 175f, 235f, 320f, 205f, 255f };
            for (int index = 0; index < heights.Length; index++)
            {
                float normalized = index / (float)(heights.Length - 1);
                Image pillar = CreateImage(parent, "Distant Pillar " + (index + 1),
                    new Color(0.055f, 0.075f, 0.13f, 1f));
                pillar.rectTransform.anchorMin = new Vector2(normalized, 0.17f);
                pillar.rectTransform.anchorMax = new Vector2(normalized, 0.17f);
                pillar.rectTransform.pivot = new Vector2(0.5f, 0f);
                pillar.rectTransform.sizeDelta = new Vector2(92f, heights[index]);
                pillar.rectTransform.anchoredPosition = Vector2.zero;

                Image light = CreateImage(pillar.transform, "Pillar Light",
                    new Color(0.55f, 0.37f, 0.92f, index % 3 == 0 ? 0.34f : 0.12f));
                light.rectTransform.anchorMin = new Vector2(0.5f, 1f);
                light.rectTransform.anchorMax = new Vector2(0.5f, 1f);
                light.rectTransform.sizeDelta = new Vector2(10f, 10f);
                light.rectTransform.anchoredPosition = new Vector2(0f, -24f);
            }
        }

        private static void BuildFloorDepth(Transform parent)
        {
            for (int index = -4; index <= 4; index++)
            {
                Image ray = CreateImage(parent, "Floor Perspective " + index,
                    new Color(0.22f, 0.39f, 0.62f, 0.2f));
                ray.rectTransform.anchorMin = new Vector2(0.5f, 0f);
                ray.rectTransform.anchorMax = new Vector2(0.5f, 0f);
                ray.rectTransform.pivot = new Vector2(0.5f, 0f);
                ray.rectTransform.sizeDelta = new Vector2(3f, 470f);
                ray.rectTransform.anchoredPosition = new Vector2(index * 205f, -80f);
                ray.rectTransform.localRotation = Quaternion.Euler(0f, 0f, index * -8.5f);
            }

            for (int index = 0; index < 4; index++)
            {
                Image band = CreateImage(parent, "Floor Depth Band " + (index + 1),
                    new Color(0.24f, 0.38f, 0.59f, 0.17f));
                float height = 0.035f + index * index * 0.012f;
                band.rectTransform.anchorMin = new Vector2(0f, height);
                band.rectTransform.anchorMax = new Vector2(1f, height);
                band.rectTransform.sizeDelta = new Vector2(0f, 3f + index);
                band.rectTransform.anchoredPosition = Vector2.zero;
            }
        }

        private static RectTransform CreateActorLabel(
            Transform parent,
            Font font,
            string label,
            Vector2 anchor,
            Color color,
            int fontSize,
            Vector2 size)
        {
            Text text = CreateText(
                parent,
                font,
                label,
                fontSize,
                FontStyle.Bold,
                color,
                TextAnchor.MiddleCenter);
            text.rectTransform.anchorMin = anchor;
            text.rectTransform.anchorMax = anchor;
            text.rectTransform.sizeDelta = size;
            text.rectTransform.anchoredPosition = Vector2.zero;
            return text.rectTransform;
        }

        private static string CharacterLabel(CharacterId characterId)
        {
            return CharacterRoster.DisplayName(characterId).ToUpperInvariant();
        }

        private static Color SpellColor(CombatMotion motion, float alpha)
        {
            if (motion == CombatMotion.MagicVoidLance || motion == CombatMotion.MagicShadowLance)
            {
                return new Color(0.44f, 0.2f, 1f, alpha);
            }

            if (motion == CombatMotion.MagicFinisher)
            {
                return new Color(0.92f, 0.32f, 1f, alpha);
            }

            return new Color(0.68f, 0.42f, 1f, alpha);
        }

        private IEnumerator Animate(float duration, Action<float> update)
        {
            float elapsed = 0f;
            while (elapsed < duration)
            {
                if (!IsPaused)
                {
                    elapsed += Time.unscaledDeltaTime * PlaybackSpeed;
                }
                update(Mathf.Clamp01(elapsed / duration));
                yield return null;
            }

            update(1f);
        }

        private IEnumerator Wait(float duration)
        {
            float elapsed = 0f;
            while (elapsed < duration)
            {
                if (!IsPaused)
                {
                    elapsed += Time.unscaledDeltaTime * PlaybackSpeed;
                }
                yield return null;
            }
        }

        private static float EaseIn(float value)
        {
            return value * value;
        }

        private static float EaseOut(float value)
        {
            float inverse = 1f - value;
            return 1f - inverse * inverse;
        }

        private void SetCinematicTextVisible(bool visible)
        {
            headline.gameObject.SetActive(visible);
            actionText.gameObject.SetActive(visible);
            outcomeText.gameObject.SetActive(visible);
        }

        private static float EaseInOut(float value)
        {
            return value < 0.5f
                ? 2f * value * value
                : 1f - Mathf.Pow(-2f * value + 2f, 2f) * 0.5f;
        }

        private static Text CreateText(
            Transform parent,
            Font font,
            string content,
            int size,
            FontStyle style,
            Color color,
            TextAnchor alignment)
        {
            GameObject textObject = new GameObject("Text", typeof(RectTransform), typeof(Text));
            textObject.transform.SetParent(parent, false);
            Text text = textObject.GetComponent<Text>();
            text.font = font;
            text.text = content;
            text.fontSize = size;
            text.fontStyle = style;
            text.color = color;
            text.alignment = alignment;
            text.raycastTarget = false;
            return text;
        }

        private static Image CreateImage(Transform parent, string name, Color color)
        {
            GameObject imageObject = new GameObject(name, typeof(RectTransform), typeof(Image));
            imageObject.transform.SetParent(parent, false);
            Image image = imageObject.GetComponent<Image>();
            image.color = color;
            image.raycastTarget = false;
            return image;
        }

        private static RectTransform CreateRect(Transform parent, string name)
        {
            GameObject gameObject = new GameObject(name, typeof(RectTransform));
            gameObject.transform.SetParent(parent, false);
            return gameObject.GetComponent<RectTransform>();
        }

        private static void Stretch(RectTransform rect)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
        }

    }
}
