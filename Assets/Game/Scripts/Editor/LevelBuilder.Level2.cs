using System.IO;
using UnityEditor;
using UnityEngine;

namespace TinkerTrek.EditorTools
{
    /// <summary>
    /// Level 2, Furnace Night: the same hero and rules on dark foundry islands. New pieces: belts that
    /// carry the hero (<see cref="Conveyor"/>), vents that throw them up in bursts (<see cref="SteamVent"/>),
    /// burners that fire in beats (<see cref="FlameJet"/>) and pools of slag (<see cref="HurtZone"/>).
    /// </summary>
    public static partial class LevelBuilder
    {
        static Material iron, slagTop, molten, arrowMat, steamMat, fireMat;

        static Material NightRock()
        {
            var m = PropMat("island_base", 0.1f, 0f, null, "Night");
            m.SetColor("_BaseColor", new Color(0.5f, 0.47f, 0.62f));
            return m;
        }

        static void NightMaterials()
        {
            iron = Lit("Iron", new Color(0.3f, 0.31f, 0.37f), 0.45f, 0.6f);
            iron.SetTexture("_BaseMap", Mottle("Iron", 71, 0.25f));
            slagTop = Lit("SlagTop", new Color(0.36f, 0.34f, 0.43f), 0.3f, 0.2f);
            slagTop.SetTexture("_BaseMap", Mottle("Slag", 51, 0.35f));
            molten = Lit("Molten", new Color(1f, 0.4f, 0.08f), 0.6f, 0f, new Color(1f, 0.22f, 0.02f) * 1.6f);
            molten.SetTexture("_BaseMap", Mottle("Molten", 93, 0.5f));
            molten.SetTexture("_EmissionMap", Mottle("Molten", 93, 0.5f));
            var dot = SoftDot();
            steamMat = Particle("Steam", dot, new Color(0.9f, 0.95f, 1f, 0.5f));
            fireMat = Particle("Fire", dot, new Color(1.6f, 0.42f, 0.06f, 0.9f));

            string path = Gen + "/T_Arrows.png";
            if (!File.Exists(path))
            {
                // One chevron pointing along +v, repeated down the belt
                const int n = 64;
                var t = new Texture2D(n, n, TextureFormat.RGBA32, false);
                for (int y = 0; y < n; y++)
                    for (int x = 0; x < n; x++)
                    {
                        float u = Mathf.Abs((x + 0.5f) / n - 0.5f) * 2f, v = (y + 0.5f) / n;
                        float d = Mathf.Repeat(v + u * 0.45f, 1f);
                        t.SetPixel(x, y, new Color(1f, 1f, 1f, u < 0.8f && d > 0.35f && d < 0.6f ? 1f : 0f));
                    }
                File.WriteAllBytes(path, t.EncodeToPNG());
                AssetDatabase.ImportAsset(path);
            }
            arrowMat = Ghost("BeltArrows", new Color(1f, 0.8f, 0.25f));
            arrowMat.color = new Color(1f, 0.8f, 0.25f, 0.9f);
            arrowMat.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(path));
            arrowMat.EnableKeyword("_EMISSION");
            arrowMat.SetColor("_EmissionColor", new Color(1f, 0.7f, 0.15f) * 1.2f);
            EditorUtility.SetDirty(arrowMat);
        }

        /// <summary>An iron walkway; <paramref name="top"/> is the centre of the walkable face.</summary>
        static void Iron(string name, Vector3 top, Vector3 size)
        {
            var go = Prim(PrimitiveType.Cube, name, world, top + Vector3.down * (size.y * 0.5f), size, iron, true);
            go.isStatic = true;
            // The walkway model is laid in pieces about as long as they are wide, so it is never stretched far
            bool alongZ = size.z >= size.x;
            float longSide = alongZ ? size.z : size.x, shortSide = alongZ ? size.x : size.z;
            int n = Mathf.Max(1, Mathf.RoundToInt(longSide / shortSide));
            bool any = false;
            for (int i = 0; i < n; i++)
            {
                float at = (i + 0.5f) / n * longSide - longSide * 0.5f;
                var piece = new Vector3(alongZ ? size.x : longSide / n, size.y, alongZ ? longSide / n : size.z);
                any |= Model("catwalk", name + "Model", world, top + Vector3.down * size.y + (alongZ ? Vector3.forward : Vector3.right) * at, piece) != null;
            }
            if (any) Hide(go);
        }

