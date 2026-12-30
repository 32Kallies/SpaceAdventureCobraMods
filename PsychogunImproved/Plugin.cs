using System.IO;
using System.Reflection;
using BepInEx;
using BepInEx.Configuration;
using BepInEx.Logging;
using HarmonyLib;
using UnityEngine;

namespace PsychogunImproved;

[BepInPlugin(MyPluginInfo.PLUGIN_GUID, MyPluginInfo.PLUGIN_NAME, MyPluginInfo.PLUGIN_VERSION)]
public class Plugin : BaseUnityPlugin
{
    internal new static ManualLogSource Logger;

    internal static Texture2D NewProjectileHitTexture { get; private set; }
    internal static Assembly ModAssembly { get; private set; }

    internal static ConfigEntry<bool> UnchargedShotsPassThroughEnemies { get; private set; }
    internal static ConfigEntry<bool> UnchargedShotsImitateChargedShots { get; private set; }

    private void Awake()
    {
        Logger = base.Logger;

        ModAssembly = Assembly.GetExecutingAssembly();
        Harmony.CreateAndPatchAll(ModAssembly);

        UnchargedShotsPassThroughEnemies = Config.Bind("General", "Uncharged Psychogun shots pass through enemies",
            true, "If enabled, all shots (instead of only fully charged shots) will pass through enemies on contact.");
        UnchargedShotsImitateChargedShots = Config.Bind("General", "Uncharged Psychogun shots imitate charged shots",
            true, "If enabled, all shots (instead of only fully charged shots) can destroy breakable walls/floors and damage tough enemies.");

        LoadTextures();
        
        Logger.LogInfo($"Plugin {MyPluginInfo.PLUGIN_GUID} is loaded!");
    }
    
    private void LoadTextures()
    {
        var modFolder = Path.GetDirectoryName(ModAssembly.Location);
        var path = Path.Combine(modFolder, "Assets", "CurvedShotHitParticle.png");

        byte[] fileData = File.ReadAllBytes(path);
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