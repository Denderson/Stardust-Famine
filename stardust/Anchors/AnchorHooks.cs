using Music;
using RWCustom;
using Stardust.CWTs;
using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using static Stardust.Enums;
using static Stardust.Plugin;

namespace Stardust.Anchors;

public static class AnchorHooks
{
    public static void Apply()
    {
        Pom.Pom.RegisterManagedObject<Anchor, AnchorData, Pom.Pom.ManagedRepresentation>("Anchor", "Stardust Famine");

        On.HUD.DialogBox.DrawPos += DialogBox_DrawPos;
        On.World.LoadWorld_Timeline_List1_Int32Array_Int32Array_Int32Array += World_LoadWorld;
        On.World.LoadWorldForFastTravel_Timeline_List1_Int32Array_Int32Array_Int32Array += World_LoadWorldForFastTravel;
        On.Music.PlayerThreatTracker.Update += PlayerThreatTracker_Update;
        On.Music.GhostSong.Update += GhostSong_Update;
        On.Music.MusicPlayer.GameRequestsSong += MusicPlayer_GameRequestsSong;
        On.Creature.Update += Creature_Update;
    }

    public static Vector2 DialogBox_DrawPos(On.HUD.DialogBox.orig_DrawPos orig, HUD.DialogBox self, float timeStacker)
    {
        Vector2 value = orig(self, timeStacker);

        if (DialogBoxCWT.TryGetData(self, out var data) && data.isAnchorBox)
        {
            value += data.positionOffset;
        }
        return value;
    }

    public static void SpawnAnchor(this World world)
    {
        if (ModManager.Expedition && Custom.rainWorld.ExpeditionMode) return;
        if (Custom.rainWorld.safariMode) return;
        if (!WorldCWT.TryGetData(world, out var data)) return;

        data.hasAnchorWorldPresence = false;
        data.anchorWorldPresence = null;

        string filePath = AssetManager.ResolveFilePath($"world/{world.region.name}/anchor.txt");
        if (!File.Exists(filePath)) return;

        string[] lines = File.ReadAllLines(filePath);
        if (lines.Length < 2)
        {
            Log.LogMessage("Anchor file is empty!");
            return;
        }

        AnchorID anchorID = AnchorIDFromString(lines[0]);
        if (!AnchorData.Active(world.game, anchorID)) return;

        string anchorSpotRoom = null;
        Dictionary<string, int> anchorPresenceRooms = new(StringComparer.OrdinalIgnoreCase);

        for (int i = 1; i < lines.Length; i++)
        {
            string line = lines[i].Trim();
            if (line.Length == 0 || line.StartsWith("//")) continue;

            string[] splitLine = line.Split(':');
            if (splitLine.Length != 2) continue;

            string roomName = splitLine[0].Trim().ToUpperInvariant();
            string value = splitLine[1].Trim();

            if (value.StartsWith("spot", StringComparison.OrdinalIgnoreCase))
            {
                anchorSpotRoom = roomName;
            }
            else if (int.TryParse(value, out int strength))
            {
                anchorPresenceRooms[roomName] = strength;
            }
        }

        if (string.IsNullOrEmpty(anchorSpotRoom))
        {
            Log.LogMessage("No anchor to load!");
            return;
        }

        Log.LogMessage($"Spawning Anchor {anchorID} in {anchorSpotRoom}");
        data.hasAnchorWorldPresence = true;
        data.anchorWorldPresence = new AnchorWorldPresence(world, anchorID, anchorSpotRoom, anchorPresenceRooms);
        world.migrationInfluences.Add(data.anchorWorldPresence);
    }

    public static bool AnchorPresenceInRoom(this AbstractRoom abstractRoom, out float intensity, out AnchorWorldPresence presence)
    {
        intensity = 0f;
        presence = null;
        if (abstractRoom?.world == null)
        {
            return false;
        }
        if (!WorldCWT.TryGetData(abstractRoom.world, out var data) || data.anchorWorldPresence == null)
        {
            return false;
        }
        presence = data.anchorWorldPresence;
        intensity = presence.AnchorMode(abstractRoom);
        return intensity > 0f;
    }

    public static AnchorID AnchorIDFromString(string id)
    {
        if (id == null)
        {
            Log.LogMessage("AnchorID is null!");
            return AnchorID.None;
        }
        switch (id.Trim().ToLowerInvariant())
        {
            case "deeperspace": return AnchorID.Deeperspace;
            case "ripplespace": return AnchorID.Ripplespace;
            case "carnalplane": return AnchorID.Carnalplane;
            case "karmaspace": return AnchorID.Karmaspace;
            case "mindspace": return AnchorID.Mindspace;
            case "weaverspace": return AnchorID.Weaverspace;
            case "interstice": return AnchorID.Interstice;
            default: return AnchorID.None;
        }
    }

