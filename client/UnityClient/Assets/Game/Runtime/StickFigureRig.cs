using StickCardRoguelike.Content;
using StickCardRoguelike.Domain;
using UnityEngine;
using UnityEngine.UI;

namespace StickCardRoguelike.UnityClient
{
    /// <summary>
    /// High-contrast duel puppet inspired by classic stick-fighter animation. The transform
    /// hierarchy remains available to the animation system, but the rendered body is one closed
    /// black silhouette: joints are overlap masks, never visible rig controls.
    /// </summary>
    internal sealed class StickFigureRig : ICombatActorRig
    {
        private readonly RectTransform root;
        private readonly RectTransform torso;
        private readonly RectTransform weaponArm;
        private readonly RectTransform weaponForearm;
        private readonly RectTransform guardArm;
        private readonly RectTransform guardForearm;
        private readonly RectTransform frontLeg;
        private readonly RectTransform frontShin;
        private readonly RectTransform backLeg;
        private readonly RectTransform backShin;
        private readonly RectTransform weaponSocket;
        private readonly WeaponVisualRenderer weaponRenderer;
        private readonly Image eyeGlow;
        private readonly Image contactGlow;
        private readonly Image phaseAura;
        private Vector2 homePosition;
        private readonly float facingDirection;
        private Vector2 stancePosition;
        private Color persistentPhaseColor;
        private float persistentAuraIntensity;
        private float persistentEyeIntensity;
        private CombatPoseFamily poseFamily;

