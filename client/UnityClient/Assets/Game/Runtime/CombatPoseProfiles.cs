using System;
using StickCardRoguelike.Content;
using StickCardRoguelike.Domain;

namespace StickCardRoguelike.UnityClient
{
    internal enum CombatPoseFamily
    {
        Automatic,
        OneHandedSword,
        Greatsword,
        StaffCasting
    }

    /// <summary>
    /// Rig-independent pose values for one attack motion. A rig decides how to render
    /// these values; weapon families decide which profile should be used.
    /// </summary>
    internal sealed class CombatPoseProfile
    {
        public CombatPoseProfile(
            string id,
            CombatPoseFamily family,
            CombatMotion motion,
            float advanceArcHeight,
            float frontLegTarget,
            float backLegTarget,
            float torsoTarget,
            float weaponArmStart,
            float weaponArmEnd,
            float weaponForearmStart,
            float weaponForearmEnd,
            float weaponSocketStart,
            float weaponSocketEnd,
            float guardArmEnd,
            float guardForearmEnd)
        {
            if (string.IsNullOrWhiteSpace(id))
            {
                throw new ArgumentException("A pose profile id is required.", nameof(id));
            }

            Id = id;
            Family = family;
            Motion = motion;
            AdvanceArcHeight = advanceArcHeight;
            FrontLegTarget = frontLegTarget;
            BackLegTarget = backLegTarget;
            TorsoTarget = torsoTarget;
            WeaponArmStart = weaponArmStart;
            WeaponArmEnd = weaponArmEnd;
            WeaponForearmStart = weaponForearmStart;
            WeaponForearmEnd = weaponForearmEnd;
            WeaponSocketStart = weaponSocketStart;
            WeaponSocketEnd = weaponSocketEnd;
            GuardArmEnd = guardArmEnd;
            GuardForearmEnd = guardForearmEnd;
        }

        public string Id { get; }
        public CombatPoseFamily Family { get; }
        public CombatMotion Motion { get; }
        public float AdvanceArcHeight { get; }
        public float FrontLegTarget { get; }
        public float BackLegTarget { get; }
        public float TorsoTarget { get; }
        public float WeaponArmStart { get; }
        public float WeaponArmEnd { get; }
        public float WeaponForearmStart { get; }
        public float WeaponForearmEnd { get; }
        public float WeaponSocketStart { get; }
        public float WeaponSocketEnd { get; }
        public float GuardArmEnd { get; }
        public float GuardForearmEnd { get; }
    }

    internal sealed class CombatDefensePoseProfile
    {
        public CombatDefensePoseProfile(
            float weaponArmTarget,
            float weaponForearmTarget,
            float guardArmTarget,
            float dodgeDistance = 0f,
            float dodgeTorsoAngle = 0f)
        {
            WeaponArmTarget = weaponArmTarget;
            WeaponForearmTarget = weaponForearmTarget;
            GuardArmTarget = guardArmTarget;
            DodgeDistance = dodgeDistance;
            DodgeTorsoAngle = dodgeTorsoAngle;
        }

        public float WeaponArmTarget { get; }
        public float WeaponForearmTarget { get; }
        public float GuardArmTarget { get; }
        public float DodgeDistance { get; }
        public float DodgeTorsoAngle { get; }
        public bool IsDodge => DodgeDistance > 0f;
    }

    internal static class CombatPoseProfileCatalog
    {
        internal const string LibraryResourcePath =
            "CombatAnimation/DefaultCombatPoseLibrary";
        private static CombatPoseLibraryAsset assetLibrary;
        private static bool assetLibraryLoaded;

        public static CombatPoseFamily FamilyFor(string animationProfileId)
        {
            if (string.Equals(
                animationProfileId,
                WeaponAnimationProfileIds.Greatsword,
                StringComparison.Ordinal))
            {
                return CombatPoseFamily.Greatsword;
            }

            if (string.Equals(
                animationProfileId,
                WeaponAnimationProfileIds.StaffCasting,
                StringComparison.Ordinal))
            {
                return CombatPoseFamily.StaffCasting;
            }

            if (string.Equals(
                animationProfileId,
                WeaponAnimationProfileIds.OneHandedSword,
                StringComparison.Ordinal))
            {
                return CombatPoseFamily.OneHandedSword;
            }

            throw new InvalidOperationException(
                "No combat pose family is registered for animation profile '" +
                animationProfileId + "'.");
        }

        public static CombatPoseProfile Resolve(
            CombatPoseFamily family,
            CombatMotion motion)
        {
            CombatPoseFamily resolvedFamily = family == CombatPoseFamily.Automatic
                ? DefaultFamily(motion)
                : family;
            CombatPoseLibraryAsset library = GetAssetLibrary();
            if (library != null &&
                library.TryResolveAttack(resolvedFamily, motion, out CombatPoseProfile profile))
            {
                return profile;
            }

            switch (resolvedFamily)
            {
                case CombatPoseFamily.OneHandedSword:
                    return CreateSwordPose(motion, false);
                case CombatPoseFamily.Greatsword:
                    return CreateSwordPose(motion, true);
                case CombatPoseFamily.StaffCasting:
                    return CreateStaffPose(motion);
                default:
                    throw new ArgumentOutOfRangeException(nameof(family), family, null);
            }
        }

