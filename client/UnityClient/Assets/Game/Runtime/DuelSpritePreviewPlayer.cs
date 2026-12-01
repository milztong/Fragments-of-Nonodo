using System;
using StickCardRoguelike.Domain;
using UnityEngine;
using UnityEngine.Rendering;

namespace StickCardRoguelike.UnityClient
{
    /// <summary>
    /// Frame-based duel player. The body of each fighter is always one complete Sprite;
    /// no body-part transforms, bones or runtime pose interpolation exist in this path.
    /// </summary>
    internal sealed class DuelSpritePreviewPlayer : MonoBehaviour
    {
        private static readonly Vector3 WorldOrigin = new Vector3(1000f, 1000f, 0f);
        private static readonly Color PlayerOneAccent = new Color(0.22f, 0.64f, 0.9f, 1f);
        private static readonly Color PlayerTwoAccent = new Color(0.6f, 0.34f, 0.86f, 1f);
        private DuelV2TimelineCompiler timelineCompiler;
        private readonly IDuelSpriteLibrary spriteLibrary = new DefaultDuelSpriteLibrary();
        private readonly DuelRootMotionProfileCatalog rootMotionProfiles =
            new DuelRootMotionProfileCatalog();
        private readonly DuelContactSpacingProfileCatalog contactSpacingProfiles =
            new DuelContactSpacingProfileCatalog();

        private Camera previewCamera;
        private RenderTexture previewTexture;
        private Transform arenaRoot;
        private DuelSpriteActor playerOne;
        private DuelSpriteActor playerTwo;
        private SpriteRenderer impactCore;
        private SpriteRenderer impactSlash;
        private SpriteRenderer phaseAura;
        private SpriteRenderer phaseEye;
        private SpriteRenderer phaseVeil;
        private SpriteRenderer phaseFlash;
        private DuelSpriteEffectVfx effectVfx;
        private DuelV2Timeline timeline;
        private DuelSpriteClip playerOneClip;
        private DuelSpriteClip playerTwoClip;
        private CharacterId playerOneCharacterId;
        private CharacterId playerTwoCharacterId;
        private WeaponVisualSpec playerOneWeapon;
        private WeaponVisualSpec playerTwoWeapon;
        private float elapsed;
        private float playbackEndTime;
        private float playbackSpeed = 1f;
        private int cueIndex;
        private int loadedCueIndex = -1;
        private float phaseTransitionEndTime = -1f;
        private EncounterPhaseTransition activePhaseTransition;

        public event Action Finished;

        public bool IsPlaying { get; private set; }
        public bool IsPaused { get; private set; }
        public float PlaybackSpeed => playbackSpeed;
        public RenderTexture PreviewTexture => previewTexture;

        private void Awake()
        {
            timelineCompiler = new DuelV2TimelineCompiler(
                cardAnimationRecipes: RuntimeCardAnimationRecipeCatalog.Current);
            BuildArena();
        }

        private void Update()
        {
            if (!IsPlaying || IsPaused || timeline == null)
            {
                return;
            }

            elapsed = Mathf.Min(
                playbackEndTime,
                elapsed + Time.unscaledDeltaTime * playbackSpeed);
            ApplyAt(elapsed);
            if (elapsed < playbackEndTime)
            {
                return;
            }

            IsPlaying = false;
            Finished?.Invoke();
        }

        private void OnDestroy()
        {
            if (previewCamera != null)
            {
                previewCamera.targetTexture = null;
            }

            if (previewTexture != null)
            {
                previewTexture.Release();
                Destroy(previewTexture);
            }
        }

