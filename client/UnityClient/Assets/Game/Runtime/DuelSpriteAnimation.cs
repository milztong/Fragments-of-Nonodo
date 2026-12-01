using System;
using System.Collections.Generic;
using StickCardRoguelike.Content;
using StickCardRoguelike.Domain;
using UnityEngine;

namespace StickCardRoguelike.UnityClient
{
    internal readonly struct DuelSpriteFrame
    {
        public DuelSpriteFrame(
            Sprite body,
            Vector2 bodyOffset,
            Vector2 weaponSocket,
            float weaponAngle,
            bool weaponBehindBody,
            Vector2 contactAnchor,
            bool showExternalWeapon = true,
            float bodyScale = 1f,
            float groundOffset = 0f,
            bool nativeFacesRight = true)
        {
            Body = body != null ? body : throw new ArgumentNullException(nameof(body));
            BodyOffset = bodyOffset;
            WeaponSocket = weaponSocket;
            WeaponAngle = weaponAngle;
            WeaponBehindBody = weaponBehindBody;
            ContactAnchor = contactAnchor;
            ShowExternalWeapon = showExternalWeapon;
            BodyScale = bodyScale;
            GroundOffset = groundOffset;
            NativeFacesRight = nativeFacesRight;
        }

        public Sprite Body { get; }
        public Vector2 BodyOffset { get; }
        public Vector2 WeaponSocket { get; }
        public float WeaponAngle { get; }
        public bool WeaponBehindBody { get; }
        public Vector2 ContactAnchor { get; }
        public bool ShowExternalWeapon { get; }
        public float BodyScale { get; }
        public float GroundOffset { get; }
        public bool NativeFacesRight { get; }
    }

    internal sealed class DuelSpriteClip
    {
        public DuelSpriteClip(string id, IReadOnlyList<DuelSpriteFrame> frames)
            : this(id, frames, null)
        {
        }

        public DuelSpriteClip(
            string id,
            IReadOnlyList<DuelSpriteFrame> frames,
            IReadOnlyList<float> frameWeights)
        {
            if (string.IsNullOrWhiteSpace(id))
            {
                throw new ArgumentException("A sprite clip id is required.", nameof(id));
            }

            if (frames == null || frames.Count == 0)
            {
                throw new ArgumentException("A sprite clip requires at least one frame.", nameof(frames));
            }

            if (frameWeights != null && frameWeights.Count != frames.Count)
            {
                throw new ArgumentException(
                    "Frame weights must match the frame count.",
                    nameof(frameWeights));
            }

            var copiedFrames = new DuelSpriteFrame[frames.Count];
            var copiedWeights = new float[frames.Count];
            var copiedEndTimes = new float[frames.Count];
            float totalWeight = 0f;
            for (int index = 0; index < frames.Count; index++)
            {
                float weight = frameWeights == null ? 1f : frameWeights[index];
                if (weight <= 0f || float.IsNaN(weight) || float.IsInfinity(weight))
                {
                    throw new ArgumentOutOfRangeException(
                        nameof(frameWeights),
                        "Frame weights must be finite and greater than zero.");
                }

                copiedFrames[index] = frames[index];
                copiedWeights[index] = weight;
                totalWeight += weight;
            }

            float cumulativeWeight = 0f;
            for (int index = 0; index < copiedWeights.Length; index++)
            {
                cumulativeWeight += copiedWeights[index];
                copiedEndTimes[index] = cumulativeWeight / totalWeight;
            }

            Id = id;
            Frames = Array.AsReadOnly(copiedFrames);
            FrameWeights = Array.AsReadOnly(copiedWeights);
            frameEndTimes = copiedEndTimes;
        }

        private readonly float[] frameEndTimes;
        public string Id { get; }
        public IReadOnlyList<DuelSpriteFrame> Frames { get; }
        public IReadOnlyList<float> FrameWeights { get; }

