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
    public static readonly Dictionary<AnchorID, Texture2D> anchorPalettes = [];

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
        On.RoomCamera.UpdateGhostMode += RoomCamera_UpdateGhostMode;
        On.RoomCamera.ApplyFade += RoomCamera_ApplyFade;
        On.RoomCamera.ApplyPalette += RoomCamera_ApplyPalette;
        On.RoomCamera.DrawUpdate += RoomCamera_DrawUpdate;
    }

    public static Vector2 DialogBox_DrawPos(On.HUD.DialogBox.orig_DrawPos orig, HUD.DialogBox self, float timeStacker)
    {
        Vector2 value = orig(self, timeStacker);

        if (DialogBoxCWT.TryGetData(self, out var data) && data.isAnchorBox)
        {
            value += data.position;
        }
        return value;
    }

    public static Texture2D GetAnchorPalette(AnchorID id)
    {
        if (anchorPalettes.TryGetValue(id, out Texture2D saved)) return saved;

        Texture2D texture = null;
        string path = AssetManager.ResolveFilePath("palettes" + Path.DirectorySeparatorChar + "anchor_" + id + ".png");
        if (File.Exists(path))
        {
            texture = new Texture2D(32, 16, TextureFormat.ARGB32, false);
            AssetManager.SafeWWWLoadTexture(ref texture, "file:///" + path, clampWrapMode: false, crispPixels: true);
            texture.Apply(false);
        }

        anchorPalettes[id] = texture;
        return texture;
    }

    public static void RoomCamera_UpdateGhostMode(On.RoomCamera.orig_UpdateGhostMode orig, RoomCamera self, Room newRoom, int newCamPos)
    {
        orig(self, newRoom, newCamPos);

        if (!RoomCameraCWT.TryGetData(self, out var data)) return;

        float previousMode = data.anchorMode;

        data.anchorMode = 0f;
        data.anchorID = AnchorID.None;
        if (newRoom?.abstractRoom != null && newRoom.abstractRoom.AnchorPresenceInRoom(out float intensity, out AnchorWorldPresence presence))
        {
            data.anchorMode = intensity;
            data.anchorID = presence.anchorID;
        }

        if (previousMode > 0f || data.anchorMode > 0f)
        {
            self.ApplyFade();
        }
    }

    public static void RoomCamera_ApplyFade(On.RoomCamera.orig_ApplyFade orig, RoomCamera self)
    {
        orig(self);

        if (!RoomCameraCWT.TryGetData(self, out var data) || data.anchorMode <= 0f) return;

        Texture2D fadeTex = GetAnchorPalette(data.anchorID) ?? self.ghostFadeTex;
        self.ApplyFadeTexToPalleteTexture(fadeTex, Mathf.Pow(data.anchorMode, 0.25f), data.anchorMode * 0.9f, false, false);

        self.paletteTexture.Apply(false);
        if (self.rippleData != null)
        {
            self.rippleData.paletteTexture.Apply(false);
            self.rippleData.ApplyPalette();
            self.rippleData.gameplayPaletteTexture.Apply(false);
            self.rippleData.ApplyGameplayPalette();
        }
        self.ApplyPalette();
    }

    public static void RoomCamera_ApplyPalette(On.RoomCamera.orig_ApplyPalette orig, RoomCamera self)
    {
        orig(self);

        if (self.room == null || !RoomCameraCWT.TryGetData(self, out var data) || data.anchorMode <= 0f) return;

        self.SetUpFullScreenEffect("GrabShaders");
        self.fullScreenEffect.shader = self.game.rainWorld.Shaders["LevelMelt2"]; // will use a different shader later on
        self.fullScreenEffect.color = new Color(1f, 0f, 0f);
        self.lightBloomAlpha = Mathf.Pow(data.anchorMode, 0.5f) * 0.8f;
        self.lightBloomAlphaEffect = RoomSettings.RoomEffect.Type.None;
        self.fullScreenEffect.alpha = self.lightBloomAlpha;

        if (self.terrainPalette != null)
        {
            float fade = 0f;
            RoomSettings.TerrainFadePalette terrainFadePalette = self.room.roomSettings.terrainFadePalette;
            if (terrainFadePalette != null && self.currentCameraPosition >= 0 && self.currentCameraPosition < terrainFadePalette.fades.Length)
            {
                fade = terrainFadePalette.fades[self.currentCameraPosition];
            }
            self.terrainPalette.UpdateFade(fade, self.mushroomMode, self.DarkPalette, data.anchorMode, self.rotMode);
        }
    }

    public static void RoomCamera_DrawUpdate(On.RoomCamera.orig_DrawUpdate orig, RoomCamera self, float timeStacker, float timeSpeed)
    {
        orig(self, timeStacker, timeSpeed);

        if (self.room == null || !RoomCameraCWT.TryGetData(self, out var data) || data.anchorMode <= 0f) return;

        Shader.SetGlobalFloat(RainWorld.ShadPropCloudsSpeed, 1f + 3f * data.anchorMode);
        if (self.room.roomSettings.Clouds != 0f)
        {
            Shader.SetGlobalFloat(RainWorld.ShadPropLight1, Mathf.Lerp(Shader.GetGlobalFloat(RainWorld.ShadPropLight1), -0.4f, data.anchorMode));
        }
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
        return id.Trim().ToLowerInvariant() switch
        {
            "deeperspace" => AnchorID.Deeperspace,
            "ripplespace" => AnchorID.Ripplespace,
            "carnalplane" => AnchorID.Carnalplane,
            "karmaspace" => AnchorID.Karmaspace,
            "mindspace" => AnchorID.Mindspace,
            "weaverspace" => AnchorID.Weaverspace,
            "interstice" => AnchorID.Interstice,
            _ => AnchorID.None,
        };
    }

    public static void Creature_Update(On.Creature.orig_Update orig, Creature self, bool eu)
    {
        orig(self, eu);

        if (self is Player || self.dead || self.room?.abstractRoom == null) return;
        if (!WorldCWT.TryGetData(self.room.world, out var data) || data.anchorWorldPresence == null) return;
        if (!data.anchorWorldPresence.CreaturesSleepInRoom(self.room.abstractRoom)) return;

        self.stun = Math.Max(self.stun, 20);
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
        if (world?.game != null && world.game.IsStorySession)
        {
            world.SpawnAnchor();
        }
    }
}