        public void Play(
            CombatSequence sequence,
            CharacterId firstCharacterId,
            CharacterId secondCharacterId,
            EncounterPhaseTransition phaseTransition = null,
            EncounterPhaseTransition enemyPhase = null)
        {
            if (sequence == null)
            {
                throw new ArgumentNullException(nameof(sequence));
            }

            EnsureActors(firstCharacterId, secondCharacterId);
            timeline = timelineCompiler.Compile(sequence, phaseTransition, enemyPhase);
            playbackEndTime = effectVfx.ResolvePresentationEndTime(timeline.Cues);
            activePhaseTransition = phaseTransition ?? enemyPhase;
            phaseTransitionEndTime = phaseTransition == null && enemyPhase != null ? 0f : -1f;
            for (int index = 0; index < timeline.Cues.Count; index++)
            {
                if (timeline.Cues[index].Kind == DuelV2MotionKind.PhaseTransition)
                {
                    phaseTransitionEndTime = timeline.Cues[index].EndTime;
                    break;
                }
            }
            elapsed = 0f;
            cueIndex = 0;
            loadedCueIndex = -1;
            IsPlaying = timeline.Cues.Count > 0;
            IsPaused = false;
            SetVisible(true);
            ApplyAt(0f);
            if (!IsPlaying)
            {
                Finished?.Invoke();
            }
        }

        public void Stop()
        {
            IsPlaying = false;
            IsPaused = false;
            elapsed = 0f;
            playbackEndTime = 0f;
            cueIndex = 0;
            loadedCueIndex = -1;
            activePhaseTransition = null;
            phaseTransitionEndTime = -1f;
            HideImpact();
            HidePhaseTransition();
            effectVfx?.Reset();
        }

        public void SetPlaybackSpeed(float speed)
        {
            playbackSpeed = Mathf.Max(0.05f, speed);
        }

        public void SetPaused(bool paused)
        {
            IsPaused = IsPlaying && paused;
        }

        public void ConfigureWeapons(
            WeaponVisualSpec firstWeapon,
            WeaponVisualSpec secondWeapon)
        {
            playerOneWeapon = firstWeapon;
            playerTwoWeapon = secondWeapon;
            ApplyConfiguredWeapons();
        }

        public void SetVisible(bool visible)
        {
            if (arenaRoot != null)
            {
                arenaRoot.gameObject.SetActive(visible);
            }

            if (previewCamera != null)
            {
                previewCamera.enabled = visible && previewTexture != null;
            }
        }

        private void BuildArena()
        {
            bool canRender = SystemInfo.graphicsDeviceType != GraphicsDeviceType.Null;
            if (canRender)
            {
                previewTexture = new RenderTexture(1536, 720, 16, RenderTextureFormat.ARGB32)
                {
                    name = "Duel Sprite Preview Texture",
                    antiAliasing = 4,
                    filterMode = FilterMode.Bilinear,
                    useMipMap = false
                };
                previewTexture.Create();
            }

            var cameraObject = new GameObject("Duel Sprite Preview Camera", typeof(Camera));
            cameraObject.transform.SetParent(transform, false);
            previewCamera = cameraObject.GetComponent<Camera>();
            previewCamera.orthographic = true;
            previewCamera.orthographicSize = 3.3f;
            previewCamera.clearFlags = CameraClearFlags.SolidColor;
            previewCamera.backgroundColor = new Color(0.075f, 0.085f, 0.115f, 1f);
            previewCamera.nearClipPlane = 0.1f;
            previewCamera.farClipPlane = 30f;
            previewCamera.targetTexture = previewTexture;
            previewCamera.enabled = canRender;
            previewCamera.transform.position = WorldOrigin + new Vector3(0f, 1.55f, -10f);

            arenaRoot = new GameObject("Duel Sprite World Arena").transform;
            arenaRoot.SetParent(transform, false);
            BuildArenaDecoration();
            BuildImpactVisuals();
            BuildPhaseVisuals();
            effectVfx = new DuelSpriteEffectVfx(arenaRoot);
        }

