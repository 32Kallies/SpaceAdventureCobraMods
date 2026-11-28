using System.Collections.Generic;
using System.Reflection.Emit;
using HarmonyLib;
using JetBrains.Annotations;
using UnityEngine;

namespace CurvedShotImprovements;

[HarmonyPatch(typeof(GuidedProjectile))]
[HarmonyPatch(nameof(GuidedProjectile.OnTrigger))]
public static class CurveShotHitParticlePatch
{
    private static float CurvedShotDepth = 0.3f;
    private static float InwardPercent = 0.2f;
    private static float TowardsCamera = 0.05f;
    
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
            .Insert(CodeInstruction.Call(typeof(CurveShotHitParticlePatch), nameof(CreateHitEffectParticle)))
            .InstructionEnumeration();
    }

    private static void CreateHitEffectParticle(GuidedProjectile projectile, Collider other)
    {
        Vector3 centerPosition;
        var nmi = other.GetComponentInParent<Nmi>();
        if (nmi == null)
        {
            var nmiBasic = other.GetComponentInParent<NmiBasic>();
            if (nmiBasic == null)
            {
                return;
            }

            centerPosition = nmiBasic.GetCenter();
        }
        else
        {
            centerPosition = nmi.GetCenter();
        }
        
        // Deepen position beyond initial contact point
        var deeperPosition = projectile.transform.position + projectile.Direction.normalized * CurvedShotDepth;
        // (the center position *used to* be other.bounds.center)
        
        // Interpolate position towards center
        Vector3 particlePosition = Vector3.Lerp(deeperPosition, centerPosition, InwardPercent);
        
        // Move towards camera
        var camera = CameraController.Instance;
        if (camera != null)
            particlePosition -= camera.transform.forward * TowardsCamera;
        
        CurvedShotHitParticle.CreateParticleSystem(projectile, null, particlePosition);
    }
}