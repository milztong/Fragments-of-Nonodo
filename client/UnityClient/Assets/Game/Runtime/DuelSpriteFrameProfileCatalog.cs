using System;
using System.Collections.Generic;
using StickCardRoguelike.Domain;
using UnityEngine;

namespace StickCardRoguelike.UnityClient
{
    /// <summary>
    /// Applies artist-editable per-frame metadata to an authored body Sprite. Keeping
    /// sockets outside the sheet loader allows pose art and weapon alignment to evolve
    /// independently without recompiling the animation player.
    /// </summary>
    internal sealed class DuelSpriteFrameProfileCatalog
    {
        private readonly Dictionary<CharacterId, IReadOnlyDictionary<DuelSpritePoseId, FrameData>> cache =
            new Dictionary<CharacterId, IReadOnlyDictionary<DuelSpritePoseId, FrameData>>();

        public DuelSpriteFrame CreateFrame(
            CharacterId characterId,
            DuelSpritePoseId poseId,
            Sprite authoredBody,
            DuelSpriteFrame fallback)
        {
            if (authoredBody == null)
            {
                throw new ArgumentNullException(nameof(authoredBody));
            }

            IReadOnlyDictionary<DuelSpritePoseId, FrameData> profile = Resolve(characterId);
            if (!profile.TryGetValue(poseId, out FrameData data))
            {
                return new DuelSpriteFrame(
                    authoredBody,
                    fallback.BodyOffset,
                    fallback.WeaponSocket,
                    fallback.WeaponAngle,
                    fallback.WeaponBehindBody,
                    fallback.ContactAnchor);
            }

            return new DuelSpriteFrame(
                authoredBody,
                new Vector2(data.bodyOffsetX, data.bodyOffsetY),
                new Vector2(data.weaponSocketX, data.weaponSocketY),
                data.weaponAngle,
                data.weaponBehindBody,
                data.hasContactAnchor
                    ? new Vector2(data.contactAnchorX, data.contactAnchorY)
                    : fallback.ContactAnchor);
        }

        private IReadOnlyDictionary<DuelSpritePoseId, FrameData> Resolve(
            CharacterId characterId)
        {
            if (cache.TryGetValue(characterId, out IReadOnlyDictionary<DuelSpritePoseId, FrameData> cached))
            {
                return cached;
            }

            var frames = new Dictionary<DuelSpritePoseId, FrameData>();
            string resourcePath = ResolveResourcePath(characterId);
            TextAsset asset = resourcePath == null
                ? null
                : Resources.Load<TextAsset>(resourcePath);
            ProfileData profile = asset == null
                ? null
                : JsonUtility.FromJson<ProfileData>(asset.text);
            if (profile?.frames != null)
            {
                for (int index = 0; index < profile.frames.Length; index++)
                {
                    FrameData frame = profile.frames[index];
                    if (frame != null &&
                        Enum.TryParse(frame.pose, true, out DuelSpritePoseId poseId))
                    {
                        frames[poseId] = frame;
                    }
                }
            }

            cache.Add(characterId, frames);
            return frames;
        }

        private static string ResolveResourcePath(CharacterId characterId)
        {
            switch (characterId)
            {
                case CharacterId.Rain:
                    return "Sprites/Duel/Profiles/swordsman-v2-frame-profile";
                case CharacterId.Lasswell:
                    return "Sprites/Duel/Profiles/dark-mage-v2-frame-profile";
                default:
                    return null;
            }
        }

        [Serializable]
        private sealed class ProfileData
        {
            public int version;
            public FrameData[] frames;
        }

        [Serializable]
        private sealed class FrameData
        {
            public string pose;
            public float bodyOffsetX;
            public float bodyOffsetY;
            public float weaponSocketX;
            public float weaponSocketY;
            public float weaponAngle;
            public bool weaponBehindBody;
            public bool hasContactAnchor;
            public float contactAnchorX;
            public float contactAnchorY;
        }
    }
}