        private void BuildArenaDecoration()
        {
            SpriteRenderer ground = CreateSprite(
                "Duel Ground",
                RuntimeSpriteCatalog.TaperedCapsule,
                new Color(0.22f, 0.27f, 0.36f, 1f),
                -4);
            ground.transform.position = WorldOrigin + new Vector3(0f, -0.08f, 0f);
            ground.transform.localScale = new Vector3(18f, 0.08f, 1f);

            SpriteRenderer backGlow = CreateSprite(
                "Duel Back Glow",
                RuntimeSpriteCatalog.Circle,
                new Color(0.12f, 0.18f, 0.28f, 0.48f),
                -6);
            backGlow.transform.position = WorldOrigin + new Vector3(0f, 1.8f, 0f);
            backGlow.transform.localScale = new Vector3(9.5f, 5f, 1f);

            for (int index = -3; index <= 3; index++)
            {
                SpriteRenderer marker = CreateSprite(
                    "Arena Depth Marker " + index,
                    RuntimeSpriteCatalog.TaperedCapsule,
                    new Color(0.19f, 0.23f, 0.31f, 0.7f),
                    -5);
                marker.transform.position = WorldOrigin + new Vector3(index * 1.7f, 0.28f, 0f);
                marker.transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
                marker.transform.localScale = new Vector3(0.08f, 0.62f, 1f);
            }
        }

        private void BuildImpactVisuals()
        {
            impactCore = CreateSprite(
                "Duel Impact Core",
                RuntimeSpriteCatalog.Circle,
                new Color(1f, 0.88f, 0.4f, 0.95f),
                20);
            impactSlash = CreateSprite(
                "Duel Impact Slash",
                RuntimeSpriteCatalog.TaperedCapsule,
                new Color(0.88f, 0.96f, 1f, 0.94f),
                19);
            impactSlash.transform.localRotation = Quaternion.Euler(0f, 0f, 58f);
            HideImpact();
        }

        private void BuildPhaseVisuals()
        {
            phaseAura = CreateSprite(
                "Duel Phase Aura",
                RuntimeSpriteCatalog.Circle,
                Color.clear,
                2);
            phaseEye = CreateSprite(
                "Duel Phase Eye",
                RuntimeSpriteCatalog.Circle,
                Color.clear,
                18);
            phaseVeil = CreateSprite(
                "Duel Phase Veil",
                RuntimeSpriteCatalog.Circle,
                Color.clear,
                8);
            phaseFlash = CreateSprite(
                "Duel Phase Flash",
                RuntimeSpriteCatalog.Circle,
                Color.clear,
                24);
            HidePhaseTransition();
        }

        private void EnsureActors(CharacterId firstCharacterId, CharacterId secondCharacterId)
        {
            if (playerOne != null && playerTwo != null &&
                playerOneCharacterId == firstCharacterId && playerTwoCharacterId == secondCharacterId)
            {
                return;
            }

            if (playerOne != null)
            {
                Destroy(playerOne.Root.gameObject);
            }

            if (playerTwo != null)
            {
                Destroy(playerTwo.Root.gameObject);
            }

            playerOneCharacterId = firstCharacterId;
            playerTwoCharacterId = secondCharacterId;
            playerOne = new DuelSpriteActor(
                arenaRoot,
                "Duel Sprite Player One",
                firstCharacterId,
                false,
                PlayerOneAccent,
                WorldOrigin);
            playerTwo = new DuelSpriteActor(
                arenaRoot,
                "Duel Sprite Player Two",
                secondCharacterId,
                true,
                PlayerTwoAccent,
                WorldOrigin);
            ApplyConfiguredWeapons();
        }

        private void ApplyConfiguredWeapons()
        {
            if (playerOne != null)
            {
                playerOne.EquipWeapon(
                    playerOneWeapon ?? WeaponVisualCatalog.ForCharacter(playerOneCharacterId));
            }

            if (playerTwo != null)
            {
                playerTwo.EquipWeapon(
                    playerTwoWeapon ?? WeaponVisualCatalog.ForCharacter(playerTwoCharacterId));
            }
        }

