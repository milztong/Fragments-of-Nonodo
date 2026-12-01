using System;
using StickCardRoguelike.Domain;
using UnityEngine;

namespace StickCardRoguelike.UnityClient
{
    [CreateAssetMenu(
        fileName = "CombatPoseLibrary",
        menuName = "Stick Card Roguelike/Animation/Combat Pose Library")]
    public sealed class CombatPoseLibraryAsset : ScriptableObject
    {
        [SerializeField] private CombatAttackPoseAssetEntry[] attackPoses =
            Array.Empty<CombatAttackPoseAssetEntry>();
        [SerializeField] private CombatDefensePoseAssetEntry[] defensePoses =
            Array.Empty<CombatDefensePoseAssetEntry>();

        internal int AttackPoseCount => attackPoses == null ? 0 : attackPoses.Length;
        internal int DefensePoseCount => defensePoses == null ? 0 : defensePoses.Length;

        internal bool TryResolveAttack(
            CombatPoseFamily family,
            CombatMotion motion,
            out CombatPoseProfile profile)
        {
            if (attackPoses != null)
            {
                foreach (CombatAttackPoseAssetEntry entry in attackPoses)
                {
                    if (entry != null && entry.Matches(family, motion) &&
                        entry.TryCreate(out profile))
                    {
                        return true;
                    }
                }
            }

            profile = null;
            return false;
        }

        internal bool TryResolveDefense(
            CombatPoseFamily family,
            DefenseType defenseType,
            out CombatDefensePoseProfile profile)
        {
            if (defensePoses != null)
            {
                foreach (CombatDefensePoseAssetEntry entry in defensePoses)
                {
                    if (entry != null && entry.Matches(family, defenseType) &&
                        entry.TryCreate(out profile))
                    {
                        return true;
                    }
                }
            }

            profile = null;
            return false;
        }
    }

    [Serializable]
    internal sealed class CombatAttackPoseAssetEntry
    {
        [SerializeField] private string id;
        [SerializeField] private CombatPoseFamily family;
        [SerializeField] private CombatMotion motion;
        [SerializeField] private float advanceArcHeight;
        [SerializeField] private float frontLegTarget;
        [SerializeField] private float backLegTarget;
        [SerializeField] private float torsoTarget;
        [SerializeField] private float weaponArmStart;
        [SerializeField] private float weaponArmEnd;
        [SerializeField] private float weaponForearmStart;
        [SerializeField] private float weaponForearmEnd;
        [SerializeField] private float weaponSocketStart;
        [SerializeField] private float weaponSocketEnd;
        [SerializeField] private float guardArmEnd;
        [SerializeField] private float guardForearmEnd;

        internal bool Matches(CombatPoseFamily requestedFamily, CombatMotion requestedMotion)
        {
            return family == requestedFamily && motion == requestedMotion;
        }

        internal bool TryCreate(out CombatPoseProfile profile)
        {
            if (string.IsNullOrWhiteSpace(id) || family == CombatPoseFamily.Automatic ||
                !AllFinite())
            {
                profile = null;
                return false;
            }

            profile = new CombatPoseProfile(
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
            return true;
        }

        private bool AllFinite()
        {
            return IsFinite(advanceArcHeight) &&
                IsFinite(frontLegTarget) &&
                IsFinite(backLegTarget) &&
                IsFinite(torsoTarget) &&
                IsFinite(weaponArmStart) &&
                IsFinite(weaponArmEnd) &&
                IsFinite(weaponForearmStart) &&
                IsFinite(weaponForearmEnd) &&
                IsFinite(weaponSocketStart) &&
                IsFinite(weaponSocketEnd) &&
                IsFinite(guardArmEnd) &&
                IsFinite(guardForearmEnd);
        }

        private static bool IsFinite(float value)
        {
            return !float.IsNaN(value) && !float.IsInfinity(value);
        }
    }

    [Serializable]
    internal sealed class CombatDefensePoseAssetEntry
    {
        [SerializeField] private CombatPoseFamily family;
        [SerializeField] private DefenseType defenseType;
        [SerializeField] private float weaponArmTarget;
        [SerializeField] private float weaponForearmTarget;
        [SerializeField] private float guardArmTarget;
        [SerializeField] private float dodgeDistance;
        [SerializeField] private float dodgeTorsoAngle;

        internal bool Matches(CombatPoseFamily requestedFamily, DefenseType requestedDefense)
        {
            return family == requestedFamily && defenseType == requestedDefense;
        }

        internal bool TryCreate(out CombatDefensePoseProfile profile)
        {
            if (family == CombatPoseFamily.Automatic ||
                !IsFinite(weaponArmTarget) ||
                !IsFinite(weaponForearmTarget) ||
                !IsFinite(guardArmTarget) ||
                !IsFinite(dodgeDistance) ||
                !IsFinite(dodgeTorsoAngle) ||
                dodgeDistance < 0f)
            {
                profile = null;
                return false;
            }

            profile = new CombatDefensePoseProfile(
                weaponArmTarget,
                weaponForearmTarget,
                guardArmTarget,
                dodgeDistance,
                dodgeTorsoAngle);
            return true;
        }

        private static bool IsFinite(float value)
        {
            return !float.IsNaN(value) && !float.IsInfinity(value);
        }
    }
}
