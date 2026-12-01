using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace StickCardRoguelike.UnityClient
{
    internal sealed class SpriteSequencePlayer : MonoBehaviour
    {
        private readonly List<Texture2D> frames = new List<Texture2D>();
        private readonly List<float> durations = new List<float>();
        private RawImage target;
        private int frameIndex;
        private float elapsed;
        private float speed = 1f;
        private bool playing;

        public void Bind(RawImage image)
        {
            target = image;
        }

        public void SetSequence(IReadOnlyList<Texture2D> textures, IReadOnlyList<float> frameDurations)
        {
            Clear();
            for (int index = 0; index < textures.Count; index++)
            {
                frames.Add(textures[index]);
                durations.Add(Mathf.Max(0.02f, frameDurations[index]));
            }

            frameIndex = 0;
            elapsed = 0f;
            playing = frames.Count > 0;
            if (target != null)
            {
                target.texture = playing ? frames[0] : null;
                target.enabled = playing;
            }
        }

        public void TogglePlayback()
        {
            playing = !playing && frames.Count > 0;
        }

        public void SetSpeed(float value)
        {
            speed = Mathf.Max(0.1f, value);
        }

        private void Update()
        {
            if (!playing || frames.Count < 2 || target == null)
            {
                return;
            }

            elapsed += Time.unscaledDeltaTime * speed;
            while (elapsed >= durations[frameIndex])
            {
                elapsed -= durations[frameIndex];
                frameIndex = (frameIndex + 1) % frames.Count;
                target.texture = frames[frameIndex];
            }
        }

        private void OnDestroy()
        {
            Clear();
        }

        private void Clear()
        {
            if (target != null)
            {
                target.texture = null;
            }

            foreach (Texture2D texture in frames)
            {
                if (texture != null)
                {
                    Destroy(texture);
                }
            }

            frames.Clear();
            durations.Clear();
            playing = false;
        }
    }
}
