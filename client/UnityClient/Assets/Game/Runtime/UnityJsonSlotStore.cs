using System;
using System.IO;
using System.Text;

namespace StickCardRoguelike.UnityClient
{
    internal sealed class UnityJsonSlotStore
    {
        private readonly string saveDirectory;

        public UnityJsonSlotStore(string saveDirectory)
        {
            if (string.IsNullOrWhiteSpace(saveDirectory))
            {
                throw new ArgumentException("A save directory is required.", nameof(saveDirectory));
            }

            this.saveDirectory = Path.GetFullPath(saveDirectory);
        }

        public string Save(string slotId, string json)
        {
            if (string.IsNullOrWhiteSpace(json))
            {
                throw new ArgumentException("Save JSON cannot be empty.", nameof(json));
            }

            string targetPath = GetSlotPath(slotId);
            string temporaryPath = targetPath + ".tmp";
            string backupPath = targetPath + ".bak";
            Directory.CreateDirectory(saveDirectory);

            try
            {
                File.WriteAllText(temporaryPath, json, new UTF8Encoding(false));
                if (File.Exists(targetPath))
                {
                    ReplaceExisting(temporaryPath, targetPath, backupPath);
                }
                else
                {
                    File.Move(temporaryPath, targetPath);
                }

                return targetPath;
            }
            finally
            {
                if (File.Exists(temporaryPath))
                {
                    File.Delete(temporaryPath);
                }
            }
        }

        public bool HasSlot(string slotId)
        {
            string targetPath = GetSlotPath(slotId);
            return File.Exists(targetPath) || File.Exists(targetPath + ".bak");
        }

        public T Load<T>(string slotId, Func<string, T> deserialize)
        {
            if (deserialize == null)
            {
                throw new ArgumentNullException(nameof(deserialize));
            }

            string targetPath = GetSlotPath(slotId);
            string backupPath = targetPath + ".bak";
            if (!File.Exists(targetPath) && !File.Exists(backupPath))
            {
                throw new FileNotFoundException(
                    "No save exists in slot '" + slotId + "'.",
                    targetPath);
            }

            if (!File.Exists(targetPath))
            {
                return LoadPath(backupPath, deserialize);
            }

            try
            {
                return LoadPath(targetPath, deserialize);
            }
            catch (Exception primaryFailure) when (IsRecoverableLoadFailure(primaryFailure))
            {
                if (!File.Exists(backupPath))
                {
                    throw;
                }

                try
                {
                    return LoadPath(backupPath, deserialize);
                }
                catch (Exception backupFailure) when (IsRecoverableLoadFailure(backupFailure))
                {
                    throw new InvalidDataException(
                        "Neither the primary save nor its backup could be loaded.",
                        new AggregateException(primaryFailure, backupFailure));
                }
            }
        }

        public string GetSlotPath(string slotId)
        {
            if (string.IsNullOrWhiteSpace(slotId) || slotId.Length > 64)
            {
                throw new ArgumentException(
                    "A save slot id between 1 and 64 characters is required.",
                    nameof(slotId));
            }

            foreach (char character in slotId)
            {
                if (!char.IsLetterOrDigit(character) && character != '-' && character != '_')
                {
                    throw new ArgumentException(
                        "Save slot ids may only contain letters, numbers, '-' and '_'.",
                        nameof(slotId));
                }
            }

            return Path.Combine(saveDirectory, slotId + ".json");
        }

        private static T LoadPath<T>(string path, Func<string, T> deserialize)
        {
            return deserialize(File.ReadAllText(path, Encoding.UTF8));
        }

        private static bool IsRecoverableLoadFailure(Exception exception)
        {
            return exception is IOException ||
                exception is UnauthorizedAccessException ||
                exception is ArgumentException ||
                exception is InvalidOperationException ||
                exception is NotSupportedException ||
                exception is FormatException;
        }

        private static void ReplaceExisting(
            string temporaryPath,
            string targetPath,
            string backupPath)
        {
            try
            {
                File.Replace(temporaryPath, targetPath, backupPath);
            }
            catch (PlatformNotSupportedException)
            {
                ReplaceWithPortableFallback(temporaryPath, targetPath, backupPath);
            }
            catch (UnauthorizedAccessException)
            {
                ReplaceWithPortableFallback(temporaryPath, targetPath, backupPath);
            }
        }

        private static void ReplaceWithPortableFallback(
            string temporaryPath,
            string targetPath,
            string backupPath)
        {
            File.Copy(targetPath, backupPath, true);
            File.Delete(targetPath);
            File.Move(temporaryPath, targetPath);
        }
    }
}
