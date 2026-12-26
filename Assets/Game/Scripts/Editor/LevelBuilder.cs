using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;

namespace TinkerTrek.EditorTools
{
    /// <summary>
    /// Generates the whole level from code: materials, lighting, post-processing, islands, pickups,
    /// enemies, the hero, the camera and the HUD. Menu: Tinker Trek > Build Level. Safe to run again.
    /// Nothing in the scene is placed by hand, so change this file, not the scene.
    /// </summary>
    public static partial class LevelBuilder
    {
        public const string ScenePath = "Assets/Game/Scenes/Level01.unity";
        const string Gen = "Assets/Game/Generated";

        static Material grass, earth, stone, wood, leaf, leafB, copper, teal, lensMat, dark, gold, cellMat, bugMat, bugEye, cloud, metal, lampOff, dustMat, sparkMat, platformMat, grassTop;
        static Transform world;
        static int gearCount, cellCount;
        static int level; // the level being built: 1 Scrapyard Skies (day), 2 Furnace Night, 3 Frostpipe Heights (dawn), 4 Stormlight Spire (a storm at dusk)
        static readonly string[] LevelNames = { "Scrapyard Skies", "Furnace Night", "Frostpipe Heights", "Stormlight Spire" };
        public static string ScenePathFor(int n) => "Assets/Game/Scenes/Level" + n.ToString("00") + ".unity";

        [MenuItem("Tinker Trek/Build Level")]
        public static void Build()
        {
            Directory.CreateDirectory(Gen);
            Directory.CreateDirectory("Assets/Game/Scenes");
            AssetDatabase.Refresh();

            MakeMaterials();
            TuneRenderPipeline();
            TuneAudio();

            var scenes = new EditorBuildSettingsScene[LevelNames.Length];
            for (level = 1; level <= LevelNames.Length; level++)
            {
                BuildScene();
                scenes[level - 1] = new EditorBuildSettingsScene(ScenePathFor(level), true);
            }
            EditorBuildSettings.scenes = scenes;
            PlayerSettings.productName = "Tinker Trek";
            PlayerSettings.runInBackground = true;
            // Gzip with the fallback loader runs on any static host, with no server headers to set up
            PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Gzip;
            PlayerSettings.WebGL.decompressionFallback = true;
            PlayerSettings.WebGL.template = "PROJECT:TinkerTrek"; // Assets/WebGLTemplates/TinkerTrek: full window, title and controls while loading
            // The Editor copies a material's base colour into its old _Color slot when it next loads it. Done here,
            // the files are saved as the Editor wants them and none shows as changed after a test run.
            foreach (string guid in AssetDatabase.FindAssets("t:Material", new[] { Gen }))
            {
                var m = AssetDatabase.LoadAssetAtPath<Material>(AssetDatabase.GUIDToAssetPath(guid));
                if (m.HasProperty("_Color") && m.HasProperty("_BaseColor")) m.SetColor("_Color", m.GetColor("_BaseColor"));
            }
            AssetDatabase.SaveAssets();
        }

        static void BuildScene()
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            world = new GameObject("World").transform;
            gearCount = cellCount = 0;

            Lighting();
            var hero = Hero(new Vector3(0f, 0.05f, -3f));
            var cam = Camera(hero);
            Level();
            // The answers of each pipe yard, for the arrow a stuck player is shown: found here, once its outlets are all laid
            foreach (var yard in world.GetComponentsInChildren<PipeGrid>())
            {
                yard.answers = yard.Answers();
                if (yard.answers.Length == 0) Debug.LogError("Tinker Trek: the pipe yard at " + yard.transform.position + " has no answer.");
            }
            var hud = BuildHud();

            var gmGo = new GameObject("Game");
            var gm = gmGo.AddComponent<GameManager>();
            gm.player = hero;
            gm.cam = cam;
            gm.hud = hud;
            gm.GearsTotal = gearCount;
            gm.cellsNeeded = cellCount;
            gm.level = level;
            gm.levelCount = LevelNames.Length;
            gm.levelName = LevelNames[level - 1];
            hero.GetComponent<PlayerVisuals>().cam = cam;

            EditorSceneManager.SaveScene(scene, ScenePathFor(level));
            Debug.Log("Tinker Trek: level " + level + " built, " + gearCount + " gears, " + cellCount + " cells.");
        }

        // ---------- materials ----------

