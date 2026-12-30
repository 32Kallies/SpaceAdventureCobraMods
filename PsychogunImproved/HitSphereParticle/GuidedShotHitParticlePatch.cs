using System.Collections.Generic;
using System.Reflection.Emit;
using HarmonyLib;
using JetBrains.Annotations;

namespace PsychogunImproved.HitSphereParticle;

[HarmonyPatch(typeof(GuidedProjectile))]
[HarmonyPatch(nameof(GuidedProjectile.OnTrigger))]
file static class GuidedShotHitParticlePatch
{
    [UsedImplicitly]
    private static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions)
    {
        return new CodeMatcher(instructions)
            .MatchForward(true,
                new CodeMatch(OpCodes.Ldarg_0), new CodeMatch(OpCodes.Ldloc_0),
                new CodeMatch(OpCodes.Call), new CodeMatch(OpCodes.Brtrue))
            .Advance(1)
            .InsertAndAdvance(new CodeInstruction(OpCodes.Ldarg_0))
            .InsertAndAdvance(new CodeInstruction(OpCodes.Ldarg_1))
            .Insert(CodeInstruction.Call(
                typeof(HitEffectCreator),
                nameof(HitEffectCreator.CreateGuidedHitEffectParticle)))
            .InstructionEnumeration();
    }
}