        private void ApplyAt(float time)
        {
            if (timeline == null || timeline.Cues.Count == 0 || playerOne == null || playerTwo == null)
            {
                return;
            }

            while (cueIndex < timeline.Cues.Count - 1 && time > timeline.Cues[cueIndex].EndTime)
            {
                cueIndex++;
            }

            DuelV2Cue cue = timeline.Cues[cueIndex];
            if (loadedCueIndex != cueIndex)
            {
                playerOneClip = spriteLibrary.Resolve(
                    playerOneCharacterId,
                    PlayerOneAccent,
                    cue,
                    PlayerId.PlayerOne);
                playerTwoClip = spriteLibrary.Resolve(
                    playerTwoCharacterId,
                    PlayerTwoAccent,
                    cue,
                    PlayerId.PlayerTwo);
                loadedCueIndex = cueIndex;
            }

            float progress = cue.Duration <= 0f
                ? 1f
                : Mathf.Clamp01((time - cue.StartTime) / cue.Duration);
            float playerOneProgress = rootMotionProfiles.Sample(
                cue,
                PlayerId.PlayerOne,
                progress);
            float playerTwoProgress = rootMotionProfiles.Sample(
                cue,
                PlayerId.PlayerTwo,
                progress);
            float playerOneX = Mathf.LerpUnclamped(
                cue.PlayerOneStartX,
                cue.PlayerOneEndX,
                playerOneProgress);
            float playerTwoX = Mathf.LerpUnclamped(
                cue.PlayerTwoStartX,
                cue.PlayerTwoEndX,
                playerTwoProgress);
            contactSpacingProfiles.Apply(
                cue,
                progress,
                ref playerOneX,
                ref playerTwoX);
            DuelSpriteFrame playerOneFrame = playerOneClip.Sample(progress);
            DuelSpriteFrame playerTwoFrame = playerTwoClip.Sample(progress);
            playerOne.Apply(playerOneX, playerOneFrame);
            playerTwo.Apply(playerTwoX, playerTwoFrame);

            float contactIntensity = ResolveContactIntensity(cue, progress);
            float midpoint = (playerOneX + playerTwoX) * 0.5f;
            float shakeX = Mathf.Sin(time * 95f) * contactIntensity * 0.045f;
            float shakeY = Mathf.Cos(time * 83f) * contactIntensity * 0.028f;
            previewCamera.orthographicSize = 3.3f;
            previewCamera.transform.position = WorldOrigin +
                new Vector3(midpoint + shakeX, 1.55f + shakeY, -10f);
            ApplyImpact(contactIntensity, cue, midpoint);
            effectVfx.Apply(
                timeline.Cues,
                cueIndex,
                time,
                playerOne,
                playerTwo);
            if (cue.Kind == DuelV2MotionKind.PhaseTransition &&
                cue.SourcePhaseTransition != null)
            {
                ApplyPhaseTransition(cue, progress, midpoint);
            }
            else if (activePhaseTransition != null &&
                phaseTransitionEndTime >= 0f &&
                time >= phaseTransitionEndTime)
            {
                if (cue.MotionId.StartsWith("duel.boss.", StringComparison.Ordinal))
                {
                    ApplyBossSignaturePhase(
                        activePhaseTransition.Profile,
                        cue,
                        progress,
                        midpoint);
                }
                else
                {
                    ApplyPersistentPhase(activePhaseTransition.Profile, playerTwo);
                }
            }
            else
            {
                HidePhaseTransition();
            }
        }

