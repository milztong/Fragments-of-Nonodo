using System;
using System.Linq;
using StickCardRoguelike.Content;
using StickCardRoguelike.Domain;
using UnityEngine;

namespace StickCardRoguelike.UnityClient
{
    /// <summary>
    /// Unity edge adapter for the versioned weapon-class JSON. The complete catalog is
    /// constructed before it becomes visible, so malformed content cannot partially load.
    /// </summary>
    internal static class UnityWeaponClassCatalogLoader
    {
        public const int CurrentFormatVersion = 1;
        private const string PrototypeResourcePath = "Content/weapon-classes";

        public static WeaponClassCatalog LoadPrototype()
        {
            TextAsset contentAsset = Resources.Load<TextAsset>(PrototypeResourcePath);
            if (contentAsset == null)
            {
                throw new InvalidOperationException(
                    "Weapon class content is missing at Resources/" +
                    PrototypeResourcePath + ".json.");
            }

            return Parse(contentAsset.text);
        }

        internal static WeaponClassCatalog Parse(string json)
        {
            if (string.IsNullOrWhiteSpace(json))
            {
                throw new ArgumentException("Weapon class JSON cannot be empty.", nameof(json));
            }

            SerializedWeaponClassCatalog serialized =
                JsonUtility.FromJson<SerializedWeaponClassCatalog>(json);
            if (serialized == null || serialized.classes == null)
            {
                throw new InvalidOperationException(
                    "Weapon class JSON is missing its class list.");
            }

            if (serialized.formatVersion != CurrentFormatVersion)
            {
                throw new InvalidOperationException(
                    "Unsupported weapon class format version '" +
                    serialized.formatVersion + "'.");
            }

            WeaponClassDefinition[] definitions = serialized.classes
                .Select(CreateDefinition)
                .ToArray();
            var catalog = new WeaponClassCatalog(serialized.catalogVersion, definitions);
            WeaponAnimationProfileCatalog.Validate(catalog);
            return catalog;
        }

        private static WeaponClassDefinition CreateDefinition(SerializedWeaponClass serialized)
        {
            if (serialized == null || serialized.compatibleCharacterIds == null)
            {
                throw new InvalidOperationException(
                    "A serialized weapon class is incomplete.");
            }

            if (!Enum.TryParse(serialized.rigProfile, false, out WeaponRigProfile rigProfile) ||
                !Enum.IsDefined(typeof(WeaponRigProfile), rigProfile))
            {
                throw new InvalidOperationException(
                    "Weapon class '" + serialized.id + "' has unknown rig profile '" +
                    serialized.rigProfile + "'.");
            }

            CharacterId[] compatibleClasses = serialized.compatibleCharacterIds
                .Select(value => ParseCharacterId(serialized.id, value))
                .ToArray();

            return new WeaponClassDefinition(
                new WeaponClassId(serialized.id),
                serialized.displayName,
                rigProfile,
                serialized.animationProfileId,
                serialized.generationShapeDescription,
                compatibleClasses);
        }

        private static CharacterId ParseCharacterId(string weaponClassId, string value)
        {
            if (!CharacterIdCodec.TryParse(value, out CharacterId characterId))
            {
                throw new InvalidOperationException(
                    "Weapon class '" + weaponClassId + "' has unknown character id '" +
                    value + "'.");
            }

            return characterId;
        }

        [Serializable]
        private sealed class SerializedWeaponClassCatalog
        {
            public int formatVersion;
            public int catalogVersion;
            public SerializedWeaponClass[] classes;
        }

        [Serializable]
        private sealed class SerializedWeaponClass
        {
            public string id;
            public string displayName;
            public string rigProfile;
            public string animationProfileId;
            public string generationShapeDescription;
            public string[] compatibleCharacterIds;
        }
    }

    /// <summary>
    /// One immutable catalog instance shared by visuals and generated-asset import.
    /// </summary>
    internal static class RuntimeWeaponClassCatalog
    {
        public static WeaponClassCatalog Current { get; } =
            UnityWeaponClassCatalogLoader.LoadPrototype();
    }
}
