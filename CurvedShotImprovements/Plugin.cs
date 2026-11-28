using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using BepInEx;
using BepInEx.Configuration;
using BepInEx.Logging;
using HarmonyLib;
using UnityEngine;

namespace CurvedShotImprovements;

[BepInPlugin(MyPluginInfo.PLUGIN_GUID, MyPluginInfo.PLUGIN_NAME, MyPluginInfo.PLUGIN_VERSION)]
public class Plugin : BaseUnityPlugin
{
    internal static new ManualLogSource Logger;
    
    internal static Texture2D NewProjectileHitTexture { get; private set; }
    internal static ConfigEntry<int> NumberOfEnemiesForCloseupPicture { get; private set; }
    internal static ConfigEntry<bool> UseExistingPicture0 { get; private set; } // squinting close-up
    internal static ConfigEntry<bool> UseExistingPicture1 { get; private set; } // cigar close-up
    internal static ConfigEntry<bool> UseExistingPicture2 { get; private set; } // shooting
    internal static string CustomCloseUpShotsPath { get; private set; }
    
    internal static Assembly Assembly { get; private set; }
    
    private void Awake()
    {
        Logger = base.Logger;

        Assembly = Assembly.GetExecutingAssembly();
        Harmony.CreateAndPatchAll(Assembly);

        LoadTextures();

        NumberOfEnemiesForCloseupPicture = Config.Bind("General", "Required kills for closeup shot picture", 3,
            new ConfigDescription("The minimum number of enemies that must be killed with a single curved shot for any picture to appear."));
        UseExistingPicture0 = Config.Bind("Pictures", "Enable picture 1: close up (squinting)", true);
        UseExistingPicture1 = Config.Bind("Pictures", "Enable picture 2: close up (cigar)", true);
        UseExistingPicture2 = Config.Bind("Pictures", "Enable picture 3: shooting to right", true);

        CustomCloseUpShotsPath = Path.Combine(
            Path.GetDirectoryName(Assembly.Location), "CustomCloseupShots");
        if (!Directory.Exists(CustomCloseUpShotsPath))
            Directory.CreateDirectory(CustomCloseUpShotsPath);
        
        Logger.LogInfo($"Plugin {MyPluginInfo.PLUGIN_GUID} is loaded!");
    }

    private void LoadTextures()
    {
        var modFolder = Path.GetDirectoryName(Assembly.Location);
        var planetFilePath = Path.Combine(modFolder, "Assets", "CurvedShotHitParticle.png");

        byte[] fileData = File.ReadAllBytes(planetFilePath);
        var texture = new Texture2D(2, 2, TextureFormat.RGBA32, false);
        if (!texture.LoadImage(fileData))
        {
            throw new FileLoadException("Could not load new projectile hit texture");
        }

        texture.wrapMode = TextureWrapMode.Clamp;
        texture.filterMode = FilterMode.Bilinear;

        NewProjectileHitTexture = texture;
    }
}