using System;
using System.IO;
using StickCardRoguelike.Application;
using UnityEngine;

namespace StickCardRoguelike.UnityClient
{
    internal sealed class UnityMatchArchiveStore
    {
        private readonly UnityJsonSlotStore slots;

        public UnityMatchArchiveStore()
            : this(Path.Combine(UnityEngine.Application.persistentDataPath, "Saves"))
        {
        }

        internal UnityMatchArchiveStore(string saveDirectory)
        {
            if (string.IsNullOrWhiteSpace(saveDirectory))
            {
                throw new ArgumentException("A save directory is required.", nameof(saveDirectory));
            }

            slots = new UnityJsonSlotStore(saveDirectory);
        }

        public string Save(string slotId, MatchArchive archive)
        {
            return slots.Save(slotId, MatchArchiveJsonSerializer.Serialize(archive, true));
        }

        public bool HasSave(string slotId)
        {
            return slots.HasSlot(slotId);
        }

        public MatchArchive Load(string slotId)
        {
            return slots.Load(slotId, MatchArchiveJsonSerializer.Deserialize);
        }

        internal string GetSlotPath(string slotId)
        {
            return slots.GetSlotPath(slotId);
        }
    }
}