        public StickFigureRig(
            Transform parent,
            string name,
            CharacterId characterId,
            Vector2 position,
            bool facesRight,
            Color color,
            WeaponVisualSpec weaponVisual = null,
            StickFigureStyle visualStyle = null)
        {
            StickFigureStyle resolvedStyle = visualStyle ?? new StickFigureStyle();
            StickFigureSilhouette silhouette = resolvedStyle.Resolve(characterId);
            Color accent = color;
            accent.a *= resolvedStyle.accentAlpha;
            Color ink = resolvedStyle.ink;
            float identityRing = Mathf.Clamp(
                resolvedStyle.identityRingThickness,
                1f,
                8f);

            facingDirection = facesRight ? 1f : -1f;
            homePosition = position;
            stancePosition = position;

            root = CreateRect(parent, name);
            root.anchorMin = new Vector2(0.5f, 0.5f);
            root.anchorMax = new Vector2(0.5f, 0.5f);
            root.pivot = new Vector2(0.5f, 0f);
            root.sizeDelta = silhouette.rootSize;
            root.anchoredPosition = position;
            root.localScale = new Vector3(facingDirection, 1f, 1f);

            phaseAura = CreateImage(root, "Phase Aura", Color.clear);
            phaseAura.sprite = RuntimeSpriteCatalog.Circle;
            AnchorToRootBottom(phaseAura.rectTransform);
            phaseAura.rectTransform.sizeDelta = silhouette.rootSize + new Vector2(20f, 15f);
            phaseAura.rectTransform.anchoredPosition = new Vector2(
                0f,
                silhouette.rootSize.y * 0.5f);

            torso = CreateBone(
                root,
                "Torso",
                ink,
                silhouette.torsoSize,
                silhouette.torsoPosition);
            torso.pivot = new Vector2(0.5f, 0.5f);

            Image identityHalo = CreateImage(root, "Identity Halo", accent);
            identityHalo.sprite = RuntimeSpriteCatalog.Circle;
            AnchorToRootBottom(identityHalo.rectTransform);
            identityHalo.rectTransform.sizeDelta = silhouette.headSize +
                Vector2.one * identityRing * 2f;
            identityHalo.rectTransform.anchoredPosition = silhouette.headPosition;

            Image head = CreateImage(
                root,
                "Head",
                ink);
            head.sprite = RuntimeSpriteCatalog.Circle;
            AnchorToRootBottom(head.rectTransform);
            head.rectTransform.sizeDelta = silhouette.headSize;
            head.rectTransform.anchoredPosition = silhouette.headPosition;

            eyeGlow = CreateImage(head.transform, "Counter Eye", new Color(1f, 0.9f, 0.2f, 0f));
            eyeGlow.sprite = RuntimeSpriteCatalog.Circle;
            eyeGlow.rectTransform.anchorMin = new Vector2(0.63f, 0.52f);
            eyeGlow.rectTransform.anchorMax = new Vector2(0.63f, 0.52f);
            eyeGlow.rectTransform.sizeDelta = new Vector2(20f, 12f);
            eyeGlow.rectTransform.anchoredPosition = Vector2.zero;

            weaponArm = CreateBone(
                root,
                "Weapon Upper Arm",
                ink,
                silhouette.upperArmSize,
                new Vector2(silhouette.shoulderSpread, silhouette.shoulderHeight));
            weaponForearm = CreateBone(
                weaponArm,
                "Weapon Forearm",
                ink,
                silhouette.forearmSize,
                new Vector2(0f, resolvedStyle.jointOverlap));
            guardArm = CreateBone(
                root,
                "Guard Upper Arm",
                ink,
                silhouette.upperArmSize,
                new Vector2(-silhouette.shoulderSpread, silhouette.shoulderHeight));
            guardForearm = CreateBone(
                guardArm,
                "Guard Forearm",
                ink,
                silhouette.forearmSize,
                new Vector2(0f, resolvedStyle.jointOverlap));

            CreateMerge(weaponArm, "Weapon Elbow Merge", ink, silhouette.jointSize);
            CreateMerge(guardArm, "Guard Elbow Merge", ink, silhouette.jointSize);

            weaponSocket = CreateRect(weaponForearm, "Weapon Socket");
            weaponSocket.anchorMin = new Vector2(0.5f, 0f);
            weaponSocket.anchorMax = new Vector2(0.5f, 0f);
            weaponSocket.pivot = new Vector2(0.5f, 0.5f);
            weaponSocket.sizeDelta = new Vector2(12f, 12f);
            weaponSocket.anchoredPosition = Vector2.zero;

            WeaponVisualSpec equippedWeapon = weaponVisual ?? WeaponVisualCatalog.ForCharacter(characterId);
            weaponRenderer = new WeaponVisualRenderer(weaponSocket, equippedWeapon);
            poseFamily = CombatPoseProfileCatalog.FamilyFor(equippedWeapon.AnimationProfileId);

            frontLeg = CreateBone(
                root,
                "Front Thigh",
                ink,
                silhouette.thighSize,
                new Vector2(silhouette.hipSpread, silhouette.hipHeight));
            frontShin = CreateBone(
                frontLeg,
                "Front Shin",
                ink,
                silhouette.shinSize,
                new Vector2(0f, resolvedStyle.jointOverlap));
            backLeg = CreateBone(
                root,
                "Back Thigh",
                ink,
                silhouette.thighSize,
                new Vector2(-silhouette.hipSpread, silhouette.hipHeight));
            backShin = CreateBone(
                backLeg,
                "Back Shin",
                ink,
                silhouette.shinSize,
                new Vector2(0f, resolvedStyle.jointOverlap));

            CreateMerge(frontLeg, "Front Knee Merge", ink, silhouette.jointSize);
            CreateMerge(backLeg, "Back Knee Merge", ink, silhouette.jointSize);
            CreateFoot(frontShin, "Front Foot", ink, silhouette.footSize);
            CreateFoot(backShin, "Back Foot", ink, silhouette.footSize);

            contactGlow = CreateImage(root, "Contact Glow", new Color(1f, 0.78f, 0.22f, 0f));
            contactGlow.sprite = RuntimeSpriteCatalog.Circle;
            AnchorToRootBottom(contactGlow.rectTransform);
            contactGlow.rectTransform.sizeDelta = new Vector2(92f, 92f);
            contactGlow.rectTransform.anchoredPosition = new Vector2(125f, 205f);

            ResetPose();
        }

