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
    private static float InitialSizeMultiplier = 0.4f;
    private static float PeakSizeMultiplier = 1.1f;
    private static float SizeSpikeDuration = 0.05f;
    private static float Size = 0.6f;
    private static Color Color = new(5, 4, 4, 1.00f);

    private const float FadeOutDelay = 0.8f;
    private const float FadeOutDuration = 0.5f;
    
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
        // Plugin.Logger.LogInfo("OTHER " + other.gameObject);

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

        var insidePosition = projectile.transform.position + projectile.Direction.normalized * CurvedShotDepth;
        // (the center position *used to* be other.bounds.center)
        Vector3 particlePosition = Vector3.Lerp(insidePosition, centerPosition, InwardPercent);
        var camera = CameraController.Instance;
        if (camera != null)
            particlePosition -= camera.transform.forward * TowardsCamera;
        CreateParticleSystem(projectile, null, particlePosition);
    }
    
    public static void CreateParticleSystem(GuidedProjectile projectile, Transform parent, Vector3 position)
    {
        GameObject go = new GameObject("CurveShotHitEffectParticle");
        go.transform.parent = parent;
        go.transform.position = position;
        go.layer = 5; // 5 is the UI layer which allows for this to render on top of everything

        ParticleSystem ps = go.AddComponent<ParticleSystem>();

        var main = ps.main;
        main.duration = FadeOutDelay + FadeOutDuration;
        main.loop = false;
        main.startLifetime = FadeOutDelay + FadeOutDuration;
        main.startSpeed = 0f;
        main.startSize = Size;
        main.startColor = Color;
        main.maxParticles = 1;
        main.simulationSpace = ParticleSystemSimulationSpace.Local;
        main.useUnscaledTime = true;

        var emission = ps.emission;
        emission.enabled = true;
        emission.SetBursts([
            new ParticleSystem.Burst(0f, 1)
        ]);

        var shape = ps.shape;
        shape.enabled = false;

        var colorOverLifetime = ps.colorOverLifetime;
        colorOverLifetime.enabled = true;

        colorOverLifetime.color = new Gradient
        {
            colorKeys =
            [
                new GradientColorKey(Color.white, 0f),
                new GradientColorKey(Color.white, 1f)
            ],
            alphaKeys =
            [
                new GradientAlphaKey(1f, 0f),
                new GradientAlphaKey(1f, FadeOutDelay / (FadeOutDelay + FadeOutDuration)),
                new GradientAlphaKey(0f, 1f)
            ]
        };
        
        var sizeOverLifetime = ps.sizeOverLifetime;
        sizeOverLifetime.enabled = true;
        sizeOverLifetime.size = new ParticleSystem.MinMaxCurve(
            1f,
            new AnimationCurve(
                new Keyframe(0f, InitialSizeMultiplier),
                new Keyframe(SizeSpikeDuration / main.duration, PeakSizeMultiplier),
                new Keyframe((SizeSpikeDuration * 2f) / main.duration, 1f),
                new Keyframe(1f, 1f)
            )
        );
        
        ParticleSystemRenderer renderer = go.GetComponent<ParticleSystemRenderer>();
        if (renderer == null) renderer = go.AddComponent<ParticleSystemRenderer>();

        var material = new Material(projectile.particles.GetComponent<Renderer>().sharedMaterial);
        material.SetTexture("Texture2D_5A7AC28A", Plugin.NewProjectileHitTexture);
        material.SetColor("Color_D9B06DDF", Color);
        material.renderQueue = 3000;
        renderer.material = material;

        ps.Play();

        float destroyTime = FadeOutDelay + FadeOutDuration + 0.1f;
        Object.Destroy(go, destroyTime);
        Object.Destroy(material, destroyTime);
    }
}