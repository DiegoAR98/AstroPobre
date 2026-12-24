using UnityEngine;

namespace TinkerTrek.EditorTools
{
    /// <summary>
    /// The layout of level 1, "Scrapyard Skies". Heights are the walkable top of each piece.
    /// Reach used for the gaps: a full jump clears about 4 m, a jump plus hover about 9 m.
    /// </summary>
    public static partial class LevelBuilder
    {
        static void Level()
        {
            // 1. Start island: room to run, turn and jump
            Island("Start", new Vector3(0f, 0f, 0f), new Vector3(14f, 5f, 14f));
            Tree(new Vector3(-4.5f, 0f, 3.5f), 1.2f, leaf);
            Tree(new Vector3(4.8f, 0f, -4f), 1f, leafB);
            Rock(new Vector3(5f, 0f, 4.5f), 1.1f);
            Rock(new Vector3(-5.2f, 0f, -4.6f), 0.8f);
            GearArc(new Vector3(0f, 0.7f, 2.5f), 3.2f, 5);

            // 2. Stepping stones up to the second island
            Block("Step1", new Vector3(0f, 0.6f, 10f), new Vector3(3f, 1f, 3f), stone);
            Block("Step2", new Vector3(2.6f, 1.3f, 14.6f), new Vector3(3f, 1f, 3f), stone);
            Block("Step3", new Vector3(0f, 2f, 19.2f), new Vector3(3f, 1f, 3f), stone);
            Gear(new Vector3(0f, 1.5f, 10f));
            Gear(new Vector3(2.6f, 2.2f, 14.6f));
            Gear(new Vector3(0f, 2.9f, 19.2f));

            // 3. Bug meadow: first enemies, first power cell on a crate stack
            Island("Meadow", new Vector3(0f, 2f, 27.5f), new Vector3(11f, 6f, 11f));
            CheckpointAt(new Vector3(-3.6f, 2f, 23.6f), 20f);
            Bug(new Vector3(-3f, 2f, 28f), new Vector3(6f, 0f, 0f));
            Bug(new Vector3(2.5f, 2f, 31f), new Vector3(0f, 0f, -4.5f));
            Block("Crate", new Vector3(-3.4f, 3.5f, 31.2f), new Vector3(2.2f, 1.5f, 2.2f), wood);
            Cell(new Vector3(-3.4f, 4.5f, 31.2f));
            Tree(new Vector3(3.8f, 2f, 24.2f), 1.1f, leaf);
            GearLine(new Vector3(-1f, 2.7f, 26f), new Vector3(1.4f, 0f, 0f), 3);

            // 4. Ferry: a moving platform to the east
            Platform(new Vector3(7.6f, 2f, 27.5f), new Vector3(3f, 0.5f, 3f), new Vector3(8f, 0f, 0f), 6f, 0f);
            GearLine(new Vector3(9f, 3f, 27.5f), new Vector3(2.5f, 0f, 0f), 3);

            // 5. Windy ledge, then the long hover gap with the second cell in the middle of it
            Island("Ledge", new Vector3(23.5f, 2f, 28.5f), new Vector3(9f, 6f, 10f));
            Rock(new Vector3(26.3f, 2f, 25.3f), 0.9f);
            CheckpointAt(new Vector3(21f, 2f, 29.5f), 0f);
            GearLine(new Vector3(23.5f, 3f, 30.5f), new Vector3(0f, 0f, 1.4f), 2);
            Gear(new Vector3(23.5f, 3.9f, 34.6f));
            Cell(new Vector3(23.5f, 4.1f, 36.7f));
            Gear(new Vector3(23.5f, 3.6f, 38.8f));

            // 6. Workshop island: more bugs, then the climb
            Island("Workshop", new Vector3(23.5f, 2f, 45.5f), new Vector3(11f, 6f, 11f));
            CheckpointAt(new Vector3(20.2f, 2f, 42f), 0f);
            Bug(new Vector3(20.5f, 2f, 46f), new Vector3(6f, 0f, 0f));
            Bug(new Vector3(25.4f, 2f, 48.6f), new Vector3(-5.5f, 0f, 0f));
            Tree(new Vector3(27.6f, 2f, 41.6f), 1.2f, leafB);
            Block("Climb1", new Vector3(28f, 3.5f, 49f), new Vector3(2.6f, 1.5f, 2.6f), wood);
            Block("Climb2", new Vector3(28f, 5f, 53.5f), new Vector3(3f, 1f, 3f), stone);
            Gear(new Vector3(28f, 4.4f, 49f));
            Gear(new Vector3(28f, 5.9f, 53.5f));
            Platform(new Vector3(23.5f, 5f, 55.5f), new Vector3(3f, 0.5f, 3f), new Vector3(0f, 3.5f, 0f), 6f, 0.25f);

            // 7. Beacon rock, with the last cell on a perch that needs the hover
            Island("BeaconRock", new Vector3(23.5f, 8.5f, 63f), new Vector3(10f, 7f, 10f));
            CheckpointAt(new Vector3(20.6f, 8.5f, 59.6f), 0f);
            Block("Perch", new Vector3(34.5f, 8.5f, 63f), new Vector3(3f, 1f, 3f), stone);
            Cell(new Vector3(34.5f, 9.5f, 63f));
            GearLine(new Vector3(29.6f, 9.8f, 63f), new Vector3(1.5f, 0f, 0f), 3);
            BeaconAt(new Vector3(23.5f, 8.5f, 66f));
            Tree(new Vector3(19.8f, 8.5f, 66.4f), 1f, leaf);

            // Scenery with no collision
            Decor("bush", new Vector3(-5.6f, -0.1f, 0.6f), 1.1f, 20f);
            Decor("bush", new Vector3(3f, -0.1f, 5.6f), 0.9f, 140f);
            Decor("scrap_pile", new Vector3(5.3f, -0.05f, -0.8f), 1.3f, 200f);
            Decor("bush", new Vector3(4.3f, 1.9f, 30.8f), 1f, 80f);
            Decor("windmill", new Vector3(26.6f, 2f, 31.6f), 5.5f, 215f);
            Decor("bush", new Vector3(20.6f, 1.9f, 25.6f), 0.9f, 10f);
            Decor("scrap_pile", new Vector3(19.8f, 1.95f, 49.3f), 1.5f, 60f);
            Decor("bush", new Vector3(27f, 1.9f, 44.5f), 1f, 300f);
            Decor("scrap_pile", new Vector3(26.6f, 8.45f, 60.3f), 1.2f, 120f);
            Decor("bush", new Vector3(20.2f, 8.4f, 63.4f), 1f, 45f);
            Cloud(new Vector3(-22f, -4f, 18f), 7f);
            Cloud(new Vector3(42f, 1f, 30f), 9f);
            Cloud(new Vector3(8f, -8f, 52f), 10f);
            Cloud(new Vector3(-12f, 10f, 70f), 8f);
            Cloud(new Vector3(48f, 12f, 78f), 11f);
            Cloud(new Vector3(-30f, 6f, 45f), 9f);
            FarIsland(new Vector3(-28f, 3f, 40f), 5f);
            FarIsland(new Vector3(52f, -3f, 55f), 7f);
            FarIsland(new Vector3(-8f, 12f, 92f), 8f);
            FarIsland(new Vector3(48f, 15f, 96f), 6f);
        }

