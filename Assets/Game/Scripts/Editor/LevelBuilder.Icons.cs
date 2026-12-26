using System.IO;
using UnityEditor;
using UnityEngine;

namespace TinkerTrek.EditorTools
{
    /// <summary>
    /// The pictures on the HUD. A counter's icon is a render of the thing it counts (the gear, the cell, the heart lamp),
    /// with a dark outline so that it reads over a bright sky. Each is drawn once: delete the file to draw it again.
    /// </summary>
    public static partial class LevelBuilder
    {
        const int IconSize = 256;
        static readonly Color IconInk = new Color(0.13f, 0.1f, 0.18f);

        /// <summary>A model seen from the front after turning it by <paramref name="euler"/>, as a sprite. Null when the model is missing.</summary>
        static Sprite ModelIcon(string key, string name, Vector3 euler)
        {
            string path = Gen + "/T_Icon" + name + ".png";
            if (!File.Exists(path))
            {
                var prefab = PropPrefab(key);
                if (prefab == null) return null;

                var pru = new PreviewRenderUtility();
                var go = Object.Instantiate(prefab);
                try
                {
                    go.transform.rotation = Quaternion.Euler(euler);
                    var mat = PropMat(key);
                    foreach (var r in go.GetComponentsInChildren<Renderer>()) r.sharedMaterial = mat;
                    pru.AddSingleGO(go);
                    Bounds b = BoundsOf(go);

                    var cam = pru.camera;
                    cam.orthographic = true;
                    cam.orthographicSize = Mathf.Max(b.extents.x, b.extents.y) * 1.22f; // room for the outline
                    cam.nearClipPlane = 0.1f;
                    cam.farClipPlane = 100f;
                    cam.transform.position = b.center - Vector3.forward * 40f;
                    cam.transform.rotation = Quaternion.identity;
                    cam.clearFlags = CameraClearFlags.SolidColor;
                    pru.lights[0].intensity = 1.25f;
                    pru.lights[0].transform.rotation = Quaternion.Euler(38f, 28f, 0f);
                    pru.lights[1].intensity = 0.55f;
                    pru.lights[1].transform.rotation = Quaternion.Euler(-20f, -140f, 0f);
                    pru.ambientColor = new Color(0.62f, 0.62f, 0.68f);

                    // Shot on black and on white: what differs between the two is the background showing through
                    Color[] onBlack = IconShot(pru, Color.black), onWhite = IconShot(pru, Color.white);
                    var px = new Color[onBlack.Length];
                    for (int i = 0; i < px.Length; i++)
                    {
                        Color k = onBlack[i], w = onWhite[i];
                        float a = 1f - Mathf.Clamp01(((w.r - k.r) + (w.g - k.g) + (w.b - k.b)) / 3f);
                        px[i] = a > 0.004f ? new Color(k.r / a, k.g / a, k.b / a, a) : Color.clear;
                    }
                    WriteIcon(path, px);
                }
                finally
                {
                    pru.Cleanup();
                }
            }
            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }

        static Color[] IconShot(PreviewRenderUtility pru, Color background)
        {
            pru.camera.backgroundColor = background;
            pru.BeginStaticPreview(new Rect(0f, 0f, IconSize, IconSize));
            pru.Render(true, false);
            Texture2D t = pru.EndStaticPreview();
            Color[] px = t.GetPixels();
            Object.DestroyImmediate(t);
            return px;
        }

        /// <summary>A shape from a coverage function over -1..1, in one colour that the HUD can tint, with the same outline as the model icons.</summary>
        static Sprite InkedShape(string name, System.Func<float, float, bool> inside, bool outline = true)
        {
            string path = Gen + "/T_Icon" + name + ".png";
            if (!File.Exists(path))
            {
                const int ss = 4;
                var px = new Color[IconSize * IconSize];
                for (int y = 0; y < IconSize; y++)
                    for (int x = 0; x < IconSize; x++)
                    {
                        int hit = 0;
                        for (int j = 0; j < ss; j++)
                            for (int i = 0; i < ss; i++)
                                if (inside(((x + (i + 0.5f) / ss) / IconSize) * 2f - 1f, ((y + (j + 0.5f) / ss) / IconSize) * 2f - 1f)) hit++;
                        px[y * IconSize + x] = new Color(1f, 1f, 1f, hit / (float)(ss * ss));
                    }
                WriteIcon(path, px, outline);
            }
            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }

        /// <summary>Saves a picture as a sprite, with a dark line round whatever is drawn in it.</summary>
        static void WriteIcon(string path, Color[] px, bool outline = true)
        {
            const int n = IconSize, r = 7;
            var result = new Color[px.Length];
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    Color c = px[y * n + x];
                    float line = 0f;
                    if (outline && c.a < 0.999f)
                        for (int j = -r; j <= r; j++)
                            for (int i = -r; i <= r; i++)
                            {
                                int xx = x + i, yy = y + j;
                                if (xx < 0 || yy < 0 || xx >= n || yy >= n) continue;
                                // A soft edge over the last pixel of the radius
                                float reach = Mathf.Clamp01(r - Mathf.Sqrt(i * i + j * j));
                                line = Mathf.Max(line, px[yy * n + xx].a * reach);
                            }
                    float a = Mathf.Max(c.a, line);
                    Color rgb = Color.Lerp(IconInk, c, c.a);
                    result[y * n + x] = new Color(rgb.r, rgb.g, rgb.b, a);
                }
            var t = new Texture2D(n, n, TextureFormat.RGBA32, false);
            t.SetPixels(result);
            File.WriteAllBytes(path, t.EncodeToPNG());
            Object.DestroyImmediate(t);
            AssetDatabase.ImportAsset(path);
            var imp = (TextureImporter)AssetImporter.GetAtPath(path);
            imp.textureType = TextureImporterType.Sprite;
            imp.alphaIsTransparency = true;
            imp.mipmapEnabled = true; // drawn at a quarter of its size: without mip maps the outline shimmers
            imp.SaveAndReimport();
        }

        /// <summary>The ring of the hover gauge: the part that empties.</summary>
        static Sprite RingSprite() => InkedShape("Ring", (x, y) =>
        {
            float r = Mathf.Sqrt(x * x + y * y);
            return r > 0.62f && r < 0.84f;
        }, false);

        /// <summary>The dark disc behind the ring, a little wider than it on both sides.</summary>
        static Sprite RingBackSprite() => InkedShape("RingBack", (x, y) => x * x + y * y < 0.95f * 0.95f, false);

        /// <summary>How far up the picture of the arrow its tip lies: the arrow hangs from there.</summary>
        const float MarkerTip = 0.075f;

        /// <summary>A fat arrow that points down, for the piece a stuck player is shown.</summary>
        static Sprite MarkerSprite() => InkedShape("Marker", (x, y) =>
        {
            const float tip = MarkerTip * 2f - 1f, neck = -0.05f;
            if (y > neck) return Mathf.Abs(x) < 0.24f && y < 0.82f;   // the shaft
            return y > tip && Mathf.Abs(x) < 0.66f * (y - tip) / (neck - tip); // the head, down to its tip
        });

        /// <summary>Three blades and a hub: the propeller on the hero's cap.</summary>
        static Sprite PropellerSprite() => InkedShape("Propeller", (x, y) =>
        {
            if (x * x + y * y < 0.17f * 0.17f) return true;
            for (int k = 0; k < 3; k++)
            {
                float a = k * 120f * Mathf.Deg2Rad, c = Mathf.Cos(a), s = Mathf.Sin(a);
                float bx = (x * c + y * s) / 0.2f, by = (-x * s + y * c - 0.42f) / 0.4f;
                if (bx * bx + by * by < 1f) return true;
            }
            return false;
        });
    }
}