        static void MakeMaterials()
        {
            grass = Lit("Grass", new Color(0.36f, 0.72f, 0.33f), 0.15f);
            earth = Lit("Earth", new Color(0.55f, 0.36f, 0.26f), 0.1f);
            stone = Lit("Stone", new Color(0.62f, 0.6f, 0.66f), 0.25f);
            wood = Lit("Wood", new Color(0.45f, 0.29f, 0.2f), 0.2f);
            leaf = Lit("Leaf", new Color(0.24f, 0.6f, 0.42f), 0.2f);
            leafB = Lit("LeafWarm", new Color(0.93f, 0.55f, 0.3f), 0.2f);
            copper = Lit("Copper", new Color(0.86f, 0.42f, 0.2f), 0.55f, 0.6f);
            teal = Lit("Teal", new Color(0.2f, 0.55f, 0.56f), 0.5f, 0.4f);
            dark = Lit("DarkMetal", new Color(0.16f, 0.17f, 0.2f), 0.5f, 0.7f);
            metal = Lit("Metal", new Color(0.7f, 0.72f, 0.76f), 0.7f, 0.9f);
            platformMat = Lit("Platform", new Color(0.95f, 0.78f, 0.36f), 0.4f, 0.2f);
            lensMat = Lit("Lens", new Color(1f, 0.7f, 0.2f), 0.9f, 0f, new Color(1f, 0.6f, 0.1f) * 2.5f);
            gold = Lit("Gear", new Color(1f, 0.8f, 0.25f), 0.8f, 0.9f, new Color(1f, 0.6f, 0.1f) * 0.35f);
            cellMat = Lit("PowerCell", new Color(0.3f, 0.95f, 0.9f), 0.9f, 0.2f, new Color(0.2f, 1f, 0.9f) * 4f);
            bugMat = Lit("RustBug", new Color(0.52f, 0.2f, 0.16f), 0.3f, 0.5f);
            bugEye = Lit("RustBugEye", new Color(1f, 0.9f, 0.3f), 0.8f, 0f, new Color(1f, 0.85f, 0.2f) * 3f);
            lampOff = Lit("Lamp", new Color(0.5f, 0.55f, 0.6f), 0.8f, 0.1f, new Color(0.1f, 0.12f, 0.14f));
            cloud = Lit("Cloud", new Color(1f, 0.98f, 0.95f), 0f, 0f, new Color(0.55f, 0.5f, 0.5f));

            grass.SetTexture("_BaseMap", Mottle("Grass", 11, 0.16f));
            grass.SetTextureScale("_BaseMap", new Vector2(5f, 5f));
            grassTop = Lit("GrassTop", new Color(0.36f, 0.72f, 0.33f), 0.15f);
            grassTop.SetTexture("_BaseMap", grass.GetTexture("_BaseMap"));
            earth.SetTexture("_BaseMap", Mottle("Earth", 23, 0.22f));
            earth.SetTextureScale("_BaseMap", new Vector2(3f, 2f));
            stone.SetTexture("_BaseMap", Mottle("Stone", 37, 0.14f));
            stone.SetTextureScale("_BaseMap", new Vector2(2f, 2f));

            var tex = SoftDot();
            dustMat = Particle("Dust", tex, new Color(1f, 0.96f, 0.88f, 0.7f));
            sparkMat = Particle("Spark", tex, new Color(1f, 0.85f, 0.4f, 1f) * 2f);
        }

        static Material Lit(string name, Color color, float smoothness, float metallic = 0f, Color? emission = null)
        {
            string path = Gen + "/M_" + name + ".mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null)
            {
                m = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                AssetDatabase.CreateAsset(m, path);
            }
            m.SetColor("_BaseColor", color);
            m.SetFloat("_Smoothness", smoothness);
            m.SetFloat("_Metallic", metallic);
            if (emission.HasValue)
            {
                m.EnableKeyword("_EMISSION");
                m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
                m.SetColor("_EmissionColor", emission.Value);
            }
            m.enableInstancing = true;
            EditorUtility.SetDirty(m);
            return m;
        }

        static Material Particle(string name, Texture2D tex, Color color)
        {
            string path = Gen + "/M_" + name + ".mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null)
            {
                m = new Material(Shader.Find("Universal Render Pipeline/Particles/Unlit"));
                AssetDatabase.CreateAsset(m, path);
            }
            m.SetTexture("_BaseMap", tex);
            m.SetColor("_BaseColor", color);
            m.SetFloat("_Surface", 1f);
            m.SetFloat("_Blend", 0f);
            m.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
            m.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
            m.SetFloat("_ZWrite", 0f);
            m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            m.SetOverrideTag("RenderType", "Transparent");
            m.renderQueue = (int)RenderQueue.Transparent;
            EditorUtility.SetDirty(m);
            return m;
        }

