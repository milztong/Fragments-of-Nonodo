using System;
using UnityEngine;

namespace StickCardRoguelike.UnityClient
{
    internal static class WeaponForgeProgressPresentation
    {
        internal const float MessageDurationSeconds = 6f;
        private const float DotDurationSeconds = 0.5f;
        private const float RotationDegreesPerSecond = 75f;

        private static readonly string[] Messages =
        {
            "Die lokale KI berechnet deine Waffe",
            "Ungültige Varianten werden automatisch verworfen",
            "Mehrere reproduzierbare Kandidaten werden geprüft",
            "Die Qualitätsprüfung achtet auf Silhouette und Hintergrund"
        };

        public static string StatusAt(float elapsedSeconds)
        {
            float elapsed = NormalizeElapsed(elapsedSeconds);
            int messageIndex = Mathf.FloorToInt(elapsed / MessageDurationSeconds) % Messages.Length;
            int dotCount = 1 + Mathf.FloorToInt(elapsed / DotDurationSeconds) % 3;
            return Messages[messageIndex] + new string('·', dotCount);
        }

        public static float IndicatorAngleAt(float elapsedSeconds)
        {
            return -NormalizeElapsed(elapsedSeconds) * RotationDegreesPerSecond;
        }

        public static float IndicatorAlphaAt(float elapsedSeconds)
        {
            float elapsed = NormalizeElapsed(elapsedSeconds);
            return Mathf.Lerp(0.45f, 1f, (Mathf.Sin(elapsed * 3f) + 1f) * 0.5f);
        }

        private static float NormalizeElapsed(float elapsedSeconds)
        {
            return float.IsNaN(elapsedSeconds) || float.IsInfinity(elapsedSeconds)
                ? 0f
                : Math.Max(0f, elapsedSeconds);
        }
    }
}
