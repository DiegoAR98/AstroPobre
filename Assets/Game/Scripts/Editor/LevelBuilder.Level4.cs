using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace TinkerTrek.EditorTools
{
    /// <summary>
    /// Level 4, Stormlight Spire: mossy rock under a storm at dusk. Its puzzles are made of light and sound: yards
    /// where a lamp's beam is led by mirrors to crystals (<see cref="BeamGrid"/>), and chimes wired together so that
    /// a strike flips its neighbours too (<see cref="ChimeRing"/>). Arcs leap between coils across the walkways.
    /// </summary>
    public static partial class LevelBuilder
    {
        static Material stormTop, arcMat, boltMat;

        static Material StormRock()
        {
            var m = PropMat("island_base", 0.2f, 0f, null, "Storm");
            m.SetColor("_BaseColor", new Color(0.6f, 0.62f, 0.82f));
            return m;
        }

        /// <summary>Level 4: a low sun under storm cloud, a violet sky and deep fog.</summary>
        static void StormLighting()
        {
            var sunGo = new GameObject("Sun");
            var sun = sunGo.AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.color = new Color(1f, 0.66f, 0.46f);
            sun.intensity = 1.25f;
            sun.shadows = LightShadows.Soft;
            sun.shadowStrength = 0.75f;
            sunGo.transform.rotation = Quaternion.Euler(14f, 140f, 0f);
            RenderSettings.sun = sun;

            string skyPath = Gen + "/M_SkyStorm.mat";
            var sky = AssetDatabase.LoadAssetAtPath<Material>(skyPath);
            if (sky == null)
            {
                sky = new Material(Shader.Find("Skybox/Procedural"));
                AssetDatabase.CreateAsset(sky, skyPath);
            }
            sky.SetFloat("_SunSize", 0.07f);
            sky.SetFloat("_AtmosphereThickness", 0.8f);
            sky.SetColor("_SkyTint", new Color(0.65f, 0.4f, 0.55f));
            sky.SetColor("_GroundColor", new Color(0.5f, 0.4f, 0.66f));
            sky.SetFloat("_Exposure", 1.02f);
            EditorUtility.SetDirty(sky);
            RenderSettings.skybox = sky;

            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.44f, 0.46f, 0.78f);
            RenderSettings.ambientEquatorColor = new Color(0.62f, 0.46f, 0.56f);
            RenderSettings.ambientGroundColor = new Color(0.26f, 0.26f, 0.4f);
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogColor = new Color(0.6f, 0.5f, 0.74f);
            RenderSettings.fogStartDistance = 38f;
            RenderSettings.fogEndDistance = 175f;

            string profilePath = Gen + "/LevelVolumeStorm.asset";
            AssetDatabase.DeleteAsset(profilePath);
            var profile = ScriptableObject.CreateInstance<VolumeProfile>();
            AssetDatabase.CreateAsset(profile, profilePath);
            Add<Tonemapping>(profile).mode.Override(TonemappingMode.Neutral);
            var bloom = Add<Bloom>(profile);
            bloom.threshold.Override(0.95f);
            bloom.intensity.Override(1.05f);
            bloom.scatter.Override(0.76f);
            var grade = Add<ColorAdjustments>(profile);
            grade.postExposure.Override(0.2f);
            grade.contrast.Override(14f);
            grade.saturation.Override(18f);
            Add<WhiteBalance>(profile).temperature.Override(2f);
            var vig = Add<Vignette>(profile);
            vig.intensity.Override(0.28f);
            vig.smoothness.Override(0.45f);
            EditorUtility.SetDirty(profile);

            var vol = new GameObject("PostProcessing").AddComponent<Volume>();
            vol.isGlobal = true;
            vol.sharedProfile = profile;
        }

        /// <summary>The picture of a beam of light: bright along its middle, fading to both edges.</summary>
        static Texture2D BeamTex()
        {
            string path = Gen + "/T_Beam.png";
            if (!File.Exists(path))
            {
                const int n = 32;
                var t = new Texture2D(4, n, TextureFormat.RGBA32, false);
                for (int y = 0; y < n; y++)
                {
                    float a = 1f - Mathf.Abs((y + 0.5f) / n - 0.5f) * 2f;
                    for (int x = 0; x < 4; x++) t.SetPixel(x, y, new Color(1f, 1f, 1f, Mathf.Pow(a, 1.5f)));
                }
                File.WriteAllBytes(path, t.EncodeToPNG());
                AssetDatabase.ImportAsset(path);
            }
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        /// <summary>A model standing at <paramref name="at"/>, or a plain shape when its file is missing. Returns its renderer.</summary>
        static Renderer Piece(string key, Transform parent, Vector3 at, float height, float yaw, Material mat, PrimitiveType shape, Vector3 size)
        {
            var model = Model(key, key, parent, at, new Vector3(0f, height, 0f), yaw, mat);
            if (model != null) return model.GetComponentInChildren<Renderer>();
            var go = Prim(shape, key, parent, at + Vector3.up * (height * 0.5f), size, mat, false);
            go.transform.localRotation = Quaternion.Euler(0f, yaw, 0f);
            return go.GetComponent<Renderer>();
        }

        /// <summary>
        /// A yard of light. <paramref name="rows"/> draws it as the solver does, north row first: '/' and '\' are
        /// mirrors, 'p' and 'q' are prisms that lean the same two ways, 'C' is a crystal, 'A' an alarm lamp and '.'
        /// an empty square. The south-west square lies at <paramref name="origin"/>; the lamp stands one square outside
        /// <paramref name="sourceCell"/> and shines along <paramref name="sourceDir"/> (0 north, 1 east, 2 south, 3 west).
        /// </summary>
        static BeamGrid BeamGridAt(Vector3 origin, string[] rows, int sourceCell, int sourceDir, int[] rusted = null, int[] twins = null)
        {
            rusted = rusted ?? new int[0]; // mirrors that never turn: they stand on stone
            twins = twins ?? new int[0];   // pairs of mirrors that turn together: each pair has a frame and a lamp of one colour
            const float pitch = 2.6f;
            int depth = rows.Length, width = rows[0].Length, n = width * depth;
            var root = new GameObject("BeamGrid").transform;
            root.SetParent(world, false);
            root.position = origin;
            var grid = root.gameObject.AddComponent<BeamGrid>();
            grid.width = width;
            grid.depth = depth;
            grid.pitch = pitch;
            grid.sourceCell = sourceCell;
            grid.sourceDir = sourceDir;
            grid.kind = new int[n];
            grid.lean = new int[n];
            grid.turners = new Transform[n];
            grid.glow = new Renderer[n];
            grid.crystalOff = PropMat("beam_crystal", 0.7f, 0.1f, null, "Off");
            grid.crystalOff.SetColor("_BaseColor", new Color(0.72f, 0.78f, 0.95f));
            grid.crystalOn = PropMat("beam_crystal", 0.7f, 0f, new Color(1f, 0.82f, 0.4f) * 1.9f, "On");
            grid.alarmOff = PropMat("alarm_lamp", 0.5f, 0.3f, null, "Off");
            grid.alarmOff.SetColor("_BaseColor", new Color(0.7f, 0.66f, 0.7f));
            grid.alarmOn = PropMat("alarm_lamp", 0.5f, 0f, new Color(1f, 0.12f, 0.08f) * 2.4f, "On");
            grid.beamMat = Particle("Beam", BeamTex(), new Color(1f, 0.8f, 0.36f, 0.55f) * 1.8f);
            var mirrorMat = PropMat("mirror", 0.8f, 0.15f, new Color(0.5f, 0.6f, 0.75f) * 0.25f);
            var rustMat = PropMat("mirror", 0.2f, 0.3f, null, "Rust");
            rustMat.SetColor("_BaseColor", new Color(0.8f, 0.5f, 0.36f));
            var prismMat = PropMat("prism", 0.9f, 0.1f, new Color(0.5f, 0.8f, 1f) * 0.35f);
            if (rusted.Length > 0)
            {
                grid.locked = new bool[n];
                foreach (int c in rusted) grid.locked[c] = true;
            }
            if (twins.Length > 0)
            {
                grid.link = new int[n];
                for (int i = 0; i < n; i++) grid.link[i] = -1;
                for (int k = 0; k < twins.Length; k += 2)
                {
                    grid.link[twins[k]] = twins[k + 1];
                    grid.link[twins[k + 1]] = twins[k];
                }
            }
            for (int i = 0; i < n; i++)
            {
                int x = i % width, z = i / width;
                char ch = rows[depth - 1 - z][x];
                var at = new Vector3(x, 0f, z) * pitch;
                bool mirror = ch == '/' || ch == '\\', prism = ch == 'p' || ch == 'q';
                grid.kind[i] = mirror ? BeamMath.Mirror : prism ? BeamMath.Prism : ch == 'C' ? BeamMath.Crystal : ch == 'A' ? BeamMath.Alarm : BeamMath.Empty;
                grid.lean[i] = ch == '\\' || ch == 'q' ? 1 : 0;
                float yaw = grid.lean[i] == 0 ? -45f : 45f;

                if (grid.Locked(i) && Model("stone_slab", "Bed", root, at + Vector3.up * 0.06f, new Vector3(pitch - 0.1f, 0f, pitch - 0.1f), hang: true) != null) { }
                else if (grid.Partner(i) >= 0)
                {
                    Color c = TwinColours[System.Array.IndexOf(twins, i) / 2 % TwinColours.Length];
                    var frame = Lit("Twin" + System.Array.IndexOf(twins, i) / 2, c, 0.4f, 0f, c * 0.9f);
                    Panel(frame);
                    Prim(PrimitiveType.Cube, "Frame", root, at + Vector3.up * 0.015f, new Vector3(pitch - 0.04f, 0.03f, pitch - 0.04f), frame, false);
                    Model("catwalk", "Bed", root, at, new Vector3(pitch - 0.5f, 0.05f, pitch - 0.5f));
                    Model("bell", "Lamp", root, at + new Vector3(pitch * 0.5f - 0.3f, 0f, pitch * 0.5f - 0.3f), new Vector3(0f, 0.55f, 0f), 0f, frame);
                }
                else if (Model("catwalk", "Bed", root, at, new Vector3(pitch - 0.12f, 0.05f, pitch - 0.12f)) == null)
                    Prim(PrimitiveType.Cube, "Bed", root, at + Vector3.up * 0.02f, new Vector3(pitch - 0.12f, 0.04f, pitch - 0.12f), dark, false);

                if (grid.kind[i] == BeamMath.Empty) continue;
                // Whatever stands on a square is solid, so the hero walks round it
                Hide(Prim(PrimitiveType.Cylinder, "Post", root, at + Vector3.up * 0.7f, new Vector3(0.8f, 0.7f, 0.8f), dark, true));
                if (mirror)
                {
                    var turner = new GameObject("Mirror" + i).transform;
                    turner.SetParent(root, false);
                    turner.localPosition = at;
                    turner.localRotation = Quaternion.Euler(0f, yaw, 0f);
                    Piece("mirror", turner, Vector3.zero, 1.7f, 0f, grid.Locked(i) ? rustMat : mirrorMat, PrimitiveType.Cube, new Vector3(1.3f, 1.7f, 0.12f));
                    grid.turners[i] = turner;
                }
                else if (prism) Piece("prism", root, at, 1.5f, yaw, prismMat, PrimitiveType.Cube, new Vector3(0.8f, 1.5f, 0.8f));
                else if (ch == 'C') grid.glow[i] = Piece("beam_crystal", root, at, 1.7f, i * 67f, grid.crystalOff, PrimitiveType.Sphere, new Vector3(0.9f, 1.7f, 0.9f));
                else grid.glow[i] = Piece("alarm_lamp", root, at, 1.5f, 0f, grid.alarmOff, PrimitiveType.Sphere, new Vector3(0.8f, 1.5f, 0.8f));
            }
            Vector2Int step = BeamMath.Step(sourceDir);
            var lampAt = new Vector3(sourceCell % width - step.x, 0f, sourceCell / width - step.y) * pitch;
            Piece("beam_lamp", root, lampAt, 1.6f, sourceDir * 90f, PropMat("beam_lamp", 0.5f, 0.3f, new Color(1f, 0.8f, 0.4f) * 0.9f), PrimitiveType.Cylinder, new Vector3(0.8f, 0.8f, 0.8f));
            Hide(Prim(PrimitiveType.Cylinder, "Post", root, lampAt + Vector3.up * 0.7f, new Vector3(0.9f, 0.7f, 0.9f), dark, true));
            Glow(root, lampAt + Vector3.up * 1.4f, new Color(1f, 0.8f, 0.45f), 6f, 2.2f);
            // The board the camera shows is every square of the yard and the lamp beside it
            Site(root, Vector3.Min(Vector3.zero, lampAt) - new Vector3(0.5f, 0f, 0.5f) * pitch,
                Vector3.Max(new Vector3(width - 1, 0f, depth - 1) * pitch, lampAt) + new Vector3(0.5f, 0f, 0.5f) * pitch, 1.2f, grid);
            return grid;
        }

        const string MirrorStuck = " Follow the arrow: spin beside the marked mirror.";
        const string ChimeStuck = " Follow the arrow: strike the marked chime, then the next one it shows.";


        /// <summary>What a yard does while every one of its crystals is lit and no alarm lamp is.</summary>
        static void BeamGoal(BeamGrid grid, PhaseBlock[] opens, params MovingPlatform[] lifts)
        {
            var crystals = new System.Collections.Generic.List<int>();
            for (int i = 0; i < grid.kind.Length; i++)
                if (grid.kind[i] == BeamMath.Crystal) crystals.Add(i);
            var goal = new BeamGrid.Goal { crystals = crystals.ToArray(), opens = opens, lifts = lifts };
            foreach (var l in lifts) l.running = false;
            ArrayUtility.Add(ref grid.goals, goal);
        }

        /// <summary>
        /// Chimes wired together: a strike flips the chime and every chime wired to it, and all lit at once wakes
        /// <paramref name="opens"/>. <paramref name="lit"/> is how they start and <paramref name="wires"/> the pairs joined.
        /// Leave a chime with one wire: it answers only to itself and its neighbour, which is where a player can
        /// start to reason. A closed ring has no such place and can only be fiddled with.
        /// </summary>
        static ChimeRing ChimeRingAt(Vector3[] bells, bool[] lit, int[] wires, PhaseBlock[] opens)
        {
            var root = new GameObject("ChimeRing").transform;
            root.SetParent(world, false);
            root.position = bells[0];
            bool hasModel = PropPrefab("bell") != null;
            var ring = root.gameObject.AddComponent<ChimeRing>();
            ring.offMat = hasModel ? PropMat("bell", 0.6f, 0.5f, null, "ChimeOff") : Lit("ChimeOff", new Color(0.4f, 0.45f, 0.6f), 0.7f, 0.8f);
            ring.offMat.SetColor("_BaseColor", new Color(0.5f, 0.56f, 0.78f));
            ring.litMat = hasModel ? PropMat("bell", 0.6f, 0.2f, new Color(0.45f, 0.95f, 1f) * 1.7f, "ChimeLit") : Lit("ChimeLit", new Color(0.4f, 0.9f, 1f), 0.7f, 0.2f, new Color(0.3f, 0.9f, 1f) * 2.5f);
            ring.bells = new Transform[bells.Length];
            ring.lamps = new Renderer[bells.Length];
            ring.lit = lit;
            ring.wires = wires;
            ring.opens = opens;
            for (int i = 0; i < bells.Length; i++)
            {
                var bell = new GameObject("Chime" + i).transform;
                bell.SetParent(root, false);
                bell.position = bells[i];
                Hide(Prim(PrimitiveType.Cylinder, "Post", bell, new Vector3(0f, 0.55f, 0f), new Vector3(0.5f, 0.55f, 0.5f), dark, true));
                ring.lamps[i] = Piece("bell", bell, Vector3.zero, 1.75f, 0f, lit[i] ? ring.litMat : ring.offMat, PrimitiveType.Sphere, Vector3.one * 0.9f);
                ring.bells[i] = bell;
            }
            // The wires lie on the ground from the foot of one chime to the foot of the other: a thin cable with a plug at each end
            ring.cableDry = pipeDry;
            ring.cableLive = Lit("ChimeCableLive", new Color(0.3f, 0.8f, 0.95f), 0.6f, 0.2f, new Color(0.15f, 0.8f, 1f) * 1.5f);
            ring.cables = new Transform[wires.Length / 2];
            for (int k = 0; k < wires.Length; k += 2)
            {
                Vector3 a = bells[wires[k]], b = bells[wires[k + 1]], d = (b - a).normalized;
                var cable = new GameObject("Wire" + k / 2).transform;
                cable.SetParent(root, false);
                cable.localPosition = a - bells[0] + Vector3.up * 0.07f;
                cable.localRotation = Quaternion.FromToRotation(Vector3.up, d);
                float length = Vector3.Distance(a, b);
                const float foot = 0.45f, plug = 0.2f;
                Prim(PrimitiveType.Cylinder, "Cable", cable, Vector3.up * (length * 0.5f), new Vector3(0.12f, length * 0.5f - foot, 0.12f), pipeDry, false);
                Prim(PrimitiveType.Cylinder, "Plug", cable, Vector3.up * (foot + plug * 0.5f), new Vector3(0.26f, plug * 0.5f, 0.26f), pipeDry, false);
                Prim(PrimitiveType.Cylinder, "Plug", cable, Vector3.up * (length - foot - plug * 0.5f), new Vector3(0.26f, plug * 0.5f, 0.26f), pipeDry, false);
                foreach (var r in cable.GetComponentsInChildren<Renderer>()) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                ring.cables[k / 2] = cable;
            }
            // The board the camera shows is the ground the chimes stand round, so every wire can be read
            Vector3 low = bells[0], top = bells[0];
            foreach (Vector3 b in bells)
            {
                low = Vector3.Min(low, b);
                top = Vector3.Max(top, b);
            }
            Site(root, low - bells[0], top - bells[0], 1.2f, ring);
            return ring;
        }

        /// <summary>
        /// Two coils either side of a walkway. An arc leaps between them in beats, a metre off the floor, and costs a
        /// heart: wait for the gap or jump over it.
        /// </summary>
        static void ArcRow(Vector3 floor, Vector3 side, float half, float period, float onSeconds, float phase)
        {
            var root = new GameObject("ArcJet").transform;
            root.SetParent(world, false);
            root.SetPositionAndRotation(floor - side * half + Vector3.up * 1f, Quaternion.LookRotation(side));
            for (int end = -1; end <= 1; end += 2)
                Piece("tesla_coil", world, floor + side * (half * end), 1.5f, 0f, PropMat("tesla_coil", 0.6f, 0.5f, new Color(0.4f, 0.8f, 1f) * 0.5f), PrimitiveType.Cylinder, new Vector3(0.5f, 0.75f, 0.5f));
            var jet = root.gameObject.AddComponent<FlameJet>();
            jet.length = half * 2f;
            jet.radius = 0.4f;
            jet.period = period;
            jet.onSeconds = onSeconds;
            jet.phase = phase;
            jet.bolt = new GameObject("Bolt").AddComponent<LineRenderer>();
            jet.bolt.transform.SetParent(root, false);
            jet.bolt.useWorldSpace = false;
            jet.bolt.sharedMaterial = boltMat;
            jet.bolt.positionCount = 9;
            jet.bolt.startWidth = jet.bolt.endWidth = 0.34f;
            jet.bolt.shadowCastingMode = ShadowCastingMode.Off;
            jet.bolt.enabled = false;
            jet.sputter = Cone("Crackle", root, 0.15f, 0.3f, 2.5f, 16f, arcMat);
        }

        static Vector3[] Circle(Vector3 centre, float radius, int count, float firstAngle)
        {
            var points = new Vector3[count];
            for (int i = 0; i < count; i++)
            {
                float a = (firstAngle + 360f * i / count) * Mathf.Deg2Rad;
                points[i] = centre + new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * radius;
            }
            return points;
        }

        static void Level4()
        {
            NightMaterials();
            stormTop = Lit("StormTop", new Color(0.2f, 0.66f, 0.55f), 0.25f);
            stormTop.SetTexture("_BaseMap", Mottle("Moss", 61, 0.2f));
            stormTop.SetTextureScale("_BaseMap", new Vector2(4f, 4f));
            arcMat = Particle("Arc", SoftDot(), new Color(0.55f, 0.9f, 1f, 0.9f) * 2.2f);
            boltMat = Particle("Bolt", BeamTex(), new Color(0.6f, 0.92f, 1f, 0.6f) * 2.2f);

            // A locked bridge spans 15 m, as in levels 2 and 3: three slabs of 5 m
            var bridgeZ = new Vector3(2.6f, 0.4f, 5f);
            var bridgeX = new Vector3(5f, 0.4f, 2.6f);
            var none = new PhaseBlock[0];
            var green = Lit("PhaseGreen", new Color(0.3f, 0.85f, 0.4f), 0.4f, 0f, new Color(0.2f, 0.9f, 0.3f) * 0.4f);
            var greenGhost = Ghost("PhaseGreenGhost", new Color(0.3f, 0.85f, 0.4f));
            var violet = Lit("PhaseViolet", new Color(0.7f, 0.4f, 1f), 0.4f, 0f, new Color(0.6f, 0.3f, 1f) * 0.4f);
            var violetGhost = Ghost("PhaseVioletGhost", new Color(0.7f, 0.4f, 1f));
            var cyan = Lit("PhaseCyan", new Color(0.3f, 0.85f, 0.95f), 0.4f, 0f, new Color(0.2f, 0.8f, 0.95f) * 0.4f);
            var cyanGhost = Ghost("PhaseCyanGhost", new Color(0.3f, 0.85f, 0.95f));
            var yellow = Lit("PhaseYellow", new Color(1f, 0.78f, 0.2f), 0.4f, 0f, new Color(1f, 0.7f, 0.1f) * 0.4f);
            var yellowGhost = Ghost("PhaseYellowGhost", new Color(1f, 0.78f, 0.2f));
            const float high = 13f; // the height of the second half of the level, reached by the lift

            // 1. Landing
            Island("T_Landing", new Vector3(0f, 0f, 0f), new Vector3(14f, 5f, 14f));
            GearArc(new Vector3(0f, 0.7f, 2.5f), 3.2f, 5);
            Hint(new Vector3(0f, 0f, -1f), 4.5f, "A storm is rolling in over the spire. Up here the old works run on light.");
            Decor("storm_lantern", new Vector3(4.6f, 0f, 4.4f), 2.6f, 215f);
            Decor("storm_lantern", new Vector3(-4.6f, 0f, 4.4f), 2.6f, 145f);
            Decor("storm_tree", new Vector3(-4.8f, 0f, -3.6f), 5.5f, 40f);
            Decor("weather_vane", new Vector3(5f, 0f, -4.2f), 4f, 20f);
            Decor("crystal_cluster", new Vector3(5.2f, 0f, 0.4f), 1.5f, 70f);

            // 2. Two platforms that pass each other, then the first light yard: three mirrors, one crystal
            Platform(new Vector3(-3f, 0f, 10.5f), new Vector3(3f, 0.6f, 3f), new Vector3(6f, 0f, 0f), 4.4f, 0f);
            Platform(new Vector3(3f, 0f, 15.5f), new Vector3(3f, 0.6f, 3f), new Vector3(-6f, 0f, 0f), 4.4f, 0.25f);
            Gear(new Vector3(0f, 0.9f, 10.5f));
            Gear(new Vector3(0f, 0.9f, 15.5f));
            Island("T_First", new Vector3(0f, 0f, 27f), new Vector3(15f, 6f, 15f));
            CheckpointAt(new Vector3(5.4f, 0f, 21.6f), 0f);
            var firstBridge = new PhaseBlock[3];
            for (int i = 0; i < 3; i++)
                firstBridge[i] = Slab(new Vector3(0f, 0f, 37f + 5f * i), bridgeZ, green, greenGhost, false);
            var firstYard = BeamGridAt(new Vector3(-1.6f, 0f, 24.4f), new[] { "...", "./C", "./\\" }, 3, 1);
            const string lightRule = "The lamp's beam must reach the crystal. Spin (X or E) beside a mirror to turn it.";
            Words(firstYard, "First light yard", lightRule, "Trace the beam from the lamp: each mirror sends it on to one side or the other." + MirrorStuck);
            BeamGoal(firstYard, firstBridge);
            Hint(new Vector3(-3.4f, 0f, 22f), 2.4f, lightRule);
            GearLine(new Vector3(0f, 0.9f, 37f), new Vector3(0f, 0f, 5f), 3);
            Decor("crystal_cluster", new Vector3(5.6f, 0f, 31.6f), 1.6f, 60f);
            Decor("storm_lantern", new Vector3(-5.6f, 0f, 32f), 2.6f, 150f);

            // 3. Fork: bugs, a cell up on crates, then a walkway with three arcs that leap across it
            Island("T_Fork", new Vector3(0f, 0f, 56f), new Vector3(13f, 6f, 13f));
            CheckpointAt(new Vector3(-4f, 0f, 52f), 0f);
            Bug(new Vector3(-3f, 0f, 57f), new Vector3(6f, 0f, 0f), true).speed = 2.4f;
            Bug(new Vector3(3f, 0f, 60.2f), new Vector3(-5.5f, 0f, 0f), true);
            Block("Crate", new Vector3(-4.2f, 1.5f, 59.8f), new Vector3(2.2f, 1.5f, 2.2f), wood);
            Block("Crate", new Vector3(-4.2f, 3f, 59.8f), new Vector3(1.6f, 1.5f, 1.6f), wood);
            Cell(new Vector3(-4.2f, 4f, 59.8f));
            BreakCrate(new Vector3(4f, 0f, 52.4f), 3);
            Iron("T_Walk", new Vector3(13.75f, 0f, 56f), new Vector3(14.5f, 1f, 3f));
            for (int i = 0; i < 3; i++)
            {
                ArcRow(new Vector3(9.5f + 4.2f * i, 0f, 56f), Vector3.forward, 1.5f, 2.6f, 1.2f, i / 3f);
                Gear(new Vector3(11.6f + 4.2f * i, 0.9f, 56f));
            }
            Hint(new Vector3(5f, 0f, 56f), 1.6f, "Arcs leap between the coils in beats. Wait for the gap, or jump clean over.");
            Decor("storm_tree", new Vector3(-4.6f, 0f, 51f), 5f, 200f);

            // 4. The first chimes: five round a pad, four of them lit. The dark one hangs off a chime with three wires,
            //    so lighting it darkens that one. The way out is the wire with a chime at its end: a strike at each
            //    end of it leaves both as they were and flips the chime with three wires alone.
            Island("T_Chime", new Vector3(28f, 0f, 56f), new Vector3(14f, 6f, 14f));
            CheckpointAt(new Vector3(22.8f, 0f, 51.2f), 0f);
            var chimeBridge = new PhaseBlock[3];
            for (int i = 0; i < 3; i++)
                chimeBridge[i] = Slab(new Vector3(28f, 0f, 65.5f + 5f * i), bridgeZ, cyan, cyanGhost, false);
            var firstChimes = ChimeRingAt(Circle(new Vector3(28f, 0f, 56f), 4.2f, 5, 54f), new[] { true, true, true, true, false },
                new[] { 0, 1, 0, 2, 0, 4, 2, 3 }, chimeBridge);
            const string chimeRule = "Spin (X or E) beside a chime to strike it. It flips, lit or dark, and so does each chime its glowing wires reach. Light all five.";
            Words(firstChimes, "First chimes", chimeRule, "A strike at one end of a wire flips the chime at its other end too: watch which lamps change." + ChimeStuck);
            firstChimes.GetComponent<PuzzleSite>().height = 9f; // the pad in the middle throws 7 m: the hero is still at the chimes up there, and the camera stays with the board
            Hint(new Vector3(24.2f, 0f, 53.2f), 2.2f, chimeRule);
            Pad(new Vector3(28f, 0f, 56f), 7f);
            Cell(new Vector3(28f, 7.2f, 56f));
            GearLine(new Vector3(28f, 0.9f, 65.5f), new Vector3(0f, 0f, 5f), 3);
            Decor("weather_vane", new Vector3(33.4f, 0f, 61.4f), 4f, 300f);

            // 5. The lift yard: a prism splits the beam in two, one mirror is rusted, and an alarm lamp must stay dark.
            //    Both crystals lit start the lift, the only way up. The first mirror to turn sends the prism's copy
            //    into the lamp, so the mirrors further along have to be set before the beam is sent to them.
            Island("T_Lift", new Vector3(28f, 0f, 87f), new Vector3(18f, 6f, 18f));
            CheckpointAt(new Vector3(21.6f, 0f, 80.4f), 0f);
            var lift = Platform(new Vector3(28f, 0f, 98.6f), new Vector3(3.4f, 0.6f, 3.4f), new Vector3(0f, high, 0f), 9f, 0f);
            var liftYard = BeamGridAt(new Vector3(24.6f, 0f, 83.1f), new[] { "/.C.", "/..\\", "/A\\\\", "\\.pC" }, 4, 1, new[] { 0 });
            BeamGoal(liftYard, none, lift);
            Words(liftYard, "Lift yard", "Light both crystals to start the lift. A prism lets the beam through and turns a copy of it. The red lamp shuts the yard down.",
                "Set the mirrors further along the beam's way before you send the beam to them." + MirrorStuck);
            Hint(new Vector3(25f, 0f, 80.4f), 2.2f, "A prism lets the beam through and turns a copy of it. A mirror on stone is rusted solid.");
            Hint(new Vector3(34.6f, 0f, 80.6f), 2.2f, "If the beam strikes the red lamp, the whole yard shuts down. Light both crystals to start the lift.");
            Iron("T_Mid", new Vector3(33.4f, 6.5f, 98.6f), new Vector3(3f, 1f, 3f));
            Cell(new Vector3(33.4f, 7.5f, 98.6f));
            Gear(new Vector3(28f, 4f, 98.6f));
            Gear(new Vector3(28f, 9f, 98.6f));
            Decor("storm_lantern", new Vector3(34.6f, 0f, 93.6f), 2.6f, 230f);
            Decor("crystal_cluster", new Vector3(21.6f, 0f, 93.4f), 1.7f, 110f);
            Iron("T_Top", new Vector3(28f, high, 103.6f), new Vector3(5f, 1f, 5f));

            // 6. Crumbling slabs, then a gallery of arcs
            CheckpointAt(new Vector3(29.6f, high, 105f), 270f);
            for (int i = 0; i < 4; i++)
            {
                Crumble(new Vector3(22.6f - 3.5f * i, high, 103.6f));
                if (i != 2) Gear(new Vector3(22.6f - 3.5f * i, high + 0.9f, 103.6f));
            }
            Cell(new Vector3(15.6f, high + 2f, 103.6f));
            Iron("T_Gallery", new Vector3(1.75f, high, 103.6f), new Vector3(16.5f, 1f, 3f));
            for (int i = 0; i < 4; i++)
            {
                ArcRow(new Vector3(7.4f - 3.6f * i, high, 103.6f), Vector3.forward, 1.5f, 2.4f, 1.15f, i * 0.37f);
                if (i < 3) Gear(new Vector3(5.6f - 3.6f * i, high + 0.9f, 103.6f));
            }

            // 7. The storm ring: the bridge wakes when every bug is gone, with an arc across the middle
            Island("T_Storm", new Vector3(-14f, high, 103.6f), new Vector3(15f, 6f, 15f));
            CheckpointAt(new Vector3(-8.6f, high, 99f), 270f);
            var arena = new[]
            {
                Bug(new Vector3(-18.5f, high, 100.4f), new Vector3(8f, 0f, 0f)),
                Bug(new Vector3(-10f, high, 107.4f), new Vector3(-8f, 0f, 0f), true),
                Bug(new Vector3(-18.6f, high, 106.4f), new Vector3(0f, 0f, -6f), true),
                Bug(new Vector3(-11f, high, 101.2f), new Vector3(0f, 0f, 5f)),
            };
            arena[0].speed = 2.8f;
            arena[1].speed = 2.4f;
            arena[2].speed = 2.2f;
            arena[3].speed = 3f;
            ArcRow(new Vector3(-14f, high, 103.6f), Vector3.right, 2.6f, 3f, 1.4f, 0f);
            var stormBridge = new PhaseBlock[3];
            for (int i = 0; i < 3; i++)
                stormBridge[i] = Slab(new Vector3(-14f, high, 113.6f + 5f * i), bridgeZ, violet, violetGhost, false);
            var arenaLock = new GameObject("ArenaLock").AddComponent<ArenaLock>();
            arenaLock.transform.SetParent(world, false);
            arenaLock.bugs = arena;
            arenaLock.opens = stormBridge;
            Words(ArenaSite(arenaLock, new Vector3(-14f, high, 103.6f), new Vector2(7f, 7f)), "Storm ring",
                "The bridge wakes when every bug here is gone. The spiked ones only fall to a spin.", ArenaStuck + " Jump the arc across the middle.");
            Cell(new Vector3(-14f, high + 2.6f, 103.6f));
            GearLine(new Vector3(-14f, high + 0.9f, 113.6f), new Vector3(0f, 0f, 5f), 3);
            Decor("storm_tree", new Vector3(-19.4f, high, 109f), 5.5f, 80f);

            // 8. The grand yard: twenty-five squares, two prisms, three crystals, two rusted mirrors, two pairs of
            //    twins and two alarm lamps. Two of the crystals light in two turns, the wrong way round: the third
            //    needs the beam to pass the west prism first, and then the whole way is another.
            Island("T_Grand", new Vector3(-14f, high, 136.1f), new Vector3(20f, 6f, 20f));
            CheckpointAt(new Vector3(-10.6f, high, 127.9f), 0f);
            var grandBridge = new PhaseBlock[3];
            for (int i = 0; i < 3; i++)
                grandBridge[i] = Slab(new Vector3(-1.5f + 5f * i, high, 136.1f), bridgeX, yellow, yellowGhost, false);
            var grandYard = BeamGridAt(new Vector3(-19f, high, 130.9f), new[] { "C\\//\\", "p//.\\", "./Aq\\", "..C.\\", "\\\\AC." }, 10, 1,
                new[] { 14, 24 }, new[] { 1, 19, 17, 21 });
            BeamGoal(grandYard, grandBridge);
            const string grandRule = "Everything at once: two prisms, three crystals, rusted mirrors and two red lamps. Mirrors with a lamp of the same colour turn together.";
            Words(grandYard, "Grand yard", grandRule, "A crystal lit the quick way may have to go dark again. Which prism must the beam pass first?" + MirrorStuck);
            Hint(new Vector3(-14f, high, 128f), 2.2f, grandRule);
            Pad(new Vector3(-21.6f, high, 143.6f), 6.5f);
            Cell(new Vector3(-21.6f, high + 6.6f, 143.6f));
            GearLine(new Vector3(-1.5f, high + 0.9f, 136.1f), new Vector3(5f, 0f, 0f), 3);
            Decor("crystal_cluster", new Vector3(-6.4f, high, 143.6f), 1.8f, 30f);
            Decor("storm_lantern", new Vector3(-21.6f, high, 128.6f), 2.6f, 45f);

            // 9. The last chimes: six round a sweeper, in a ring with one wire missing, where the bridge leaves. The
            //    two chimes at the gap have one wire each. Put right from one of them to the other, each by a strike
            //    at the next, the chimes come out at the far end for only one of the two ways to begin.
            Island("T_Ring", new Vector3(17.5f, high, 136.1f), new Vector3(13f, 6f, 13f));
            CheckpointAt(new Vector3(12.6f, high, 131.6f), 90f);
            SweeperAt(new Vector3(17.5f, high, 136.1f), 3.2f, 105f, 2, 1.4f);
            Cell(new Vector3(17.5f, high + 2.4f, 136.1f));
            var ringBridge = new PhaseBlock[3];
            for (int i = 0; i < 3; i++)
                ringBridge[i] = Slab(new Vector3(26.5f + 5f * i, high, 136.1f), bridgeX, cyan, cyanGhost, false);
            var lastChimes = ChimeRingAt(Circle(new Vector3(17.5f, high, 136.1f), 4.5f, 6, 30f), new[] { false, true, false, true, true, true },
                new[] { 0, 1, 1, 2, 2, 3, 3, 4, 4, 5 }, ringBridge);
            const string ringRule = "Six chimes in a broken ring: a strike flips the chime and each chime its glowing wires reach. The two at the gap have one wire each. Light all six, and mind the arm.";
            Words(lastChimes, "Last chimes", ringRule, "Start at one end of the broken ring and work along it: a chime you have passed is put right by striking the next one." + ChimeStuck);
            Hint(new Vector3(12.4f, high, 136.1f), 1.8f, ringRule);
            GearLine(new Vector3(26.5f, high + 0.9f, 136.1f), new Vector3(5f, 0f, 0f), 3);

            // 10. The beacon
            Island("T_BeaconRock", new Vector3(44.5f, high, 136.1f), new Vector3(11f, 7f, 11f));
            BeaconAt(new Vector3(46.5f, high, 136.1f));
            Decor("weather_vane", new Vector3(47f, high, 140f), 4f, 120f);
            Decor("storm_lantern", new Vector3(41.6f, high, 132.6f), 2.6f, 20f);
            Decor("crystal_cluster", new Vector3(47f, high, 132.4f), 1.6f, 200f);

            Cloud(new Vector3(-26f, 4f, 36f), 9f);
            Cloud(new Vector3(48f, -2f, 30f), 10f);
            Cloud(new Vector3(54f, 9f, 84f), 11f);
            Cloud(new Vector3(-34f, 20f, 84f), 10f);
            Cloud(new Vector3(50f, 22f, 112f), 9f);
            Cloud(new Vector3(-36f, 14f, 150f), 11f);
            Cloud(new Vector3(8f, 6f, 122f), 8f);
        }
    }
}