        // ---------- pieces ----------

        static GameObject Prim(PrimitiveType type, string name, Transform parent, Vector3 pos, Vector3 scale, Material mat, bool collider)
        {
            var go = GameObject.CreatePrimitive(type);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localScale = scale;
            go.GetComponent<Renderer>().sharedMaterial = mat;
            var col = go.GetComponent<Collider>();
            if (!collider) Object.DestroyImmediate(col);
            else if (type == PrimitiveType.Cylinder)
            {
                Object.DestroyImmediate(col);
                go.AddComponent<MeshCollider>();
            }
            return go;
        }

        /// <summary>A grass-topped slab over an earth body that tapers into rock. <paramref name="top"/> is the walkable centre.</summary>
        static void Island(string name, Vector3 top, Vector3 size)
        {
            var root = new GameObject(name).transform;
            root.SetParent(world, false);
            root.position = top;
            if (IslandModel(root, name, size)) return;
            Prim(PrimitiveType.Cube, "Grass", root, new Vector3(0f, -0.25f, 0f), new Vector3(size.x, 0.5f, size.z), grass, true).isStatic = true;
            Prim(PrimitiveType.Cube, "Earth", root, new Vector3(0f, -0.5f - size.y * 0.3f, 0f), new Vector3(size.x - 0.5f, size.y * 0.6f, size.z - 0.5f), earth, true).isStatic = true;
            Prim(PrimitiveType.Sphere, "Root", root, new Vector3(0f, -0.5f - size.y * 0.6f, 0f), new Vector3(size.x * 0.8f, size.y * 0.9f, size.z * 0.8f), stone, false).isStatic = true;
        }

