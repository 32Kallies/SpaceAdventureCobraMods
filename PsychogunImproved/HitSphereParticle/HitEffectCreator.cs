using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
// ReSharper disable FieldCanBeMadeReadOnly.Local

namespace PsychogunImproved.HitSphereParticle;

internal static class HitEffectCreator
{
    private static float _normalShotDepth = 0.5f;
    private static float _normalInwardPercent = 0.7f;
    private static float _normalTowardsCamera = 0f;
    private static float _normalExitShotDelay = 0.07f;
    
    private static float _guidedShotDepth = 0.3f;
    private static float _guidedInwardPercent = 0.2f;
    private static float _guidedTowardsCamera = 0.05f;
    private static float _guidedExitShotDelay = 0.075f;

    private static float _exitShotInwardPercent = 0.5f;
    
    private static float _maxDistanceFromBoundsForExitShotSqr = 0.174f * 0.174f;

    // bones matching this will have an exit particle as well
    private static readonly HashSet<string> PenetrableBones =
    [
        "forearm_L", "forearm_R", "torso", "hips", "arm_R", "arm_L"
    ];

    public static void CreateNormalHitEffectParticle(Projectile projectile, Collider other)
    {
        if (projectile.damageType is not Damage.DamageType.Psychogun)
            return;
        
        CreateHitEffectParticleInternal(projectile, other, false);
    } 
    
    public static void CreateGuidedHitEffectParticle(Projectile projectile, Collider other)
    {
        if (projectile.damageType is not Damage.DamageType.GuidedPsychogun)
            return;
        
        CreateHitEffectParticleInternal(projectile, other, true);
    } 
    
    private static void CreateHitEffectParticleInternal(Projectile projectile, Collider other, bool isGuided)
    {
        if (other.GetComponent<Destructible>() != null)
            return;

        var nmi = other.GetComponentInParent<Nmi>();
        if (nmi == null)
        {
            if (other.GetComponentInParent<NmiBasic>() == null)
            {
                return;
            }
        }
        
        Plugin.Logger.LogWarning("BONE: " + other);
        
        // Deepen position beyond initial contact point
        var deeperPosition = projectile.transform.position +
                             projectile.Direction.normalized * (isGuided ? _guidedShotDepth : _normalShotDepth);
        // (the center position *used to* be other.bounds.center)

        // Interpolate position towards center
        Vector3 particlePosition = Vector3.Lerp(
            deeperPosition, other.bounds.center, isGuided ? _guidedInwardPercent : _normalInwardPercent);

        // Move towards camera
        var camera = CameraController.Instance;
        if (camera != null)
            particlePosition -= camera.transform.forward * (isGuided ? _guidedTowardsCamera : _normalTowardsCamera);

        PsychogunHitParticle.CreateParticleSystem(projectile, other.transform, particlePosition, true);

        if (PenetrableBones.Contains(other.gameObject.name))
        {
            projectile.StartCoroutine(SpawnExitParticle(projectile, other.transform.parent, isGuided));
        }
    }

    private static IEnumerator SpawnExitParticle(Projectile projectile, Transform enemyParent, bool guided)
    {
        yield return new WaitForSecondsRealtime(guided ? _guidedExitShotDelay : _normalExitShotDelay);
        if (projectile == null) yield break;
        if (enemyParent == null) yield break;
        if (!GetIsHitValid(enemyParent, projectile.transform.position, out Collider closestBone))
        {
            yield break;
        }

        var projectilePosition = projectile.transform.position;
        var centeredPosition = Vector3.Lerp(projectilePosition, closestBone.bounds.center, _exitShotInwardPercent);
        PsychogunHitParticle.CreateParticleSystem(projectile, enemyParent, centeredPosition, false);
    }

    private static bool GetIsHitValid(Transform enemyParent, Vector3 point, out Collider closestBone)
    {
        closestBone = null;
        
        float closestDist = float.MaxValue;
        var colliders = enemyParent.GetComponentsInChildren<Collider>();
        foreach (var collider in colliders)
        {
            if (collider.gameObject.layer != 22) continue; // ignore colliders not on 22 (NmiHitArea)
            var sqrDist = Vector3.SqrMagnitude(collider.bounds.ClosestPoint(point) - point);
            if (collider.bounds.Contains(point) || sqrDist < _maxDistanceFromBoundsForExitShotSqr)
            {
                if (sqrDist < closestDist)
                {
                    closestBone = collider;
                    closestDist = sqrDist;
                }
            }
        }

        Plugin.Logger.LogInfo("closest bone : " + closestBone);
        return closestBone != null;
    }
}