        /// <summary>A walkway with a belt on it that carries the hero at <paramref name="velocity"/>.</summary>
        static void ConveyorAt(string name, Vector3 top, Vector3 size, Vector3 velocity)
        {
            Iron(name, top, size);
            var root = new GameObject("Conveyor").transform;
            root.SetParent(world, false);
            root.position = top;
            var belt = root.gameObject.AddComponent<Conveyor>();
            belt.velocity = velocity;
            belt.half = new Vector2(size.x, size.z) * 0.5f;
            bool alongZ = Mathf.Abs(velocity.z) > Mathf.Abs(velocity.x);
            var quad = GameObject.CreatePrimitive(PrimitiveType.Quad);
            Object.DestroyImmediate(quad.GetComponent<Collider>());
            quad.name = "Arrows";
            quad.transform.SetParent(root, false);
            quad.transform.localPosition = Vector3.up * 0.03f;
            quad.transform.rotation = Quaternion.LookRotation(Vector3.down, velocity.normalized);
            quad.transform.localScale = new Vector3((alongZ ? size.x : size.z) * 0.6f, alongZ ? size.z : size.x, 1f);
            var r = quad.GetComponent<Renderer>();
            r.sharedMaterial = arrowMat;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            belt.arrows = r;
        }

        static SteamVent VentAt(Vector3 at, float height, float phase)
        {
            var root = new GameObject("SteamVent").transform;
            root.SetParent(world, false);
            root.position = at;
            var grate = Prim(PrimitiveType.Cylinder, "Grate", root, new Vector3(0f, 0.02f, 0f), new Vector3(1.9f, 0.02f, 1.9f), dark, false);
            if (Model("steam_vent", "Model", root, Vector3.zero, new Vector3(2f, 0.14f, 2f)) != null) Hide(grate);
            var vent = root.gameObject.AddComponent<SteamVent>();
            vent.height = height;
            vent.phase = phase;
            vent.steam = Particles("Steam", root, steamMat, 0.7f, 0.5f, 1.1f, height * 1.5f, -0.1f, true);
            var shape = vent.steam.shape;
            shape.shapeType = ParticleSystemShapeType.Cone;
            shape.angle = 7f;
            shape.radius = 0.5f;
            shape.rotation = new Vector3(-90f, 0f, 0f);
            vent.steam.transform.localPosition = Vector3.up * 0.1f;
            var steamRate = vent.steam.emission;
            steamRate.rateOverTime = 90f;
            return vent;
        }

        /// <summary>Two floor burners side by side, firing straight up together: a wall of flame across a walkway.</summary>
        static void FlameRow(Vector3 floor, Vector3 side, float period, float onSeconds, float phase)
        {
            FlameAt(floor - side * 0.75f, 3f, period, onSeconds, phase);
            FlameAt(floor + side * 0.75f, 3f, period, onSeconds, phase);
        }

        /// <summary>A floor burner at <paramref name="floor"/> firing straight up.</summary>
        static FlameJet FlameAt(Vector3 floor, float length, float period, float onSeconds, float phase)
        {
            const float tall = 0.45f;
            var root = new GameObject("FlameJet").transform;
            root.SetParent(world, false);
            root.SetPositionAndRotation(floor + Vector3.up * tall, Quaternion.LookRotation(Vector3.up));
            var nozzle = Prim(PrimitiveType.Cylinder, "Nozzle", root, new Vector3(0f, 0f, -tall * 0.5f), new Vector3(0.5f, tall * 0.5f, 0.5f), dark, false);
            nozzle.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            var model = Model("flame_nozzle", "Model", world, floor, new Vector3(0f, tall, 0f));
            if (model != null)
            {
                model.SetParent(root, true);
                Hide(nozzle);
            }
            var jet = root.gameObject.AddComponent<FlameJet>();
            jet.length = length;
            jet.period = period;
            jet.onSeconds = onSeconds;
            jet.phase = phase;
            jet.flame = Cone("Flame", root, 0.3f, 1.1f, length / 0.3f, 130f);
            jet.sputter = Cone("Sputter", root, 0.2f, 0.35f, 3f, 14f);
            return jet;
        }

        static ParticleSystem Cone(string name, Transform parent, float life, float size, float speed, float rate)
        {
            var ps = Particles(name, parent, fireMat, life, 0.12f, size, speed, 0f, true);
            var main = ps.main;
            main.startLifetime = life;
            main.startSpeed = new ParticleSystem.MinMaxCurve(speed * 0.8f, speed);
            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Cone;
            shape.angle = 4f;
            shape.radius = 0.12f;
            shape.rotation = Vector3.zero;
            var em = ps.emission;
            em.rateOverTime = rate;
            return ps;
        }

