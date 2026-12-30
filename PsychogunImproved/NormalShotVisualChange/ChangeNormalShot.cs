using UnityEngine;

namespace PsychogunImproved.NormalShotVisualChange;

public static class ChangeNormalShot
{
    // Disable warnings because I need to change this at runtime for testing
    // ReSharper disable FieldCanBeMadeReadOnly.Local
    private static float _time = 0.2f;
    private static float _widthMultiplier = 0.06f;
    private static float _flashSizeMultiplier = 4f;
    private static float _baseOffset = -2.8f;
    private static float _additionalOffsetWhileMoving = 4f;
    private static float _minVerticalControllerAimToDisableOffsetWhileMoving = 0.6f;
    private static float _radiusMultiplier = 0.5f;
    // ReSharper restore FieldCanBeMadeReadOnly.Local

    public static void Change(GameObject shot)
    {
        shot.GetComponent<SphereCollider>().radius *= _radiusMultiplier;
        
        Renderer glowingBallMesh = shot.GetComponent<MeshRenderer>();
        glowingBallMesh.enabled = false;
        
        TrailRenderer trail = shot.transform.Find("trail").GetComponent<TrailRenderer>();
        trail.time = _time;
        trail.widthMultiplier = _widthMultiplier;
        
        Transform chargeTrail = shot.transform.Find("vfx_charge_trail_00");
        
        if (chargeTrail == null)
        {
            Plugin.Logger.LogError("vfx_charge_trail_00 is missing; this is not intended behavior");
        }
        else
        {
            // ChargedPsychogunProjectile/vfx_charge_trail_00/vfx_ps_flipbook_00
            var flipbook = chargeTrail.transform.GetChild(0).GetComponent<ParticleSystem>();
            var main = flipbook.main;
            main.startSizeMultiplier = _flashSizeMultiplier;
            chargeTrail.localPosition += new Vector3(0, 0, _baseOffset);
            if (CobraCharacter.Instance.aimDirFromStick.y < _minVerticalControllerAimToDisableOffsetWhileMoving &&
                CobraCharacter.Instance.isMoving && CobraCharacter.Instance.IsStanding())
                chargeTrail.localPosition += new Vector3(0, 0, _additionalOffsetWhileMoving);
        }

        /* TEST TO SHOW SOMETHING IS HAPPENING AT ALL
        var cube = GameObject.CreatePrimitive(PrimitiveType.Cube);
        cube.GetComponent<Collider>().enabled = false;
        cube.GetComponent<Renderer>().material = null;
        cube.transform.SetParent(shot.transform);
        cube.transform.localPosition = Vector3.zero;
        */
    }
}