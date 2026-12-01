using System;
using System.IO;
using StickCardRoguelike.Application;
using UnityEngine;

namespace StickCardRoguelike.UnityClient
{
    internal sealed class UnityCampaignArchiveStore
    {
        private readonly UnityJsonSlotStore slots;

        public UnityCampaignArchiveStore()
            : this(Path.Combine(UnityEngine.Application.persistentDataPath, "CampaignSaves"))
        {
        }

        internal UnityCampaignArchiveStore(string saveDirectory)
        {
            slots = new UnityJsonSlotStore(saveDirectory);
        }

        public string Save(string slotId, CampaignArchive archive)
        {
            return slots.Save(slotId, CampaignArchiveJsonSerializer.Serialize(archive, true));
        }

        public bool HasSave(string slotId)
        {
            return slots.HasSlot(slotId);
        }

        public CampaignArchive Load(string slotId)
        {
            return slots.Load(slotId, CampaignArchiveJsonSerializer.Deserialize);
        }
    }
}
