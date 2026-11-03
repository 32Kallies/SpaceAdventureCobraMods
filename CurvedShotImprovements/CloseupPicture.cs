using System;
using System.IO;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace CurvedShotImprovements;

public class CloseupPicture
{
    public string Name { get; }
    public bool FlashLeft { get; }
    public Sprite Sprite { get; private set; }
    public bool IsCustom { get; private set; }

    private VignetteController.Vignette _customVignette;

    public CloseupPicture(string name, bool flashLeft)
    {
        Name = name;
        IsCustom = false;
        FlashLeft = flashLeft;
    }
    
    public bool LoadCustom(string path)
    {
        IsCustom = true;
        try
        {
            byte[] fileData = File.ReadAllBytes(path);
            var texture = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            if (!texture.LoadImage(fileData) || texture.width <= 2 || texture.height <= 2)
            {
                Plugin.Logger.LogWarning($"Failed to decode image texture at path '{path}'");
                return false;
            }

            texture.wrapMode = TextureWrapMode.Clamp;
            texture.filterMode = FilterMode.Bilinear;

            Sprite = Sprite.Create(
                texture,
                new Rect(0, 0, texture.width, texture.height),
                new Vector2(1024, 341),
                0.5f
            );

            return Sprite != null;
        }
        catch (Exception e)
        {
            Plugin.Logger.LogWarning($"Exception thrown while loading custom picture '{path}': {e}");
        }

        return false;
    }

    public VignetteController.Vignette GetCustomVignetteObject(VignetteController controller)
    {
        if (_customVignette != null && _customVignette.go != null) return _customVignette;
        
        var go = Object.Instantiate(controller.NameToVignette["GuidedShot0"].go);
        go.name = "CustomInsertPicture_" + Name;
        // under ui_insert_CobraShoot_00_00
        go.transform.Find("insert_Content/insert_FrameMask/tex_UI_CobraInsert_01").GetComponent<Image>().sprite = Sprite;
        if (FlashLeft)
        {
            var imageRect = go.transform.Find("insert_Content/insert_FrameMask/tex_UI_CobraInsert_01").GetComponent<RectTransform>();
            var newPos = new Vector3(25, imageRect.localPosition.y, imageRect.localPosition.z);
            imageRect.localPosition = newPos;
            // why is this shit required lmao
            imageRect.gameObject.AddComponent<PositionForcer>().localPos = newPos;
            var flashRect = go.transform.Find("insert_Content/insert_FrameMask/insert_Cobra")
                .GetComponent<RectTransform>();
            flashRect.localScale = flashRect.localScale with { x = -flashRect.localScale.x };
        }

        _customVignette = new VignetteController.Vignette
        {
            name = Name,
            type = VignetteController.Type.Highlight,
            go = go,
            isOverHud = true,
            destroyPrevious = false
        };
        return _customVignette;
    }

    public void Unload(float delay)
    {
        if (IsCustom)
        {
            Object.Destroy(Sprite, delay);
            if (_customVignette != null)
            {
                Object.Destroy(_customVignette.go, delay);
            }
        }
    }

    // small fixer class because this just didn't change the value if i did it normally :shrug:
    private class PositionForcer : MonoBehaviour
    {
        public Vector3 localPos;
        
        private void LateUpdate() => transform.localPosition = localPos;
    }
}