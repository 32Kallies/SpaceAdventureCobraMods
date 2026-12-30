using System.Collections;
using System.Collections.Generic;
using System.Reflection.Emit;
using HarmonyLib;
using JetBrains.Annotations;
using UnityEngine;

namespace PsychogunImproved.HitSphereParticle;

[HarmonyPatch(typeof(GuidedProjectile))]
[HarmonyPatch(nameof(GuidedProjectile.OnTrigger))]
public static class CurvedShotHitParticlePatch
{
    private static float CurvedShotDepth = 0.3f;
    private static float InwardPercent = 0.2f;
    private static float TowardsCamera = 0.05f;
    private static float ExitShotDelay = 0.075f;
    private static float MaxDistanceFromBoundsForExitShotSqr = 0.174f * 0.174f;

    // bones matching this will have an exit particle as well
    private static readonly HashSet<string> PenetrableBones =
    [
        "forearm_L", "forearm_R", "torso", "hips", "arm_R", "arm_L"
    ];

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
            .Insert(CodeInstruction.Call(typeof(CurvedShotHitParticlePatch), nameof(CreateHitEffectParticle)))
            .InstructionEnumeration();
    }

    private static void CreateHitEffectParticle(GuidedProjectile projectile, Collider other)
    {
        Vector3 centerPosition;
        Transform parent;
        var nmi = other.GetComponentInParent<Nmi>();
        if (nmi == null)
        {
            var nmiBasic = other.GetComponentInParent<NmiBasic>();
            if (nmiBasic == null)
            {
                return;
            }

            parent = nmiBasic.transform;
            centerPosition = nmiBasic.GetCenter();
        }
        else
        {
            parent = nmi.transform;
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

        PsychogunHitParticle.CreateParticleSystem(projectile, null, particlePosition, true);

        if (PenetrableBones.Contains(other.gameObject.name))
        {
            projectile.StartCoroutine(SpawnExitParticle(projectile, parent));
        }
    }

    private static IEnumerator SpawnExitParticle(GuidedProjectile projectile, Transform enemyParent)
    {
        yield return new WaitForSecondsRealtime(ExitShotDelay);
        if (projectile == null) yield break;
        if (enemyParent == null) yield break;
        if (!GetIsHitValid(enemyParent, projectile.transform.position))
        {
            yield break;
        }

        var spawnPosition = projectile.transform.position;
        PsychogunHitParticle.CreateParticleSystem(projectile, null, spawnPosition, false);
    }

    private static bool GetIsHitValid(Transform enemyParent, Vector3 point)
    {
        var colliders = enemyParent.GetComponentsInChildren<Collider>();
        foreach (var collider in colliders)
        {
            if (collider.gameObject.layer != 22) continue; // ignore colliders not on 22 (NmiHitArea)
            if (collider.bounds.Contains(point) ||
                Vector3.SqrMagnitude(collider.bounds.ClosestPoint(point) - point) < MaxDistanceFromBoundsForExitShotSqr)
            {
                return true;
            }
        }

        return false;
    }
}