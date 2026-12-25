using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace TinkerTrek.EditorTools
{
    /// <summary>
    /// Scenery and pickups from the Meshy models in Assets/Game/Art/Props (sources and task ids in
    /// SourceArt/Meshy/README.md). Every user of a model falls back to primitives when its file is missing.
    /// </summary>
    public static partial class LevelBuilder
    {
        const string PropDir = "Assets/Game/Art/Props";

        static GameObject PropPrefab(string key)
        {
            string fbx = PropDir + "/" + key + ".fbx";
            if (!File.Exists(fbx)) return null;
            var importer = (ModelImporter)AssetImporter.GetAtPath(fbx);
            if (importer.materialImportMode != ModelImporterMaterialImportMode.None || !importer.isReadable || importer.importAnimation)
            {
                importer.materialImportMode = ModelImporterMaterialImportMode.None;
                importer.isReadable = true;
                importer.importAnimation = false;
                importer.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<GameObject>(fbx);
        }

        /// <summary>The model's painted texture on a lit material. With an emission colour the texture also glows in that colour.</summary>
        static Material PropMat(string key, float smoothness = 0.15f, float metallic = 0f, Color? emission = null, string variant = "")
        {
            var m = Lit("Prop_" + key + variant, Color.white, smoothness, metallic, emission);
            var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(PropDir + "/" + key + "_BaseColor.png");
            m.SetTexture("_BaseMap", tex);
            if (emission.HasValue) m.SetTexture("_EmissionMap", tex);
            EditorUtility.SetDirty(m);
            return m;
        }

        /// <summary>
        /// Places a model so that its bounding box has the size <paramref name="fit"/>; a zero component keeps
        /// the model's proportions. The origin of the returned object is the bottom centre of the model, or the
        /// top centre with <paramref name="hang"/>. Returns null when the model file is missing.
        /// </summary>
        static Transform Model(string key, string name, Transform parent, Vector3 localPos, Vector3 fit,
            float yaw = 0f, Material mat = null, bool hang = false, bool upright = false)
        {
            var prefab = PropPrefab(key);
            if (prefab == null) return null;

            var holder = new GameObject(name).transform;
            var fitT = new GameObject("Fit").transform;
            fitT.SetParent(holder, false);
            var inst = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            inst.transform.SetParent(fitT, false);
            if (mat == null) mat = PropMat(key);
            foreach (var r in inst.GetComponentsInChildren<Renderer>()) r.sharedMaterial = mat;

            Bounds b = BoundsOf(inst);
            if (upright)
            {
                // Stand a flat object on its edge: its thinnest axis becomes Z
                Vector3 sz = b.size;
                if (sz.y <= sz.x && sz.y <= sz.z) inst.transform.rotation = Quaternion.Euler(90f, 0f, 0f) * inst.transform.rotation;
                else if (sz.x <= sz.z) inst.transform.rotation = Quaternion.Euler(0f, 90f, 0f) * inst.transform.rotation;
                b = BoundsOf(inst);
            }

            float u = fit.y > 0f ? fit.y / b.size.y : fit.x > 0f ? fit.x / b.size.x : fit.z / b.size.z;
            var s = new Vector3(fit.x > 0f ? fit.x / b.size.x : u, fit.y > 0f ? fit.y / b.size.y : u, fit.z > 0f ? fit.z / b.size.z : u);
            fitT.localScale = s;
            fitT.localPosition = -Vector3.Scale(new Vector3(b.center.x, hang ? b.max.y : b.min.y, b.center.z), s);

            holder.SetParent(parent, false);
            holder.localPosition = localPos;
            holder.localRotation = Quaternion.Euler(0f, yaw, 0f);
            return holder;
        }

        static Bounds BoundsOf(GameObject go)
        {
            var rs = go.GetComponentsInChildren<Renderer>();
            Bounds b = rs[0].bounds;
            foreach (var r in rs) b.Encapsulate(r.bounds);
            return b;
        }

        static void Hide(GameObject primitive) => primitive.GetComponent<Renderer>().enabled = false;

        /// <summary>
        /// An island made from the Meshy island: stretched to <paramref name="size"/>, its top pressed flat at
        /// y = 0 and given the tiling grass, so what the hero stands on is exactly what is drawn.
        /// </summary>
        static bool IslandModel(Transform root, string name, Vector3 size)
        {
            var prefab = PropPrefab("island_base");
            if (prefab == null) return false;
            var mf = prefab.GetComponentInChildren<MeshFilter>();
            Mesh src = mf.sharedMesh;
            Matrix4x4 toWorld = mf.transform.localToWorldMatrix;

            Vector3[] v = src.vertices;
            Vector2[] uv = src.uv;
            Vector3 min = Vector3.positiveInfinity, max = Vector3.negativeInfinity;
            for (int i = 0; i < v.Length; i++)
            {
                v[i] = toWorld.MultiplyPoint3x4(v[i]);
                min = Vector3.Min(min, v[i]);
                max = Vector3.Max(max, v[i]);
            }
            Vector3 c = (min + max) * 0.5f, ext = max - min;
            var flat = new bool[v.Length];
            for (int i = 0; i < v.Length; i++)
            {
                float y = (v[i].y - max.y) / ext.y;
                flat[i] = y > -IslandTopBand;
                v[i] = new Vector3((v[i].x - c.x) / ext.x * size.x * IslandSpread, flat[i] ? 0f : y * size.y, (v[i].z - c.z) / ext.z * size.z * IslandSpread);
            }

            var verts = new List<Vector3>(v);
            var uvs = new List<Vector2>(uv);
            var side = new List<int>();
            var top = new List<int>();
            var topIndex = new Dictionary<int, int>();
            int[] tris = src.triangles;
            for (int t = 0; t < tris.Length; t += 3)
            {
                int a = tris[t], b = tris[t + 1], d = tris[t + 2];
                bool up = Vector3.Cross(v[b] - v[a], v[d] - v[a]).y > 0f;
                if (flat[a] && flat[b] && flat[d] && up)
                {
                    // The walkable top gets its own vertices: tiling grass, laid out in metres
                    foreach (int i in new[] { a, b, d })
                    {
                        if (!topIndex.TryGetValue(i, out int ni))
                        {
                            ni = verts.Count;
                            topIndex[i] = ni;
                            verts.Add(v[i]);
                            uvs.Add(new Vector2(v[i].x, v[i].z) / 2.8f);
                        }
                        top.Add(ni);
                    }
                }
                else { side.Add(a); side.Add(b); side.Add(d); }
            }

            string path = Gen + "/Island_" + name + ".asset";
            var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (mesh == null)
            {
                mesh = new Mesh();
                AssetDatabase.CreateAsset(mesh, path);
            }
            mesh.Clear();
            mesh.SetVertices(verts);
            mesh.SetUVs(0, uvs);
            mesh.subMeshCount = 2;
            mesh.SetTriangles(side, 0);
            mesh.SetTriangles(top, 1);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            EditorUtility.SetDirty(mesh);

            var go = new GameObject("Body");
            go.transform.SetParent(root, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            go.AddComponent<MeshRenderer>().sharedMaterials = level == 4 ? new[] { StormRock(), stormTop } : level == 3 ? new[] { FrostRock(), snowTop } : level == 2 ? new[] { NightRock(), slagTop } : new[] { PropMat("island_base", 0.1f), grassTop };
            go.AddComponent<MeshCollider>().sharedMesh = mesh;
            go.isStatic = true;
            return true;
        }

        // Share of the island's height, from the top, that is pressed flat into the walkable surface
        const float IslandTopBand = 0.07f;
        // The model's outline is rounder than the box the layout was planned on; widen it a little to cover the corners
        const float IslandSpread = 1.08f;

        /// <summary>A tower with a rotor that turns; the old one-piece windmill when the two models are missing.</summary>
        static void Windmill(Vector3 at, float height, float yaw)
        {
            if (PropPrefab("windmill_tower") == null || PropPrefab("windmill_rotor") == null) { Decor("windmill", at, height, yaw); return; }
            var root = new GameObject("Windmill").transform;
            root.SetParent(world, false);
            root.position = at;
            root.rotation = Quaternion.Euler(0f, yaw, 0f);
            Model("windmill_tower", "Tower", root, Vector3.zero, new Vector3(0f, height * 0.85f, 0f), WindmillHubYaw);
            var hub = new GameObject("Rotor").transform;
            hub.SetParent(root, false);
            hub.localPosition = new Vector3(0f, height * 0.78f, height * 0.13f);
            float d = height * 0.8f;
            Model("windmill_rotor", "Blades", hub, new Vector3(0f, -d * 0.5f, 0f), new Vector3(0f, d, 0f), 0f, null, false, true);
            hub.gameObject.AddComponent<Spinner>().degreesPerSecond = 45f;
        }

        const float WindmillHubYaw = 0f; // turns the tower model so that its hub cap faces the rotor

        /// <summary>A white shape on a clear background, drawn from a coverage function over -1..1, as a UI sprite.</summary>
        static Sprite ShapeSprite(string name, System.Func<float, float, bool> inside)
        {
            string path = Gen + "/T_" + name + ".png";
            if (!File.Exists(path))
            {
                const int n = 128, ss = 4;
                var t = new Texture2D(n, n, TextureFormat.RGBA32, false);
                for (int y = 0; y < n; y++)
                    for (int x = 0; x < n; x++)
                    {
                        int hit = 0;
                        for (int j = 0; j < ss; j++)
                            for (int i = 0; i < ss; i++)
                                if (inside(((x + (i + 0.5f) / ss) / n) * 2f - 1f, ((y + (j + 0.5f) / ss) / n) * 2f - 1f)) hit++;
                        t.SetPixel(x, y, new Color(1f, 1f, 1f, hit / (float)(ss * ss)));
                    }
                File.WriteAllBytes(path, t.EncodeToPNG());
                AssetDatabase.ImportAsset(path);
                var imp = (TextureImporter)AssetImporter.GetAtPath(path);
                imp.textureType = TextureImporterType.Sprite;
                imp.alphaIsTransparency = true;
                imp.mipmapEnabled = false;
                imp.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }

        static Sprite HeartSprite() => ShapeSprite("Heart", (x, y) =>
        {
            x *= 1.25f; y = y * 1.25f + 0.12f;
            float a = x * x + y * y - 1f;
            return a * a * a - x * x * y * y * y < 0f;
        });

        static Sprite GearSprite() => ShapeSprite("GearIcon", (x, y) =>
        {
            float r = Mathf.Sqrt(x * x + y * y), a = Mathf.Atan2(y, x);
            return r > 0.3f && r < (Mathf.Cos(a * 8f) > 0f ? 0.95f : 0.72f);
        });

        static Sprite CellSprite() => ShapeSprite("CellIcon", (x, y) =>
        {
            // A battery standing up: a rounded body and a small cap
            bool cap = Mathf.Abs(x) < 0.22f && y > 0.72f && y < 0.95f;
            float qx = Mathf.Max(Mathf.Abs(x) - 0.3f, 0f), qy = Mathf.Max(Mathf.Abs(y + 0.1f) - 0.6f, 0f);
            return cap || qx * qx + qy * qy < 0.2f * 0.2f;
        });

        /// <summary>The blur of the hero's turning propeller: two soft blades on a faint disc.</summary>
        static Material PropBlurMat()
        {
            string path = Gen + "/T_PropBlur.png";
            if (!File.Exists(path))
            {
                const int n = 128;
                var t = new Texture2D(n, n, TextureFormat.RGBA32, false);
                for (int y = 0; y < n; y++)
                    for (int x = 0; x < n; x++)
                    {
                        float px = (x + 0.5f) / n * 2f - 1f, py = (y + 0.5f) / n * 2f - 1f;
                        float r = Mathf.Sqrt(px * px + py * py), c = Mathf.Abs(Mathf.Cos(Mathf.Atan2(py, px)));
                        float alpha = Mathf.Clamp01((1f - r) * 8f) * (0.16f + 0.55f * Mathf.Pow(c, 10f));
                        t.SetPixel(x, y, new Color(1f, 1f, 1f, alpha));
                    }
                File.WriteAllBytes(path, t.EncodeToPNG());
                AssetDatabase.ImportAsset(path);
            }
            var m = Ghost("PropBlur", new Color(0.75f, 0.95f, 1f));
            m.color = new Color(0.75f, 0.95f, 1f, 1f);
            m.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(path));
            m.SetFloat("_Cull", 0f);
            EditorUtility.SetDirty(m);
            return m;
        }

        static void Decor(string key, Vector3 at, float height, float yaw)
        {
            var m = Model(key, key, world, at, new Vector3(0f, height, 0f), yaw);
            if (m != null) m.gameObject.isStatic = true;
        }
    }
}