        public DuelSpriteFrame Sample(float normalizedTime)
        {
            float progress = Mathf.Clamp01(normalizedTime);
            for (int index = 0; index < frameEndTimes.Length - 1; index++)
            {
                if (progress < frameEndTimes[index])
                {
                    return Frames[index];
                }
            }

            return Frames[Frames.Count - 1];
        }
    }

    internal interface IDuelSpriteLibrary
    {
        DuelSpriteClip Resolve(
            CharacterId characterId,
            Color accent,
            DuelV2Cue cue,
            PlayerId actor);
    }

    internal sealed class DefaultDuelSpriteLibrary : IDuelSpriteLibrary
    {
        private readonly DuelStickSpriteFactory spriteFactory = new DuelStickSpriteFactory();
        private readonly DuelSpriteSheetCatalog spriteSheets = new DuelSpriteSheetCatalog();
        private readonly DuelSpriteFrameProfileCatalog frameProfiles =
            new DuelSpriteFrameProfileCatalog();
        private readonly DuelSpriteMotionProfileCatalog motionProfiles =
            new DuelSpriteMotionProfileCatalog();
        private readonly FfbeCombatSpriteCatalog sourceSprites =
            new FfbeCombatSpriteCatalog();

        public DuelSpriteClip Resolve(
            CharacterId characterId,
            Color accent,
            DuelV2Cue cue,
            PlayerId actor)
        {
            if (cue == null)
            {
                throw new ArgumentNullException(nameof(cue));
            }

            if (cue.CardAnimationRecipe != null &&
                cue.CardAnimationRecipe.CharacterId == characterId &&
                cue.Attacker == actor &&
                sourceSprites.TryResolve(cue.CardAnimationRecipe, actor, out DuelSpriteClip sourceClip))
            {
                return sourceClip;
            }

            if (sourceSprites.TryResolveCharacter(characterId, cue, actor, out DuelSpriteClip characterClip))
            {
                return characterClip;
            }

            DuelSpritePoseSequence sequence = motionProfiles.TryResolve(
                cue,
                actor,
                characterId,
                out DuelSpritePoseSequence authored)
                ? authored
                : ResolveSequence(cue, actor, characterId);
            var frames = new DuelSpriteFrame[sequence.Poses.Count];
            for (int index = 0; index < sequence.Poses.Count; index++)
            {
                DuelSpritePoseId pose = sequence.Poses[index];
                DuelSpriteFrame fallback = spriteFactory.CreateFrame(
                    characterId,
                    accent,
                    pose);
                frames[index] = spriteSheets.TryResolve(
                    characterId,
                    pose,
                    out Sprite authoredBody)
                    ? frameProfiles.CreateFrame(
                        characterId,
                        pose,
                        authoredBody,
                        fallback)
                    : fallback;
            }

            return new DuelSpriteClip(
                cue.CardAnimationRecipe == null
                    ? cue.MotionId + "." + actor
                    : "card." + cue.CardAnimationRecipe.CardDefinitionId + "." + actor,
                frames,
                sequence.FrameWeights);
        }