        public static CombatDefensePoseProfile ResolveDefense(
            CombatPoseFamily family,
            DefenseType defenseType)
        {
            CombatPoseLibraryAsset library = GetAssetLibrary();
            if (library != null &&
                library.TryResolveDefense(
                    family,
                    defenseType,
                    out CombatDefensePoseProfile profile))
            {
                return profile;
            }

            switch (defenseType)
            {
                case DefenseType.Dodge:
                    return family == CombatPoseFamily.Greatsword
                        ? new CombatDefensePoseProfile(0f, 0f, 0f, 68f, 14f)
                        : family == CombatPoseFamily.StaffCasting
                            ? new CombatDefensePoseProfile(0f, 0f, 0f, 92f, 22f)
                            : new CombatDefensePoseProfile(0f, 0f, 0f, 80f, 18f);
                case DefenseType.Block:
                    return family == CombatPoseFamily.Greatsword
                        ? new CombatDefensePoseProfile(-126f, 40f, 80f)
                        : family == CombatPoseFamily.StaffCasting
                            ? new CombatDefensePoseProfile(-92f, 20f, 68f)
                            : new CombatDefensePoseProfile(-112f, 32f, 72f);
                case DefenseType.Parry:
                    return family == CombatPoseFamily.Greatsword
                        ? new CombatDefensePoseProfile(-86f, -8f, 78f)
                        : family == CombatPoseFamily.StaffCasting
                            ? new CombatDefensePoseProfile(-64f, -30f, 66f)
                            : new CombatDefensePoseProfile(-78f, -16f, 72f);
                default:
                    return new CombatDefensePoseProfile(-60f, 0f, 72f);
            }
        }

        private static CombatPoseFamily DefaultFamily(CombatMotion motion)
        {
            return CombatMotionTraits.IsMagic(motion)
                ? CombatPoseFamily.StaffCasting
                : CombatPoseFamily.OneHandedSword;
        }

        private static CombatPoseLibraryAsset GetAssetLibrary()
        {
            if (!assetLibraryLoaded)
            {
                assetLibrary = UnityEngine.Resources.Load<CombatPoseLibraryAsset>(
                    LibraryResourcePath);
                assetLibraryLoaded = true;
            }

            return assetLibrary;
        }

        private static CombatPoseProfile CreateSwordPose(CombatMotion motion, bool greatsword)
        {
            switch (motion)
            {
                case CombatMotion.SwordReverseSlash:
                    return greatsword
                        ? Pose("greatsword.reverse", CombatPoseFamily.Greatsword, motion,
                            6f, -50f, 46f, -14f, 112f, -120f, 30f, -38f, 28f, -30f, 8f, 12f)
                        : Pose("sword.reverse", CombatPoseFamily.OneHandedSword, motion,
                            0f, -40f, 38f, -9f, 98f, -104f, 22f, -30f, 24f, -22f, 14f, 18f);
                case CombatMotion.SwordRisingSlash:
                    return greatsword
                        ? Pose("greatsword.rising", CombatPoseFamily.Greatsword, motion,
                            12f, -54f, 48f, -16f, 76f, -148f, 42f, -18f, 24f, -38f, 6f, 10f)
                        : Pose("sword.rising", CombatPoseFamily.OneHandedSword, motion,
                            0f, -40f, 38f, -9f, 62f, -132f, 34f, -12f, 18f, -30f, 14f, 18f);
                case CombatMotion.SwordOverheadSlash:
                    return greatsword
                        ? Pose("greatsword.overhead", CombatPoseFamily.Greatsword, motion,
                            8f, -56f, 50f, -20f, -188f, 78f, -52f, 34f, -28f, 42f, 4f, 8f)
                        : Pose("sword.overhead", CombatPoseFamily.OneHandedSword, motion,
                            0f, -40f, 38f, -12f, -172f, 68f, -42f, 26f, -22f, 34f, 14f, 18f);
                case CombatMotion.SwordDashThrust:
                    return greatsword
                        ? Pose("greatsword.thrust", CombatPoseFamily.Greatsword, motion,
                            18f, -50f, 46f, -22f, -64f, -20f, -58f, -8f, 8f, -62f, 6f, 10f)
                        : Pose("sword.thrust", CombatPoseFamily.OneHandedSword, motion,
                            24f, -40f, 38f, -18f, -52f, -24f, -46f, -12f, 2f, -54f, 14f, 18f);
                case CombatMotion.SwordComboFinisher:
                    return greatsword
                        ? Pose("greatsword.finisher", CombatPoseFamily.Greatsword, motion,
                            34f, -68f, 58f, -24f, -184f, 142f, -58f, 42f, -32f, 52f, 2f, 6f)
                        : Pose("sword.finisher", CombatPoseFamily.OneHandedSword, motion,
                            42f, -62f, 52f, -18f, -166f, 126f, -48f, 34f, -24f, 42f, 14f, 18f);
                case CombatMotion.SwordLauncher:
                    return Pose("sword.signature.launcher", CombatPoseFamily.OneHandedSword, motion,
                        26f, -54f, 48f, -16f, 72f, -150f, 38f, -18f, 20f, -36f, 10f, 14f);
                case CombatMotion.SwordAerialCross:
                    return Pose("sword.signature.aerial", CombatPoseFamily.OneHandedSword, motion,
                        58f, -72f, 64f, -28f, 132f, -136f, 28f, -42f, 34f, -38f, -18f, 8f);
                case CombatMotion.SwordGroundFinisher:
                    return Pose("sword.signature.ground-finisher", CombatPoseFamily.OneHandedSword, motion,
                        76f, -76f, 68f, -30f, -188f, 148f, -58f, 46f, -34f, 58f, -12f, 6f);
                case CombatMotion.SwordHorizontalSlash:
                    return greatsword
                        ? Pose("greatsword.horizontal", CombatPoseFamily.Greatsword, motion,
                            4f, -48f, 44f, -13f, -125f, 100f, -35f, 24f, -18f, 36f, 8f, 12f)
                        : Pose("sword.horizontal", CombatPoseFamily.OneHandedSword, motion,
                            0f, -40f, 38f, -9f, -105f, 88f, -22f, 18f, -12f, 28f, 14f, 18f);
                default:
                    throw IncompatibleMotion(greatsword
                        ? CombatPoseFamily.Greatsword
                        : CombatPoseFamily.OneHandedSword, motion);
            }
        }

