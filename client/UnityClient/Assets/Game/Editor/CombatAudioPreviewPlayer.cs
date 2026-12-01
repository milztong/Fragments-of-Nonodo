using System;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEngine;

namespace StickCardRoguelike.UnityClient.Editor
{
    /// <summary>
    /// Isolates Unity's editor-only audio preview API from the runtime audio layer.
    /// Unity does not expose a public edit-mode preview service, so reflection stays
    /// contained here and can fail without affecting the game or imported assets.
    /// </summary>
    internal static class CombatAudioPreviewPlayer
    {
        private const BindingFlags StaticFlags =
            BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;
        private static readonly Type AudioUtilType =
            typeof(AudioImporter).Assembly.GetType("UnityEditor.AudioUtil");

        internal static bool IsSupported =>
            FindMethod("PlayPreviewClip", "PlayClip") != null &&
            FindMethod("StopAllPreviewClips", "StopAllClips") != null;

        internal static bool TryPlay(AudioClip clip, out string error)
        {
            if (clip == null)
            {
                error = "Kein AudioClip für diese Auswahl vorhanden.";
                return false;
            }

            MethodInfo method = FindMethod("PlayPreviewClip", "PlayClip");
            if (method == null)
            {
                error = "Unity stellt in dieser Editor-Version keine Audio-Vorschau bereit.";
                return false;
            }

            try
            {
                Stop();
                method.Invoke(null, BuildArguments(method, clip));
                error = string.Empty;
                return true;
            }
            catch (Exception exception)
            {
                error = "Audio-Vorschau fehlgeschlagen: " +
                    (exception.InnerException?.Message ?? exception.Message);
                return false;
            }
        }

        internal static void Stop()
        {
            MethodInfo method = FindMethod("StopAllPreviewClips", "StopAllClips");
            if (method == null)
            {
                return;
            }

            try
            {
                method.Invoke(null, Array.Empty<object>());
            }
            catch (Exception)
            {
                // Preview cleanup must never interfere with closing the editor window.
            }
        }

        private static MethodInfo FindMethod(params string[] names)
        {
            if (AudioUtilType == null)
            {
                return null;
            }

            return AudioUtilType
                .GetMethods(StaticFlags)
                .FirstOrDefault(method =>
                    names.Contains(method.Name) &&
                    (method.GetParameters().Length == 0 ||
                     method.GetParameters()[0].ParameterType == typeof(AudioClip)));
        }

        private static object[] BuildArguments(MethodInfo method, AudioClip clip)
        {
            ParameterInfo[] parameters = method.GetParameters();
            var arguments = new object[parameters.Length];
            for (int index = 0; index < parameters.Length; index++)
            {
                Type type = parameters[index].ParameterType;
                if (index == 0 && type == typeof(AudioClip))
                {
                    arguments[index] = clip;
                }
                else if (type == typeof(int))
                {
                    arguments[index] = 0;
                }
                else if (type == typeof(bool))
                {
                    arguments[index] = false;
                }
                else
                {
                    arguments[index] = parameters[index].HasDefaultValue
                        ? parameters[index].DefaultValue
                        : Activator.CreateInstance(type);
                }
            }

            return arguments;
        }
    }
}