        static void Block(string name, Vector3 top, Vector3 size, Material mat)
        {
            var go = Prim(PrimitiveType.Cube, name, world, top + Vector3.down * (size.y * 0.5f), size, mat, true);
            go.isStatic = true;
            if (mat == wood && Model("crate", name + "Model", world, top + Vector3.down * size.y, size) != null) Hide(go);
            if (mat == stone && Model("stone_slab", name + "Model", world, top, new Vector3(size.x * 1.06f, 0f, size.z * 1.06f), hang: true) != null) Hide(go);
            else if (mat == stone)
                Prim(PrimitiveType.Sphere, "Under", go.transform, new Vector3(0f, -0.6f, 0f), new Vector3(0.85f, 1.4f, 0.85f), earth, false);
        }

        static void Platform(Vector3 top, Vector3 size, Vector3 offset, float period, float phase)
        {
            var go = Prim(PrimitiveType.Cube, "MovingPlatform", world, top + Vector3.down * (size.y * 0.5f), size, platformMat, true);
            // The model hangs from the walkable top; its parent is the stretched collider box, so undo that stretch
            var model = Model("hover_platform", "Model", go.transform, new Vector3(0f, 0.5f, 0f), new Vector3(size.x, 0f, size.z), hang: true);
            if (model != null)
            {
                model.localScale = new Vector3(1f / size.x, 1f / size.y, 1f / size.z);
                Hide(go);
            }
            else Prim(PrimitiveType.Cube, "Trim", go.transform, new Vector3(0f, -0.6f, 0f), new Vector3(0.8f, 0.5f, 0.8f), dark, false);
            var mp = go.AddComponent<MovingPlatform>();
            mp.offset = offset;
            mp.period = period;
            mp.phase = phase;
        }

        static void Tree(Vector3 at, float s, Material canopy)
        {
            bool pine = canopy == leafB;
            var model = Model(pine ? "tree_pine" : "tree_round", "Tree", world, at + Vector3.down * 0.05f, new Vector3(0f, (pine ? 4.6f : 3.9f) * s, 0f), at.x * 53f);
            if (model != null)
            {
                var trunk = model.gameObject.AddComponent<CapsuleCollider>();
                trunk.center = new Vector3(0f, 0.9f * s, 0f);
                trunk.radius = 0.3f * s;
                trunk.height = 1.8f * s;
                return;
            }
            var root = new GameObject("Tree").transform;
            root.SetParent(world, false);
            root.position = at;
            Prim(PrimitiveType.Cylinder, "Trunk", root, new Vector3(0f, 0.9f * s, 0f), new Vector3(0.35f * s, 0.9f * s, 0.35f * s), wood, true);
            Prim(PrimitiveType.Sphere, "Canopy", root, new Vector3(0f, 2.3f * s, 0f), new Vector3(2.1f, 1.8f, 2.1f) * s, canopy, false);
            Prim(PrimitiveType.Sphere, "Canopy2", root, new Vector3(0.6f * s, 2.9f * s, 0.2f * s), new Vector3(1.3f, 1.2f, 1.3f) * s, canopy, false);
        }

