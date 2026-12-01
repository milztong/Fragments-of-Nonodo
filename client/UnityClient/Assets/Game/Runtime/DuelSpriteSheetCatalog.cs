using System;
using System.Collections.Generic;
using StickCardRoguelike.Domain;
using UnityEngine;

namespace StickCardRoguelike.UnityClient
{
    /// <summary>
    /// Loads authored full-body sheets and slices them by the stable pose contract.
    /// Missing sheets or poses deliberately fall back to DuelStickSpriteFactory.
    /// </summary>
    internal sealed class DuelSpriteSheetCatalog
    {
        private const string SwordsmanSheetPath = "Sprites/Duel/swordsman-body-sheet-v2";
        private const string DarkMageSheetPath = "Sprites/Duel/dark-mage-body-sheet-v2";
        private const string SwordsmanAdvanceStripPath =
            "Sprites/Duel/swordsman-advance-strip-v1";
        private const string SwordsmanAdvanceRearPath =
            "Sprites/Duel/swordsman-advance-rear-v1";
        private const string DarkMageAdvanceStripPath =
            "Sprites/Duel/dark-mage-advance-strip-v1";
        private const string DarkMageAdvanceRearPath =
            "Sprites/Duel/dark-mage-advance-rear-v1";
        private const int Columns = 4;
        private const int Rows = 4;
        private const float ReferenceWorldHeight = 320f / 82f;

        private readonly Dictionary<string, IReadOnlyDictionary<DuelSpritePoseId, Sprite>> cache =
            new Dictionary<string, IReadOnlyDictionary<DuelSpritePoseId, Sprite>>();
        private readonly Dictionary<string, Sprite> footworkCache =
            new Dictionary<string, Sprite>();

        public bool TryResolve(
            CharacterId characterId,
            DuelSpritePoseId poseId,
            out Sprite sprite)
        {
            // The Swordsman currently uses the deterministic classic silhouette generator.
            // Keeping the old authored sheet available but inactive makes the transition
            // reversible while every pose is rebuilt from the approved proportions.
            if (characterId == CharacterId.Rain)
            {
                sprite = null;
                return false;
            }

            if (poseId == DuelSpritePoseId.AdvanceLead ||
                poseId == DuelSpritePoseId.AdvanceRear)
            {
                return TryResolveFootwork(characterId, poseId, out sprite);
            }

            string resourcePath = ResolveResourcePath(characterId);
            if (resourcePath == null)
            {
                sprite = null;
                return false;
            }

            if (!cache.TryGetValue(resourcePath, out IReadOnlyDictionary<DuelSpritePoseId, Sprite> sheet))
            {
                sheet = LoadSheet(resourcePath, characterId);
                cache.Add(resourcePath, sheet);
            }

            return sheet.TryGetValue(poseId, out sprite);
        }

        private bool TryResolveFootwork(
            CharacterId characterId,
            DuelSpritePoseId poseId,
            out Sprite sprite)
        {
            string resourcePath = ResolveFootworkResourcePath(characterId, poseId);
            if (resourcePath == null)
            {
                sprite = null;
                return false;
            }

            string key = characterId + "." + poseId;
            if (footworkCache.TryGetValue(key, out sprite))
            {
                return sprite != null;
            }

            Texture2D texture = Resources.Load<Texture2D>(resourcePath);
            if (texture == null)
            {
                footworkCache.Add(key, null);
                sprite = null;
                return false;
            }

            float bottom = texture.height * 0.08f;
            float cropHeight = texture.height * 0.8f;
            float cropWidth = poseId == DuelSpritePoseId.AdvanceLead
                ? texture.width * 0.5f
                : texture.width;
            Rect rect = new Rect(0f, bottom, cropWidth, cropHeight);
            float pixelsPerUnit = cropHeight / ReferenceWorldHeight;
            sprite = Sprite.Create(
                texture,
                rect,
                new Vector2(0.5f, 0.045f),
                pixelsPerUnit,
                0,
                SpriteMeshType.FullRect);
            sprite.name = "Authored " + characterId + " " + poseId;
            footworkCache.Add(key, sprite);
            return true;
        }

        private static string ResolveFootworkResourcePath(
            CharacterId characterId,
            DuelSpritePoseId poseId)
        {
            bool lead = poseId == DuelSpritePoseId.AdvanceLead;
            switch (characterId)
            {
                case CharacterId.Rain:
                    return lead ? SwordsmanAdvanceStripPath : SwordsmanAdvanceRearPath;
                case CharacterId.Lasswell:
                    return lead ? DarkMageAdvanceStripPath : DarkMageAdvanceRearPath;
                default:
                    return null;
            }
        }

        private static string ResolveResourcePath(CharacterId characterId)
        {
            switch (characterId)
            {
                case CharacterId.Rain:
                    return SwordsmanSheetPath;
                case CharacterId.Lasswell:
                    return DarkMageSheetPath;
                default:
                    return null;
            }
        }

        private static IReadOnlyDictionary<DuelSpritePoseId, Sprite> LoadSheet(
            string resourcePath,
            CharacterId characterId)
        {
            Texture2D texture = Resources.Load<Texture2D>(resourcePath);
            var sprites = new Dictionary<DuelSpritePoseId, Sprite>();
            if (texture == null)
            {
                return sprites;
            }

            DuelSpritePoseId[] poses =
            {
                DuelSpritePoseId.GuardLow,
                DuelSpritePoseId.Guard,
                DuelSpritePoseId.GuardHigh,
                DuelSpritePoseId.Windup,
                DuelSpritePoseId.SlashHigh,
                DuelSpritePoseId.SlashLow,
                DuelSpritePoseId.SlashThrust,
                DuelSpritePoseId.Pressure,
                DuelSpritePoseId.HitHigh,
                DuelSpritePoseId.HitLow,
                DuelSpritePoseId.Recoil,
                DuelSpritePoseId.Parry,
                DuelSpritePoseId.CounterReady,
                DuelSpritePoseId.Airborne,
                DuelSpritePoseId.Grounded
            };

            float pixelsPerUnit = (texture.height / (float)Rows) / ReferenceWorldHeight;
            for (int index = 0; index < poses.Length; index++)
            {
                int column = index % Columns;
                int topRow = index / Columns;
                Rect rect = ResolveCell(texture, column, topRow);
                Sprite sprite = Sprite.Create(
                    texture,
                    rect,
                    new Vector2(0.5f, 0.045f),
                    pixelsPerUnit,
                    0,
                    SpriteMeshType.FullRect);
                sprite.name = "Authored " + characterId + " " + poses[index];
                sprites.Add(poses[index], sprite);
            }

            return sprites;
        }

        private static Rect ResolveCell(Texture2D texture, int column, int topRow)
        {
            int left = Mathf.FloorToInt(column * texture.width / (float)Columns);
            int right = Mathf.FloorToInt((column + 1) * texture.width / (float)Columns);
            int bottomRow = Rows - 1 - topRow;
            int bottom = Mathf.FloorToInt(bottomRow * texture.height / (float)Rows);
            int top = Mathf.FloorToInt((bottomRow + 1) * texture.height / (float)Rows);
            return new Rect(left, bottom, right - left, top - bottom);
        }
    }
}