    public static void Creature_Update(On.Creature.orig_Update orig, Creature self, bool eu)
    {
        orig(self, eu);

        if (self is Player || self.dead || self.room?.abstractRoom == null)
        {
            return;
        }
        if (self.Template.type == CreatureTemplate.Type.Overseer)
        {
            return;
        }
        if (!WorldCWT.TryGetData(self.room.world, out var data) || data.anchorWorldPresence == null)
        {
            return;
        }
        if (data.anchorWorldPresence.CreaturesSleepInRoom(self.room.abstractRoom))
        {
            self.stun = Math.Max(self.stun, 20);
        }
    }

    public static void PlayerThreatTracker_Update(On.Music.PlayerThreatTracker.orig_Update orig, PlayerThreatTracker self)
    {
        orig(self);

        if (!PlayerThreatTrackerCWT.TryGetData(self, out var data)) return;
        if (self.musicPlayer?.manager?.currentMainLoop is not RainWorldGame game || !game.IsStorySession) return;
        if (self.playerNumber >= game.Players.Count || game.Players[self.playerNumber].realizedCreature is not Player player || player.room == null) return;
        if (player.room.game.GameOverModeActive) return;

        string songName = null;
        if (player.room.abstractRoom.AnchorPresenceInRoom(out float intensity, out AnchorWorldPresence presence) && presence.anchorID != AnchorID.None)
        {
            songName = presence.songName;
            data.anchorMode = true;
            data.anchorIntensity = intensity;
        }
        else
        {
            data.anchorMode = false;
            data.anchorIntensity = 0f;
        }

        if (data.anchorMode)
        {
            self.recommendedDroneVolume = 0f;
            self.musicPlayer.FadeOutAllNonGhostSongs(120f);
            if ((self.musicPlayer.song == null || self.musicPlayer.song is not GhostSong) && songName != null)
            {
                self.musicPlayer.RequestGhostSong(songName);
            }
        }
    }

    public static void GhostSong_Update(On.Music.GhostSong.orig_Update orig, GhostSong self)
    {
        if (self?.musicPlayer?.threatTracker != null && PlayerThreatTrackerCWT.TryGetData(self.musicPlayer.threatTracker, out var data) && data.anchorMode)
        {
            float oldGhostMode = self.musicPlayer.threatTracker.ghostMode;
            self.musicPlayer.threatTracker.ghostMode = data.anchorIntensity;
            orig(self);
            self.musicPlayer.threatTracker.ghostMode = oldGhostMode;
            return;
        }
        orig(self);
    }

    public static void MusicPlayer_GameRequestsSong(On.Music.MusicPlayer.orig_GameRequestsSong orig, MusicPlayer self, MusicEvent musicEvent)
    {
        if (self?.threatTracker != null && PlayerThreatTrackerCWT.TryGetData(self.threatTracker, out var data) && data.anchorMode)
        {
            Log.LogMessage("Not loading song due to Anchor presence!");
            return;
        }
        orig(self, musicEvent);
    }

    public static void World_LoadWorld(On.World.orig_LoadWorld_Timeline_List1_Int32Array_Int32Array_Int32Array orig, World self, SlugcatStats.Timeline timelinePosition, List<AbstractRoom> abstractRoomsList, int[] swarmRooms, int[] shelters, int[] gates)
    {
        orig(self, timelinePosition, abstractRoomsList, swarmRooms, shelters, gates);
        TrySpawnAnchor(self);
    }

    public static void World_LoadWorldForFastTravel(On.World.orig_LoadWorldForFastTravel_Timeline_List1_Int32Array_Int32Array_Int32Array orig, World self, SlugcatStats.Timeline timelinePosition, List<AbstractRoom> abstractRoomsList, int[] swarmRooms, int[] shelters, int[] gates)
    {
        orig(self, timelinePosition, abstractRoomsList, swarmRooms, shelters, gates);
        TrySpawnAnchor(self);
    }

    private static void TrySpawnAnchor(World world)
    {
        if (world?.game != null && !world.singleRoomWorld && world.game.session is StoryGameSession && SharedMechanics(world.game.GetStorySession.saveStateNumber))
        {
            world.SpawnAnchor();
        }
    }
}