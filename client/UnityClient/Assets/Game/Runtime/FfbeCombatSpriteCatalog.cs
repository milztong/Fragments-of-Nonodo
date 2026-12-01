using System;
using System.Collections.Generic;
using StickCardRoguelike.Content;
using StickCardRoguelike.Domain;
using UnityEngine;

namespace StickCardRoguelike.UnityClient
{
    /// <summary>
    /// Loads the small, prepacked subset of reference frames used by card recipes.
    /// The source archive and the authoring scripts are deliberately not runtime dependencies.
    /// </summary>
    internal sealed class FfbeCombatSpriteCatalog
    {
        private const string ResourceRoot = "FFBECombat";
        private const string CharacterCatalogResource = "Content/combat-character-sprites";
        private readonly Dictionary<string, SourceClip> sourceClips =
            new Dictionary<string, SourceClip>(StringComparer.Ordinal);
        private readonly Dictionary<string, DuelSpriteClip> recipeClips =
            new Dictionary<string, DuelSpriteClip>(StringComparer.Ordinal);
        private readonly Dictionary<CharacterId, string> characterUnits =
            new Dictionary<CharacterId, string>();
        private readonly Dictionary<string, CharacterPresentation> unitPresentation =
            new Dictionary<string, CharacterPresentation>(StringComparer.Ordinal);
        private readonly Dictionary<string, DuelSpriteClip> characterClips =
            new Dictionary<string, DuelSpriteClip>(StringComparer.Ordinal);
        private bool characterCatalogLoaded;

        public bool TryResolveCharacter(
            CharacterId characterId,
            DuelV2Cue cue,
            PlayerId actor,
            out DuelSpriteClip clip)
        {
            if (cue == null)
            {
                throw new ArgumentNullException(nameof(cue));
            }

            EnsureCharacterCatalog();
            if (!characterUnits.TryGetValue(characterId, out string sourceUnitId))
            {
                clip = null;
                return false;
            }

            string animationKey = AnimationKeyFor(cue, actor);
            string clipKey = characterId + "." + animationKey;
            if (characterClips.TryGetValue(clipKey, out clip))
            {
                return true;
            }

            if (!TryLoadSource(sourceUnitId, animationKey, out SourceClip source))
            {
                clip = null;
                return false;
            }

            clip = new DuelSpriteClip(
                "character." + characterId + "." + animationKey,
                source.Frames,
                source.FrameDurationsMs);
            characterClips.Add(clipKey, clip);
            return true;
        }

        public bool TryResolve(
            CardAnimationRecipe recipe,
            PlayerId actor,
            out DuelSpriteClip clip)
        {
            if (recipe == null)
            {
                throw new ArgumentNullException(nameof(recipe));
            }

            if (recipe.Status != CardAnimationRecipeStatus.PreviewApproved)
            {
                clip = null;
                return false;
            }

            string recipeKey = recipe.CardDefinitionId + "." + actor;
            if (recipeClips.TryGetValue(recipeKey, out clip))
            {
                return true;
            }

            var frames = new List<DuelSpriteFrame>();
            var weights = new List<float>();
            foreach (CardAnimationClipReference reference in recipe.Clips)
            {
                if (!TryLoadSource(reference, out SourceClip source))
                {
                    clip = null;
                    return false;
                }

                frames.AddRange(source.Frames);
                weights.AddRange(source.FrameDurationsMs);
            }

            clip = new DuelSpriteClip(
                "card." + recipe.CardDefinitionId + "." + actor,
                frames,
                weights);
            recipeClips.Add(recipeKey, clip);
            return true;
        }

        public bool HasSource(CardAnimationClipReference reference)
        {
            return TryLoadSource(reference, out _);
        }

        private bool TryLoadSource(
            CardAnimationClipReference reference,
            out SourceClip source)
        {
            return TryLoadSource(reference.SourceUnitId, reference.AnimationKey, out source);
        }

