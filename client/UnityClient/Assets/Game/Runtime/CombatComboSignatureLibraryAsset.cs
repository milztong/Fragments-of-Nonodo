using System;
using System.Collections.Generic;
using StickCardRoguelike.Domain;
using UnityEngine;

namespace StickCardRoguelike.UnityClient
{
    internal enum CombatPhraseRole
    {
        None,
        RushOpener,
        CrossCut,
        Launcher,
        AerialFollowUp,
        GroundFinisher
    }

    internal sealed class CombatComboSignatureMatch
    {
        public CombatComboSignatureMatch(string id, IReadOnlyList<CombatPhraseRole> roles)
        {
            Id = id;
            Roles = roles;
        }

        public string Id { get; }
        public IReadOnlyList<CombatPhraseRole> Roles { get; }
    }

    [CreateAssetMenu(
        fileName = "CombatComboSignatureLibrary",
        menuName = "Stick Card Roguelike/Animation/Combat Combo Signature Library")]
    public sealed class CombatComboSignatureLibraryAsset : ScriptableObject
    {
        [SerializeField] internal CombatComboSignatureAssetEntry[] signatures =
            Array.Empty<CombatComboSignatureAssetEntry>();

        internal int Count => signatures == null ? 0 : signatures.Length;

        internal bool TryResolve(
            IReadOnlyList<AttackType> attacks,
            out CombatComboSignatureMatch match)
        {
            if (attacks != null && signatures != null)
            {
                foreach (CombatComboSignatureAssetEntry signature in signatures)
                {
                    if (signature != null && signature.TryMatch(attacks, out match))
                    {
                        return true;
                    }
                }
            }

            match = null;
            return false;
        }
    }

    internal static class CombatComboSignatureCatalog
    {
        internal const string ResourcePath =
            "CombatAnimation/DefaultCombatComboSignatureLibrary";

        internal static bool TryResolve(
            IReadOnlyList<AttackType> attacks,
            out CombatComboSignatureMatch match)
        {
            CombatComboSignatureLibraryAsset library =
                Resources.Load<CombatComboSignatureLibraryAsset>(ResourcePath);
            if (library == null)
            {
                match = null;
                return false;
            }

            return library.TryResolve(attacks, out match);
        }
    }

    [Serializable]
    internal sealed class CombatComboSignatureAssetEntry
    {
        [SerializeField] internal string id;
        [SerializeField] internal AttackType[] attacks = Array.Empty<AttackType>();
        [SerializeField] internal CombatPhraseRole[] roles = Array.Empty<CombatPhraseRole>();

        internal bool TryMatch(
            IReadOnlyList<AttackType> requestedAttacks,
            out CombatComboSignatureMatch match)
        {
            if (string.IsNullOrWhiteSpace(id) || requestedAttacks == null ||
                attacks == null || roles == null || attacks.Length == 0 ||
                attacks.Length != roles.Length || attacks.Length != requestedAttacks.Count)
            {
                match = null;
                return false;
            }

            for (int index = 0; index < attacks.Length; index++)
            {
                if (attacks[index] != requestedAttacks[index] ||
                    roles[index] == CombatPhraseRole.None)
                {
                    match = null;
                    return false;
                }
            }

            match = new CombatComboSignatureMatch(
                id,
                Array.AsReadOnly((CombatPhraseRole[])roles.Clone()));
            return true;
        }
    }
}