        static void Rock(Vector3 at, float s)
        {
            var model = Model("rocks", "Rock", world, at + Vector3.down * 0.06f, new Vector3(1.9f * s, 0f, 0f), at.x * 37f);
            if (model != null)
            {
                var col = model.gameObject.AddComponent<SphereCollider>();
                col.center = new Vector3(0f, 0.3f * s, 0f);
                col.radius = 0.65f * s;
                return;
            }
            var go = Prim(PrimitiveType.Sphere, "Rock", world, at + Vector3.up * (0.25f * s), new Vector3(1.2f, 0.8f, 1f) * s, stone, true);
            go.transform.rotation = Quaternion.Euler(8f, at.x * 37f, -6f);
        }

        static void Cloud(Vector3 at, float s)
        {
            var root = new GameObject("Cloud").transform;
            root.SetParent(world, false);
            root.position = at;
            Prim(PrimitiveType.Sphere, "A", root, Vector3.zero, new Vector3(1f, 0.45f, 0.7f) * s, cloud, false);
            Prim(PrimitiveType.Sphere, "B", root, new Vector3(0.45f, 0.1f, 0.1f) * s, new Vector3(0.7f, 0.4f, 0.55f) * s, cloud, false);
            Prim(PrimitiveType.Sphere, "C", root, new Vector3(-0.42f, 0.02f, -0.05f) * s, new Vector3(0.6f, 0.32f, 0.5f) * s, cloud, false);
            foreach (var r in root.GetComponentsInChildren<Renderer>()) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }

        static void FarIsland(Vector3 at, float s)
        {
            if (Model("island_base", "FarIsland", world, at, new Vector3(s, s * 0.8f, s), at.z * 31f, hang: true) != null)
            {
                Decor("tree_round", at + new Vector3(s * 0.1f, -0.03f * s, 0f), s * 0.5f, at.x * 17f);
                return;
            }
            var root = new GameObject("FarIsland").transform;
            root.SetParent(world, false);
            root.position = at;
            Prim(PrimitiveType.Cylinder, "Grass", root, Vector3.zero, new Vector3(s, 0.2f, s), grass, false);
            Prim(PrimitiveType.Sphere, "Root", root, new Vector3(0f, -s * 0.35f, 0f), new Vector3(s * 0.9f, s * 0.9f, s * 0.9f), earth, false);
            Prim(PrimitiveType.Sphere, "Canopy", root, new Vector3(s * 0.15f, s * 0.35f, 0f), Vector3.one * (s * 0.45f), leaf, false);
        }

        static void Gear(Vector3 at)
        {
            gearCount++;
            var root = new GameObject("Gear").transform;
            root.SetParent(world, false);
            root.position = at;
            var gearMat = PropMat("gear", 0.6f, 0.4f, new Color(1f, 0.75f, 0.3f) * 0.3f);
            if (Model("gear", "Model", root, new Vector3(0f, -0.36f, 0f), new Vector3(0f, 0.72f, 0f), 0f, gearMat, upright: true) == null)
            {
                var disc = Prim(PrimitiveType.Cylinder, "Disc", root, Vector3.zero, new Vector3(0.5f, 0.05f, 0.5f), gold, false);
                disc.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
                for (int i = 0; i < 4; i++)
                {
                    var tooth = Prim(PrimitiveType.Cube, "Tooth", root, Vector3.zero, new Vector3(0.68f, 0.14f, 0.09f), gold, false);
                    tooth.transform.localRotation = Quaternion.Euler(0f, 0f, i * 45f);
                }
            }
            var p = root.gameObject.AddComponent<Pickup>();
            p.burst = Burst(root, sparkMat, 8, 0.12f, 3f);
        }

