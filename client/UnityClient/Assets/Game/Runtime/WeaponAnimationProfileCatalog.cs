using System;
using System.Collections.Generic;
using StickCardRoguelike.Content;

namespace StickCardRoguelike.UnityClient
{
    internal sealed class WeaponAnimationProfile
    {
        private readonly Func<CombatBeat, CombatMotionProfile> resolver;

        public WeaponAnimationProfile(
            string id,
            WeaponRigProfile requiredRigProfile,
            Func<CombatBeat, CombatMotionProfile> resolver)
        {
            if (string.IsNullOrWhiteSpace(id))
            {
                throw new ArgumentException("An animation profile id is required.", nameof(id));
            }

            Id = id;
            RequiredRigProfile = requiredRigProfile;
            this.resolver = resolver ?? throw new ArgumentNullException(nameof(resolver));
        }

        public string Id { get; }
        public WeaponRigProfile RequiredRigProfile { get; }

        public CombatMotionProfile Resolve(CombatBeat beat)
        {
            if (beat == null)
            {
                throw new ArgumentNullException(nameof(beat));
            }

            return CombatMotionLibraryCatalog.TryResolve(Id, beat, out CombatMotionProfile motion)
                ? motion
                : resolver(beat);
        }
    }

    /// <summary>
    /// Maps stable content ids to presentation-only movement families. Adding a weapon class
    /// that reuses a profile remains data-only; adding new movement semantics is explicit here.
    /// </summary>
    internal static class WeaponAnimationProfileCatalog
    {
        private static readonly IReadOnlyDictionary<string, WeaponAnimationProfile> Profiles =
            new Dictionary<string, WeaponAnimationProfile>(StringComparer.Ordinal)
            {
                {
                    WeaponAnimationProfileIds.OneHandedSword,
                    new WeaponAnimationProfile(
                        WeaponAnimationProfileIds.OneHandedSword,
                        WeaponRigProfile.Blade,
                        SwordMotionCatalog.Resolve)
                },
                {
                    WeaponAnimationProfileIds.Greatsword,
                    new WeaponAnimationProfile(
                        WeaponAnimationProfileIds.Greatsword,
                        WeaponRigProfile.HeavyBlade,
                        GreatswordMotionCatalog.Resolve)
                },
                {
                    WeaponAnimationProfileIds.StaffCasting,
                    new WeaponAnimationProfile(
                        WeaponAnimationProfileIds.StaffCasting,
                        WeaponRigProfile.FocusStaff,
                        DarkMageMotionCatalog.Resolve)
                }
            };

        public static CombatMotionProfile Resolve(WeaponVisualSpec weapon, CombatBeat beat)
        {
            if (weapon == null)
            {
                throw new ArgumentNullException(nameof(weapon));
            }

            WeaponAnimationProfile profile = GetRequired(weapon.AnimationProfileId);
            EnsureCompatible(profile, weapon.RigProfile, weapon.WeaponClassId.Value);
            return profile.Resolve(beat);
        }

        public static void Validate(WeaponClassCatalog weaponClasses)
        {
            if (weaponClasses == null)
            {
                throw new ArgumentNullException(nameof(weaponClasses));
            }

            foreach (WeaponClassDefinition weaponClass in weaponClasses.All)
            {
                WeaponAnimationProfile profile = GetRequired(weaponClass.AnimationProfileId);
                EnsureCompatible(profile, weaponClass.RigProfile, weaponClass.Id.Value);
            }
        }

        private static WeaponAnimationProfile GetRequired(string id)
        {
            if (!Profiles.TryGetValue(id, out WeaponAnimationProfile profile))
            {
                throw new InvalidOperationException(
                    "Weapon animation profile '" + id + "' is not installed.");
            }

            return profile;
        }

        private static void EnsureCompatible(
            WeaponAnimationProfile profile,
            WeaponRigProfile actualRigProfile,
            string weaponClassId)
        {
            if (profile.RequiredRigProfile != actualRigProfile)
            {
                throw new InvalidOperationException(
                    "Weapon class '" + weaponClassId + "' uses animation profile '" +
                    profile.Id + "' with incompatible rig profile '" + actualRigProfile + "'.");
            }
        }
    }
}
