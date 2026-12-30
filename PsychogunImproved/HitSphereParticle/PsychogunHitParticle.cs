using UnityEngine;

// ReSharper disable FieldCanBeMadeReadOnly.Local

namespace PsychogunImproved.HitSphereParticle;

public static class PsychogunHitParticle
{
    private static Color _color = new(5, 4, 4, 1.00f);
    
    private static float _fadeOutDelay = 100f;
    private static float _fadeOutDuration = 20f;

    private static float _baseSize = 0.6f;
    private static float _initialSizeMultiplier = 0.4f;
    private static float _peakSizeMultiplier = 1.1f;
    private static float _sizeSpikeDuration = 0.05f;
    
    private static readonly int ParticleTextureProperty = Shader.PropertyToID("Texture2D_5A7AC28A");
    private static readonly int ParticleColorProperty = Shader.PropertyToID("Color_D9B06DDF");

    public static void CreateParticleSystem(Projectile projectile, Transform parent, Vector3 position, bool inFront)
    {
        var gameObject = new GameObject("CurveShotHitEffectParticle");
        gameObject.transform.parent = parent;
        gameObject.transform.position = position;
        if (inFront) gameObject.layer = 5; // 5 is the UI layer which allows for this to render on top of everything

        ParticleSystem ps = gameObject.AddComponent<ParticleSystem>();

        var main = ps.main;
        main.duration = _fadeOutDelay + _fadeOutDuration;
        main.loop = false;
        main.startLifetime = _fadeOutDelay + _fadeOutDuration;
        main.startSpeed = 0f;
        main.startSize = _baseSize;
        main.startColor = _color;
        main.maxParticles = 1;
        main.simulationSpace = ParticleSystemSimulationSpace.Local;
        main.useUnscaledTime = true;
        main.scalingMode = ParticleSystemScalingMode.Shape;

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
                new GradientAlphaKey(1f, _fadeOutDelay / (_fadeOutDelay + _fadeOutDuration)),
                new GradientAlphaKey(0f, 1f)
            ]
        };

        var sizeOverLifetime = ps.sizeOverLifetime;
        sizeOverLifetime.enabled = true;
        sizeOverLifetime.size = new ParticleSystem.MinMaxCurve(
            1f,
            new AnimationCurve(
                new Keyframe(0f, _initialSizeMultiplier),
                new Keyframe(_sizeSpikeDuration / main.duration, _peakSizeMultiplier),
                new Keyframe((_sizeSpikeDuration * 2f) / main.duration, 1f),
                new Keyframe(1f, 1f)
            )
        );

        ParticleSystemRenderer renderer = gameObject.GetComponent<ParticleSystemRenderer>();
        if (renderer == null) renderer = gameObject.AddComponent<ParticleSystemRenderer>();

        Material sourceMaterial;
        if (projectile is GuidedProjectile guided)
        {
            sourceMaterial = guided.particles.GetComponent<Renderer>().sharedMaterial;
        }
        else
        {
            var particleRenderer = projectile.GetComponentInChildren<Renderer>();
            sourceMaterial = particleRenderer != null ? particleRenderer.sharedMaterial : null;
        }
        var material = new Material(sourceMaterial);
        material.SetTexture(ParticleTextureProperty, Plugin.NewProjectileHitTexture);
        material.SetColor(ParticleColorProperty, _color);
        if (inFront) material.renderQueue = 3000; // this puts it BEHIND the UI
        renderer.material = material;

        ps.Play();

        float destroyTime = _fadeOutDelay + _fadeOutDuration + 0.1f;
        Object.Destroy(gameObject, destroyTime);
        Object.Destroy(material, destroyTime);
    }
}