        static void GearLine(Vector3 from, Vector3 step, int count)
        {
            for (int i = 0; i < count; i++) Gear(from + step * i);
        }

        static void GearArc(Vector3 centre, float radius, int count)
        {
            for (int i = 0; i < count; i++)
            {
                float a = Mathf.Lerp(-60f, 60f, i / (float)(count - 1)) * Mathf.Deg2Rad;
                Gear(centre + new Vector3(Mathf.Sin(a) * radius, 0f, Mathf.Cos(a) * radius));
            }
        }

        static void Cell(Vector3 at)
        {
            var root = new GameObject("PowerCell").transform;
            root.SetParent(world, false);
            root.position = at;
            var cellModelMat = PropMat("power_cell", 0.5f, 0.1f, new Color(0.5f, 1f, 1f) * 1.2f);
            if (Model("power_cell", "Model", root, new Vector3(0f, -0.5f, 0f), new Vector3(0f, 1f, 0f), 0f, cellModelMat) == null)
            {
                Prim(PrimitiveType.Capsule, "Core", root, Vector3.zero, new Vector3(0.42f, 0.42f, 0.42f), cellMat, false);
                Prim(PrimitiveType.Cylinder, "CapTop", root, new Vector3(0f, 0.36f, 0f), new Vector3(0.36f, 0.06f, 0.36f), metal, false);
                Prim(PrimitiveType.Cylinder, "CapBottom", root, new Vector3(0f, -0.36f, 0f), new Vector3(0.36f, 0.06f, 0.36f), metal, false);
            }
            var p = root.gameObject.AddComponent<Pickup>();
            p.isCell = true;
            p.collectRadius = 1f;
            p.magnetRadius = 1.6f;
            p.burst = Burst(root, sparkMat, 24, 0.18f, 5f);
        }

        static void Bug(Vector3 at, Vector3 patrol)
        {
            var root = new GameObject("RustBug").transform;
            root.SetParent(world, false);
            root.position = at;
            if (Model("rust_bug", "Model", root, Vector3.zero, new Vector3(1.25f, 0f, 0f), 0f, PropMat("rust_bug", 0.3f, 0.2f)) == null)
            {
                Prim(PrimitiveType.Sphere, "Shell", root, new Vector3(0f, 0.38f, 0f), new Vector3(0.9f, 0.7f, 0.95f), bugMat, false);
                Prim(PrimitiveType.Cylinder, "Bolt", root, new Vector3(0f, 0.76f, 0f), new Vector3(0.3f, 0.05f, 0.3f), metal, false);
                Prim(PrimitiveType.Sphere, "EyeL", root, new Vector3(-0.17f, 0.42f, 0.4f), Vector3.one * 0.16f, bugEye, false);
                Prim(PrimitiveType.Sphere, "EyeR", root, new Vector3(0.17f, 0.42f, 0.4f), Vector3.one * 0.16f, bugEye, false);
                Prim(PrimitiveType.Sphere, "FootL", root, new Vector3(-0.3f, 0.08f, 0f), new Vector3(0.25f, 0.16f, 0.4f), dark, false);
                Prim(PrimitiveType.Sphere, "FootR", root, new Vector3(0.3f, 0.08f, 0f), new Vector3(0.25f, 0.16f, 0.4f), dark, false);
            }
            var bug = root.gameObject.AddComponent<RustBug>();
            bug.patrolOffset = patrol;
            bug.burst = Burst(root, dustMat, 14, 0.3f, 3.5f);
        }

