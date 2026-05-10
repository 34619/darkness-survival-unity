// ============================================================
// VignetteEffect — Screen-space dark vignette overlay
// Uses OnGUI to draw darkened edges, no custom shader needed
// ============================================================
using UnityEngine;

public class VignetteEffect : MonoBehaviour
{
    [Range(0f, 1f)]
    public float intensity = 0.15f;

    Texture2D vignetteTex;
    int lastW, lastH;

    void EnsureTex()
    {
        if (vignetteTex != null && lastW == Screen.width && lastH == Screen.height) return;
        lastW = Screen.width; lastH = Screen.height;
        if (vignetteTex != null) Destroy(vignetteTex);

        int w = lastW, h = lastH;
        vignetteTex = new Texture2D(w, h, TextureFormat.RGBA32, false);
        float cx = w * 0.5f, cy = h * 0.5f;
        float maxDist = Mathf.Sqrt(cx * cx + cy * cy);

        for (int y = 0; y < h; y++)
        {
            for (int x = 0; x < w; x++)
            {
                float dx = (x - cx) / cx;
                float dy = (y - cy) / cy;
                float dist = Mathf.Sqrt(dx * dx + dy * dy);
                float a = Mathf.Clamp01((dist - 0.75f) / 0.4f) * intensity;
                vignetteTex.SetPixel(x, y, new Color(0, 0, 0, a));
            }
        }
        vignetteTex.Apply();
    }

    void OnGUI()
    {
        EnsureTex();
        GUI.depth = -1000; // draw on top
        GUI.DrawTexture(new Rect(0, 0, Screen.width, Screen.height), vignetteTex);
    }
}