        public Vector2 HomePosition => homePosition;
        public Vector2 StagePosition => stancePosition;
        public float FacingDirection => facingDirection;
        public string EquippedWeaponId => weaponRenderer.EquippedWeaponId;
        public WeaponClassId EquippedWeaponClassId => weaponRenderer.EquippedWeaponClassId;
        public void EquipWeapon(WeaponVisualSpec weaponVisual)
        {
            weaponRenderer.Equip(weaponVisual);
            poseFamily = CombatPoseProfileCatalog.FamilyFor(weaponVisual.AnimationProfileId);
        }

        public RectTransform CreateUprightAttachment(string name, Vector2 localPosition)
        {
            RectTransform attachment = CreateRect(root, name);
            attachment.anchorMin = new Vector2(0.5f, 0f);
            attachment.anchorMax = new Vector2(0.5f, 0f);
            attachment.sizeDelta = new Vector2(276f, 44f);
            attachment.anchoredPosition = localPosition;
            attachment.localScale = new Vector3(facingDirection, 1f, 1f);
            return attachment;
        }

        public void SetHomePosition(Vector2 position)
        {
            Vector2 displacement = stancePosition - homePosition;
            homePosition = position;
            stancePosition = position + displacement;
            ResetPose();
        }

        public void ResetToHome()
        {
            stancePosition = homePosition;
            ResetPose();
        }

        public void CommitForwardMovement(float distance)
        {
            stancePosition += new Vector2(facingDirection * distance, 0f);
            ResetPose();
        }

        public void CommitWorldMovement(float horizontalDistance)
        {
            stancePosition += new Vector2(horizontalDistance, 0f);
            ResetPose();
        }

        public void SetWorldOffset(float horizontalDistance)
        {
            float verticalOffset = root.anchoredPosition.y - stancePosition.y;
            root.anchoredPosition = stancePosition +
                new Vector2(horizontalDistance, verticalOffset);
        }

        public void ResetPose()
        {
            root.anchoredPosition = stancePosition;
            root.localRotation = Quaternion.identity;
            torso.localRotation = Quaternion.identity;
            weaponArm.localRotation = Quaternion.Euler(0f, 0f, -32f);
            weaponForearm.localRotation = Quaternion.Euler(0f, 0f, -38f);
            guardArm.localRotation = Quaternion.Euler(0f, 0f, 32f);
            guardForearm.localRotation = Quaternion.Euler(0f, 0f, 42f);
            frontLeg.localRotation = Quaternion.Euler(0f, 0f, -13f);
            frontShin.localRotation = Quaternion.Euler(0f, 0f, 8f);
            backLeg.localRotation = Quaternion.Euler(0f, 0f, 16f);
            backShin.localRotation = Quaternion.Euler(0f, 0f, -7f);
            weaponSocket.localRotation = Quaternion.Euler(0f, 0f, -18f);
            RestorePhaseAppearance();
            SetContactGlow(0f);
            SetWeaponTrail(0f);
        }

        public void SetIdle(float phase)
        {
            float breath = Mathf.Sin(phase * Mathf.PI * 2f) * 3f;
            root.anchoredPosition = stancePosition + new Vector2(0f, breath);
            torso.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(phase * Mathf.PI * 2f) * 1.5f);
        }

        public void SetAdvance(float progress, float distance, CombatPoseProfile pose)
        {
            if (pose == null)
            {
                throw new System.ArgumentNullException(nameof(pose));
            }

            float verticalOffset = Mathf.Sin(progress * Mathf.PI) * pose.AdvanceArcHeight;
            root.anchoredPosition = stancePosition +
                new Vector2(facingDirection * distance * progress, verticalOffset);

            frontLeg.localRotation = Quaternion.Euler(
                0f, 0f, Mathf.Lerp(-13f, pose.FrontLegTarget, progress));
            backLeg.localRotation = Quaternion.Euler(
                0f, 0f, Mathf.Lerp(16f, pose.BackLegTarget, progress));
            torso.localRotation = Quaternion.Euler(
                0f, 0f, Mathf.Lerp(0f, pose.TorsoTarget, progress));
        }