        /// <summary>A tiling grey texture of soft blotches, multiplied with the material colour so big surfaces are not flat.</summary>
        static Texture2D Mottle(string name, int seed, float strength)
        {
            string path = Gen + "/T_" + name + ".png";
            if (!File.Exists(path))
            {
                const int n = 256;
                var t = new Texture2D(n, n, TextureFormat.RGBA32, false);
                for (int y = 0; y < n; y++)
                    for (int x = 0; x < n; x++)
                    {
                        // Periodic noise: sample on a torus so the edges match
                        float u = x / (float)n * Mathf.PI * 2f, v = y / (float)n * Mathf.PI * 2f;
                        float a = Mathf.PerlinNoise(seed + Mathf.Cos(u) * 1.3f + Mathf.Cos(v) * 0.7f, seed + Mathf.Sin(u) * 1.3f + Mathf.Sin(v) * 0.7f);
                        float b = Mathf.PerlinNoise(seed * 2 + Mathf.Cos(u) * 4f + Mathf.Sin(v) * 3f, seed * 2 + Mathf.Sin(u) * 4f + Mathf.Cos(v) * 3f);
                        float g = 1f - strength + strength * (a * 0.65f + b * 0.35f) * 1.6f;
                        t.SetPixel(x, y, new Color(g, g, g, 1f));
                    }
                File.WriteAllBytes(path, t.EncodeToPNG());
                AssetDatabase.ImportAsset(path);
            }
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        static Texture2D SoftDot()
        {
            string path = Gen + "/T_SoftDot.png";
            if (!File.Exists(path))
            {
                const int n = 64;
                var t = new Texture2D(n, n, TextureFormat.RGBA32, false);
                for (int y = 0; y < n; y++)
                    for (int x = 0; x < n; x++)
                    {
                        float d = Vector2.Distance(new Vector2(x, y), new Vector2(n - 1, n - 1) * 0.5f) / (n * 0.5f);
                        float a = Mathf.Clamp01(1f - d);
                        t.SetPixel(x, y, new Color(1f, 1f, 1f, a * a));
                    }
                File.WriteAllBytes(path, t.EncodeToPNG());
                AssetDatabase.ImportAsset(path);
            }
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        // ---------- rendering ----------

        /// <summary>The music stays compressed in memory, at a quality that keeps the web download small.</summary>
        static void TuneAudio()
        {
            var importer = AssetImporter.GetAtPath("Assets/Game/Audio/Resources/Audio/music_level.mp3") as AudioImporter;
            if (importer == null) return;
            var s = importer.defaultSampleSettings;
            if (s.loadType == AudioClipLoadType.CompressedInMemory && s.quality == 0.5f) return;
            s.loadType = AudioClipLoadType.CompressedInMemory;
            s.compressionFormat = AudioCompressionFormat.Vorbis;
            s.quality = 0.5f;
            importer.defaultSampleSettings = s;
            importer.SaveAndReimport();
        }

        static void TuneRenderPipeline()
        {
            foreach (string guid in AssetDatabase.FindAssets("t:UniversalRenderPipelineAsset", new[] { "Assets/Settings" }))
            {
                var asset = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(AssetDatabase.GUIDToAssetPath(guid));
                bool mobile = asset.name.Contains("Mobile");
                asset.supportsHDR = true;
                asset.msaaSampleCount = 4;
                asset.shadowDistance = mobile ? 55f : 80f;
                asset.shadowCascadeCount = mobile ? 2 : 4;
                var so = new SerializedObject(asset);
                Set(so, "m_MainLightShadowmapResolution", mobile ? 2048 : 4096);
                Set(so, "m_SoftShadowsSupported", true);
                Set(so, "m_MainLightShadowsSupported", true);
                so.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(asset);
            }

            // The browser is a desktop target here: give it the PC tier, not the mobile one it defaults to
            var quality = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/QualitySettings.asset")[0]);
            var perPlatform = quality.FindProperty("m_PerPlatformDefaultQuality");
            int pc = System.Array.IndexOf(QualitySettings.names, "PC");
            for (int i = 0; i < perPlatform.arraySize && pc >= 0; i++)
            {
                var entry = perPlatform.GetArrayElementAtIndex(i);
                if (entry.FindPropertyRelative("first").stringValue == "WebGL") entry.FindPropertyRelative("second").intValue = pc;
            }
            quality.ApplyModifiedPropertiesWithoutUndo();
        }

        static void Set(SerializedObject so, string name, int value)
        {
            var p = so.FindProperty(name);
            if (p != null) p.intValue = value;
        }

        static void Set(SerializedObject so, string name, bool value)
        {
            var p = so.FindProperty(name);
            if (p != null) p.boolValue = value;
        }

        static void Lighting()
        {
            if (level == 2) { NightLighting(); return; }
            if (level == 3) { DawnLighting(); return; }
            if (level == 4) { StormLighting(); return; }
            var sunGo = new GameObject("Sun");
            var sun = sunGo.AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.color = new Color(1f, 0.92f, 0.78f);
            sun.intensity = 1.35f;
            sun.shadows = LightShadows.Soft;
            sun.shadowStrength = 0.75f;
            sunGo.transform.rotation = Quaternion.Euler(40f, -38f, 0f);
            RenderSettings.sun = sun;

            string skyPath = Gen + "/M_Sky.mat";
            var sky = AssetDatabase.LoadAssetAtPath<Material>(skyPath);
            if (sky == null)
            {
                sky = new Material(Shader.Find("Skybox/Procedural"));
                AssetDatabase.CreateAsset(sky, skyPath);
            }
            sky.SetFloat("_SunSize", 0.05f);
            sky.SetFloat("_AtmosphereThickness", 0.85f);
            sky.SetColor("_SkyTint", new Color(0.45f, 0.62f, 0.9f));
            sky.SetColor("_GroundColor", new Color(0.72f, 0.82f, 0.97f));
            sky.SetFloat("_Exposure", 1.25f);
            EditorUtility.SetDirty(sky);
            RenderSettings.skybox = sky;

            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.62f, 0.74f, 0.98f);
            RenderSettings.ambientEquatorColor = new Color(0.72f, 0.66f, 0.62f);
            RenderSettings.ambientGroundColor = new Color(0.42f, 0.33f, 0.36f);
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogColor = new Color(0.8f, 0.8f, 0.92f);
            RenderSettings.fogStartDistance = 45f;
            RenderSettings.fogEndDistance = 190f;

            string profilePath = Gen + "/LevelVolume.asset";
            AssetDatabase.DeleteAsset(profilePath);
            var profile = ScriptableObject.CreateInstance<VolumeProfile>();
            AssetDatabase.CreateAsset(profile, profilePath);
            var tone = Add<Tonemapping>(profile);
            tone.mode.Override(TonemappingMode.Neutral);
            var bloom = Add<Bloom>(profile);
            bloom.threshold.Override(1f);
            bloom.intensity.Override(0.7f);
            bloom.scatter.Override(0.72f);
            var grade = Add<ColorAdjustments>(profile);
            grade.postExposure.Override(0.15f);
            grade.contrast.Override(14f);
            grade.saturation.Override(16f);
            var white = Add<WhiteBalance>(profile);
            white.temperature.Override(8f);
            var vig = Add<Vignette>(profile);
            vig.intensity.Override(0.22f);
            vig.smoothness.Override(0.45f);
            EditorUtility.SetDirty(profile);

            var volGo = new GameObject("PostProcessing");
            var vol = volGo.AddComponent<Volume>();
            vol.isGlobal = true;
            vol.sharedProfile = profile;
        }

        /// <summary>Level 2: moonlight from above, furnace glow from below, and more bloom for the fires.</summary>
        static void NightLighting()
        {
            var moonGo = new GameObject("Moon");
            var moon = moonGo.AddComponent<Light>();
            moon.type = LightType.Directional;
            moon.color = new Color(0.62f, 0.74f, 1f);
            moon.intensity = 0.9f;
            moon.shadows = LightShadows.Soft;
            moon.shadowStrength = 0.6f;
            moonGo.transform.rotation = Quaternion.Euler(48f, 32f, 0f);
            RenderSettings.sun = moon;

            string skyPath = Gen + "/M_SkyNight.mat";
            var sky = AssetDatabase.LoadAssetAtPath<Material>(skyPath);
            if (sky == null)
            {
                sky = new Material(Shader.Find("Skybox/Procedural"));
                AssetDatabase.CreateAsset(sky, skyPath);
            }
            sky.SetFloat("_SunSize", 0.035f);
            sky.SetFloat("_AtmosphereThickness", 0.55f);
            sky.SetColor("_SkyTint", new Color(0.2f, 0.25f, 0.6f));
            sky.SetColor("_GroundColor", new Color(0.1f, 0.07f, 0.16f));
            sky.SetFloat("_Exposure", 0.32f);
            EditorUtility.SetDirty(sky);
            RenderSettings.skybox = sky;

            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.3f, 0.36f, 0.62f);
            RenderSettings.ambientEquatorColor = new Color(0.34f, 0.27f, 0.36f);
            RenderSettings.ambientGroundColor = new Color(0.36f, 0.17f, 0.12f);
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogColor = new Color(0.1f, 0.09f, 0.19f);
            RenderSettings.fogStartDistance = 40f;
            RenderSettings.fogEndDistance = 170f;

            string profilePath = Gen + "/LevelVolumeNight.asset";
            AssetDatabase.DeleteAsset(profilePath);
            var profile = ScriptableObject.CreateInstance<VolumeProfile>();
            AssetDatabase.CreateAsset(profile, profilePath);
            Add<Tonemapping>(profile).mode.Override(TonemappingMode.Neutral);
            var bloom = Add<Bloom>(profile);
            bloom.threshold.Override(0.9f);
            bloom.intensity.Override(1.1f);
            bloom.scatter.Override(0.75f);
            var grade = Add<ColorAdjustments>(profile);
            grade.postExposure.Override(0.2f);
            grade.contrast.Override(12f);
            grade.saturation.Override(18f);
            Add<WhiteBalance>(profile).temperature.Override(-6f);
            var vig = Add<Vignette>(profile);
            vig.intensity.Override(0.3f);
            vig.smoothness.Override(0.45f);
            EditorUtility.SetDirty(profile);

            var vol = new GameObject("PostProcessing").AddComponent<Volume>();
            vol.isGlobal = true;
            vol.sharedProfile = profile;
        }