        private bool TryLoadSource(
            string sourceUnitId,
            string animationKey,
            out SourceClip source)
        {
            EnsureCharacterCatalog();
            string key = SourceKey(sourceUnitId, animationKey);
            if (sourceClips.TryGetValue(key, out source))
            {
                return true;
            }

            string resourcePath = ResourceRoot + "/" + key;
            TextAsset manifestAsset = Resources.Load<TextAsset>(resourcePath + "/manifest");
            if (manifestAsset == null)
            {
                source = null;
                return false;
            }

            FfbeCombatAtlasManifest manifest = JsonUtility.FromJson<FfbeCombatAtlasManifest>(
                manifestAsset.text);
            if (manifest == null || manifest.pages == null || manifest.pages.Length == 0 ||
                manifest.frames == null || manifest.frames.Length == 0 ||
                !string.Equals(manifest.sourceUnitId, sourceUnitId, StringComparison.Ordinal) ||
                !string.Equals(manifest.animationKey, animationKey, StringComparison.Ordinal))
            {
                source = null;
                return false;
            }

            float pixelsPerUnit = Mathf.Max(1f, manifest.pixelsPerUnit);
            var atlases = new Texture2D[manifest.pages.Length];
            for (int index = 0; index < manifest.pages.Length; index++)
            {
                string pageName = System.IO.Path.GetFileNameWithoutExtension(manifest.pages[index]);
                atlases[index] = Resources.Load<Texture2D>(resourcePath + "/" + pageName);
                if (atlases[index] == null)
                {
                    source = null;
                    return false;
                }
            }

            var frames = new DuelSpriteFrame[manifest.frames.Length];
            var durations = new float[manifest.frames.Length];
            CharacterPresentation presentation = unitPresentation.TryGetValue(
                sourceUnitId,
                out CharacterPresentation configuredPresentation)
                    ? configuredPresentation
                    : CharacterPresentation.Default;
            for (int index = 0; index < manifest.frames.Length; index++)
            {
                FfbeCombatAtlasFrame frame = manifest.frames[index];
                if (frame.page < 0 || frame.page >= atlases.Length)
                {
                    source = null;
                    return false;
                }

                Texture2D atlas = atlases[frame.page];
                Rect rectangle = new Rect(frame.x, frame.y, frame.width, frame.height);
                if (rectangle.xMin < 0f || rectangle.yMin < 0f ||
                    rectangle.xMax > atlas.width || rectangle.yMax > atlas.height ||
                    rectangle.width <= 0f || rectangle.height <= 0f)
                {
                    source = null;
                    return false;
                }

                Sprite sprite = Sprite.Create(
                    atlas,
                    rectangle,
                    new Vector2(0.5f, 0f),
                    pixelsPerUnit,
                    0,
                    SpriteMeshType.FullRect);
                sprite.name = sourceUnitId + "." + animationKey +
                    "." + index.ToString("D4");
                frames[index] = new DuelSpriteFrame(
                    sprite,
                    Vector2.zero,
                    Vector2.zero,
                    0f,
                    false,
                    new Vector2(0f, presentation.contactHeight),
                    showExternalWeapon: false,
                    bodyScale: presentation.scale,
                    groundOffset: presentation.groundOffset,
                    nativeFacesRight: false);
                durations[index] = Mathf.Max(20f, frame.durationMs);
            }

            source = new SourceClip(frames, durations);
            sourceClips.Add(key, source);
            return true;
        }

        private void EnsureCharacterCatalog()
        {
            if (characterCatalogLoaded)
            {
                return;
            }

            characterCatalogLoaded = true;
            TextAsset asset = Resources.Load<TextAsset>(CharacterCatalogResource);
            CharacterSpriteCatalog serialized = asset == null
                ? null
                : JsonUtility.FromJson<CharacterSpriteCatalog>(asset.text);
            if (serialized?.characters == null)
            {
                return;
            }

            foreach (CharacterSpriteEntry entry in serialized.characters)
            {
                if (entry != null &&
                    CharacterIdCodec.TryParse(entry.characterId, out CharacterId characterId) &&
                    !string.IsNullOrWhiteSpace(entry.sourceUnitId))
                {
                    characterUnits[characterId] = entry.sourceUnitId;
                    unitPresentation[entry.sourceUnitId] = new CharacterPresentation(
                        entry.scale,
                        entry.groundOffset,
                        entry.contactHeight);
                }
            }
        }

        private static string AnimationKeyFor(DuelV2Cue cue, PlayerId actor)
        {
            if (cue.Kind == DuelV2MotionKind.Entrance)
            {
                return "2move";
            }

            if (cue.Kind != DuelV2MotionKind.Exchange || !cue.Attacker.HasValue)
            {
                return "standby";
            }

            if (cue.Attacker.Value == actor)
            {
                return "3atk";
            }

            return cue.SourceBeat != null &&
                cue.SourceBeat.Choreography.Outcome == CombatOutcome.Hit
                    ? "dying"
                    : "standby";
        }

        private static string SourceKey(string sourceUnitId, string animationKey)
        {
            return sourceUnitId + "/" + animationKey;
        }

        private sealed class SourceClip
        {
            public SourceClip(
                IReadOnlyList<DuelSpriteFrame> frames,
                IReadOnlyList<float> frameDurationsMs)
            {
                Frames = frames;
                FrameDurationsMs = frameDurationsMs;
            }

            public IReadOnlyList<DuelSpriteFrame> Frames { get; }
            public IReadOnlyList<float> FrameDurationsMs { get; }
        }

        [Serializable]
        private sealed class FfbeCombatAtlasManifest
        {
            public string sourceUnitId;
            public string animationKey;
            public int pixelsPerUnit;
            public string[] pages;
            public FfbeCombatAtlasFrame[] frames;
        }

        [Serializable]
        private sealed class FfbeCombatAtlasFrame
        {
            public int page;
            public int x;
            public int y;
            public int width;
            public int height;
            public int durationMs;
        }

        [Serializable]
        private sealed class CharacterSpriteCatalog
        {
            public CharacterSpriteEntry[] characters;
        }

        [Serializable]
        private sealed class CharacterSpriteEntry
        {
            public string characterId;
            public string sourceUnitId;
            public float scale = 1f;
            public float groundOffset;
            public float contactHeight = 1.65f;
        }

        private readonly struct CharacterPresentation
        {
            public static readonly CharacterPresentation Default =
                new CharacterPresentation(1f, 0f, 1.65f);

            public CharacterPresentation(float scale, float groundOffset, float contactHeight)
            {
                this.scale = scale > 0f ? scale : 1f;
                this.groundOffset = groundOffset;
                this.contactHeight = contactHeight > 0f ? contactHeight : 1.65f;
            }

            public readonly float scale;
            public readonly float groundOffset;
            public readonly float contactHeight;
        }
    }
}