        static void CheckpointAt(Vector3 at, float yaw)
        {
            var root = new GameObject("Checkpoint").transform;
            root.SetParent(world, false);
            root.SetPositionAndRotation(at, Quaternion.Euler(0f, yaw, 0f));
            var post = Prim(PrimitiveType.Cylinder, "Post", root, new Vector3(0f, 0.9f, 0f), new Vector3(0.12f, 0.9f, 0.12f), metal, true);
            var cp = root.gameObject.AddComponent<Checkpoint>();
            // The whole lamp post lights up through its texture when the checkpoint is reached
            var model = Model("checkpoint_lamp", "Model", root, Vector3.zero, new Vector3(0f, 2.3f, 0f), 0f, PropMat("checkpoint_lamp", 0.4f, 0.2f, Color.black));
            if (model != null)
            {
                Hide(post);
                cp.lamp = model.GetComponentInChildren<Renderer>();
                cp.litColor = new Color(0.45f, 1f, 0.85f) * 1.6f;
                return;
            }
            Prim(PrimitiveType.Cylinder, "Base", root, new Vector3(0f, 0.08f, 0f), new Vector3(0.7f, 0.08f, 0.7f), dark, false);
            var lamp = Prim(PrimitiveType.Sphere, "Lamp", root, new Vector3(0f, 1.95f, 0f), Vector3.one * 0.45f, lampOff, false);
            cp.lamp = lamp.GetComponent<Renderer>();
        }

        static void BeaconAt(Vector3 at)
        {
            var root = new GameObject("Beacon").transform;
            root.SetParent(world, false);
            root.position = at;
            var baseCol = Prim(PrimitiveType.Cylinder, "Base", root, new Vector3(0f, 0.3f, 0f), new Vector3(2.4f, 0.3f, 2.4f), stone, true);
            var towerCol = Prim(PrimitiveType.Cylinder, "Tower", root, new Vector3(0f, 2.6f, 0f), new Vector3(1.1f, 2f, 1.1f), copper, true);
            Renderer lampRenderer;
            Color? lampEmission = null;
            var model = Model("beacon_tower", "Model", root, Vector3.zero, new Vector3(0f, 7f, 0f), 180f, PropMat("beacon_tower", 0.35f, 0.2f, Color.black));
            if (model != null)
            {
                Hide(baseCol);
                Hide(towerCol);
                lampRenderer = model.GetComponentInChildren<Renderer>();
                lampEmission = new Color(1f, 0.8f, 0.45f) * 1.3f;
            }
            else
            {
                Prim(PrimitiveType.Cylinder, "Band", root, new Vector3(0f, 3.2f, 0f), new Vector3(1.2f, 0.12f, 1.2f), teal, false);
                Prim(PrimitiveType.Cylinder, "Gallery", root, new Vector3(0f, 4.7f, 0f), new Vector3(1.7f, 0.1f, 1.7f), dark, false);
                lampRenderer = Prim(PrimitiveType.Sphere, "Lamp", root, new Vector3(0f, 5.5f, 0f), Vector3.one * 1.3f, lampOff, false).GetComponent<Renderer>();
                Prim(PrimitiveType.Cylinder, "Roof", root, new Vector3(0f, 6.35f, 0f), new Vector3(1.5f, 0.12f, 1.5f), teal, false);
            }

            var lightGo = new GameObject("Glow");
            lightGo.transform.SetParent(root, false);
            lightGo.transform.localPosition = new Vector3(0f, 5.5f, 0f);
            var glow = lightGo.AddComponent<Light>();
            glow.type = LightType.Point;
            glow.color = new Color(1f, 0.8f, 0.45f);
            glow.range = 22f;
            glow.intensity = 0f;

            var fireworks = Particles("Fireworks", root, sparkMat, 1.6f, 0.6f, 0.3f, 9f, 0.6f, true);
            fireworks.transform.localPosition = new Vector3(0f, 6f, 0f);
            var shape = fireworks.shape;
            shape.shapeType = ParticleSystemShapeType.Sphere;

            var beacon = root.gameObject.AddComponent<Beacon>();
            beacon.glow = glow;
            beacon.lamp = lampRenderer;
            if (lampEmission.HasValue) beacon.lampEmission = lampEmission.Value;
            beacon.fireworks = fireworks;
        }
    }
}