        static void MoltenAt(Vector3 at, float radius)
        {
            var root = new GameObject("MoltenPool").transform;
            root.SetParent(world, false);
            root.position = at;
            Prim(PrimitiveType.Cylinder, "Slag", root, new Vector3(0f, 0.03f, 0f), new Vector3(radius * 2f, 0.03f, radius * 2f), molten, false);
            Model("sweeper_hub", "Rim", root, Vector3.zero, new Vector3(radius * 2f + 0.5f, 0.05f, radius * 2f + 0.5f), 0f, PropMat("sweeper_hub", 0.4f, 0.4f));
            root.gameObject.AddComponent<HurtZone>().radius = radius - 0.1f;
            Glow(root, new Vector3(0f, 0.8f, 0f), new Color(1f, 0.45f, 0.15f), 6f, 5f);
        }

        static void Glow(Transform parent, Vector3 localPos, Color color, float range, float intensity)
        {
            var go = new GameObject("Glow");
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            var l = go.AddComponent<Light>();
            l.type = LightType.Point;
            l.color = color;
            l.range = range;
            l.intensity = intensity;
            l.shadows = LightShadows.None;
        }

        /// <summary>A furnace with a glowing mouth; scenery only.</summary>
        static void FurnaceAt(Vector3 at, float height, float yaw)
        {
            var m = Model("furnace", "Furnace", world, at, new Vector3(0f, height, 0f), yaw, PropMat("furnace", 0.3f, 0.3f, new Color(1f, 0.5f, 0.25f) * 0.3f));
            if (m == null) return;
            m.gameObject.isStatic = true;
            Glow(m, new Vector3(0f, height * 0.35f, height * 0.45f), new Color(1f, 0.5f, 0.2f), 9f, 7f);
        }

