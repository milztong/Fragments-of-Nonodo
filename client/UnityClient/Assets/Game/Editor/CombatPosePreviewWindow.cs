using System;
using System.Collections.Generic;
using System.Linq;
using StickCardRoguelike.Content;
using StickCardRoguelike.Domain;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace StickCardRoguelike.UnityClient.Editor
{
    internal enum CombatPosePreviewMode
    {
        Attack,
        Defense,
        Combat,
        Combo,
        Sequence
    }

    internal enum CombatPreviewPhase
    {
        Anticipation,
        Strike,
        Impact,
        Reaction,
        Recovery
    }

    internal enum CombatPreviewViewportMode
    {
        GameView,
        Landscape,
        Portrait
    }

    internal readonly struct CombatPreviewViewportSpec
    {
        public CombatPreviewViewportSpec(Vector2Int screenSize, Vector2Int textureSize)
        {
            ScreenSize = screenSize;
            TextureSize = textureSize;
        }

        public Vector2Int ScreenSize { get; }
        public Vector2Int TextureSize { get; }
        public float Aspect => ScreenSize.x / (float)Mathf.Max(1, ScreenSize.y);
    }

    internal static class CombatPreviewViewportResolver
    {
        private static readonly Vector2Int LandscapeSize = new Vector2Int(1920, 1080);
        private static readonly Vector2Int PortraitSize = new Vector2Int(1080, 1920);

        internal static CombatPreviewViewportSpec Resolve(
            CombatPreviewViewportMode mode,
            Vector2 gameViewSize,
            int maximumTextureDimension = 960)
        {
            Vector2Int screenSize;
            switch (mode)
            {
                case CombatPreviewViewportMode.Portrait:
                    screenSize = PortraitSize;
                    break;
                case CombatPreviewViewportMode.Landscape:
                    screenSize = LandscapeSize;
                    break;
                default:
                    screenSize = gameViewSize.x > 0f && gameViewSize.y > 0f
                        ? new Vector2Int(
                            Mathf.Max(1, Mathf.RoundToInt(gameViewSize.x)),
                            Mathf.Max(1, Mathf.RoundToInt(gameViewSize.y)))
                        : LandscapeSize;
                    break;
            }

            int maximum = Mathf.Max(64, maximumTextureDimension);
            float scale = Mathf.Min(1f, maximum / (float)Mathf.Max(screenSize.x, screenSize.y));
            var textureSize = new Vector2Int(
                Mathf.Max(1, Mathf.RoundToInt(screenSize.x * scale)),
                Mathf.Max(1, Mathf.RoundToInt(screenSize.y * scale)));
            return new CombatPreviewViewportSpec(screenSize, textureSize);
        }
    }

    internal readonly struct CombatPreviewFrame
    {
        public CombatPreviewFrame(CombatPreviewPhase phase, float progress)
        {
            Phase = phase;
            Progress = Mathf.Clamp01(progress);
        }

        public CombatPreviewPhase Phase { get; }
        public float Progress { get; }
    }

    internal static class CombatPreviewTimeline
    {
        public static CombatPreviewFrame Sample(float normalizedProgress)
        {
            float progress = Mathf.Clamp01(normalizedProgress);
            if (progress < 0.22f)
            {
                return Segment(CombatPreviewPhase.Anticipation, progress, 0f, 0.22f);
            }

            if (progress < 0.55f)
            {
                return Segment(CombatPreviewPhase.Strike, progress, 0.22f, 0.55f);
            }

            if (progress < 0.68f)
            {
                return Segment(CombatPreviewPhase.Impact, progress, 0.55f, 0.68f);
            }

            if (progress < 0.88f)
            {
                return Segment(CombatPreviewPhase.Reaction, progress, 0.68f, 0.88f);
            }

            return Segment(CombatPreviewPhase.Recovery, progress, 0.88f, 1f);
        }

        private static CombatPreviewFrame Segment(
            CombatPreviewPhase phase,
            float progress,
            float start,
            float end)
        {
            return new CombatPreviewFrame(phase, (progress - start) / (end - start));
        }
    }

    internal readonly struct CombatComboPreviewFrame
    {
        public CombatComboPreviewFrame(
            int beatIndex,
            int beatCount,
            CombatPreviewFrame combatFrame)
        {
            BeatIndex = beatIndex;
            BeatCount = beatCount;
            CombatFrame = combatFrame;
        }

        public int BeatIndex { get; }
        public int BeatCount { get; }
        public CombatPreviewFrame CombatFrame { get; }
        public bool IsFinisher => BeatIndex == BeatCount - 1;
    }

    internal static class CombatComboPreviewTimeline
    {
        public static CombatComboPreviewFrame Sample(float normalizedProgress, int beatCount)
        {
            if (beatCount < 2 || beatCount > 5)
            {
                throw new ArgumentOutOfRangeException(nameof(beatCount));
            }

            float progress = Mathf.Clamp01(normalizedProgress);
            float scaled = progress * beatCount;
            int beatIndex = progress >= 1f
                ? beatCount - 1
                : Mathf.Min(beatCount - 1, Mathf.FloorToInt(scaled));
            float beatProgress = progress >= 1f ? 1f : scaled - beatIndex;
            return new CombatComboPreviewFrame(
                beatIndex,
                beatCount,
                CombatPreviewTimeline.Sample(beatProgress));
        }
    }

    internal readonly struct ResolvedSequencePreviewFrame
    {
        public ResolvedSequencePreviewFrame(
            int beatIndex,
            int beatCount,
            CombatPreviewFrame combatFrame)
        {
            BeatIndex = beatIndex;
            BeatCount = beatCount;
            CombatFrame = combatFrame;
        }

        public int BeatIndex { get; }
        public int BeatCount { get; }
        public CombatPreviewFrame CombatFrame { get; }
    }

    internal static class ResolvedSequencePreviewTimeline
    {
        public static ResolvedSequencePreviewFrame Sample(
            float normalizedProgress,
            int beatCount)
        {
            if (beatCount <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(beatCount));
            }

            float progress = Mathf.Clamp01(normalizedProgress);
            float scaled = progress * beatCount;
            int beatIndex = progress >= 1f
                ? beatCount - 1
                : Mathf.Min(beatCount - 1, Mathf.FloorToInt(scaled));
            float beatProgress = progress >= 1f ? 1f : scaled - beatIndex;
            return new ResolvedSequencePreviewFrame(
                beatIndex,
                beatCount,
                CombatPreviewTimeline.Sample(beatProgress));
        }
    }

    internal sealed class CombatPosePreviewModel
    {
        private static readonly CombatMotion[] SwordMotions =
        {
            CombatMotion.SwordHorizontalSlash,
            CombatMotion.SwordReverseSlash,
            CombatMotion.SwordRisingSlash,
            CombatMotion.SwordOverheadSlash,
            CombatMotion.SwordDashThrust,
            CombatMotion.SwordComboFinisher
        };

        private static readonly CombatMotion[] StaffMotions =
        {
            CombatMotion.MagicBolt,
            CombatMotion.MagicBurst,
            CombatMotion.MagicVoidLance,
            CombatMotion.MagicChainPulse,
            CombatMotion.MagicShadowLance,
            CombatMotion.MagicFinisher
        };

        public CombatPoseFamily Family { get; private set; } = CombatPoseFamily.OneHandedSword;
        public CombatPoseFamily OpponentFamily { get; private set; } = CombatPoseFamily.OneHandedSword;
        public CombatPosePreviewMode Mode { get; set; } = CombatPosePreviewMode.Attack;
        public CombatMotion Motion { get; private set; } = CombatMotion.SwordHorizontalSlash;
        public DefenseType Defense { get; set; } = DefenseType.Parry;
        public CombatOutcome Outcome { get; set; } = CombatOutcome.Hit;
        public int ComboLength { get; private set; } = 5;
        public CombatPreviewScenario SequenceScenario { get; private set; } =
            CombatPreviewScenario.CounterChain;
        public float Progress { get; private set; }
        public bool IsPlaying { get; set; }

        public CombatMotion[] AvailableMotions =>
            Family == CombatPoseFamily.StaffCasting ? StaffMotions : SwordMotions;

        public void SetFamily(CombatPoseFamily family)
        {
            if (family == CombatPoseFamily.Automatic)
            {
                throw new ArgumentOutOfRangeException(nameof(family));
            }

            Family = family;
            CombatMotion[] available = AvailableMotions;
            if (Array.IndexOf(available, Motion) < 0)
            {
                Motion = available[0];
            }
        }

        public void SetMotion(CombatMotion motion)
        {
            if (Array.IndexOf(AvailableMotions, motion) < 0)
            {
                throw new InvalidOperationException(
                    "Motion '" + motion + "' is not available for '" + Family + "'.");
            }

            Motion = motion;
        }

        public void SetOpponentFamily(CombatPoseFamily family)
        {
            if (family == CombatPoseFamily.Automatic)
            {
                throw new ArgumentOutOfRangeException(nameof(family));
            }

            OpponentFamily = family;
        }

        public void SetProgress(float progress)
        {
            Progress = Mathf.Clamp01(progress);
        }

        public void SetComboLength(int comboLength)
        {
            if (comboLength < 2 || comboLength > 5)
            {
                throw new ArgumentOutOfRangeException(nameof(comboLength));
            }

            ComboLength = comboLength;
        }

        public void SetSequenceScenario(CombatPreviewScenario scenario)
        {
            if (scenario == CombatPreviewScenario.BossTransformation)
            {
                throw new ArgumentException(
                    "The transformation has no combat beats.",
                    nameof(scenario));
            }

            SequenceScenario = scenario;
        }

        public CombatMotion ComboMotionAt(int beatIndex)
        {
            if (beatIndex < 0 || beatIndex >= ComboLength)
            {
                throw new ArgumentOutOfRangeException(nameof(beatIndex));
            }

            bool staff = Family == CombatPoseFamily.StaffCasting;
            if (beatIndex == ComboLength - 1)
            {
                return staff
                    ? CombatMotion.MagicFinisher
                    : CombatMotion.SwordComboFinisher;
            }

            if (staff)
            {
                CombatMotion[] sequence =
                {
                    CombatMotion.MagicBolt,
                    CombatMotion.MagicChainPulse,
                    CombatMotion.MagicShadowLance,
                    CombatMotion.MagicVoidLance
                };
                return sequence[beatIndex % sequence.Length];
            }

            CombatMotion[] swordSequence =
            {
                CombatMotion.SwordHorizontalSlash,
                CombatMotion.SwordReverseSlash,
                CombatMotion.SwordRisingSlash,
                CombatMotion.SwordOverheadSlash
            };
            return swordSequence[beatIndex % swordSequence.Length];
        }

        public void Advance(float deltaTime, float cycleDuration)
        {
            if (!IsPlaying || deltaTime <= 0f || cycleDuration <= 0f)
            {
                return;
            }

            Progress = Mathf.Repeat(Progress + deltaTime / cycleDuration, 1f);
        }

        public void Reset()
        {
            Progress = 0f;
            IsPlaying = false;
        }

        public WeaponClassId WeaponClassId
        {
            get
            {
                switch (Family)
                {
                    case CombatPoseFamily.Greatsword:
                        return WeaponClassIds.Greatsword;
                    case CombatPoseFamily.StaffCasting:
                        return WeaponClassIds.Staff;
                    default:
                        return WeaponClassIds.OneHandedSword;
                }
            }
        }

        public CharacterId CharacterId => Family == CombatPoseFamily.StaffCasting
            ? CharacterId.Lasswell
            : CharacterId.Rain;

        public WeaponClassId OpponentWeaponClassId => WeaponClassFor(OpponentFamily);

        public CharacterId OpponentCharacterId =>
            OpponentFamily == CombatPoseFamily.StaffCasting
                ? CharacterId.Lasswell
                : CharacterId.Rain;

        private static WeaponClassId WeaponClassFor(CombatPoseFamily family)
        {
            switch (family)
            {
                case CombatPoseFamily.Greatsword:
                    return WeaponClassIds.Greatsword;
                case CombatPoseFamily.StaffCasting:
                    return WeaponClassIds.Staff;
                default:
                    return WeaponClassIds.OneHandedSword;
            }
        }
    }

    public sealed class CombatPosePreviewWindow : EditorWindow
    {
        private static readonly string[] FamilyLabels =
        {
            "Einhandschwert",
            "Großschwert",
            "Magiestab"
        };

        private static readonly CombatPreviewScenario[] SequenceScenarios =
        {
            CombatPreviewScenario.CounterChain,
            CombatPreviewScenario.FiveHitCombo,
            CombatPreviewScenario.BossCombo,
            CombatPreviewScenario.Greatsword,
            CombatPreviewScenario.BonusDamage,
            CombatPreviewScenario.Healing,
            CombatPreviewScenario.LifeSteal,
            CombatPreviewScenario.Critical,
            CombatPreviewScenario.Bleed,
            CombatPreviewScenario.Poison,
            CombatPreviewScenario.LifeDrain,
            CombatPreviewScenario.Shield
        };

        private static readonly string[] SequenceScenarioLabels =
        {
            "Konterkette",
            "5er-Combo",
            "Boss-Combo",
            "Großschwert",
            "Bonus-Schaden",
            "Heilung",
            "Lebensraub (Karte)",
            "Kritischer Treffer",
            "Blutung",
            "Gift",
            "Lebensraub (Build)",
            "Schild"
        };

        private static readonly string[] AudioCueLabels =
        {
            "Schwert – Ausholen",
            "Schwert – Schwung",
            "Magie – Aufladen",
            "Magie – Freigabe",
            "Treffer",
            "Konter",
            "Finisher",
            "Phasenwechsel"
        };

        private readonly CombatPosePreviewModel model = new CombatPosePreviewModel();
        private GameObject previewRoot;
        private Camera previewCamera;
        private RenderTexture previewTexture;
        private ICombatActorRig actorRig;
        private ICombatActorRig opponentRig;
        private CombatCameraRig combatCamera;
        private CombatVfxDirector combatVfx;
        private CombatEffectVfxDirector effectVfx;
        private CombatDirectionSettingsAsset directionSettings;
        private CombatPresentationStyleAsset presentationStyle;
        private CombatHudView previewHud;
        private RectTransform previewActorLayer;
        private CombatPreview resolvedPreview;
        private CombatPreviewViewportMode viewportMode = CombatPreviewViewportMode.GameView;
        private CombatPreviewViewportSpec viewport;
        private Vector2 lastGameViewSize;
        private double lastUpdateTime;
        private float cycleDuration = 1.2f;
        private bool audioPreviewExpanded = true;
        private CombatSound audioPreviewSound = CombatSound.Impact;
        private int audioPreviewVariation;
        private string audioPreviewMessage = string.Empty;
        private MessageType audioPreviewMessageType = MessageType.Info;

        [MenuItem("Tools/Stick Card Roguelike/Kampfpose Vorschau")]
        public static void Open()
        {
            var window = GetWindow<CombatPosePreviewWindow>();
            window.titleContent = new GUIContent("Kampfpose Vorschau");
            window.minSize = new Vector2(620f, 600f);
            window.Show();
        }

        private void OnEnable()
        {
            lastUpdateTime = EditorApplication.timeSinceStartup;
            EditorApplication.update += OnEditorUpdate;
            BuildPreview();
        }

        private void OnDisable()
        {
            EditorApplication.update -= OnEditorUpdate;
            CombatAudioPreviewPlayer.Stop();
            DestroyPreview();
        }

        private void OnInspectorUpdate()
        {
            ApplyPose();
            Repaint();
        }

        private void OnGUI()
        {
            EnsurePreview();
            EditorGUILayout.Space(8f);
            EditorGUILayout.LabelField("Waffen-Pose Vorschau", EditorStyles.boldLabel);
            EditorGUILayout.HelpBox(
                "Verwendet das echte Kampf-Rig und die Werte aus der DefaultCombatPoseLibrary.",
                MessageType.Info);

            DrawViewportSelection();

            DrawLibrarySelection();
            EditorGUILayout.Space(5f);

            int selectedFamily = Mathf.Max(0, (int)model.Family - 1);
            int nextFamily = GUILayout.Toolbar(selectedFamily, FamilyLabels);
            if (nextFamily != selectedFamily)
            {
                model.SetFamily((CombatPoseFamily)(nextFamily + 1));
                RebuildPreview();
            }

            int selectedMode = GUILayout.Toolbar(
                (int)model.Mode,
                new[] { "Angriff", "Abwehr", "Kampf", "Combo", "Sequenz" });
            if (selectedMode != (int)model.Mode)
            {
                model.Mode = (CombatPosePreviewMode)selectedMode;
                model.Reset();
                RebuildPreview();
                cycleDuration = SuggestedCycleDuration();
            }

            if (model.Mode == CombatPosePreviewMode.Attack)
            {
                DrawMotionSelection();
            }
            else if (model.Mode == CombatPosePreviewMode.Defense)
            {
                model.Defense = (DefenseType)EditorGUILayout.EnumPopup(
                    "Verteidigung",
                    model.Defense);
            }
            else if (model.Mode == CombatPosePreviewMode.Combat)
            {
                DrawMotionSelection();
                DrawCombatSelection();
            }
            else if (model.Mode == CombatPosePreviewMode.Combo)
            {
                DrawComboSelection();
            }
            else
            {
                DrawResolvedSequenceSelection();
            }

            cycleDuration = EditorGUILayout.Slider(
                "Zyklusdauer",
                cycleDuration,
                0.25f,
                8f);
            float nextProgress = EditorGUILayout.Slider(
                "Fortschritt",
                model.Progress,
                0f,
                1f);
            if (!Mathf.Approximately(nextProgress, model.Progress))
            {
                model.SetProgress(nextProgress);
                model.IsPlaying = false;
            }

            DrawPlaybackButtons();
            ApplyPose();
            DrawPreview();
        }

        private void DrawViewportSelection()
        {
            int selected = GUILayout.Toolbar(
                (int)viewportMode,
                new[] { "Game View", "Querformat", "Hochformat" });
            if (selected != (int)viewportMode)
            {
                viewportMode = (CombatPreviewViewportMode)selected;
                RebuildPreview();
            }

            EditorGUILayout.LabelField(
                "Simulierte Auflösung",
                viewport.ScreenSize.x + " × " + viewport.ScreenSize.y);
        }

        private void DrawLibrarySelection()
        {
            CombatPoseLibraryAsset library = Resources.Load<CombatPoseLibraryAsset>(
                CombatPoseProfileCatalog.LibraryResourcePath);
            using (new EditorGUI.DisabledScope(true))
            {
                EditorGUILayout.ObjectField(
                    "Pose-Bibliothek",
                    library,
                    typeof(CombatPoseLibraryAsset),
                    false);
            }

            using (new EditorGUI.DisabledScope(library == null))
            {
                if (GUILayout.Button("Bibliothek im Inspector öffnen"))
                {
                    Selection.activeObject = library;
                    EditorGUIUtility.PingObject(library);
                }
            }

            CombatMotionLibraryAsset motionLibrary =
                Resources.Load<CombatMotionLibraryAsset>(
                    CombatMotionLibraryCatalog.ResourcePath);
            using (new EditorGUI.DisabledScope(true))
            {
                EditorGUILayout.ObjectField(
                    "Motion-Bibliothek",
                    motionLibrary,
                    typeof(CombatMotionLibraryAsset),
                    false);
            }

            using (new EditorGUI.DisabledScope(motionLibrary == null))
            {
                if (GUILayout.Button("Motions im Inspector öffnen"))
                {
                    Selection.activeObject = motionLibrary;
                    EditorGUIUtility.PingObject(motionLibrary);
                }
            }

            CombatEffectVfxSettingsAsset effectSettings =
                Resources.Load<CombatEffectVfxSettingsAsset>(
                    CombatEffectVfxSettingsCatalog.ResourcePath);
            using (new EditorGUI.DisabledScope(true))
            {
                EditorGUILayout.ObjectField(
                    "Effekt-Einstellungen",
                    effectSettings,
                    typeof(CombatEffectVfxSettingsAsset),
                    false);
            }

            using (new EditorGUI.DisabledScope(effectSettings == null))
            {
                if (GUILayout.Button("Effekte im Inspector öffnen"))
                {
                    Selection.activeObject = effectSettings;
                    EditorGUIUtility.PingObject(effectSettings);
                }
            }

            CombatDirectionSettingsAsset direction =
                Resources.Load<CombatDirectionSettingsAsset>(
                    CombatDirectionSettingsCatalog.ResourcePath);
            using (new EditorGUI.DisabledScope(true))
            {
                EditorGUILayout.ObjectField(
                    "Kampfregie",
                    direction,
                    typeof(CombatDirectionSettingsAsset),
                    false);
            }

            using (new EditorGUI.DisabledScope(direction == null))
            {
                if (GUILayout.Button("Kampfregie im Inspector öffnen"))
                {
                    Selection.activeObject = direction;
                    EditorGUIUtility.PingObject(direction);
                }
            }

            CombatAudioSettingsAsset audio =
                Resources.Load<CombatAudioSettingsAsset>(
                    CombatAudioSettingsCatalog.ResourcePath);
            using (new EditorGUI.DisabledScope(true))
            {
                EditorGUILayout.ObjectField(
                    "Kampf-Audio",
                    audio,
                    typeof(CombatAudioSettingsAsset),
                    false);
            }

            using (new EditorGUI.DisabledScope(audio == null))
            {
                if (GUILayout.Button("Kampf-Audio im Inspector öffnen"))
                {
                    Selection.activeObject = audio;
                    EditorGUIUtility.PingObject(audio);
                }
            }

            DrawAudioPreview(audio);

            CombatPresentationStyleAsset presentation =
                Resources.Load<CombatPresentationStyleAsset>(
                    CombatPresentationStyleCatalog.ResourcePath);
            using (new EditorGUI.DisabledScope(true))
            {
                EditorGUILayout.ObjectField(
                    "Arena, HUD und Phasen",
                    presentation,
                    typeof(CombatPresentationStyleAsset),
                    false);
            }

            using (new EditorGUI.DisabledScope(presentation == null))
            {
                if (GUILayout.Button("Präsentationsstil im Inspector öffnen"))
                {
                    Selection.activeObject = presentation;
                    EditorGUIUtility.PingObject(presentation);
                }
            }

            BattleScreenLayoutAsset battleLayout =
                Resources.Load<BattleScreenLayoutAsset>(
                    BattleScreenLayoutCatalog.ResourcePath);
            using (new EditorGUI.DisabledScope(true))
            {
                EditorGUILayout.ObjectField(
                    "Planungs-Layout",
                    battleLayout,
                    typeof(BattleScreenLayoutAsset),
                    false);
            }

            using (new EditorGUI.DisabledScope(battleLayout == null))
            {
                if (GUILayout.Button("Planungs-Layout im Inspector öffnen"))
                {
                    Selection.activeObject = battleLayout;
                    EditorGUIUtility.PingObject(battleLayout);
                }
            }
        }

        private void DrawAudioPreview(CombatAudioSettingsAsset audio)
        {
            audioPreviewExpanded = EditorGUILayout.Foldout(
                audioPreviewExpanded,
                "Audio-Vorschau",
                true);
            if (!audioPreviewExpanded)
            {
                return;
            }

            using (new EditorGUI.IndentLevelScope())
            {
                int nextSound = EditorGUILayout.Popup(
                    "Cue",
                    (int)audioPreviewSound,
                    AudioCueLabels);
                if (nextSound != (int)audioPreviewSound)
                {
                    CombatAudioPreviewPlayer.Stop();
                    audioPreviewSound = (CombatSound)nextSound;
                    audioPreviewVariation = 0;
                    audioPreviewMessage = string.Empty;
                }

                int importedCount = audio == null
                    ? 0
                    : audio.ImportedClipCount(audioPreviewSound);
                if (importedCount > 1)
                {
                    audioPreviewVariation = EditorGUILayout.IntSlider(
                        "Clip-Variante",
                        Mathf.Clamp(audioPreviewVariation, 0, importedCount - 1) + 1,
                        1,
                        importedCount) - 1;
                }
                else
                {
                    audioPreviewVariation = 0;
                    EditorGUILayout.LabelField(
                        "Quelle",
                        importedCount == 1
                            ? "Importierter AudioClip"
                            : "Generierter Prototyp-Fallback");
                }

                bool enabled = audio != null && audio.IsEnabled(audioPreviewSound);
                if (audio != null && !enabled)
                {
                    EditorGUILayout.HelpBox(
                        "Dieser Cue ist im Audio-Profil deaktiviert.",
                        MessageType.Warning);
                }

                EditorGUILayout.BeginHorizontal();
                using (new EditorGUI.DisabledScope(!enabled))
                {
                    if (GUILayout.Button("Anhören"))
                    {
                        AudioClip clip = audio.ResolveClip(
                            audioPreviewSound,
                            audioPreviewVariation);
                        if (CombatAudioPreviewPlayer.TryPlay(clip, out string error))
                        {
                            audioPreviewMessage = "Spielt: " + clip.name;
                            audioPreviewMessageType = MessageType.Info;
                        }
                        else
                        {
                            audioPreviewMessage = error;
                            audioPreviewMessageType = MessageType.Error;
                        }
                    }
                }

                if (GUILayout.Button("Stoppen"))
                {
                    CombatAudioPreviewPlayer.Stop();
                    audioPreviewMessage = "Wiedergabe gestoppt.";
                    audioPreviewMessageType = MessageType.Info;
                }
                EditorGUILayout.EndHorizontal();

                if (!string.IsNullOrWhiteSpace(audioPreviewMessage))
                {
                    EditorGUILayout.HelpBox(
                        audioPreviewMessage,
                        audioPreviewMessageType);
                }
            }
        }

        private void DrawMotionSelection()
        {
            CombatMotion[] motions = model.AvailableMotions;
            string[] labels = new string[motions.Length];
            for (int index = 0; index < motions.Length; index++)
            {
                labels[index] = MotionLabel(motions[index]);
            }

            int selected = Mathf.Max(0, Array.IndexOf(motions, model.Motion));
            int next = EditorGUILayout.Popup("Bewegung", selected, labels);
            if (next != selected)
            {
                model.SetMotion(motions[next]);
                model.Reset();
            }
        }

        private void DrawCombatSelection()
        {
            DrawOpponentAndDefenseSelection();
            int outcome = EditorGUILayout.Popup(
                "Ergebnis",
                (int)model.Outcome,
                new[] { "Treffer", "Konter", "Geblockt" });
            model.Outcome = (CombatOutcome)outcome;
        }

        private void DrawComboSelection()
        {
            DrawOpponentAndDefenseSelection();
            int nextLength = EditorGUILayout.IntSlider(
                "Combo-Treffer",
                model.ComboLength,
                2,
                5);
            if (nextLength != model.ComboLength)
            {
                model.SetComboLength(nextLength);
                model.Reset();
                cycleDuration = nextLength * 0.9f;
            }

            CombatComboPreviewFrame frame = CombatComboPreviewTimeline.Sample(
                model.Progress,
                model.ComboLength);
            CombatMotion motion = model.ComboMotionAt(frame.BeatIndex);
            EditorGUILayout.LabelField(
                "Aktueller Treffer",
                (frame.BeatIndex + 1) + " / " + frame.BeatCount + " · " +
                MotionLabel(motion));
        }

        private void DrawOpponentAndDefenseSelection()
        {
            int selectedOpponent = Mathf.Max(0, (int)model.OpponentFamily - 1);
            int nextOpponent = EditorGUILayout.Popup(
                "Gegnerwaffe",
                selectedOpponent,
                FamilyLabels);
            if (nextOpponent != selectedOpponent)
            {
                model.SetOpponentFamily((CombatPoseFamily)(nextOpponent + 1));
                RebuildPreview();
            }

            model.Defense = (DefenseType)EditorGUILayout.EnumPopup(
                "Verteidigung",
                model.Defense);
        }

        private void DrawResolvedSequenceSelection()
        {
            int selected = Mathf.Max(
                0,
                Array.IndexOf(SequenceScenarios, model.SequenceScenario));
            int next = EditorGUILayout.Popup(
                "Aufgelöste Sequenz",
                selected,
                SequenceScenarioLabels);
            if (next != selected)
            {
                model.SetSequenceScenario(SequenceScenarios[next]);
                model.Reset();
                RebuildPreview();
                cycleDuration = SuggestedCycleDuration();
            }

            if (resolvedPreview == null || resolvedPreview.Sequence.Beats.Count == 0)
            {
                EditorGUILayout.HelpBox(
                    "Dieses Szenario enthält keine Kampf-Beats.",
                    MessageType.Warning);
                return;
            }

            ResolvedSequencePreviewFrame frame = ResolvedSequencePreviewTimeline.Sample(
                model.Progress,
                resolvedPreview.Sequence.Beats.Count);
            CombatBeat beat = resolvedPreview.Sequence.Beats[frame.BeatIndex];
            EditorGUILayout.LabelField(
                "Aktueller Beat",
                (frame.BeatIndex + 1) + " / " + frame.BeatCount + " · " +
                PlayerLabel(beat.Choreography.Attacker) + " · " +
                OutcomeLabel(beat.Choreography.Outcome));
            EditorGUILayout.LabelField(
                "Positionszeiger",
                PositionLabel(beat));
            EditorGUILayout.LabelField(
                "Spezialeffekte",
                EffectLabel(beat));
        }

        private float SuggestedCycleDuration()
        {
            if (model.Mode == CombatPosePreviewMode.Combo)
            {
                return model.ComboLength * 0.9f;
            }

            if (model.Mode == CombatPosePreviewMode.Sequence && resolvedPreview != null)
            {
                return Mathf.Clamp(resolvedPreview.Sequence.Beats.Count * 0.9f, 1.2f, 8f);
            }

            return 1.2f;
        }

        private void DrawPlaybackButtons()
        {
            EditorGUILayout.BeginHorizontal();
            if (GUILayout.Button(model.IsPlaying ? "Pause" : "Abspielen"))
            {
                model.IsPlaying = !model.IsPlaying;
                lastUpdateTime = EditorApplication.timeSinceStartup;
            }

            if (GUILayout.Button("Zurücksetzen"))
            {
                model.Reset();
            }
            EditorGUILayout.EndHorizontal();
        }

        private void DrawPreview()
        {
            Rect previewRect = GUILayoutUtility.GetAspectRect(
                viewport.Aspect,
                GUILayout.ExpandWidth(true),
                GUILayout.MaxHeight(560f));
            if (Event.current.type == EventType.Repaint && previewCamera != null)
            {
                previewCamera.Render();
            }

            if (previewTexture != null)
            {
                GUI.DrawTexture(previewRect, previewTexture, ScaleMode.ScaleToFit, false);
            }
        }

        private void OnEditorUpdate()
        {
            if (viewportMode == CombatPreviewViewportMode.GameView)
            {
                Vector2 gameViewSize = Handles.GetMainGameViewSize();
                if (gameViewSize.x > 0f && gameViewSize.y > 0f &&
                    gameViewSize != lastGameViewSize)
                {
                    lastGameViewSize = gameViewSize;
                    RebuildPreview();
                }
            }

            double now = EditorApplication.timeSinceStartup;
            float deltaTime = (float)(now - lastUpdateTime);
            lastUpdateTime = now;
            model.Advance(deltaTime, cycleDuration);
            if (model.IsPlaying)
            {
                ApplyPose();
                Repaint();
            }
        }

        private void EnsurePreview()
        {
            if (previewRoot == null || actorRig == null)
            {
                BuildPreview();
            }
        }

        private void RebuildPreview()
        {
            DestroyPreview();
            BuildPreview();
        }

        private void BuildPreview()
        {
            if (previewRoot != null)
            {
                return;
            }

            presentationStyle = CombatPresentationStyleCatalog.LoadDefault();
            Vector2 gameViewSize = Handles.GetMainGameViewSize();
            lastGameViewSize = gameViewSize;
            viewport = CombatPreviewViewportResolver.Resolve(viewportMode, gameViewSize);
            CombatLayoutProfile layout = presentationStyle.responsiveLayout.Resolve(
                viewport.ScreenSize);
            previewRoot = new GameObject("Combat Pose Preview")
            {
                hideFlags = HideFlags.HideAndDontSave
            };

            var cameraObject = new GameObject("Preview Camera", typeof(Camera))
            {
                hideFlags = HideFlags.HideAndDontSave
            };
            cameraObject.transform.SetParent(previewRoot.transform, false);
            previewCamera = cameraObject.GetComponent<Camera>();
            previewCamera.orthographic = true;
            previewCamera.orthographicSize = layout.referenceResolution.y * 0.005f;
            previewCamera.nearClipPlane = 0.1f;
            previewCamera.farClipPlane = 50f;
            previewCamera.transform.localPosition = new Vector3(0f, 0f, -10f);
            previewCamera.clearFlags = CameraClearFlags.SolidColor;
            previewCamera.backgroundColor = presentationStyle.arena.background;

            previewTexture = new RenderTexture(
                viewport.TextureSize.x,
                viewport.TextureSize.y,
                16,
                RenderTextureFormat.ARGB32)
            {
                name = "Combat Pose Preview Texture",
                hideFlags = HideFlags.HideAndDontSave
            };
            previewCamera.targetTexture = previewTexture;

            var canvasObject = new GameObject(
                "Preview Canvas",
                typeof(RectTransform),
                typeof(Canvas))
            {
                hideFlags = HideFlags.HideAndDontSave
            };
            canvasObject.transform.SetParent(previewRoot.transform, false);
            Canvas canvas = canvasObject.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;
            canvas.worldCamera = previewCamera;
            canvas.sortingOrder = 1;
            RectTransform canvasRect = canvasObject.GetComponent<RectTransform>();
            canvasRect.sizeDelta = layout.referenceResolution;
            canvasRect.localScale = Vector3.one * 0.01f;

            RectTransform farBackground = CreateLayer(canvasRect, "Far Background");
            RectTransform nearBackground = CreateLayer(canvasRect, "Near Background");
            CreatePreviewStage(farBackground, nearBackground, presentationStyle, layout);
            RectTransform cameraStage = CreateLayer(canvasRect, "Combat Camera Stage");
            cameraStage.anchorMin = layout.cameraStageAnchorMin;
            cameraStage.anchorMax = layout.cameraStageAnchorMax;
            RectTransform actorLayer = CreateLayer(cameraStage, "Actor Layer");
            previewActorLayer = actorLayer;
            combatCamera = new CombatCameraRig(cameraStage, farBackground, nearBackground);

            resolvedPreview = model.Mode == CombatPosePreviewMode.Sequence
                ? CombatPreviewScenarioFactory.Create(
                    model.CharacterId,
                    model.SequenceScenario)
                : null;
            WeaponVisualSpec weapon = resolvedPreview == null
                ? WeaponVisualCatalog.ForWeaponClass(model.WeaponClassId)
                : resolvedPreview.PlayerOneWeapon;
            CharacterId actorClass = resolvedPreview == null
                ? model.CharacterId
                : resolvedPreview.AttackerCharacterId;
            actorRig = new StickFigureRig(
                actorLayer,
                "Preview Attacker",
                actorClass,
                layout.playerHome,
                false,
                presentationStyle.arena.player,
                weapon);
            WeaponVisualSpec opponentWeapon = resolvedPreview == null
                ? WeaponVisualCatalog.ForWeaponClass(model.OpponentWeaponClassId)
                : resolvedPreview.PlayerTwoWeapon;
            CharacterId opponentClass = resolvedPreview == null
                ? model.OpponentCharacterId
                : resolvedPreview.DefenderCharacterId;
            opponentRig = new StickFigureRig(
                actorLayer,
                "Preview Defender",
                opponentClass,
                layout.enemyHome,
                true,
                presentationStyle.arena.enemy,
                opponentWeapon);
            previewHud = new CombatHudView(canvasRect, presentationStyle, layout);
            previewHud.Begin(
                BattleRules.StartingHealth,
                BattleRules.StartingHealth,
                BattleRules.StartingHealth,
                actorClass,
                opponentClass);
            combatVfx = new CombatVfxDirector(actorLayer);
            effectVfx = new CombatEffectVfxDirector(actorLayer);
            directionSettings = CombatDirectionSettingsCatalog.LoadDefault();
            ApplyPose();
        }

        private static RectTransform CreateLayer(RectTransform parent, string name)
        {
            var layerObject = new GameObject(name, typeof(RectTransform))
            {
                hideFlags = HideFlags.HideAndDontSave
            };
            layerObject.transform.SetParent(parent, false);
            RectTransform layer = layerObject.GetComponent<RectTransform>();
            layer.anchorMin = Vector2.zero;
            layer.anchorMax = Vector2.one;
            layer.offsetMin = Vector2.zero;
            layer.offsetMax = Vector2.zero;
            return layer;
        }

        private static void CreatePreviewStage(
            RectTransform farBackground,
            RectTransform nearBackground,
            CombatPresentationStyleAsset style,
            CombatLayoutProfile layout)
        {
            Image horizon = CreatePreviewImage(
                farBackground,
                "Preview Horizon",
                style.arena.horizon);
            horizon.rectTransform.anchorMin = layout.horizonAnchorMin;
            horizon.rectTransform.anchorMax = layout.horizonAnchorMax;
            horizon.rectTransform.offsetMin = Vector2.zero;
            horizon.rectTransform.offsetMax = Vector2.zero;

            Image floor = CreatePreviewImage(
                nearBackground,
                "Preview Floor",
                style.arena.floor);
            floor.rectTransform.anchorMin = layout.floorAnchorMin;
            floor.rectTransform.anchorMax = layout.floorAnchorMax;
            floor.rectTransform.offsetMin = Vector2.zero;
            floor.rectTransform.offsetMax = Vector2.zero;
        }

        private static Image CreatePreviewImage(
            RectTransform parent,
            string name,
            Color color)
        {
            var imageObject = new GameObject(name, typeof(RectTransform), typeof(Image))
            {
                hideFlags = HideFlags.HideAndDontSave
            };
            imageObject.transform.SetParent(parent, false);
            Image image = imageObject.GetComponent<Image>();
            image.color = color;
            image.raycastTarget = false;
            return image;
        }

        private void ApplyPose()
        {
            if (actorRig == null || opponentRig == null)
            {
                return;
            }

            actorRig.ResetPose();
            opponentRig.ResetPose();
            actorRig.SetEyeGlow(0f);
            opponentRig.SetEyeGlow(0f);
            actorRig.SetContactGlow(0f);
            opponentRig.SetContactGlow(0f);
            previewActorLayer.anchoredPosition = Vector2.zero;
            combatCamera.Reset();
            combatVfx.Reset();
            effectVfx.Reset();
            if (model.Mode == CombatPosePreviewMode.Defense)
            {
                actorRig.SetDefensePose(model.Progress, model.Defense);
                actorRig.SetWeaponTrail(0f);
                return;
            }

            if (model.Mode == CombatPosePreviewMode.Sequence)
            {
                ApplyResolvedSequence();
                return;
            }

            CombatPoseProfile pose = CombatPoseProfileCatalog.Resolve(
                model.Family,
                model.Motion);
            if (model.Mode == CombatPosePreviewMode.Combat)
            {
                ApplyCombatPose(
                    actorRig,
                    opponentRig,
                    pose,
                    CombatPreviewTimeline.Sample(model.Progress),
                    model.Motion,
                    model.Outcome,
                    model.Defense,
                    0f,
                    null);
                return;
            }

            if (model.Mode == CombatPosePreviewMode.Combo)
            {
                ApplyComboPose();
                return;
            }

            float distance = model.Family == CombatPoseFamily.StaffCasting ? 24f : 230f;
            actorRig.SetAdvance(model.Progress, distance, pose);
            actorRig.SetAttackPose(model.Progress, pose);
            actorRig.SetWeaponTrail(Mathf.Sin(model.Progress * Mathf.PI));
        }

        private void ApplyComboPose()
        {
            CombatComboPreviewFrame comboFrame = CombatComboPreviewTimeline.Sample(
                model.Progress,
                model.ComboLength);
            CombatMotion motion = model.ComboMotionAt(comboFrame.BeatIndex);
            CombatPoseProfile pose = CombatPoseProfileCatalog.Resolve(model.Family, motion);
            float stageTravel = model.Family == CombatPoseFamily.StaffCasting ? 18f : 44f;
            previewActorLayer.anchoredPosition = new Vector2(
                comboFrame.BeatIndex * stageTravel,
                0f);
            ApplyCombatPose(
                actorRig,
                opponentRig,
                pose,
                comboFrame.CombatFrame,
                motion,
                CombatOutcome.Hit,
                model.Defense,
                comboFrame.BeatIndex * stageTravel,
                null);
        }

        private void ApplyResolvedSequence()
        {
            if (resolvedPreview == null || resolvedPreview.Sequence.Beats.Count == 0)
            {
                return;
            }

            ResolvedSequencePreviewFrame frame = ResolvedSequencePreviewTimeline.Sample(
                model.Progress,
                resolvedPreview.Sequence.Beats.Count);
            CombatBeat beat = resolvedPreview.Sequence.Beats[frame.BeatIndex];
            CombatMotionProfile motion = ResolveSequenceMotion(beat);
            float stageOffset = ResolveCommittedStageTravel(frame.BeatIndex);
            previewActorLayer.anchoredPosition = new Vector2(stageOffset, 0f);
            ICombatActorRig attacker = beat.Choreography.Attacker == PlayerId.PlayerOne
                ? actorRig
                : opponentRig;
            ICombatActorRig defender = beat.Choreography.Defender == PlayerId.PlayerOne
                ? actorRig
                : opponentRig;
            ApplyCombatPose(
                attacker,
                defender,
                motion.PoseProfile,
                frame.CombatFrame,
                motion.Motion,
                beat.Choreography.Outcome,
                beat.Choreography.DefenseType,
                stageOffset,
                beat);
        }

        private float ResolveCommittedStageTravel(int beforeBeatIndex)
        {
            float travel = 0f;
            for (int index = 0; index < beforeBeatIndex; index++)
            {
                CombatBeat previous = resolvedPreview.Sequence.Beats[index];
                if (!previous.ContinuesIntoNext)
                {
                    continue;
                }

                CombatMotionProfile motion = ResolveSequenceMotion(previous);
                ICombatActorRig attacker = previous.Choreography.Attacker == PlayerId.PlayerOne
                    ? actorRig
                    : opponentRig;
                travel += attacker.FacingDirection * motion.StageTravel;
            }

            return travel;
        }

        private CombatMotionProfile ResolveSequenceMotion(CombatBeat beat)
        {
            if (beat.Choreography.Attacker == PlayerId.PlayerTwo &&
                resolvedPreview.EnemyPhase != null &&
                resolvedPreview.DefenderCharacterId == CharacterId.Lasswell)
            {
                return BossMotionCatalog.Resolve(beat);
            }

            WeaponVisualSpec weapon = beat.Choreography.Attacker == PlayerId.PlayerOne
                ? resolvedPreview.PlayerOneWeapon
                : resolvedPreview.PlayerTwoWeapon;
            return WeaponAnimationProfileCatalog.Resolve(weapon, beat);
        }

        private void ApplyCombatPose(
            ICombatActorRig attacker,
            ICombatActorRig defender,
            CombatPoseProfile pose,
            CombatPreviewFrame frame,
            CombatMotion motion,
            CombatOutcome outcome,
            DefenseType defense,
            float stageOffset,
            CombatBeat resolvedBeat)
        {
            bool arcane = CombatMotionTraits.IsMagic(motion);
            float attackDistance = arcane ? 24f : 350f;
            Vector2 projectileStart = attacker.StagePosition +
                new Vector2(
                    attacker.FacingDirection * directionSettings.projectile.startOffset.x,
                    directionSettings.projectile.startOffset.y);
            Vector2 impactPosition = defender.StagePosition -
                new Vector2(
                    attacker.FacingDirection * directionSettings.projectile.impactOffset.x,
                    -directionSettings.projectile.impactOffset.y);
            float engagementFocus = Mathf.Lerp(
                attacker.StagePosition.x,
                defender.StagePosition.x,
                directionSettings.camera.engagementFocusBlend) + stageOffset;
            float contactFocus =
                (attacker.StagePosition.x + defender.StagePosition.x) * 0.5f + stageOffset;
            CombatVfxProfile vfx = CreatePreviewVfxProfile(motion, outcome);

            switch (frame.Phase)
            {
                case CombatPreviewPhase.Anticipation:
                    attacker.SetAttackPose(
                        frame.Progress * directionSettings.actors.attackWindupPose,
                        pose);
                    defender.SetDefensePose(
                        frame.Progress * directionSettings.actors.defenseWindupPose,
                        defense);
                    combatVfx.SetAnticipation(vfx, frame.Progress, projectileStart);
                    combatCamera.SetShot(
                        engagementFocus,
                        Mathf.Lerp(1f, 1.075f, EaseOut(frame.Progress)),
                        attacker.FacingDirection * Mathf.Lerp(0f, 0.7f, frame.Progress));
                    break;
                case CombatPreviewPhase.Strike:
                    attacker.SetAdvance(frame.Progress, attackDistance, pose);
                    float windup = directionSettings.actors.attackWindupPose;
                    attacker.SetAttackPose(
                        windup + frame.Progress * (1f - windup),
                        pose);
                    attacker.SetWeaponTrail(Mathf.Clamp01(
                        frame.Progress * directionSettings.actors.weaponTrailRamp));
                    defender.SetDefensePose(frame.Progress, defense);
                    combatVfx.SetStrike(
                        vfx,
                        frame.Progress,
                        projectileStart,
                        impactPosition,
                        attacker.FacingDirection);
                    combatCamera.SetShot(
                        Mathf.Lerp(engagementFocus, contactFocus, frame.Progress),
                        Mathf.Lerp(1.075f, 1.14f, frame.Progress),
                        attacker.FacingDirection * Mathf.Lerp(0.7f, 0.1f, frame.Progress));
                    break;
                case CombatPreviewPhase.Impact:
                    attacker.SetAdvance(1f, attackDistance, pose);
                    attacker.SetAttackPose(1f, pose);
                    defender.SetDefensePose(1f, defense);
                    attacker.SetWeaponTrail(1f - frame.Progress);
                    combatVfx.BeginImpact(vfx, impactPosition, attacker.FacingDirection);
                    combatVfx.SetImpact(frame.Progress);
                    attacker.SetContactGlow(1f - frame.Progress);
                    defender.SetContactGlow(1f - frame.Progress);
                    if (outcome == CombatOutcome.Counter)
                    {
                        defender.SetEyeGlow(1f - frame.Progress * 0.35f);
                    }
                    combatCamera.SetShot(
                        contactFocus,
                        directionSettings.ImpactZoom(1f));
                    combatCamera.SetShake(new Vector2(
                        Mathf.Sin(
                            frame.Progress * Mathf.PI *
                            directionSettings.impact.shakeCycles) *
                        directionSettings.impact.shakeStrength * 0.75f *
                        (1f - frame.Progress),
                        0f));
                    break;
                case CombatPreviewPhase.Reaction:
                    ApplyReaction(
                        attacker,
                        defender,
                        pose,
                        frame.Progress,
                        attackDistance,
                        contactFocus,
                        outcome,
                        defense);
                    break;
                default:
                    ApplyRecovery(
                        attacker,
                        defender,
                        pose,
                        frame.Progress,
                        attackDistance,
                        contactFocus,
                        outcome,
                        defense);
                    break;
            }

            if (resolvedBeat != null)
            {
                ApplyResolvedEffects(
                    resolvedBeat,
                    attacker,
                    defender,
                    frame,
                    impactPosition,
                    contactFocus);
            }
        }

        private void ApplyResolvedEffects(
            CombatBeat beat,
            ICombatActorRig attacker,
            ICombatActorRig defender,
            CombatPreviewFrame frame,
            Vector2 impactPosition,
            float contactFocus)
        {
            if (frame.Phase == CombatPreviewPhase.Impact)
            {
                if (beat.Choreography.HasEffect(CombatEffectCueType.Shield))
                {
                    effectVfx.SetShield(frame.Progress, impactPosition, true);
                }

                CombatEffectCueType? impactEffect =
                    CombatEffectVfxPlayback.SelectImpactEffect(beat.Choreography);
                if (impactEffect.HasValue)
                {
                    CombatEffectVfxPlayback.SetImpactEffect(
                        effectVfx,
                        impactEffect.Value,
                        frame.Progress,
                        impactPosition,
                        attacker.FacingDirection);
                }

                return;
            }

            if (frame.Phase != CombatPreviewPhase.Recovery)
            {
                return;
            }

            CombatEffectCue recovery = beat.Choreography.EffectCues.FirstOrDefault(
                cue => cue.Type == CombatEffectCueType.Healing ||
                    cue.Type == CombatEffectCueType.LifeSteal);
            float recoveryEffectEnd = effectVfx.PreviewRecoveryShare;
            if (recovery != null && frame.Progress <= recoveryEffectEnd)
            {
                float progress = Mathf.Clamp01(frame.Progress / recoveryEffectEnd);
                ICombatActorRig target = Actor(recovery.Target);
                Vector2 sourceCenter = defender.StagePosition + new Vector2(0f, 175f);
                Vector2 targetCenter = target.StagePosition + new Vector2(0f, 175f);
                CombatEffectVfxPlayback.SetRecoveryEffect(
                    effectVfx,
                    recovery.Type,
                    progress,
                    sourceCenter,
                    targetCenter);
                float pulse = Mathf.Sin(progress * Mathf.PI);
                target.SetContactGlow(pulse * 0.55f);
                combatCamera.SetShot(
                    target.StagePosition.x + contactFocus * 0.08f,
                    Mathf.Lerp(1.035f, 1.075f, pulse));
            }

            StatusEffectTriggered[] triggers = beat.Step.Events
                .OfType<StatusEffectTriggered>()
                .ToArray();
            if (triggers.Length == 0 || frame.Progress < recoveryEffectEnd)
            {
                return;
            }

            float scaled = Mathf.Clamp01(
                (frame.Progress - recoveryEffectEnd) / (1f - recoveryEffectEnd)) *
                triggers.Length;
            int triggerIndex = Mathf.Min(
                triggers.Length - 1,
                Mathf.FloorToInt(scaled));
            float triggerProgress = frame.Progress >= 1f
                ? 1f
                : scaled - triggerIndex;
            StatusEffectTriggered trigger = triggers[triggerIndex];
            ICombatActorRig statusTarget = Actor(trigger.TargetId);
            Vector2 statusCenter = statusTarget.StagePosition + new Vector2(0f, 175f);
            CombatEffectVfxPlayback.SetStatusEffect(
                effectVfx,
                trigger.StatusType,
                triggerProgress,
                statusCenter,
                statusTarget.FacingDirection);
            float statusPulse = Mathf.Sin(triggerProgress * Mathf.PI);
            statusTarget.SetContactGlow(statusPulse * 0.72f);
            combatCamera.SetShot(
                statusTarget.StagePosition.x,
                Mathf.Lerp(1.04f, 1.09f, statusPulse));
        }

        private ICombatActorRig Actor(PlayerId player)
        {
            return player == PlayerId.PlayerOne ? actorRig : opponentRig;
        }

        private void ApplyReaction(
            ICombatActorRig attacker,
            ICombatActorRig defender,
            CombatPoseProfile pose,
            float progress,
            float attackDistance,
            float contactFocus,
            CombatOutcome outcome,
            DefenseType defense)
        {
            if (outcome == CombatOutcome.Counter)
            {
                attacker.SetAdvance(1f, attackDistance, pose);
                attacker.SetAttackPose(1f - progress * 0.7f, pose);
                attacker.SetCounterRecoil(progress);
                defender.SetDefensePose(1f - progress * 0.35f, defense);
                defender.SetEyeGlow(1f - progress);
            }
            else if (outcome == CombatOutcome.Blocked)
            {
                attacker.SetAdvance(Mathf.Lerp(1f, 0.2f, progress), attackDistance, pose);
                attacker.SetAttackPose(1f - progress * 0.45f, pose);
                attacker.SetCounterRecoil(progress * 0.65f);
                defender.SetDefensePose(1f - progress * 0.18f, defense);
            }
            else
            {
                attacker.SetAdvance(Mathf.Lerp(1f, 0.35f, progress), attackDistance, pose);
                attacker.SetAttackPose(1f - progress * 0.35f, pose);
                defender.SetHitReaction(progress, 1f);
            }

            attacker.SetWeaponTrail(1f - progress);
            combatCamera.SetShot(
                Mathf.Lerp(contactFocus, 0f, EaseOut(progress)),
                Mathf.Lerp(1.14f, 1.04f, EaseOut(progress)));
        }

        private void ApplyRecovery(
            ICombatActorRig attacker,
            ICombatActorRig defender,
            CombatPoseProfile pose,
            float progress,
            float attackDistance,
            float contactFocus,
            CombatOutcome outcome,
            DefenseType defense)
        {
            float inverse = 1f - EaseOut(progress);
            attacker.SetAdvance(inverse * 0.35f, attackDistance, pose);
            attacker.SetAttackPose(inverse * 0.65f, pose);
            if (outcome == CombatOutcome.Hit)
            {
                defender.SetHitReaction(inverse, 1f);
            }
            else
            {
                defender.SetDefensePose(inverse, defense);
            }

            combatCamera.SetShot(
                Mathf.Lerp(contactFocus * 0.25f, 0f, progress),
                Mathf.Lerp(1.04f, 1f, progress));
        }

        private CombatVfxProfile CreatePreviewVfxProfile(
            CombatMotion motion,
            CombatOutcome outcome)
        {
            bool arcane = CombatMotionTraits.IsMagic(motion);
            return new CombatVfxProfile(
                arcane ? CombatVfxStyle.Arcane : CombatVfxStyle.Blade,
                arcane
                    ? new Color(0.9f, 0.48f, 1f, 1f)
                    : new Color(1f, 0.95f, 0.7f, 1f),
                arcane
                    ? new Color(0.35f, 0.12f, 0.95f, 1f)
                    : new Color(1f, 0.5f, 0.16f, 1f),
                motion == CombatMotion.SwordComboFinisher ||
                    motion == CombatMotion.MagicFinisher ? 14 : 8,
                1.2f,
                outcome == CombatOutcome.Counter);
        }

        private static float EaseOut(float value)
        {
            float inverse = 1f - value;
            return 1f - inverse * inverse;
        }

        private void DestroyPreview()
        {
            actorRig = null;
            opponentRig = null;
            combatCamera = null;
            combatVfx = null;
            effectVfx = null;
            directionSettings = null;
            presentationStyle = null;
            previewHud = null;
            previewActorLayer = null;
            resolvedPreview = null;
            if (previewCamera != null)
            {
                previewCamera.targetTexture = null;
            }

            if (previewTexture != null)
            {
                previewTexture.Release();
                DestroyImmediate(previewTexture);
            }

            if (previewRoot != null)
            {
                DestroyImmediate(previewRoot);
            }

            previewTexture = null;
            previewCamera = null;
            previewRoot = null;
        }

        private static string MotionLabel(CombatMotion motion)
        {
            switch (motion)
            {
                case CombatMotion.SwordHorizontalSlash:
                    return "Horizontaler Hieb";
                case CombatMotion.SwordReverseSlash:
                    return "Rückschwung";
                case CombatMotion.SwordRisingSlash:
                    return "Aufwärtshieb";
                case CombatMotion.SwordOverheadSlash:
                    return "Überkopfschlag";
                case CombatMotion.SwordDashThrust:
                    return "Ansturm";
                case CombatMotion.SwordComboFinisher:
                    return "Finisher";
                case CombatMotion.MagicBolt:
                    return "Magisches Geschoss";
                case CombatMotion.MagicBurst:
                    return "Magische Explosion";
                case CombatMotion.MagicVoidLance:
                    return "Leerenlanze";
                case CombatMotion.MagicChainPulse:
                    return "Kettenimpuls";
                case CombatMotion.MagicShadowLance:
                    return "Schattenlanze";
                default:
                    return "Magischer Finisher";
            }
        }

        private static string PlayerLabel(PlayerId player)
        {
            return player == PlayerId.PlayerOne ? "Spieler 1" : "Spieler 2";
        }

        private static string OutcomeLabel(CombatOutcome outcome)
        {
            switch (outcome)
            {
                case CombatOutcome.Counter:
                    return "Konter";
                case CombatOutcome.Blocked:
                    return "Geblockt";
                default:
                    return "Treffer";
            }
        }

        private static string PositionLabel(CombatBeat beat)
        {
            AttackRevealed attack = beat.Step.Events
                .OfType<AttackRevealed>()
                .FirstOrDefault();
            DefenseRevealed defense = beat.Step.Events
                .OfType<DefenseRevealed>()
                .FirstOrDefault();
            if (attack == null || defense == null)
            {
                return "Keine Positionsdaten";
            }

            return "Angriff " + attack.Position + " · Verteidigung " +
                defense.Position;
        }

        private static string EffectLabel(CombatBeat beat)
        {
            var labels = new List<string>();
            foreach (CombatEffectCue cue in beat.Choreography.EffectCues)
            {
                labels.Add(EffectCueLabel(cue));
            }

            foreach (StatusEffectTriggered trigger in beat.Step.Events
                .OfType<StatusEffectTriggered>())
            {
                labels.Add(
                    (trigger.StatusType == StatusEffectType.Bleed ? "Blutung" : "Gift") +
                    " tickt · -" + trigger.Damage + " LP");
            }

            return labels.Count == 0 ? "Keine" : string.Join(" · ", labels);
        }

        private static string EffectCueLabel(CombatEffectCue cue)
        {
            string label;
            switch (cue.Type)
            {
                case CombatEffectCueType.BonusDamage:
                    label = "Bonus-Schaden";
                    break;
                case CombatEffectCueType.Healing:
                    label = "Heilung";
                    break;
                case CombatEffectCueType.LifeSteal:
                    label = "Lebensraub";
                    break;
                case CombatEffectCueType.Shield:
                    label = "Schild";
                    break;
                case CombatEffectCueType.Critical:
                    label = "Kritischer Treffer";
                    break;
                case CombatEffectCueType.Bleed:
                    label = "Blutung anwenden";
                    break;
                default:
                    label = "Gift anwenden";
                    break;
            }

            return cue.Amount > 0 && cue.Type != CombatEffectCueType.Shield
                ? label + " · " + cue.Amount
                : label;
        }
    }
}
