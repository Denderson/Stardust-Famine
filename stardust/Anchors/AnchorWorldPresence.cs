using System;
using System.Collections.Generic;
using UnityEngine;
using static Stardust.Plugin;
using static Stardust.Enums;

namespace Stardust.Anchors
{
    public class AnchorWorldPresence : World.IMigrationInfluence
    {
        public World world;

        public AbstractRoom anchorRoom;

        public AnchorID anchorID = AnchorID.None;

        public string songName;

        public Dictionary<string, int> presenceRooms;

        public AnchorWorldPresence(World world, AnchorID anchorID, string spotRoom, Dictionary<string, int> presenceRooms)
        {
            this.world = world;
            this.anchorID = anchorID;
            this.presenceRooms = presenceRooms ?? new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
            songName = GetSongName(anchorID);

            if (spotRoom == null || spotRoom.Trim().Equals("placeholder", StringComparison.OrdinalIgnoreCase))
            {
                Log.LogMessage("No room to assign anchor to!!! Or placeholder.");
            }
            else
            {
                anchorRoom = world.GetAbstractRoom(spotRoom.Trim().ToUpperInvariant());
                if (anchorRoom == null)
                {
                    Log.LogMessage($"ANCHOR ROOM NOT FOUND: {spotRoom}");
                }
            }
        }

        private static string GetSongName(AnchorID anchorID)
        {
            switch (anchorID)
            {
                case AnchorID.Deeperspace:
                case AnchorID.Ripplespace:
                case AnchorID.Carnalplane:
                case AnchorID.Karmaspace:
                case AnchorID.Mindspace:
                case AnchorID.Weaverspace:
                case AnchorID.Interstice: return null;
                default: return null;
            }
        }

        public bool CreaturesSleepInRoom(AbstractRoom room)
        {
            if (room == null || anchorRoom == null)
                return false;
            if (room.index == anchorRoom.index)
                return true;
            return AnchorMode(room) > 0.05f;
        }

        public float AnchorMode(AbstractRoom room)
        {
            if (room == null) return 0f;
            if (anchorRoom != null && anchorRoom.index == room.index) return 1f;
            if (presenceRooms != null && presenceRooms.TryGetValue(room.name, out int value)) return Mathf.Clamp01(value * 0.01f);
            return 0f;
        }

        public float AttractionValueForCreature(AbstractRoom room, CreatureTemplate.Type tp, float defValue)
        {
            if (AnchorMode(room) > 0f) return 0f;
            float num = CreaturesAllowedInThisRoom(room);
            return Mathf.Lerp(Mathf.Min(defValue, num), defValue * num, 0.5f);
        }

        public float AttractionValueForCreature(AbstractRoom room, string namedAttr, float defValue)
        {
            return AttractionValueForCreature(room, (CreatureTemplate.Type)null, defValue);
        }

        private float CreaturesAllowedInThisRoom(AbstractRoom room)
        {
            return Mathf.Pow(1f - AnchorMode(room), 7f);
        }
    }
}