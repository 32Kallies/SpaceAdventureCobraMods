using System.IO;
using HarmonyLib;
using PsychogunImproved.Behaviour;

namespace PsychogunImproved.RecoilAnimation;

[HarmonyPatch]
internal static class RecoilAnimationPatch
{
    [HarmonyPostfix]
    [HarmonyPatch(typeof(CobraCharacter), nameof(CobraCharacter.Start))]
    private static void AddImprovedPsychogunBehaviour(CobraCharacter __instance)
    {
        var behaviour = __instance.gameObject.AddComponent<ImprovedPsychogunBehaviour>();

        var armAnimation = __instance.gameObject.AddComponent<RuntimeAdditiveAnimation>();
        armAnimation.LoadFromJSON(
            Path.Combine(Path.GetDirectoryName(Plugin.ModAssembly.Location),
                "Assets", "RecoilAnimation.json"),
            __instance.transform);
        armAnimation.transitionDuration = 0.1f;

        behaviour.animation = armAnimation;
    }
}