        public void SetAttackPose(float progress, CombatPoseProfile pose)
        {
            if (pose == null)
            {
                throw new System.ArgumentNullException(nameof(pose));
            }

            weaponArm.localRotation = Quaternion.Euler(
                0f, 0f, Mathf.Lerp(pose.WeaponArmStart, pose.WeaponArmEnd, progress));
            weaponForearm.localRotation = Quaternion.Euler(
                0f, 0f, Mathf.Lerp(
                    pose.WeaponForearmStart,
                    pose.WeaponForearmEnd,
                    progress));
            weaponSocket.localRotation = Quaternion.Euler(
                0f, 0f, Mathf.Lerp(pose.WeaponSocketStart, pose.WeaponSocketEnd, progress));
            guardArm.localRotation = Quaternion.Euler(
                0f, 0f, Mathf.Lerp(38f, pose.GuardArmEnd, progress));
            guardForearm.localRotation = Quaternion.Euler(
                0f, 0f, Mathf.Lerp(42f, pose.GuardForearmEnd, progress));
        }

        public void SetDefensePose(float progress, DefenseType type)
        {
            CombatDefensePoseProfile pose = CombatPoseProfileCatalog.ResolveDefense(
                poseFamily,
                type);
            if (pose.IsDodge)
            {
                root.anchoredPosition = stancePosition -
                    new Vector2(facingDirection * pose.DodgeDistance * progress, 0f);
                torso.localRotation = Quaternion.Euler(
                    0f, 0f, pose.DodgeTorsoAngle * progress);
                return;
            }

            weaponArm.localRotation = Quaternion.Euler(
                0f, 0f, Mathf.Lerp(-32f, pose.WeaponArmTarget, progress));
            weaponForearm.localRotation = Quaternion.Euler(
                0f, 0f, Mathf.Lerp(-38f, pose.WeaponForearmTarget, progress));
            guardArm.localRotation = Quaternion.Euler(
                0f, 0f, Mathf.Lerp(32f, pose.GuardArmTarget, progress));
        }

        public void SetDuelReaction(CombatDuelFrame frame, float strength)
        {
            float reaction = frame.DefenderReaction;
            float clampedStrength = Mathf.Clamp(strength, 0.5f, 1.6f);
            float direction = frame.ReactionDirection;
            float recoil = reaction * clampedStrength;

            root.anchoredPosition = stancePosition - new Vector2(
                facingDirection * recoil * (12f + frame.Swing.SwingIndex * 4f),
                -Mathf.Sin(frame.Swing.LocalProgress * Mathf.PI) * 3f);
            root.localRotation = Quaternion.Euler(
                0f,
                0f,
                direction * recoil * 7f);
            torso.localRotation = Quaternion.Euler(
                0f,
                0f,
                -direction * recoil * 9f);
            weaponArm.localRotation = Quaternion.Euler(
                0f,
                0f,
                Mathf.Lerp(-32f, 24f * direction, recoil));
            guardArm.localRotation = Quaternion.Euler(
                0f,
                0f,
                Mathf.Lerp(32f, -38f * direction, recoil));
        }

        public void SetHitReaction(float progress, float strength)
        {
            float wave = Mathf.Sin(progress * Mathf.PI);
            float clampedStrength = Mathf.Clamp(strength, 0.5f, 1.6f);
            root.anchoredPosition = stancePosition -
                new Vector2(facingDirection * 70f * clampedStrength * wave, 0f);
            root.localRotation = Quaternion.Euler(0f, 0f, 12f * clampedStrength * wave);
            weaponArm.localRotation = Quaternion.Euler(0f, 0f, Mathf.Lerp(-32f, 42f, wave));
            guardArm.localRotation = Quaternion.Euler(0f, 0f, Mathf.Lerp(32f, -48f, wave));
        }

