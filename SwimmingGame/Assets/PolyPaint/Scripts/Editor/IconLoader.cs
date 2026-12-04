using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

// Part of PolyPaint, a vertex colour painting tool for Unity by @artofsully

namespace PolyPaint
{

// Shared icon loader for the PolyPaint window and Scene view toolbar
internal static class IconLoader
{
    // Icon tinting - match Unity defaults
    private static readonly Color IconTintDark = new Color(0xC4 / 255f, 0xC4 / 255f, 0xC4 / 255f);
    private static readonly Color IconTintLight = new Color(0x4D / 255f, 0x4D / 255f, 0x4D / 255f);
    internal static Color IconTintColour => EditorGUIUtility.isProSkin ? IconTintDark : IconTintLight;

    // Bundled-texture lookup
    private static readonly Dictionary<string, Texture2D> _bundledTextureCache = new();
    private static readonly Dictionary<string, Texture2D> _tintedIconCache = new();

    // Bundled texture lookup by filename
    internal static Texture2D LoadBundledTexture(string fileNameNoExt)
    {
        if (_bundledTextureCache.TryGetValue(fileNameNoExt, out Texture2D cached) && cached != null) return cached;

        string[] guids = AssetDatabase.FindAssets(fileNameNoExt + " t:Texture2D");
        foreach (string guid in guids)
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            if (System.IO.Path.GetFileNameWithoutExtension(path) == fileNameNoExt)
            {
                Texture2D texture = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
                if (texture != null)
                {
                    _bundledTextureCache[fileNameNoExt] = texture;
                    return texture;
                }
            }
        }
        return null;
    }

    // Load a bundled UI icon and return a per-skin tinted copy
    internal static Texture2D LoadBundledIconTinted(string fileNameNoExt)
    {
        string key = fileNameNoExt + (EditorGUIUtility.isProSkin ? ":d" : ":l");
        if (_tintedIconCache.TryGetValue(key, out Texture2D cached) && cached != null) return cached;
        Texture2D source = LoadBundledTexture(fileNameNoExt);
        if (source == null) return null;
        Texture2D tinted = CreateTintedCopy(source, IconTintColour);
        _tintedIconCache[key] = tinted;
        return tinted;
    }

    // Drop icon caches without destroying tinted values
    internal static void ClearCaches()
    {
        _tintedIconCache.Clear();
        _bundledTextureCache.Clear();
    }

    // Multiply each pixel by tint
    private static Texture2D CreateTintedCopy(Texture2D source, Color tint)
    {
        Texture2D result = new Texture2D(source.width, source.height, TextureFormat.RGBA32, false) { hideFlags = HideFlags.DontSave };
        Color32[] pixels = source.GetPixels32();
        byte tr = (byte)Mathf.RoundToInt(tint.r * 255f);
        byte tg = (byte)Mathf.RoundToInt(tint.g * 255f);
        byte tb = (byte)Mathf.RoundToInt(tint.b * 255f);
        for (int i = 0; i < pixels.Length; i++)
        {
            Color32 p = pixels[i];
            pixels[i] = new Color32((byte)(p.r * tr / 255), (byte)(p.g * tg / 255), (byte)(p.b * tb / 255), p.a);
        }
        result.SetPixels32(pixels);
        result.Apply(false);
        return result;
    }
}

}