        private static DuelSpritePoseSequence ResolveSequence(
            DuelV2Cue cue,
            PlayerId actor,
            CharacterId characterId)
        {
            if (cue.Kind == DuelV2MotionKind.Entrance)
            {
                return Sequence(
                    new[]
                    {
                        DuelSpritePoseId.AdvanceLead,
                        DuelSpritePoseId.AdvanceRear,
                        DuelSpritePoseId.AdvanceLead,
                        DuelSpritePoseId.Guard
                    },
                    new[] { 0.85f, 1f, 1f, 1.25f });
            }

            if (cue.Kind == DuelV2MotionKind.Settle || !cue.Attacker.HasValue)
            {
                DuelV2Pose pose = actor == PlayerId.PlayerOne
                    ? cue.PlayerOneExitPose
                    : cue.PlayerTwoExitPose;
                return Sequence(new[] { ResolvePose(pose) });
            }

            bool isAttacker = cue.Attacker.Value == actor;
            if (isAttacker &&
                cue.CardAnimationRecipe != null &&
                cue.CardAnimationRecipe.CharacterId == characterId)
            {
                return ResolveCardRecipe(cue.CardAnimationRecipe);
            }

            if (cue.MotionId.StartsWith("duel.light.triple", StringComparison.Ordinal))
            {
                if (isAttacker &&
                    CharacterRoster.GetRequired(characterId).PresentationFamily ==
                    CharacterPresentationFamily.Blade)
                {
                    return Sequence(
                        new[]
                        {
                            DuelSpritePoseId.LightRunIn,
                            DuelSpritePoseId.LightLowPlant,
                            DuelSpritePoseId.LightSpinBack,
                            DuelSpritePoseId.LightSpinBack,
                            DuelSpritePoseId.LightSweepHigh,
                            DuelSpritePoseId.LightCrossReady,
                            DuelSpritePoseId.LightSpinThrough,
                            DuelSpritePoseId.LightSweepHigh,
                            DuelSpritePoseId.LightCrossReady,
                            DuelSpritePoseId.LightSpinThrough,
                            DuelSpritePoseId.LightSweepWide,
                            DuelSpritePoseId.LightRunOut
                        },
                        LightTripleFrameWeights());
                }

                return isAttacker
                    ? Sequence(
                        new[]
                        {
                            DuelSpritePoseId.AdvanceLead,
                            DuelSpritePoseId.Windup,
                            DuelSpritePoseId.Windup,
                            DuelSpritePoseId.Windup,
                            DuelSpritePoseId.SlashHigh,
                            DuelSpritePoseId.AdvanceRear,
                            DuelSpritePoseId.AdvanceRear,
                            DuelSpritePoseId.SlashLow,
                            DuelSpritePoseId.Pressure,
                            DuelSpritePoseId.AdvanceLead,
                            DuelSpritePoseId.SlashThrust,
                            DuelSpritePoseId.Pressure
                        },
                        LightTripleFrameWeights())
                    : Sequence(
                        new[]
                        {
                            DuelSpritePoseId.Guard,
                            DuelSpritePoseId.GuardHigh,
                            DuelSpritePoseId.GuardHigh,
                            DuelSpritePoseId.GuardHigh,
                            DuelSpritePoseId.HitHigh,
                            DuelSpritePoseId.GuardLow,
                            DuelSpritePoseId.GuardLow,
                            DuelSpritePoseId.HitLow,
                            DuelSpritePoseId.GuardHigh,
                            DuelSpritePoseId.GuardHigh,
                            DuelSpritePoseId.HitHigh,
                            DuelSpritePoseId.HitHigh
                        },
                        LightTripleFrameWeights());
            }

            if (cue.MotionId.StartsWith("duel.counter", StringComparison.Ordinal))
            {
                return isAttacker
                    ? Sequence(new[]
                    {
                        DuelSpritePoseId.Guard,
                        DuelSpritePoseId.Windup,
                        DuelSpritePoseId.Recoil,
                        DuelSpritePoseId.Recoil
                    })
                    : Sequence(new[]
                    {
                        DuelSpritePoseId.Guard,
                        DuelSpritePoseId.Parry,
                        DuelSpritePoseId.CounterReady,
                        DuelSpritePoseId.CounterReady
                    });
            }

            return isAttacker
                ? Sequence(new[]
                {
                    DuelSpritePoseId.Guard,
                    DuelSpritePoseId.Windup,
                    DuelSpritePoseId.SlashHigh,
                    DuelSpritePoseId.Pressure
                })
                : Sequence(new[]
                {
                    DuelSpritePoseId.Guard,
                    DuelSpritePoseId.GuardHigh,
                    DuelSpritePoseId.HitHigh,
                    DuelSpritePoseId.HitHigh
                });
        }

        private static DuelSpritePoseSequence ResolveCardRecipe(
            CardAnimationRecipe recipe)
        {
            var poses = new List<DuelSpritePoseId>();
            foreach (CardAnimationClipReference clip in recipe.Clips)
            {
                AppendClipFallback(poses, clip.AnimationKey);
            }

            return Sequence(poses.ToArray());
        }