        private void ApplyPhaseTransition(
            DuelV2Cue cue,
            float progress,
            float midpoint)
        {
            PhaseTransitionProfile profile = cue.SourcePhaseTransition.Profile;
            float totalDuration = profile.FocusDuration +
                profile.SurgeDuration +
                profile.RevealDuration;
            float focusEnd = profile.FocusDuration / totalDuration;
            float surgeEnd = (profile.FocusDuration + profile.SurgeDuration) /
                totalDuration;
            float auraIntensity;
            float eyeIntensity;
            float veilIntensity;
            float flashIntensity = 0f;
            float cameraZoom;
            float cameraShake = 0f;

            if (progress < focusEnd)
            {
                float phase = Mathf.InverseLerp(0f, focusEnd, progress);
                float eased = SmoothStep(phase);
                auraIntensity = Mathf.Lerp(0f, 0.38f, eased);
                eyeIntensity = Mathf.Lerp(0.15f, 0.42f, eased);
                veilIntensity = eased;
                cameraZoom = Mathf.Lerp(1f, profile.FocusZoom, eased);
            }
            else if (progress < surgeEnd)
            {
                float phase = Mathf.InverseLerp(focusEnd, surgeEnd, progress);
                float pulse = Mathf.Abs(Mathf.Sin(
                    phase * Mathf.PI * profile.EyePulseCount));
                auraIntensity = Mathf.Clamp01(0.42f + pulse * 0.58f);
                eyeIntensity = Mathf.Clamp01(0.5f + pulse * 0.5f);
                veilIntensity = Mathf.Lerp(1f, 0.55f, phase);
                flashIntensity = pulse * 0.28f;
                cameraZoom = profile.FocusZoom;
                cameraShake = pulse * (1f - phase * 0.45f) * 0.085f;
            }
            else
            {
                float phase = Mathf.InverseLerp(surgeEnd, 1f, progress);
                float eased = SmoothStep(phase);
                auraIntensity = Mathf.Lerp(
                    0.82f,
                    profile.PersistentAuraIntensity,
                    eased);
                eyeIntensity = Mathf.Lerp(
                    1f,
                    profile.PersistentEyeIntensity,
                    eased);
                veilIntensity = Mathf.Lerp(0.55f, 0f, eased);
                cameraZoom = Mathf.Lerp(profile.FocusZoom, 1f, eased);
            }

            DuelSpriteActor phaseActor = cue.Attacker == PlayerId.PlayerOne
                ? playerOne
                : playerTwo;
            ApplyPhaseVisuals(
                phaseActor,
                profile,
                auraIntensity,
                eyeIntensity,
                veilIntensity,
                flashIntensity,
                midpoint);
            previewCamera.orthographicSize = 3.3f / cameraZoom;
            if (cameraShake > 0f)
            {
                Vector3 cameraPosition = previewCamera.transform.position;
                cameraPosition.x += Mathf.Sin(progress * Mathf.PI * 14f) * cameraShake;
                cameraPosition.y -= cameraShake * 0.42f;
                previewCamera.transform.position = cameraPosition;
            }
        }

        private void ApplyPersistentPhase(
            PhaseTransitionProfile profile,
            DuelSpriteActor phaseActor)
        {
            ApplyPhaseVisuals(
                phaseActor,
                profile,
                profile.PersistentAuraIntensity,
                profile.PersistentEyeIntensity,
                0f,
                0f,
                0f);
        }

        private void ApplyBossSignaturePhase(
            PhaseTransitionProfile profile,
            DuelV2Cue cue,
            float progress,
            float midpoint)
        {
            float contact = ResolveContactIntensity(cue, progress);
            float rhythm = Mathf.Sin(progress * Mathf.PI);
            float aura = Mathf.Clamp01(
                profile.PersistentAuraIntensity + rhythm * 0.18f + contact * 0.3f);
            float eye = Mathf.Clamp01(
                profile.PersistentEyeIntensity + contact * 0.55f);
            float veil = cue.MotionId == "duel.boss.world-eclipse"
                ? rhythm * 0.48f
                : 0f;
            float flash = cue.MotionId == "duel.boss.world-eclipse"
                ? contact * 0.42f
                : contact * 0.14f;

            ApplyPhaseVisuals(
                playerTwo,
                profile,
                aura,
                eye,
                veil,
                flash,
                midpoint);

            if (cue.MotionId == "duel.boss.world-eclipse")
            {
                previewCamera.orthographicSize = 3.3f / Mathf.Lerp(1f, 1.1f, rhythm);
            }
        }