        static void Level2()
        {
            NightMaterials();
            var size = new Vector3(2.5f, 0.4f, 2.5f);
            var longSlab = new Vector3(2.6f, 0.4f, 4.5f);
            var none = new PhaseBlock[0];
            var yellow = Lit("PhaseYellow", new Color(1f, 0.78f, 0.2f), 0.4f, 0f, new Color(1f, 0.7f, 0.1f) * 0.4f);
            var yellowGhost = Ghost("PhaseYellowGhost", new Color(1f, 0.78f, 0.2f));
            var green = Lit("PhaseGreen", new Color(0.3f, 0.85f, 0.4f), 0.4f, 0f, new Color(0.2f, 0.9f, 0.3f) * 0.4f);
            var greenGhost = Ghost("PhaseGreenGhost", new Color(0.3f, 0.85f, 0.4f));
            var violet = Lit("PhaseViolet", new Color(0.7f, 0.4f, 1f), 0.4f, 0f, new Color(0.6f, 0.3f, 1f) * 0.4f);
            var violetGhost = Ghost("PhaseVioletGhost", new Color(0.7f, 0.4f, 1f));
            const float lip = 0.03f; // walkways sit a hair above the islands they overlap

            // 1. Loading dock: the first belt starts here
            Island("F_Dock", new Vector3(0f, 0f, 0f), new Vector3(14f, 5f, 14f));
            GearArc(new Vector3(0f, 0.7f, 2.5f), 3.2f, 5);
            Hint(new Vector3(0f, 0f, -1f), 4.5f, "The night shift. A belt carries you the way its arrows point.");
            FurnaceAt(new Vector3(-4.6f, 0f, 3.6f), 4.2f, 140f);
            Decor("ingot_stack", new Vector3(4.6f, 0f, -3.8f), 1.2f, 30f);
            Decor("chimney", new Vector3(5.2f, 0f, 4.4f), 7f, 0f);

            // 2. A belt that helps
            ConveyorAt("F_Belt1", new Vector3(0f, lip, 13.75f), new Vector3(3f, 1f, 14.5f), new Vector3(0f, 0f, 2.5f));
            GearLine(new Vector3(0f, 0.9f, 9f), new Vector3(0f, 0f, 2.5f), 5);
            Island("F_Yard", new Vector3(0f, 0f, 26.5f), new Vector3(11f, 6f, 11f));
            CheckpointAt(new Vector3(-3.6f, 0f, 23f), 0f);
            Bug(new Vector3(-3f, 0f, 27f), new Vector3(6f, 0f, 0f));
            Bug(new Vector3(2.8f, 0f, 30.3f), new Vector3(-5.5f, 0f, 0f));
            BreakCrate(new Vector3(-3.6f, 0f, 30.4f), 3);
            Decor("pipe_cluster", new Vector3(3.9f, 0f, 22.6f), 1.8f, 200f);

            // 3. A belt that fights back
            ConveyorAt("F_Belt2", new Vector3(12.25f, lip, 26.5f), new Vector3(14.5f, 1f, 3f), new Vector3(-2.5f, 0f, 0f));
            GearLine(new Vector3(8f, 0.9f, 26.5f), new Vector3(2.8f, 0f, 0f), 4);
            Hint(new Vector3(4.2f, 0f, 26.5f), 2f, "This one runs against you. Keep moving, and jump to beat it.");
            Island("F_Press", new Vector3(25f, 0f, 26.5f), new Vector3(11f, 6f, 11f));
            CheckpointAt(new Vector3(21.6f, 0f, 23.2f), 0f);
            FurnaceAt(new Vector3(28.6f, 0f, 23.4f), 4f, 300f);

            // 4. First vent: up to a ledge with the first cell
            VentAt(new Vector3(25f, 0f, 29.8f), 6.5f, 0f);
            Hint(new Vector3(25f, 0f, 27.4f), 2.2f, "Steam blows in bursts. Stand on the vent and ride it up.");
            Iron("F_High1", new Vector3(25f, 5f, 35.5f), new Vector3(5f, 1f, 5f));
            Cell(new Vector3(25f, 6f, 35.5f));
            Gear(new Vector3(25f, 4.4f, 31f));
            Gear(new Vector3(25f, 6.2f, 32.3f));

            // 5. Kiln: pools of slag
            Island("F_Kiln", new Vector3(25f, 3f, 47f), new Vector3(11f, 6f, 11f));
            CheckpointAt(new Vector3(28.3f, 3f, 43.4f), 0f);
            Hint(new Vector3(25f, 3f, 43.3f), 2.2f, "Molten slag burns. Go round it, or over it.");
            MoltenAt(new Vector3(22.6f, 3f, 46.8f), 1.4f);
            MoltenAt(new Vector3(27.2f, 3f, 49.6f), 1.3f);
            Bug(new Vector3(23f, 3f, 44.2f), new Vector3(4.5f, 0f, 0f), true);
            Bug(new Vector3(24.8f, 3f, 51f), new Vector3(0f, 0f, -4.5f));
            GearLine(new Vector3(24.9f, 3.8f, 45.6f), new Vector3(0f, 0f, 1.6f), 4);
            Decor("ingot_stack", new Vector3(21.4f, 3f, 51.2f), 1.1f, 80f);

            // 6. The burners: three flames across a walkway, one after another
            Iron("F_Burn", new Vector3(25f, 3f + lip, 59.75f), new Vector3(3f, 1f, 15.5f));
            Hint(new Vector3(25f, 3f, 53.2f), 1.8f, "Burners fire in beats and sputter just before. Wait, then run.");
            for (int i = 0; i < 3; i++)
            {
                FlameRow(new Vector3(25f, 3f + lip, 56f + 4f * i), Vector3.right, 3f, 1.2f, i / 3f);
                Gear(new Vector3(25f, 3.9f, 58f + 4f * i));
            }
            Island("F_Hub", new Vector3(25f, 3f, 73f), new Vector3(11f, 6f, 11f));
            CheckpointAt(new Vector3(28.4f, 3f, 69.5f), 0f);
            SweeperAt(new Vector3(25f, 3f, 73f), 3.3f, 80f, 2, 1.4f);
            Cell(new Vector3(25f, 5.4f, 73f));
            Decor("chimney", new Vector3(29f, 3f, 77f), 8f, 0f);

            // 7. Carried into the fire: the belt pulls towards two burners
            ConveyorAt("F_Belt3", new Vector3(12f, 3f + lip, 73f), new Vector3(15f, 1f, 3f), new Vector3(-2.5f, 0f, 0f));
            Hint(new Vector3(20.6f, 3f, 73f), 1.6f, "The belt will not wait for the flames. Run against it until the way is clear.");
            FlameRow(new Vector3(15f, 3f + lip, 73f), Vector3.forward, 2.6f, 1.1f, 0f);
            FlameRow(new Vector3(9.5f, 3f + lip, 73f), Vector3.forward, 2.6f, 1.1f, 0.5f);
            GearLine(new Vector3(17.5f, 3.9f, 73f), new Vector3(-2.7f, 0f, 0f), 4);

            // 8. Works: bells round a pool
            Island("F_Works", new Vector3(-1f, 3f, 73f), new Vector3(11f, 6f, 11f));
            CheckpointAt(new Vector3(2.8f, 3f, 76f), 270f);
            MoltenAt(new Vector3(-1f, 3f, 73f), 1.4f);
            Bug(new Vector3(-4.6f, 3f, 75.3f), new Vector3(6.5f, 0f, 0f)).speed = 2.2f;
            Bug(new Vector3(-4.4f, 3f, 71f), new Vector3(0f, 0f, 3f), true);
            var works = new PhaseBlock[3];
            for (int i = 0; i < 3; i++)
                works[i] = Slab(new Vector3(-1f, 3f, 81f + 3.5f * i), size, green, greenGhost, false);
            BellLockAt(new[] { new Vector3(-1f, 3f, 76.6f), new Vector3(-4.7f, 3f, 69.6f), new Vector3(2.6f, 3f, 69.9f) }, works);
            Hint(new Vector3(1.6f, 3f, 73.4f), 1.8f, "Bells again: X (or E) beside each, fewest dots first.");
            GearLine(new Vector3(-1f, 3.8f, 81f), new Vector3(0f, 0f, 3.5f), 3);

            // 9. The stack: three vents, each on its own beat, up to the roof
            Island("F_Stack", new Vector3(-1f, 3f, 96f), new Vector3(11f, 6f, 11f));
            CheckpointAt(new Vector3(-4.2f, 3f, 93f), 0f);
            Hint(new Vector3(-1f, 3f, 96.5f), 2.2f, "Each vent keeps its own time. Watch before you step.");
            VentAt(new Vector3(-1f, 3f, 100f), 6f, 0f);
            Iron("F_Step1", new Vector3(-1f, 7.5f, 105f), new Vector3(4.5f, 1f, 4.5f));
            VentAt(new Vector3(-1f, 7.5f, 106f), 6f, 0.4f);
            Cell(new Vector3(-1f, 12.4f, 106f));
            Iron("F_Step2", new Vector3(3.5f, 12f, 108f), new Vector3(4.5f, 1f, 4.5f));
            VentAt(new Vector3(4.2f, 12f, 109f), 6f, 0.7f);
            FurnaceAt(new Vector3(-4.6f, 3f, 99.4f), 4f, 160f);
            Decor("pipe_cluster", new Vector3(2.8f, 3f, 92.4f), 1.7f, 20f);

            // 10. Roof: clear the bugs to wake the bridge
            Island("F_Roof", new Vector3(4.5f, 16f, 116.5f), new Vector3(11f, 6f, 11f));
            CheckpointAt(new Vector3(1f, 16f, 113f), 0f);
            var arena = new[]
            {
                Bug(new Vector3(1.5f, 16f, 118f), new Vector3(6f, 0f, 0f)),
                Bug(new Vector3(7.6f, 16f, 114.6f), new Vector3(0f, 0f, 5f)),
                Bug(new Vector3(2f, 16f, 120.4f), new Vector3(5f, 0f, -3f)),
                Bug(new Vector3(8f, 16f, 119.6f), new Vector3(-5.5f, 0f, 0f), true),
            };
            arena[0].speed = 2.6f;
            arena[1].speed = 2.4f;
            arena[2].speed = 3f;
            arena[3].speed = 2.2f;
            var roofBridge = new PhaseBlock[3];
            for (int i = 0; i < 3; i++)
                roofBridge[i] = Slab(new Vector3(11.75f + 3.5f * i, 16f, 116.5f), size, green, greenGhost, false);
            var arenaLock = new GameObject("ArenaLock").AddComponent<ArenaLock>();
            arenaLock.transform.SetParent(world, false);
            arenaLock.bugs = arena;
            arenaLock.opens = roofBridge;
            Hint(new Vector3(4.5f, 16f, 113.4f), 2.2f, "The bridge wakes when every bug here is gone.");
            GearLine(new Vector3(11.75f, 16.8f, 116.5f), new Vector3(3.5f, 0f, 0f), 3);

            // 11. Gantry: a long timed bridge, only just long enough for a clean run
            Island("F_Gantry", new Vector3(25f, 16f, 116.5f), new Vector3(9f, 6f, 9f));
            CheckpointAt(new Vector3(22.3f, 16f, 114f), 0f);
            Cell(new Vector3(27.6f, 17f, 114.2f));
            MoltenAt(new Vector3(27.4f, 16f, 118.2f), 1.2f);
            var dash = new PhaseBlock[4];
            for (int i = 0; i < 4; i++)
                dash[i] = Slab(new Vector3(25f, 16.05f, 123.25f + 4.5f * i), longSlab, yellow, yellowGhost, false);
            PlateAt(new Vector3(24.6f, 16f, 119.3f), yellow, dash, none, 5.5f);
            Hint(new Vector3(24.6f, 16f, 117.6f), 1.8f, "The yellow bridge is long and does not last. Press, then run.");
            GearLine(new Vector3(25f, 16.9f, 123.25f), new Vector3(0f, 0f, 4.5f), 4);

            // 12. Mill: a cell on the sweeper, then crumbling slabs to the west
            Island("F_Mill", new Vector3(25f, 16f, 144.5f), new Vector3(11f, 6f, 11f));
            CheckpointAt(new Vector3(28.3f, 16f, 141.5f), 0f);
            SweeperAt(new Vector3(25f, 16f, 144.5f), 3.3f, 85f, 2, 1.4f);
            Cell(new Vector3(25f, 18.4f, 144.5f));
            FurnaceAt(new Vector3(28.6f, 16f, 148.1f), 4f, 230f);
            for (int i = 0; i < 4; i++)
            {
                Crumble(new Vector3(17.7f - 3.5f * i, 16f, 144.5f));
                Gear(new Vector3(17.7f - 3.5f * i, 16.9f, 144.5f));
            }

            // 13. Switch room: three plates, five slabs; the second and third make the bridge whole
            Island("F_Switch", new Vector3(0f, 16f, 144.5f), new Vector3(11f, 6f, 11f));
            CheckpointAt(new Vector3(3.4f, 16f, 141.5f), 0f);
            var board = new PhaseBlock[5];
            for (int i = 0; i < 5; i++)
                board[i] = Slab(new Vector3(0f, 16f, 152.25f + 4.5f * i), longSlab, violet, violetGhost, i == 0 || i == 3);
            var flips = new[]
            {
                PlateAt(new Vector3(-2.9f, 16f, 145f), violet, new[] { board[0], board[1] }, none, 0f),
                PlateAt(new Vector3(2.9f, 16f, 145f), violet, new[] { board[1], board[2], board[3] }, none, 0f),
                PlateAt(new Vector3(0f, 16f, 142.1f), violet, new[] { board[3], board[4] }, none, 0f),
            };
            for (int i = 0; i < flips.Length; i++)
            {
                flips[i].flip = true;
                flips[i].name = "FlipPlate" + (i + 1);
            }
            Hint(new Vector3(0f, 16f, 147.1f), 1.8f, "Each plate flips part of the bridge. Make all five solid.");
            Decor("ingot_stack", new Vector3(-3.8f, 16f, 148.1f), 1.2f, 10f);

            // 14. Crown: the last cell over a pool, one more vent, and the beacon
            Island("F_Crown", new Vector3(0f, 16f, 179f), new Vector3(11f, 6f, 11f));
            CheckpointAt(new Vector3(-3.4f, 16f, 176f), 0f);
            MoltenAt(new Vector3(0f, 16f, 179f), 1.3f);
            Cell(new Vector3(0f, 17.7f, 179f));
            Bug(new Vector3(-3.4f, 16f, 181.5f), new Vector3(6.8f, 0f, 0f), true);
            Bug(new Vector3(3.6f, 16f, 176.5f), new Vector3(0f, 0f, 5f), true);
            VentAt(new Vector3(0f, 16f, 182.9f), 6f, 0.2f);
            Iron("F_Top", new Vector3(0f, 20.5f, 188f), new Vector3(5f, 1f, 5f));
            GearLine(new Vector3(0f, 21.6f, 191.5f), new Vector3(0f, 0f, 1.5f), 3);
            Island("F_BeaconRock", new Vector3(0f, 20.5f, 199.5f), new Vector3(9f, 7f, 9f));
            BeaconAt(new Vector3(0f, 20.5f, 201.5f));
            Decor("chimney", new Vector3(3.2f, 20.5f, 202.1f), 8f, 0f);
            Decor("chimney", new Vector3(-3.4f, 20.5f, 197.1f), 6f, 0f);
            FurnaceAt(new Vector3(3.6f, 16f, 182.1f), 4f, 220f);
        }
    }
}