        private static void AppendClipFallback(
            ICollection<DuelSpritePoseId> poses,
            string animationKey)
        {
            switch (animationKey)
            {
                case "1idle":
                case "standby":
                    poses.Add(DuelSpritePoseId.Guard);
                    break;
                case "2move":
                case "limitmove":
                    poses.Add(DuelSpritePoseId.AdvanceLead);
                    poses.Add(DuelSpritePoseId.AdvanceRear);
                    break;
                case "3atk":
                case "atk1":
                    poses.Add(DuelSpritePoseId.Windup);
                    poses.Add(DuelSpritePoseId.SlashHigh);
                    poses.Add(DuelSpritePoseId.Pressure);
                    break;
                case "jump":
                    poses.Add(DuelSpritePoseId.Windup);
                    poses.Add(DuelSpritePoseId.Airborne);
                    poses.Add(DuelSpritePoseId.SlashLow);
                    poses.Add(DuelSpritePoseId.Grounded);
                    break;
                case "magic":
                    poses.Add(DuelSpritePoseId.GuardHigh);
                    poses.Add(DuelSpritePoseId.Windup);
                    break;
                case "magicatk":
                    poses.Add(DuelSpritePoseId.Windup);
                    poses.Add(DuelSpritePoseId.SlashThrust);
                    poses.Add(DuelSpritePoseId.Pressure);
                    break;
                case "limitatk":
                    poses.Add(DuelSpritePoseId.Windup);
                    poses.Add(DuelSpritePoseId.SlashLow);
                    poses.Add(DuelSpritePoseId.SlashHigh);
                    poses.Add(DuelSpritePoseId.Pressure);
                    break;
                case "super":
                    poses.Add(DuelSpritePoseId.GuardHigh);
                    poses.Add(DuelSpritePoseId.Airborne);
                    poses.Add(DuelSpritePoseId.SlashHigh);
                    poses.Add(DuelSpritePoseId.Pressure);
                    break;
                case "brave":
                    poses.Add(DuelSpritePoseId.GuardLow);
                    poses.Add(DuelSpritePoseId.GuardHigh);
                    poses.Add(DuelSpritePoseId.Windup);
                    break;
                default:
                    poses.Add(DuelSpritePoseId.Guard);
                    break;
            }
        }

        private static DuelSpritePoseSequence Sequence(
            DuelSpritePoseId[] poses,
            float[] frameWeights = null)
        {
            return new DuelSpritePoseSequence(poses, frameWeights);
        }

        private static float[] LightTripleFrameWeights()
        {
            return new[]
            {
                0.7f,
                1f,
                0.8f,
                0.6f,
                0.8f,
                0.8f,
                1f,
                0.8f,
                0.8f,
                0.9f,
                0.8f,
                1f
            };
        }

        private static DuelSpritePoseId ResolvePose(DuelV2Pose pose)
        {
            switch (pose)
            {
                case DuelV2Pose.Pressure:
                    return DuelSpritePoseId.Pressure;
                case DuelV2Pose.HitStagger:
                    return DuelSpritePoseId.HitHigh;
                case DuelV2Pose.Recoiling:
                    return DuelSpritePoseId.Recoil;
                case DuelV2Pose.CounterReady:
                    return DuelSpritePoseId.CounterReady;
                case DuelV2Pose.Airborne:
                    return DuelSpritePoseId.Airborne;
                case DuelV2Pose.Grounded:
                    return DuelSpritePoseId.Grounded;
                default:
                    return DuelSpritePoseId.Guard;
            }
        }
    }

    /// <summary>
    /// A sprite actor has no bones. It swaps one complete body Sprite and positions a separate
    /// weapon from frame metadata so generated weapon art remains interchangeable.
    /// </summary>
    internal sealed class DuelSpriteActor
    {
        private readonly Transform root;
        private readonly Transform body;
        private readonly Transform weapon;
        private readonly SpriteRenderer bodyRenderer;
        private readonly SpriteRenderer weaponRenderer;
        private readonly bool facesRight;
        private readonly Vector3 worldOrigin;
        private Vector2 contactAnchor = new Vector2(0f, 2.05f);