        private static CombatPoseProfile CreateStaffPose(CombatMotion motion)
        {
            switch (motion)
            {
                case CombatMotion.MagicBolt:
                    return Pose("staff.bolt", CombatPoseFamily.StaffCasting, motion,
                        0f, -18f, 21f, -5f, -24f, -58f, -34f, -12f, -18f, -4f, -72f, 12f);
                case CombatMotion.MagicBurst:
                    return Pose("staff.burst", CombatPoseFamily.StaffCasting, motion,
                        0f, -18f, 21f, -5f, -42f, -148f, -28f, 22f, -12f, 28f, -128f, 38f);
                case CombatMotion.MagicVoidLance:
                    return Pose("staff.void-lance", CombatPoseFamily.StaffCasting, motion,
                        0f, -18f, 21f, -5f, -18f, -76f, -48f, -8f, 12f, -18f, -86f, -18f);
                case CombatMotion.MagicChainPulse:
                    return Pose("staff.chain-pulse", CombatPoseFamily.StaffCasting, motion,
                        0f, -18f, 21f, -5f, -62f, -22f, -12f, -46f, -6f, 20f, -58f, 28f);
                case CombatMotion.MagicShadowLance:
                    return Pose("staff.shadow-lance", CombatPoseFamily.StaffCasting, motion,
                        0f, -18f, 21f, -5f, -22f, -94f, -42f, 4f, 8f, -24f, -102f, -8f);
                case CombatMotion.MagicFinisher:
                    return Pose("staff.finisher", CombatPoseFamily.StaffCasting, motion,
                        0f, -18f, 21f, -5f, -36f, -168f, -26f, 34f, -14f, 38f, -154f, 44f);
                default:
                    throw IncompatibleMotion(CombatPoseFamily.StaffCasting, motion);
            }
        }

        private static CombatPoseProfile Pose(
            string id,
            CombatPoseFamily family,
            CombatMotion motion,
            float advanceArcHeight,
            float frontLegTarget,
            float backLegTarget,
            float torsoTarget,
            float weaponArmStart,
            float weaponArmEnd,
            float weaponForearmStart,
            float weaponForearmEnd,
            float weaponSocketStart,
            float weaponSocketEnd,
            float guardArmEnd,
            float guardForearmEnd)
        {
            return new CombatPoseProfile(
                id,
                family,
                motion,
                advanceArcHeight,
                frontLegTarget,
                backLegTarget,
                torsoTarget,
                weaponArmStart,
                weaponArmEnd,
                weaponForearmStart,
                weaponForearmEnd,
                weaponSocketStart,
                weaponSocketEnd,
                guardArmEnd,
                guardForearmEnd);
        }

        private static InvalidOperationException IncompatibleMotion(
            CombatPoseFamily family,
            CombatMotion motion)
        {
            return new InvalidOperationException(
                "Motion '" + motion + "' is incompatible with pose family '" + family + "'.");
        }
    }
}