        static T Add<T>(VolumeProfile profile) where T : VolumeComponent
        {
            var c = profile.Add<T>(true);
            c.hideFlags = HideFlags.HideInInspector | HideFlags.HideInHierarchy;
            AssetDatabase.AddObjectToAsset(c, profile);
            return c;
        }

        // ---------- hero and camera ----------

        static PlayerMotor Hero(Vector3 pos)
        {
            var go = new GameObject("Hero");
            go.layer = 2; // Ignore Raycast: ground and camera probes skip the hero
            go.transform.position = pos;
            var cc = go.AddComponent<CharacterController>();
            cc.height = 1f;
            cc.radius = 0.3f;
            cc.center = new Vector3(0f, 0.5f, 0f);
            cc.skinWidth = 0.03f;
            var motor = go.AddComponent<PlayerMotor>();
            motor.groundMask = ~(1 << 2);

            Animator animator = null;
            var rig = HeroModelAvailable
                ? BuildHeroModel(go.transform, out animator)
                : HeroRig.Build(go.transform, copper, teal, lensMat, dark);
            var vis = go.AddComponent<PlayerVisuals>();
            vis.motor = motor;
            vis.rig = rig;
            vis.animator = animator;
            vis.dust = Particles("Dust", null, dustMat, 0.45f, 0.5f, 0.22f, 1.2f, 0.3f, false);
            vis.hoverSparks = Particles("HoverSparks", rig.head != null ? rig.head : rig.root, sparkMat, 0.3f, 0.35f, 0.07f, 1.5f, -0.6f, true);
            vis.hoverSparks.transform.localPosition = new Vector3(0f, rig.head != null ? 0.8f : 1.15f, 0f);
            return motor;
        }

