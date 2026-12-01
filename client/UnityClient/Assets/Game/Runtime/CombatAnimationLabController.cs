using StickCardRoguelike.Domain;
using UnityEngine;

namespace StickCardRoguelike.UnityClient
{
    /// <summary>
    /// Coordinates the developer animation lab. It is deliberately independent from the
    /// active match, so previewing or cancelling an animation can never mutate game state.
    /// </summary>
    internal sealed class CombatAnimationLabController : MonoBehaviour
    {
        private static readonly float[] PlaybackSpeeds = { 0.5f, 1f, 1.5f };

        private CombatAnimationLabView view;
        private DuelSpritePreviewPlayer spriteDuelPlayer;
        private CharacterId selectedCharacterId = CharacterId.Rain;
        private CombatPreviewScenario selectedScenario = CombatPreviewScenario.RainTripleCut;
        private int speedIndex = 1;
        private bool isOpen;

        private void Awake()
        {
            view = gameObject.AddComponent<CombatAnimationLabView>();

            var spriteDuelObject = new GameObject("Duel Sprite Preview Player");
            spriteDuelObject.transform.SetParent(transform, false);
            spriteDuelPlayer = spriteDuelObject.AddComponent<DuelSpritePreviewPlayer>();
            spriteDuelPlayer.Finished += OnSequenceFinished;
            spriteDuelPlayer.SetVisible(false);

            view.ClosePressed += Close;
            view.ReplayPressed += PlayPreview;
            view.SpeedPressed += CycleSpeed;
            view.CharacterSelected += SelectCharacter;
            view.ScenarioSelected += SelectScenario;
        }

        private void OnDestroy()
        {
            if (spriteDuelPlayer != null)
            {
                spriteDuelPlayer.Finished -= OnSequenceFinished;
            }

            if (view != null)
            {
                view.ClosePressed -= Close;
                view.ReplayPressed -= PlayPreview;
                view.SpeedPressed -= CycleSpeed;
                view.CharacterSelected -= SelectCharacter;
                view.ScenarioSelected -= SelectScenario;
            }
        }

        public void Open()
        {
            isOpen = true;
            view.Show();
            PlayPreview();
        }

        public void Close()
        {
            isOpen = false;
            spriteDuelPlayer.Stop();
            spriteDuelPlayer.SetVisible(false);
            view.SetSpriteDuelPreview(null, false);
            view.Hide();
        }

        private void SelectCharacter(CharacterId characterId)
        {
            selectedCharacterId = characterId;
            PlayPreview();
        }

        private void SelectScenario(CombatPreviewScenario scenario)
        {
            selectedScenario = scenario;
            PlayPreview();
        }

        private void CycleSpeed()
        {
            speedIndex = (speedIndex + 1) % PlaybackSpeeds.Length;
            spriteDuelPlayer.SetPlaybackSpeed(PlaybackSpeeds[speedIndex]);
            RefreshView();
        }

        private void PlayPreview()
        {
            if (!isOpen)
            {
                return;
            }

            CombatPreview preview = CombatPreviewScenarioFactory.Create(selectedCharacterId, selectedScenario);
            spriteDuelPlayer.Stop();
            spriteDuelPlayer.SetPlaybackSpeed(PlaybackSpeeds[speedIndex]);
            spriteDuelPlayer.ConfigureWeapons(
                preview.PlayerOneWeapon,
                preview.PlayerTwoWeapon);
            spriteDuelPlayer.Play(
                preview.Sequence,
                preview.AttackerCharacterId,
                preview.DefenderCharacterId,
                preview.PhaseTransition,
                preview.EnemyPhase);
            view.SetSpriteDuelPreview(spriteDuelPlayer.PreviewTexture, true);
            RefreshView();
        }

        private void OnSequenceFinished()
        {
            RefreshView();
        }

        private void RefreshView()
        {
            if (!isOpen)
            {
                return;
            }

            view.Render(
                selectedCharacterId,
                selectedScenario,
                PlaybackSpeeds[speedIndex],
                spriteDuelPlayer.IsPlaying);
        }
    }
}