        public void SetPhraseStaging(CombatPhraseRole role, float phase)
        {
            float breath = Mathf.Sin(phase * Mathf.PI * 2f) * 2f;
            switch (role)
            {
                case CombatPhraseRole.AerialFollowUp:
                    root.anchoredPosition = stancePosition + new Vector2(0f, 72f + breath);
                    root.localRotation = Quaternion.Euler(0f, 0f, -14f);
                    weaponArm.localRotation = Quaternion.Euler(0f, 0f, 28f);
                    guardArm.localRotation = Quaternion.Euler(0f, 0f, -22f);
                    break;
                case CombatPhraseRole.GroundFinisher:
                    root.anchoredPosition = stancePosition + new Vector2(0f, 12f);
                    root.localRotation = Quaternion.Euler(0f, 0f, -78f);
                    weaponArm.localRotation = Quaternion.Euler(0f, 0f, 44f);
                    guardArm.localRotation = Quaternion.Euler(0f, 0f, -52f);
                    break;
                default:
                    SetIdle(phase);
                    break;
            }
        }

        public void SetPhraseHitReaction(
            CombatPhraseRole role,
            float progress,
            float strength)
        {
            float clampedStrength = Mathf.Clamp(strength, 0.5f, 1.7f);
            float wave = Mathf.Sin(progress * Mathf.PI);
            switch (role)
            {
                case CombatPhraseRole.Launcher:
                    root.anchoredPosition = stancePosition + new Vector2(
                        -facingDirection * 46f * clampedStrength * progress,
                        Mathf.Lerp(0f, 72f, EaseOut(progress)));
                    root.localRotation = Quaternion.Euler(
                        0f,
                        0f,
                        Mathf.Lerp(0f, -14f, EaseOut(progress)));
                    weaponArm.localRotation = Quaternion.Euler(0f, 0f, Mathf.Lerp(-32f, 58f, progress));
                    guardArm.localRotation = Quaternion.Euler(0f, 0f, Mathf.Lerp(32f, -60f, progress));
                    break;
                case CombatPhraseRole.AerialFollowUp:
                    root.anchoredPosition = stancePosition + new Vector2(
                        -facingDirection * 58f * clampedStrength * progress,
                        Mathf.Lerp(72f, 14f, EaseIn(progress)) + wave * 16f);
                    root.localRotation = Quaternion.Euler(
                        0f,
                        0f,
                        Mathf.Lerp(-14f, -64f, EaseOut(progress)));
                    weaponArm.localRotation = Quaternion.Euler(0f, 0f, Mathf.Lerp(28f, 76f, progress));
                    guardArm.localRotation = Quaternion.Euler(0f, 0f, Mathf.Lerp(-22f, -72f, progress));
                    break;
                case CombatPhraseRole.GroundFinisher:
                    root.anchoredPosition = stancePosition + new Vector2(
                        -facingDirection * 34f * clampedStrength * wave,
                        12f + wave * 18f * clampedStrength);
                    root.localRotation = Quaternion.Euler(0f, 0f, -78f + wave * 8f);
                    weaponArm.localRotation = Quaternion.Euler(0f, 0f, Mathf.Lerp(44f, 88f, wave));
                    guardArm.localRotation = Quaternion.Euler(0f, 0f, Mathf.Lerp(-52f, -84f, wave));
                    break;
                default:
                    SetHitReaction(progress, strength);
                    break;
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

        public void SetCounterRecoil(float progress)
        {
            float wave = Mathf.Sin(progress * Mathf.PI);
            root.anchoredPosition = stancePosition - new Vector2(facingDirection * 45f * wave, 0f);
            root.localRotation = Quaternion.Euler(0f, 0f, 8f * wave);
        }

        public void SetEyeGlow(float intensity)
        {
            intensity = Mathf.Max(intensity, persistentEyeIntensity);
            Color color = eyeGlow.color;
            color.a = Mathf.Clamp01(intensity);
            eyeGlow.color = color;
            eyeGlow.rectTransform.localScale = Vector3.one * Mathf.Lerp(0.7f, 1.8f, intensity);
        }

        public void SetContactGlow(float intensity)
        {
            Color color = contactGlow.color;
            color.a = Mathf.Clamp01(intensity);
            contactGlow.color = color;
            contactGlow.rectTransform.localScale = Vector3.one * Mathf.Lerp(0.35f, 1.55f, intensity);
        }

        public void SetWeaponTrail(float intensity)
        {
            Image weaponTrail = weaponRenderer.Trail;
            Color color = weaponTrail.color;
            color.a = Mathf.Clamp01(intensity) * 0.42f;
            weaponTrail.color = color;
            weaponTrail.rectTransform.localScale = new Vector3(
                Mathf.Lerp(0.45f, 1.3f, intensity),
                Mathf.Lerp(0.85f, 1.15f, intensity),
                1f);
        }

        public void ConfigurePhaseAppearance(
            Color color,
            float auraIntensity,
            float eyeIntensity)
        {
            persistentPhaseColor = color;
            persistentAuraIntensity = Mathf.Clamp01(auraIntensity);
            persistentEyeIntensity = Mathf.Clamp01(eyeIntensity);
            RestorePhaseAppearance();
        }

        public void ClearPhaseAppearance()
        {
            persistentPhaseColor = Color.clear;
            persistentAuraIntensity = 0f;
            persistentEyeIntensity = 0f;
            RestorePhaseAppearance();
        }

        public void RestorePhaseAppearance()
        {
            SetEyeGlow(persistentEyeIntensity);
            SetPhaseAura(persistentPhaseColor, persistentAuraIntensity);
        }

        public void SetPhaseAura(Color color, float intensity)
        {
            float clamped = Mathf.Clamp01(intensity);
            color.a *= clamped * 0.52f;
            phaseAura.color = color;
            phaseAura.rectTransform.localScale = new Vector3(
                Mathf.Lerp(0.68f, 1.18f, clamped),
                Mathf.Lerp(0.82f, 1.12f, clamped),
                1f);
        }

        private static RectTransform CreateBone(
            Transform parent,
            string name,
            Color ink,
            Vector2 size,
            Vector2 position)
        {
            Image image = CreateImage(parent, name, ink);
            image.sprite = RuntimeSpriteCatalog.TaperedCapsule;
            RectTransform rect = image.rectTransform;
            rect.anchorMin = new Vector2(0.5f, 0f);
            rect.anchorMax = new Vector2(0.5f, 0f);
            rect.pivot = new Vector2(0.5f, 1f);
            rect.sizeDelta = size;
            rect.anchoredPosition = position;
            return rect;
        }

        private static void CreateMerge(
            RectTransform parent,
            string name,
            Color ink,
            float size)
        {
            CreateEndpoint(parent, name, ink, new Vector2(size, size), Vector2.zero);
        }

        private static void CreateFoot(
            RectTransform parent,
            string name,
            Color ink,
            Vector2 size)
        {
            CreateEndpoint(
                parent,
                name,
                ink,
                size,
                new Vector2(size.x * 0.22f, -2f));
        }

        private static void CreateEndpoint(
            RectTransform parent,
            string name,
            Color ink,
            Vector2 size,
            Vector2 position)
        {
            Image image = CreateImage(parent, name, ink);
            image.sprite = RuntimeSpriteCatalog.Circle;
            RectTransform rect = image.rectTransform;
            rect.anchorMin = new Vector2(0.5f, 0f);
            rect.anchorMax = new Vector2(0.5f, 0f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.sizeDelta = size;
            rect.anchoredPosition = position;
        }

        private static Image CreateImage(Transform parent, string name, Color color)
        {
            GameObject gameObject = new GameObject(name, typeof(RectTransform), typeof(Image));
            gameObject.transform.SetParent(parent, false);
            Image image = gameObject.GetComponent<Image>();
            image.color = color;
            image.raycastTarget = false;
            return image;
        }

        private static void AnchorToRootBottom(RectTransform rect)
        {
            rect.anchorMin = new Vector2(0.5f, 0f);
            rect.anchorMax = new Vector2(0.5f, 0f);
            rect.pivot = new Vector2(0.5f, 0.5f);
        }

        private static RectTransform CreateRect(Transform parent, string name)
        {
            GameObject gameObject = new GameObject(name, typeof(RectTransform));
            gameObject.transform.SetParent(parent, false);
            return gameObject.GetComponent<RectTransform>();
        }

    }
}
