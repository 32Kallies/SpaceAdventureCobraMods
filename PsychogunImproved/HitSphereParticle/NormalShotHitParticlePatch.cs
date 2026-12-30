using System.Collections;
using System.Collections.Generic;
using System.Reflection.Emit;
using HarmonyLib;
using JetBrains.Annotations;
using UnityEngine;

namespace PsychogunImproved.HitSphereParticle;

[HarmonyPatch(typeof(Projectile))]
[HarmonyPatch(nameof(Projectile.OnTrigger))]
file static class NormalShotHitParticlePatch
{
    [UsedImplicitly]
    private static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions)
    {
        return new CodeMatcher(instructions)
            .MatchForward(true,
                new CodeMatch(OpCodes.Ldfld), new CodeMatch(OpCodes.Stfld),
                new CodeMatch(OpCodes.Ldloc_S), new CodeMatch(OpCodes.Brfalse),
                new CodeMatch(OpCodes.Ldarg_0))
            .ThrowIfInvalid("Could not find damageable != null check")
            .InsertAndAdvance(new CodeInstruction(OpCodes.Ldarg_0))
            .InsertAndAdvance(new CodeInstruction(OpCodes.Ldarg_1))
            .InsertAndAdvance(CodeInstruction.Call(
                typeof(HitEffectCreator),
                nameof(HitEffectCreator.CreateNormalHitEffectParticle)))
            .InstructionEnumeration();
    }
}