        public DuelSpriteActor(
            Transform parent,
            string name,
            CharacterId characterId,
            bool facesRight,
            Color accent,
            Vector3 worldOrigin)
        {
            this.facesRight = facesRight;
            this.worldOrigin = worldOrigin;
            root = new GameObject(name).transform;
            root.SetParent(parent, false);

            body = new GameObject("Complete Body Sprite", typeof(SpriteRenderer)).transform;
            body.SetParent(root, false);
            bodyRenderer = body.GetComponent<SpriteRenderer>();
            bodyRenderer.sortingOrder = 4;

            weapon = new GameObject("Weapon Socket").transform;
            weapon.SetParent(root, false);
            Transform weaponVisual = new GameObject(
                "Weapon Sprite",
                typeof(SpriteRenderer)).transform;
            weaponVisual.SetParent(weapon, false);
            weaponRenderer = weaponVisual.GetComponent<SpriteRenderer>();
            weaponRenderer.sortingOrder = 7;
            EquipWeapon(WeaponVisualCatalog.ForCharacter(characterId));
        }

        public Transform Root => root;
        public SpriteRenderer BodyRenderer => bodyRenderer;
        public Vector3 ContactPoint => WorldPoint(contactAnchor);

        public Vector3 WorldPoint(Vector2 localPoint)
        {
            return root.position + new Vector3(
                facesRight ? localPoint.x : -localPoint.x,
                localPoint.y,
                0f);
        }

        public void EquipWeapon(WeaponVisualSpec visual)
        {
            if (visual == null)
            {
                throw new ArgumentNullException(nameof(visual));
            }

            weaponRenderer.sprite = visual.Sprite ?? RuntimeSpriteCatalog.TaperedCapsule;
            weaponRenderer.color = visual.Sprite == null ? visual.PrimaryColor : Color.white;

            float targetWidth = visual.DisplaySize.x / 107f;
            float targetHeight = visual.DisplaySize.y / 107f;
            Vector2 sourceSize = weaponRenderer.sprite.bounds.size;
            weaponRenderer.transform.localScale = new Vector3(
                targetWidth / Mathf.Max(0.001f, sourceSize.x),
                targetHeight / Mathf.Max(0.001f, sourceSize.y),
                1f);
            weaponRenderer.transform.localPosition = visual.Sprite == null
                ? new Vector3(
                    (0.5f - visual.GripPivot.x) * targetWidth,
                    (0.5f - visual.GripPivot.y) * targetHeight,
                    0f)
                : Vector3.zero;
        }

        public void Apply(float timelineX, DuelSpriteFrame frame)
        {
            root.position = worldOrigin + new Vector3(timelineX, 0f, 0f);
            bodyRenderer.sprite = frame.Body;
            bodyRenderer.flipX = facesRight != frame.NativeFacesRight;
            body.localScale = Vector3.one * frame.BodyScale;
            body.localPosition = new Vector3(
                (facesRight ? frame.BodyOffset.x : -frame.BodyOffset.x) * frame.BodyScale,
                frame.BodyOffset.y * frame.BodyScale + frame.GroundOffset,
                0f);
            weapon.localPosition = new Vector3(
                facesRight ? frame.WeaponSocket.x : -frame.WeaponSocket.x,
                frame.WeaponSocket.y,
                0f);
            weapon.localRotation = Quaternion.Euler(
                0f,
                0f,
                facesRight ? frame.WeaponAngle : -frame.WeaponAngle);
            weaponRenderer.flipX = !facesRight;
            weaponRenderer.enabled = frame.ShowExternalWeapon;
            weaponRenderer.sortingOrder = frame.WeaponBehindBody ? 3 : 7;
            contactAnchor = frame.ContactAnchor;
        }

        public void SetVisible(bool visible)
        {
            root.gameObject.SetActive(visible);
        }
    }
}
