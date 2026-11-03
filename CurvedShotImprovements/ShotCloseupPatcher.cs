using System;
using System.Collections.Generic;
using System.IO;
using HarmonyLib;
using UnityEngine;
using Random = UnityEngine.Random;

namespace CurvedShotImprovements;

[HarmonyPatch]
public static class ShotCloseupPatcher
{
    private static readonly List<CloseupPicture> CloseupPictures = new();
    
    [HarmonyPostfix]
    [HarmonyPatch(typeof(GuidedProjectile))]
    [HarmonyPatch(nameof(GuidedProjectile.Init), typeof(bool), typeof(string), typeof(Vector3), typeof(Vector3),
        typeof(float), typeof(Vector3), typeof(float), typeof(float), typeof(GameObject), typeof(GameObject[]))]
    private static void PatchNumberOfEnemiesForCloseupPicture()
    {
        var instance = CobraCharacter.Instance;
        if (instance)
            instance.aiming.NbKillToPlayGuidedShotVignette = Plugin.NumberOfEnemiesForCloseupPicture.Value;
    }

    [HarmonyPrefix]
    [HarmonyPatch(typeof(VignetteController))]
    [HarmonyPatch(nameof(VignetteController._StartVignette))]
    private static void StartVignettePrefix(ref string name, bool pauseIfHighlight)
    {
        if (!name.StartsWith("GuidedShot"))
        {
            // Only affect guided shots
            return;
        }
        
        if (name.Equals("GuidedShotDelon"))
        {
            // Keep the 1-1 image intact
            return;
        }

        string random;
        try
        {
            random = RebuildPicturesAndChooseRandom();
        }
        catch (Exception e)
        {
            Plugin.Logger.LogError("Exception thrown while picking a random vignette: " + e);
            return;
        }
        name = random;
    }

    private static string RebuildPicturesAndChooseRandom()
    {
        UpdatePossiblePictures();
        if (CloseupPictures.Count == 0)
        {
            Plugin.Logger.LogWarning("No possible guided shot closeup pictures found; using default");
            return "GuidedShot0";
        }

        var random = CloseupPictures[Random.Range(0, CloseupPictures.Count)];
        foreach (var anyCloseupPicture in CloseupPictures)
        {
            anyCloseupPicture.Unload(anyCloseupPicture == random ? 15 : 0);
        }
        return random.Name;
    }

    private static void UpdatePossiblePictures()
    {
        var controller = VignetteController.Instance;
        controller.Init(); // NECESSARY to build the dictionary
        
        CloseupPictures.Clear();
        if (Plugin.UseExistingPicture0.Value) CloseupPictures.Add(new CloseupPicture("GuidedShot0", false)); 
        if (Plugin.UseExistingPicture1.Value) CloseupPictures.Add(new CloseupPicture("GuidedShot1", false)); 
        if (Plugin.UseExistingPicture2.Value) CloseupPictures.Add(new CloseupPicture("GuidedShot2", false));
        int customIndex = 3;
        foreach (string customImagePath in Directory.GetFiles(Plugin.CustomCloseUpShotsPath))
        {
            // skip text formats
            var extension = Path.GetExtension(customImagePath);
            if (extension == ".txt" || extension == ".md" || extension == ".json") continue;
            string fileName = Path.GetFileNameWithoutExtension(customImagePath);
            if (fileName.ToLower().StartsWith("template")) continue;
            if (fileName.Equals("references", StringComparison.OrdinalIgnoreCase)) continue;
            // register
            string name = "GuidedShot" + customIndex;
            var customPicture = new CloseupPicture(name, fileName.ToLower().EndsWith("left"));
            if (!customPicture.LoadCustom(customImagePath)) continue;
            VignetteController.Vignette customVignette = customPicture.GetCustomVignetteObject(controller);
            // controller.vignettes.Add(customVignette);
            controller.NameToVignette[name] = customVignette;
            CloseupPictures.Add(customPicture);
            customIndex++;
        }
    }
}