        static ParticleSystem Particles(string name, Transform parent, Material mat, float life, float radius, float size, float speed, float gravity, bool looping)
        {
            var go = new GameObject(name);
            if (parent != null) go.transform.SetParent(parent, false);
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main;
            main.playOnAwake = false;
            main.loop = looping;
            main.startLifetime = new ParticleSystem.MinMaxCurve(life * 0.6f, life);
            main.startSpeed = new ParticleSystem.MinMaxCurve(speed * 0.4f, speed);
            main.startSize = new ParticleSystem.MinMaxCurve(size * 0.6f, size);
            main.gravityModifier = gravity;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = 200;
            var em = ps.emission;
            em.rateOverTime = looping ? 40f : 0f;
            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Circle;
            shape.radius = radius;
            shape.rotation = new Vector3(90f, 0f, 0f);
            var sol = ps.sizeOverLifetime;
            sol.enabled = true;
            sol.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.EaseInOut(0f, 1f, 1f, 0f));
            go.GetComponent<ParticleSystemRenderer>().sharedMaterial = mat;
            return ps;
        }

        static ParticleSystem Burst(Transform parent, Material mat, int count, float size, float speed)
        {
            var ps = Particles("Burst", parent, mat, 0.6f, 0.2f, size, speed, 0.8f, false);
            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Sphere;
            var em = ps.emission;
            em.SetBursts(new[] { new ParticleSystem.Burst(0f, (short)count) });
            ps.transform.localPosition = Vector3.up * 0.3f;
            return ps;
        }

        static OrbitCamera Camera(PlayerMotor hero)
        {
            var go = new GameObject("Main Camera");
            go.tag = "MainCamera";
            var cam = go.AddComponent<Camera>();
            cam.fieldOfView = 58f;
            cam.nearClipPlane = 0.15f;
            cam.farClipPlane = 400f;
            go.AddComponent<AudioListener>();
            var data = go.AddComponent<UniversalAdditionalCameraData>();
            data.renderPostProcessing = true;
            data.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;
            var orbit = go.AddComponent<OrbitCamera>();
            orbit.target = hero;
            orbit.collisionMask = ~(1 << 2);
            hero.cameraTransform = go.transform;
            return orbit;
        }

        // ---------- HUD ----------

        static Hud BuildHud()
        {
            var canvasGo = new GameObject("HUD");
            var canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = canvasGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 1f;
            var hud = canvasGo.AddComponent<Hud>();
            var font = AssetDatabase.LoadAssetAtPath<Font>("Assets/Game/Fonts/Fredoka-SemiBold.ttf");
            if (font == null) font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            Color ink = new Color(0.12f, 0.1f, 0.16f, 0.6f);

            // Counters, top left
            // Each counter's icon is a picture of the thing itself; a flat shape stands in when its model is missing
            Sprite gearIcon = ModelIcon("gear", "Gear", new Vector3(-72f, 0f, 14f)), cellIcon = ModelIcon("power_cell", "Cell", new Vector3(0f, 200f, 12f)), heartIcon = ModelIcon("heart", "Heart", new Vector3(0f, 180f, 0f));
            hud.gearIcon = Icon(canvasGo.transform, gearIcon != null ? gearIcon : GearSprite(), gearIcon != null ? Color.white : new Color(1f, 0.8f, 0.25f), new Vector2(0f, 1f), new Vector2(72f, -72f), 84f).rectTransform;
            hud.gears = Label(canvasGo.transform, font, "0 / 0", 48, TextAnchor.MiddleLeft, new Vector2(0f, 1f), new Vector2(124f, -72f), new Vector2(360f, 70f), ink);
            hud.cellIcon = Icon(canvasGo.transform, cellIcon != null ? cellIcon : CellSprite(), cellIcon != null ? Color.white : new Color(0.3f, 0.95f, 0.9f), new Vector2(0f, 1f), new Vector2(72f, -158f), 84f).rectTransform;
            hud.cells = Label(canvasGo.transform, font, "0 / 3", 48, TextAnchor.MiddleLeft, new Vector2(0f, 1f), new Vector2(124f, -158f), new Vector2(360f, 70f), ink);
            hud.hearts = new Image[3];
            for (int i = 0; i < 3; i++)
                hud.hearts[i] = Icon(canvasGo.transform, heartIcon != null ? heartIcon : HeartSprite(), Color.white, new Vector2(1f, 1f), new Vector2(-76f - 88f * (2 - i), -76f), 92f);
            hud.heartFull = heartIcon != null ? Color.white : new Color(1f, 0.32f, 0.3f);
            hud.tip = Label(canvasGo.transform, font, "", 40, TextAnchor.MiddleCenter, new Vector2(0.5f, 0f), new Vector2(0f, 110f), new Vector2(1700f, 70f), ink);
            Wide(hud.tip, TextAnchor.LowerCenter);
            hud.hint = Label(canvasGo.transform, font, "", 40, TextAnchor.MiddleCenter, new Vector2(0.5f, 1f), new Vector2(0f, -80f), new Vector2(1100f, 70f), ink);

            // Hover gauge: a ring beside the hero that empties as the propeller tires, with the propeller in its middle
            var gauge = Icon(canvasGo.transform, RingBackSprite(), new Color(IconInk.r, IconInk.g, IconInk.b, 0.78f), new Vector2(0.5f, 0.5f), new Vector2(110f, 60f), 78f);
            gauge.name = "HoverGauge";
            var bar = Icon(gauge.transform, RingSprite(), new Color(1f, 0.85f, 0.4f), new Vector2(0.5f, 0.5f), Vector2.zero, 78f);
            bar.type = Image.Type.Filled;
            bar.fillMethod = Image.FillMethod.Radial360;
            bar.fillOrigin = (int)Image.Origin360.Top;
            bar.fillClockwise = false;
            hud.hoverBar = bar;
            hud.hoverRoot = gauge.rectTransform;
            hud.hoverProp = Icon(gauge.transform, PropellerSprite(), Color.white, new Vector2(0.5f, 0.5f), Vector2.zero, 46f).rectTransform;
            gauge.gameObject.SetActive(false);

            // The arrow over the piece a stuck player is shown: it hangs from its tip, so it turns about the piece
            var marker = Icon(canvasGo.transform, MarkerSprite(), new Color(1f, 0.85f, 0.4f), new Vector2(0.5f, 0.5f), Vector2.zero, 110f);
            marker.name = "Marker";
            marker.rectTransform.pivot = new Vector2(0.5f, MarkerTip);
            hud.marker = marker.rectTransform;
            marker.gameObject.SetActive(false);

            // Fade for respawns
            hud.fade = Panel(canvasGo.transform, "Fade", new Color(0.05f, 0.04f, 0.08f, 0f));

            // Title card
            hud.title = Panel(canvasGo.transform, "Title", new Color(0.08f, 0.07f, 0.14f, 0.55f)).gameObject;
            Label(hud.title.transform, font, "TINKER TREK", 150, TextAnchor.MiddleCenter, new Vector2(0.5f, 0.5f), new Vector2(0f, 150f), new Vector2(1600f, 200f), ink).color = new Color(1f, 0.8f, 0.35f);
            Label(hud.title.transform, font, "Find the power cells and light the beacon", 52, TextAnchor.MiddleCenter, new Vector2(0.5f, 0.5f), new Vector2(0f, 10f), new Vector2(1600f, 80f), ink);
            Label(hud.title.transform, font, "Press  A  or  Space  to start", 60, TextAnchor.MiddleCenter, new Vector2(0.5f, 0.5f), new Vector2(0f, -120f), new Vector2(1600f, 90f), ink);
            hud.levelLine = Label(hud.title.transform, font, "", 46, TextAnchor.MiddleCenter, new Vector2(0.5f, 0.5f), new Vector2(0f, -215f), new Vector2(1600f, 70f), ink);
            hud.levelLine.color = new Color(1f, 0.8f, 0.35f);
            Label(hud.title.transform, font, "Left / right: choose the level", 30, TextAnchor.MiddleCenter, new Vector2(0.5f, 0.5f), new Vector2(0f, -268f), new Vector2(1600f, 50f), ink);
            Wide(Label(hud.title.transform, font, "Left stick: move      Right stick: camera      A: jump, again in the air to hover\nX: spin      Start: pause", 34, TextAnchor.MiddleCenter, new Vector2(0.5f, 0f), new Vector2(0f, 110f), new Vector2(1800f, 60f), ink), TextAnchor.LowerCenter);
            Wide(Label(hud.title.transform, font, "Keyboard: WASD, Space, E, hold right mouse to look, Esc or P to pause", 30, TextAnchor.MiddleCenter, new Vector2(0.5f, 0f), new Vector2(0f, 60f), new Vector2(1800f, 50f), ink), TextAnchor.UpperCenter);

            // Win card
            hud.win = Panel(canvasGo.transform, "Win", new Color(0.08f, 0.07f, 0.14f, 0.55f)).gameObject;
            Label(hud.win.transform, font, "BEACON LIT!", 150, TextAnchor.MiddleCenter, new Vector2(0.5f, 0.5f), new Vector2(0f, 130f), new Vector2(1600f, 200f), ink).color = new Color(1f, 0.8f, 0.35f);
            hud.winDetail = Label(hud.win.transform, font, "", 56, TextAnchor.MiddleCenter, new Vector2(0.5f, 0.5f), new Vector2(0f, -10f), new Vector2(1600f, 80f), ink);
            hud.winNext = Label(hud.win.transform, font, "Press  A  or  Space  to play again", 50, TextAnchor.MiddleCenter, new Vector2(0.5f, 0.5f), new Vector2(0f, -130f), new Vector2(1600f, 80f), ink);
            hud.win.SetActive(false);

            // Pause card
            hud.pause = Panel(canvasGo.transform, "Pause", new Color(0.08f, 0.07f, 0.14f, 0.7f)).gameObject;
            Label(hud.pause.transform, font, "PAUSED", 120, TextAnchor.MiddleCenter, new Vector2(0.5f, 0.5f), new Vector2(0f, 260f), new Vector2(1600f, 160f), ink).color = new Color(1f, 0.8f, 0.35f);
            hud.pauseLines = new Text[5];
            for (int i = 0; i < 5; i++)
                hud.pauseLines[i] = Label(hud.pause.transform, font, "", 60, TextAnchor.MiddleCenter, new Vector2(0.5f, 0.5f), new Vector2(0f, 110f - 85f * i), new Vector2(1600f, 90f), ink);
            Wide(Label(hud.pause.transform, font, "Up / down: choose      Left / right: change      A or Space: select      Start, Esc or P: back", 32, TextAnchor.MiddleCenter, new Vector2(0.5f, 0f), new Vector2(0f, 90f), new Vector2(1800f, 60f), ink), TextAnchor.LowerCenter);

            // The playtest log: a page that covers the pause card, with a column for each thing it counts.
            // The columns keep within 700 of the middle of their table, which the HUD shrinks to fit a narrower window.
            hud.log = Panel(hud.pause.transform, "Log", new Color(0.08f, 0.07f, 0.14f, 1f)).gameObject;
            hud.logTable = (RectTransform)new GameObject("Table", typeof(RectTransform)).transform;
            hud.logTable.SetParent(hud.log.transform, false);
            hud.logTable.sizeDelta = new Vector2(Hud.LogWidth, 1080f);
            Label(hud.logTable, font, "PUZZLE LOG", 80, TextAnchor.MiddleCenter, new Vector2(0.5f, 0.5f), new Vector2(0f, 350f), new Vector2(1400f, 110f), ink).color = new Color(1f, 0.8f, 0.35f);
            hud.logTitle = Label(hud.logTable, font, "", 46, TextAnchor.MiddleCenter, new Vector2(0.5f, 0.5f), new Vector2(0f, 262f), new Vector2(1400f, 70f), ink);
            float[] columnX = { -640f, 40f, 230f, 420f, 600f };
            hud.logColumns = new Text[columnX.Length];
            for (int c = 0; c < columnX.Length; c++)
            {
                var column = Label(hud.logTable, font, "", 42, c == 0 ? TextAnchor.MiddleLeft : TextAnchor.MiddleCenter, new Vector2(0.5f, 0.5f), new Vector2(columnX[c], -40f), new Vector2(c == 0 ? 580f : 200f, 520f), ink);
                column.alignment = c == 0 ? TextAnchor.UpperLeft : TextAnchor.UpperCenter;
                column.supportRichText = true;
                column.verticalOverflow = VerticalWrapMode.Overflow;
                hud.logColumns[c] = column;
            }
            var key = Label(hud.log.transform, font, "White: solved      Gold: begun      Grey: not reached", 32, TextAnchor.MiddleCenter, new Vector2(0.5f, 0f), new Vector2(0f, 150f), new Vector2(1800f, 60f), ink);
            key.color = new Color(0.54f, 0.53f, 0.61f);
            Wide(key, TextAnchor.LowerCenter);
            Wide(Label(hud.log.transform, font, "Left / right: another level      A or Space: back", 32, TextAnchor.MiddleCenter, new Vector2(0.5f, 0f), new Vector2(0f, 90f), new Vector2(1800f, 60f), ink), TextAnchor.LowerCenter);
            hud.log.SetActive(false);
            hud.pause.SetActive(false);
            return hud;
        }

        static Image Panel(Transform parent, string name, Color color)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var rt = (RectTransform)go.transform;
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = rt.offsetMax = Vector2.zero;
            var img = go.AddComponent<Image>();
            img.color = color;
            img.raycastTarget = false;
            return img;
        }

        static Image Icon(Transform parent, Sprite sprite, Color color, Vector2 anchor, Vector2 pos, float size)
        {
            var go = new GameObject("Icon", typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var rt = (RectTransform)go.transform;
            rt.anchorMin = rt.anchorMax = anchor;
            rt.anchoredPosition = pos;
            rt.sizeDelta = new Vector2(size, size);
            var img = go.AddComponent<Image>();
            img.sprite = sprite;
            img.color = color;
            img.raycastTarget = false;
            return img;
        }

        /// <summary>Makes a line span the screen and wrap, so a narrow window does not cut it off.</summary>
        static void Wide(Text t, TextAnchor align)
        {
            var rt = t.rectTransform;
            float y = rt.anchoredPosition.y;
            rt.anchorMin = new Vector2(0f, rt.anchorMin.y);
            rt.anchorMax = new Vector2(1f, rt.anchorMax.y);
            rt.sizeDelta = new Vector2(-120f, rt.sizeDelta.y);
            rt.anchoredPosition = new Vector2(0f, y);
            t.horizontalOverflow = HorizontalWrapMode.Wrap;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            t.alignment = align;
        }

        static Text Label(Transform parent, Font font, string text, int size, TextAnchor align, Vector2 anchor, Vector2 pos, Vector2 box, Color shadow)
        {
            var go = new GameObject("Text", typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var rt = (RectTransform)go.transform;
            rt.anchorMin = rt.anchorMax = anchor;
            rt.pivot = new Vector2(align == TextAnchor.MiddleLeft ? 0f : 0.5f, 0.5f);
            rt.anchoredPosition = pos;
            rt.sizeDelta = box;
            var t = go.AddComponent<Text>();
            t.font = font;
            t.text = text;
            t.fontSize = size;
            t.fontStyle = font.name.StartsWith("Fredoka") ? FontStyle.Normal : FontStyle.Bold; // the game font is already heavy
            t.alignment = align;
            t.color = Color.white;
            t.raycastTarget = false;
            t.horizontalOverflow = HorizontalWrapMode.Overflow;
            var sh = go.AddComponent<Shadow>();
            sh.effectColor = shadow;
            sh.effectDistance = new Vector2(3f, -3f);
            return t;
        }
    }
}