        private void ApplyPhaseVisuals(
            DuelSpriteActor phaseActor,
            PhaseTransitionProfile profile,
            float auraIntensity,
            float eyeIntensity,
            float veilIntensity,
            float flashIntensity,
            float midpoint)
        {
            Color auraColor = profile.AccentColor;
            auraColor.a = auraIntensity * 0.42f;
            SetPhaseVisual(
                phaseAura,
                auraColor,
                phaseActor.WorldPoint(new Vector2(0f, 1.65f)),
                new Vector3(
                    Mathf.Lerp(1.8f, 3.8f, auraIntensity),
                    Mathf.Lerp(2.8f, 5.2f, auraIntensity),
                    1f));

            Color eyeColor = profile.AccentColor;
            eyeColor.a = eyeIntensity;
            SetPhaseVisual(
                phaseEye,
                eyeColor,
                phaseActor.WorldPoint(new Vector2(0.23f, 2.64f)),
                Vector3.one * Mathf.Lerp(0.08f, 0.24f, eyeIntensity));

            Color veilColor = profile.VeilColor;
            veilColor.a *= veilIntensity;
            SetPhaseVisual(
                phaseVeil,
                veilColor,
                WorldOrigin + new Vector3(midpoint, 1.7f, 0f),
                new Vector3(15f, 7.4f, 1f));

            Color flashColor = profile.AccentColor;
            flashColor.a = flashIntensity;
            SetPhaseVisual(
                phaseFlash,
                flashColor,
                WorldOrigin + new Vector3(midpoint, 1.7f, 0f),
                new Vector3(15f, 7.4f, 1f));
        }

        private static void SetPhaseVisual(
            SpriteRenderer renderer,
            Color color,
            Vector3 position,
            Vector3 scale)
        {
            bool visible = color.a > 0.001f;
            renderer.gameObject.SetActive(visible);
            if (!visible)
            {
                return;
            }

            renderer.color = color;
            renderer.transform.position = position;
            renderer.transform.localScale = scale;
        }

        private static float SmoothStep(float value)
        {
            return value * value * (3f - 2f * value);
        }

        private static float ResolveContactIntensity(DuelV2Cue cue, float progress)
        {
            float intensity = 0f;
            for (int index = 0; index < cue.Contacts.Count; index++)
            {
                float distance = Mathf.Abs(progress - cue.Contacts[index].NormalizedTime);
                float pulse = Mathf.Clamp01(1f - distance / 0.085f);
                intensity = Mathf.Max(intensity, pulse * pulse * (3f - 2f * pulse));
            }

            return intensity;
        }

        private void ApplyImpact(float intensity, DuelV2Cue cue, float midpoint)
        {
            if (intensity <= 0.001f)
            {
                HideImpact();
                return;
            }

            Vector3 contactPosition = cue.Defender == PlayerId.PlayerOne
                ? playerOne.ContactPoint
                : cue.Defender == PlayerId.PlayerTwo
                    ? playerTwo.ContactPoint
                    : WorldOrigin + new Vector3(midpoint, 2.05f, 0f);
            contactPosition.z = WorldOrigin.z - 0.1f;
            impactCore.gameObject.SetActive(true);
            impactSlash.gameObject.SetActive(true);
            impactCore.transform.position = contactPosition;
            impactSlash.transform.position = contactPosition;
            impactCore.transform.localScale = Vector3.one * Mathf.Lerp(0.15f, 0.48f, intensity);
            impactSlash.transform.localScale = new Vector3(
                Mathf.Lerp(0.12f, 0.26f, intensity),
                Mathf.Lerp(0.45f, 1.65f, intensity),
                1f);
        }

        private void HideImpact()
        {
            if (impactCore != null)
            {
                impactCore.gameObject.SetActive(false);
            }

            if (impactSlash != null)
            {
                impactSlash.gameObject.SetActive(false);
            }
        }

        private void HidePhaseTransition()
        {
            SetActive(phaseAura, false);
            SetActive(phaseEye, false);
            SetActive(phaseVeil, false);
            SetActive(phaseFlash, false);
        }

        private static void SetActive(SpriteRenderer renderer, bool active)
        {
            if (renderer != null)
            {
                renderer.gameObject.SetActive(active);
            }
        }

        private SpriteRenderer CreateSprite(
            string name,
            Sprite sprite,
            Color color,
            int sortingOrder)
        {
            GameObject item = new GameObject(name, typeof(SpriteRenderer));
            item.transform.SetParent(arenaRoot, false);
            SpriteRenderer renderer = item.GetComponent<SpriteRenderer>();
            renderer.sprite = sprite;
            renderer.color = color;
            renderer.sortingOrder = sortingOrder;
            return renderer;
        }
    }
}
