using System.IO;
using UnityEditor;
using UnityEngine;

namespace TinkerTrek.EditorTools
{
    /// <summary>
    /// Level 2, Furnace Night: the same hero and rules on dark foundry islands. New pieces: belts that
    /// carry the hero (<see cref="Conveyor"/>), vents that throw them up in bursts (<see cref="SteamVent"/>),
    /// burners that fire in beats (<see cref="FlameJet"/>) and pools of slag (<see cref="HurtZone"/>).
    /// Its puzzles run on steam and iron: pipe plates to turn (<see cref="PipeGrid"/>), valves on one shared
    /// boiler (<see cref="Valve"/>, <see cref="Boiler"/>) and carts to shunt onto their plates (<see cref="CartYard"/>).
    /// </summary>
    public static partial class LevelBuilder
    {
        static Material iron, slagTop, molten, arrowMat, steamMat, fireMat, pipeDry, pipeLive;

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
            pipeDry = Lit("PipeDry", new Color(0.62f, 0.37f, 0.22f), 0.6f, 0.7f);
            pipeDry.SetTexture("_BaseMap", Mottle("Pipe", 29, 0.4f));
            pipeLive = Lit("PipeLive", new Color(0.8f, 0.32f, 0.12f), 0.6f, 0.3f, new Color(1f, 0.26f, 0.04f) * 0.8f);
            pipeLive.SetTexture("_BaseMap", Mottle("Pipe", 29, 0.4f));
            pipeLive.SetTexture("_EmissionMap", Mottle("Pipe", 29, 0.4f));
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
            // Plain alpha blending: the glow then shows on the arrows only, not on the clear strip between them
            arrowMat.SetFloat("_BlendModePreserveSpecular", 0f);
            arrowMat.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
            arrowMat.DisableKeyword("_ALPHAPREMULTIPLY_ON");
            arrowMat.EnableKeyword("_EMISSION");
            // Without this flag the Editor takes the glow off again the next time it loads the material
            arrowMat.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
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

        static ParticleSystem Cone(string name, Transform parent, float life, float size, float speed, float rate, Material mat = null)
        {
            var ps = Particles(name, parent, mat != null ? mat : fireMat, life, 0.12f, size, speed, 0f, true);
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

        /// <summary>A pipe between two points in the space of <paramref name="parent"/>, with a flange at its far end.</summary>
        /// <summary>The model of a pipe piece as a dry or a live pipe. The models are grey so that these two colours can paint them.</summary>
        static Material PipeMat(string key, bool live)
        {
            var m = live ? Lit("Pipe_" + key + "Live", new Color(1f, 0.45f, 0.18f), 0.6f, 0.3f, new Color(1f, 0.24f, 0.03f) * 0.55f)
                         : Lit("Pipe_" + key + "Dry", new Color(0.78f, 0.47f, 0.28f), 0.6f, 0.7f);
            var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(PropDir + "/" + key + "_BaseColor.png");
            m.SetTexture("_BaseMap", tex);
            if (live) m.SetTexture("_EmissionMap", tex);
            EditorUtility.SetDirty(m);
            return m;
        }

        static readonly string[] PipeModels = { "pipe_straight", "pipe_elbow", "pipe_cross" };

        /// <summary>
        /// One pipe model: turned by <paramref name="turn"/>, stretched by <paramref name="scale"/> along the parent's axes, and
        /// placed so that the point <paramref name="anchor"/> of the turned model lies at <paramref name="at"/>. Null when the model is missing.
        /// </summary>
        static Renderer PipePiece(Transform parent, string key, Quaternion turn, Vector3 scale, Vector3 anchor, Vector3 at, bool live = false)
        {
            var prefab = PropPrefab(key);
            if (prefab == null) return null;
            var holder = new GameObject("Pipe").transform;
            holder.SetParent(parent, false);
            holder.localScale = scale;
            holder.localPosition = at - Vector3.Scale(anchor, scale);
            var inst = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            inst.transform.SetParent(holder, false);
            inst.transform.localRotation = turn * inst.transform.localRotation;
            inst.transform.localPosition = turn * inst.transform.localPosition;
            var r = inst.GetComponentInChildren<Renderer>();
            r.sharedMaterial = PipeMat(key, live);
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return r;
        }

        // The pipe models as Meshy made them: the straight one runs along x, 1 long and 0.575 across its flanges.
        // The elbow lies in the xy plane, its ends face -x and -y, and their centre lines cross at (0.167, 0.239).
        // The cross lies in the xy plane, 1 by 0.98, and 0.41 thick.
        const float PipeAcross = 0.83f, PipeTall = 0.74f;

        /// <summary>
        /// The pipes of one plate from the models, for openings given as a mask: half of each round pipe lies below the plate.
        /// False when a model is missing or the mask is none of straight, elbow, tee and cross.
        /// </summary>
        static bool PipePlate(Transform plate, int mask, float pitch)
        {
            foreach (string key in PipeModels)
                if (PropPrefab(key) == null) return false;
            float h = pitch * 0.5f;
            var axis = Vector3.up * 0.06f;
            for (int q = 0; q < 4; q++)
            {
                int shape = mask == PipeMath.Turn(5, q) ? 5 : mask == PipeMath.Turn(3, q) ? 3 : mask == PipeMath.Turn(7, q) ? 7 : mask == 15 ? 15 : 0;
                if (shape == 0) continue;
                var turned = new GameObject("Pipes").transform;
                turned.SetParent(plate, false);
                turned.localRotation = Quaternion.Euler(0f, q * 90f, 0f);
                if (shape == 5 || shape == 7) // north to south
                    PipePiece(turned, "pipe_straight", Quaternion.Euler(0f, 90f, 0f), new Vector3(PipeAcross / 0.58f, PipeTall / 0.57f, pitch), Vector3.zero, axis);
                if (shape == 7) // and a branch to the east
                    PipePiece(turned, "pipe_straight", Quaternion.identity, new Vector3(h, PipeTall / 0.57f, PipeAcross / 0.58f), Vector3.zero, axis + Vector3.right * h * 0.5f);
                if (shape == 3) // north and east: the model's -y end to the north, its -x end to the east
                    PipePiece(turned, "pipe_elbow", Quaternion.LookRotation(Vector3.down, Vector3.back), new Vector3(h / 0.667f, PipeTall / 0.648f, h / 0.739f), new Vector3(-0.167f, 0f, -0.239f), axis);
                if (shape == 15)
                    PipePiece(turned, "pipe_cross", Quaternion.Euler(90f, 0f, 0f), new Vector3(pitch, PipeTall / 0.41f, pitch / 0.98f), Vector3.zero, axis);
                return true;
            }
            return false;
        }

        static Renderer[] Pipe(Transform parent, Vector3 from, Vector3 to, Material mat, float across = 0.5f)
        {
            Vector3 d = to - from;
            if (PropPrefab("pipe_straight") != null)
            {
                // Flanged lengths of about a metre each, end to end
                int n = Mathf.Max(1, Mathf.RoundToInt(d.magnitude / 1.2f));
                var run = new Renderer[n];
                var along = new GameObject("PipeRun").transform;
                along.SetParent(parent, false);
                along.localPosition = from;
                along.localRotation = Quaternion.FromToRotation(Vector3.right, d.normalized);
                for (int k = 0; k < n; k++)
                    run[k] = PipePiece(along, "pipe_straight", Quaternion.identity, new Vector3(d.magnitude / n, across / 0.57f, across / 0.58f), Vector3.zero, Vector3.right * (d.magnitude * (k + 0.5f) / n), mat == pipeLive);
                return run;
            }
            var turn = Quaternion.FromToRotation(Vector3.up, d.normalized);
            var pipe = Prim(PrimitiveType.Cylinder, "Pipe", parent, (from + to) * 0.5f, new Vector3(0.26f, d.magnitude * 0.5f, 0.26f), mat, false);
            var flange = Prim(PrimitiveType.Cylinder, "Flange", parent, to - d.normalized * 0.05f, new Vector3(0.44f, 0.05f, 0.44f), mat, false);
            var both = new[] { pipe.GetComponent<Renderer>(), flange.GetComponent<Renderer>() };
            foreach (var r in both)
            {
                r.transform.localRotation = turn;
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }
            return both;
        }

        /// <summary>
        /// Pipe plates to turn. <paramref name="shape"/> gives the openings of each plate before any turn and
        /// <paramref name="turns"/> its quarter turns at the start, both row by row from the south-west plate,
        /// which lies at <paramref name="origin"/>. Steam comes in through one side of one plate.
        /// </summary>
        static PipeGrid PipeGridAt(Vector3 origin, int width, int depth, int[] shape, int[] turns, int sourceCell, int sourceSide,
            int[] rusted = null, int[] twins = null)
        {
            rusted = rusted ?? new int[0]; // plates that never turn: they lie on stone
            twins = twins ?? new int[0];   // pairs of plates that turn together: each pair has lamps of one colour
            const float pitch = 2.2f, lift = 0.13f;
            var root = new GameObject("PipeGrid").transform;
            root.SetParent(world, false);
            root.position = origin;
            var grid = root.gameObject.AddComponent<PipeGrid>();
            grid.width = width;
            grid.depth = depth;
            grid.pitch = pitch;
            grid.shape = shape;
            grid.turns = turns;
            grid.sourceCell = sourceCell;
            grid.sourceSide = sourceSide;
            grid.liveMat = pipeLive;
            grid.dryMat = pipeDry;
            if (PropPrefab(PipeModels[0]) != null && PropPrefab(PipeModels[1]) != null && PropPrefab(PipeModels[2]) != null)
            {
                grid.dryMats = System.Array.ConvertAll(PipeModels, k => PipeMat(k, false));
                grid.liveMats = System.Array.ConvertAll(PipeModels, k => PipeMat(k, true));
            }
            grid.plates = new Transform[shape.Length];
            if (rusted.Length > 0)
            {
                grid.locked = new bool[shape.Length];
                foreach (int c in rusted) grid.locked[c] = true;
            }
            if (twins.Length > 0)
            {
                grid.link = new int[shape.Length];
                for (int i = 0; i < shape.Length; i++) grid.link[i] = -1;
                for (int k = 0; k < twins.Length; k += 2)
                {
                    grid.link[twins[k]] = twins[k + 1];
                    grid.link[twins[k + 1]] = twins[k];
                }
            }
            for (int i = 0; i < shape.Length; i++)
            {
                var at = new Vector3(i % width, 0f, i / width) * pitch;
                int pair = System.Array.IndexOf(twins, i) / 2;
                if (grid.Locked(i) && Model("stone_slab", "Bed", root, at + Vector3.up * 0.06f, new Vector3(pitch - 0.1f, 0f, pitch - 0.1f), hang: true) != null) { }
                else if (grid.Partner(i) >= 0)
                {
                    // A coloured frame round the plate and a lamp at its corner, the same for both plates of a pair
                    Color c = TwinColours[pair % TwinColours.Length];
                    var frame = Lit("Twin" + pair, c, 0.4f, 0f, c * 0.9f);
                    Panel(frame);
                    Prim(PrimitiveType.Cube, "Frame", root, at + Vector3.up * 0.015f, new Vector3(pitch - 0.04f, 0.03f, pitch - 0.04f), frame, false);
                    Model("catwalk", "Bed", root, at, new Vector3(pitch - 0.5f, 0.05f, pitch - 0.5f));
                    Model("bell", "Lamp", root, at + new Vector3(pitch * 0.5f - 0.3f, 0f, pitch * 0.5f - 0.3f), new Vector3(0f, 0.55f, 0f), 0f, frame);
                }
                else if (Model("catwalk", "Bed", root, at, new Vector3(pitch - 0.12f, 0.05f, pitch - 0.12f)) == null)
                    Prim(PrimitiveType.Cube, "Bed", root, at + Vector3.up * 0.02f, new Vector3(pitch - 0.12f, 0.04f, pitch - 0.12f), dark, false);
                var plate = new GameObject("Plate" + i).transform;
                plate.SetParent(root, false);
                plate.localPosition = at;
                plate.localRotation = Quaternion.Euler(0f, turns[i] * 90f, 0f);
                grid.plates[i] = plate;
                if (shape[i] == 0 || PipePlate(plate, shape[i], pitch)) continue;
                Prim(PrimitiveType.Sphere, "Hub", plate, Vector3.up * lift, Vector3.one * 0.44f, pipeDry, false);
                for (int side = 0; side < 4; side++)
                    if ((shape[i] & (1 << side)) != 0)
                        Pipe(plate, Vector3.up * lift, Quaternion.Euler(0f, side * 90f, 0f) * Vector3.forward * (pitch * 0.5f) + Vector3.up * lift, pipeDry);
            }
            Site(root, new Vector3(-0.5f, 0f, -0.5f) * pitch, new Vector3(width - 0.5f, 0f, depth - 0.5f) * pitch, 1f, grid);
            return grid;
        }

        /// <summary>
        /// Steam leaving one side of one plate: it drives a vent or wakes blocks. The fixed pipe runs on to
        /// <paramref name="runTo"/>, and from there to each point of <paramref name="onTo"/> in turn.
        /// </summary>
        static void PipeOutlet(PipeGrid grid, int cell, int side, SteamVent vent, PhaseBlock[] opens, Vector3 runTo, params Vector3[] onTo)
        {
            Vector3 dir = side == PipeMath.North ? Vector3.forward : side == PipeMath.East ? Vector3.right : side == PipeMath.South ? Vector3.back : Vector3.left;
            Vector3 from = grid.transform.position + new Vector3(cell % grid.width, 0f, cell / grid.width) * grid.pitch + dir * (grid.pitch * 0.5f);
            from.y = runTo.y;
            if (vent != null) vent.open = false;
            var run = new System.Collections.Generic.List<Renderer>(Pipe(world, from, runTo, pipeDry));
            foreach (Vector3 next in onTo)
            {
                run.AddRange(Pipe(world, runTo, next, pipeDry));
                runTo = next;
            }
            var all = new System.Collections.Generic.List<PipeGrid.Outlet>(grid.outlets);
            all.Add(new PipeGrid.Outlet { cell = cell, side = side, vent = vent, opens = opens, run = run.ToArray() });
            grid.outlets = all.ToArray();
        }

        /// <summary>A cracked pipe out of one side of one plate: steam that reaches it leaks away, and no other outlet has pressure.</summary>
        static void PipeDrain(PipeGrid grid, int cell, int side, Vector3 runTo)
        {
            PipeOutlet(grid, cell, side, null, new PhaseBlock[0], runTo);
            var drain = grid.outlets[grid.outlets.Length - 1];
            drain.drain = true;
            Model("steam_vent", "Crack", world, new Vector3(runTo.x, grid.transform.position.y, runTo.z), new Vector3(1.1f, 0.1f, 1.1f));
            drain.leak = Particles("Leak", world, steamMat, 0.6f, 0.25f, 0.9f, 4f, -0.1f, true);
            drain.leak.transform.position = runTo;
            var cone = drain.leak.shape;
            cone.shapeType = ParticleSystemShapeType.Cone;
            cone.angle = 18f;
            cone.radius = 0.25f;
            cone.rotation = new Vector3(-90f, 0f, 0f);
            var rate = drain.leak.emission;
            rate.rateOverTime = 60f;
        }

        static readonly Color[] TwinColours = { new Color(0.2f, 0.85f, 0.95f), new Color(1f, 0.35f, 0.8f), new Color(0.6f, 1f, 0.3f) };

        /// <summary>A valve wheel for a vent: on the ground, or with <paramref name="pole"/> that far above it.</summary>
        static void ValveAt(Vector3 ground, SteamVent vent, float pole = 0f)
        {
            var valve = Wheel(ground, pole).gameObject.AddComponent<Valve>();
            valve.vent = vent;
            if (pole > 0f) valve.reach = 0.7f; // from the middle of the vent beside the pole
            valve.wheel = valve.transform.Find("Wheel");
        }

        /// <summary>A hand wheel on its stand; the returned object sits at the middle of the wheel, and its child "Wheel" is what turns.</summary>
        static Transform Wheel(Vector3 ground, float pole = 0f)
        {
            const float tall = 1.1f, grip = tall * 0.85f; // the wheel is near the top of the model
            var root = new GameObject("Valve").transform;
            root.SetParent(world, false);
            root.position = ground + Vector3.up * (pole + grip);
            if (pole > 0f)
            {
                if (Model("windmill_tower", "Pole", root, Vector3.down * (grip + pole), new Vector3(0.9f, pole, 0.9f)) == null)
                {
                    Prim(PrimitiveType.Cylinder, "Pole", root, Vector3.down * (grip + pole * 0.5f), new Vector3(0.26f, pole * 0.5f, 0.26f), iron, false);
                    Prim(PrimitiveType.Cylinder, "Foot", root, Vector3.down * (grip + pole - 0.06f), new Vector3(0.8f, 0.06f, 0.8f), iron, false);
                }
            }
            else
            {
                var body = root.gameObject.AddComponent<CapsuleCollider>();
                body.radius = 0.5f;
                body.height = tall + 0.1f;
                body.center = Vector3.down * (grip - tall * 0.5f);
            }
            var wheel = Model("valve", "Wheel", root, Vector3.down * grip, new Vector3(0f, tall, 0f));
            if (wheel == null)
            {
                wheel = new GameObject("Wheel").transform;
                wheel.SetParent(root, false);
                wheel.localPosition = Vector3.down * grip;
                Prim(PrimitiveType.Cylinder, "Stand", wheel, Vector3.up * (grip * 0.5f), new Vector3(0.22f, grip * 0.5f, 0.22f), dark, false);
                Prim(PrimitiveType.Cube, "Spokes", wheel, Vector3.up * grip, new Vector3(1f, 0.1f, 0.14f), molten, false);
                Prim(PrimitiveType.Cube, "Spokes", wheel, Vector3.up * grip, new Vector3(0.14f, 0.1f, 1f), molten, false);
            }
            return root;
        }

        /// <summary>One boiler behind these vents: they blow all the time, harder the fewer are open. The lamps by each show how hard, one for each step.</summary>
        static void BoilerAt(SteamVent[] vents, float[] limit, float[] heights = null)
        {
            var go = new GameObject("Boiler");
            go.transform.SetParent(world, false);
            var boiler = go.AddComponent<Boiler>();
            if (heights != null) boiler.heights = heights;
            boiler.vents = vents;
            boiler.limit = limit;
            boiler.lampOn = Lit("PressureLamp", new Color(0.2f, 0.8f, 0.9f), 0.8f, 0f, new Color(0.15f, 0.85f, 1f) * 1.3f);
            boiler.lampOff = dark;
            int each = boiler.heights.Length;
            boiler.lamps = new Renderer[vents.Length * each];
            for (int i = 0; i < vents.Length; i++)
            {
                vents[i].period = vents[i].onSeconds = 1f;
                // A gauge by the vent: a dark bar with a row of lamps, more of them lit the harder it blows
                if (Model("catwalk", "Gauge", vents[i].transform, new Vector3(0f, 0f, -1.3f), new Vector3(0.42f * each + 0.14f, 0.1f, 0.5f)) == null)
                    Prim(PrimitiveType.Cube, "Gauge", vents[i].transform, new Vector3(0f, 0.06f, -1.3f), new Vector3(1.3f, 0.12f, 0.36f), iron, false);
                for (int k = 0; k < each; k++)
                {
                    var at = new Vector3((k - (each - 1) * 0.5f) * 0.42f, 0.08f, -1.3f);
                    var lamp = Model("bell", "Lamp", vents[i].transform, at, new Vector3(0f, 0.42f, 0f), 0f, dark);
                    boiler.lamps[i * each + k] = lamp != null ? lamp.GetComponentInChildren<Renderer>()
                        : Prim(PrimitiveType.Sphere, "Lamp", vents[i].transform, at + Vector3.up * 0.06f, Vector3.one * 0.24f, dark, false).GetComponent<Renderer>();
                }
            }
        }

        /// <summary>Two rails and their sleepers through the square at <paramref name="at"/>, reaching <paramref name="back"/> and <paramref name="front"/> along the axis.</summary>
        static void Track(Transform parent, Vector3 at, Vector3 axis, float back, float front)
        {
            bool alongX = axis.x != 0f;
            Vector3 side = alongX ? Vector3.forward : Vector3.right;
            float length = back + front;
            Vector3 mid = at + axis * ((front - back) * 0.5f);
            if (PropPrefab("rail_track") != null)
            {
                // Lengths of track of about a metre, end to end
                int n = Mathf.Max(1, Mathf.RoundToInt(length / 1.1f));
                for (int k = 0; k < n; k++)
                {
                    var piece = Model("rail_track", "Track", parent, at + axis * (-back + length * (k + 0.5f) / n), new Vector3(1.25f, 0.13f, length / n), alongX ? 90f : 0f);
                    foreach (var r in piece.GetComponentsInChildren<Renderer>()) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                }
                return;
            }
            foreach (float s in new[] { -0.45f, 0.45f })
                Prim(PrimitiveType.Cube, "Rail", parent, mid + side * s + Vector3.up * 0.05f, alongX ? new Vector3(length, 0.08f, 0.08f) : new Vector3(0.08f, 0.08f, length), metal, false)
                    .GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            for (float t = -back + 0.25f; t < front; t += 0.5f)
                Prim(PrimitiveType.Cube, "Sleeper", parent, at + axis * t + Vector3.up * 0.02f, alongX ? new Vector3(0.2f, 0.04f, 1.25f) : new Vector3(1.25f, 0.04f, 0.2f), PropMat("crate"), false)
                    .GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }

        /// <summary>
        /// A yard of carts on rails. The south-west square lies at <paramref name="origin"/>; squares are numbered
        /// x + z * width. <paramref name="track"/> lists the squares with rails, <paramref name="starts"/> and
        /// <paramref name="homes"/> the square of each cart and of its plate. A spin by the wheel at
        /// <paramref name="resetAt"/> puts the carts back.
        /// </summary>
        static CartYard CartYardAt(Vector3 origin, int width, int depth, int[] track, int[] starts, int[] homes, Color[] colours, PhaseBlock[] opens, Vector3 resetAt)
        {
            const float pitch = 2f, half = 0.85f;
            var root = new GameObject("CartYard").transform;
            root.SetParent(world, false);
            root.position = origin;
            var yard = root.gameObject.AddComponent<CartYard>();
            yard.width = width;
            yard.depth = depth;
            yard.pitch = pitch;
            yard.rail = new bool[width * depth];
            foreach (int c in track) yard.rail[c] = true;
            foreach (int c in track)
            {
                int x = c % width, z = c / width;
                var at = new Vector3(x, 0f, z) * pitch;
                bool east = x + 1 < width && yard.rail[c + 1], west = x > 0 && yard.rail[c - 1];
                bool north = z + 1 < depth && yard.rail[c + width], south = z > 0 && yard.rail[c - width];
                if (east || west) Track(root, at, Vector3.right, west ? pitch * 0.5f : half, east ? pitch * 0.5f : half);
                if (north || south) Track(root, at, Vector3.forward, south ? pitch * 0.5f : (east || west ? 0f : half), north ? pitch * 0.5f : (east || west ? 0f : half));
            }

            int count = starts.Length;
            yard.carts = new Transform[count];
            yard.cartCell = (int[])starts.Clone();
            yard.startCell = starts;
            yard.reset = Wheel(resetAt);
            yard.homeCell = homes;
            yard.plates = new Renderer[count];
            yard.plateOn = new Material[count];
            yard.plateOff = new Material[count];
            yard.opens = opens;
            var size = new Vector3(1.5f, 1.3f, 1.5f);
            for (int i = 0; i < count; i++)
            {
                Color c = colours[i];
                yard.plateOn[i] = Lit("CartPlateOn" + i, c, 0.4f, 0f, c * 1.8f);
                yard.plateOff[i] = Lit("CartPlateOff" + i, c * 0.6f, 0.4f, 0f, c * 0.3f);
                var plateAt = new Vector3(homes[i] % width * pitch, 0.015f, homes[i] / width * pitch);
                Panel(yard.plateOn[i]);
                Panel(yard.plateOff[i]);
                yard.plates[i] = Prim(PrimitiveType.Cube, "Plate" + i, root, plateAt, new Vector3(1.96f, 0.03f, 1.96f), yard.plateOff[i], false).GetComponent<Renderer>();

                var cart = new GameObject("Cart" + i).transform;
                cart.SetParent(root, false);
                cart.localPosition = new Vector3(starts[i] % width, 0f, starts[i] / width) * pitch;
                var box = cart.gameObject.AddComponent<BoxCollider>();
                box.size = size;
                box.center = Vector3.up * (size.y * 0.5f);
                // The cart model is grey, so one model takes the colour of each cart through its material
                var paint = PropMat("ingot_cart", 0.35f, 0.3f, c * 0.18f, "Cart" + i);
                paint.SetColor("_BaseColor", c);
                if (Model("ingot_cart", "Model", cart, Vector3.zero, size, 0f, paint) == null)
                    Prim(PrimitiveType.Cube, "Body", cart, box.center, size, yard.plateOn[i], false);
                yard.carts[i] = cart;
            }
            // The board the camera shows is every square of the yard and the whole of the wheel that sets the carts back
            Vector3 wheel = resetAt - origin, rim = new Vector3(0.8f, 0f, 0.8f);
            wheel.y = 0f;
            Site(root, Vector3.Min(new Vector3(-0.5f, 0f, -0.5f) * pitch, wheel - rim), Vector3.Max(new Vector3(width - 0.5f, 0f, depth - 0.5f) * pitch, wheel + rim), 1.2f, yard);
            return yard;
        }

        static readonly Color[] bellColours = { new Color(1f, 0.25f, 0.2f), new Color(1f, 0.8f, 0.15f), new Color(0.25f, 0.5f, 1f), new Color(0.3f, 0.85f, 0.4f) };

        /// <summary>
        /// The board of a bell lock that keeps its order to itself, flat on the ground with its middle at
        /// <paramref name="at"/>, and read like a page by a camera that looks along <paramref name="yaw"/>. Each bell
        /// stands on a plate of its own colour, and the colours go round the ring from the north, so that they say
        /// nothing of the order. A row is one round: a tile for each turn, in the colour of the bell rung then, and
        /// past a gap a lamp for each bell that was rung in its turn. The studs over the columns count the turns:
        /// one, two, three. A player who rings only orders that fit every row so far opens a lock of n bells in
        /// 2n - 2 rounds at worst (four for three bells, six for four), so the board has 2n - 3 rows: every round
        /// that player needs to read is still on it.
        /// </summary>
        static void BellBoard(BellLock bellLock, Vector3 at, float yaw)
        {
            const float step = 0.46f, tile = 0.4f, lampStep = 0.36f, lamp = 0.22f, gap = 0.28f, head = 0.3f;
            int n = bellLock.bells.Length, rows = 2 * n - 3;
            float width = n * step + gap + n * lampStep, depth = head + rows * step;

            Vector3 middle = Vector3.zero;
            foreach (Transform bell in bellLock.bells) middle += bell.position / n;
            float Bearing(int bell) => Mathf.Repeat(Mathf.Atan2(bellLock.bells[bell].position.x - middle.x, bellLock.bells[bell].position.z - middle.z), Mathf.PI * 2f);
            var round = new int[n];
            for (int i = 0; i < n; i++) round[i] = i;
            System.Array.Sort(round, (a, b) => Bearing(a).CompareTo(Bearing(b)));
            bellLock.bellTile = new Material[n];
            for (int i = 0; i < n; i++)
            {
                Color c = bellColours[i];
                var paint = Lit("BellTile" + i, c, 0.4f, 0f, c * 0.6f);
                Panel(paint);
                Prim(PrimitiveType.Cube, "Plate", bellLock.bells[round[i]], new Vector3(0f, 0.015f, 0f), new Vector3(1.7f, 0.03f, 1.7f), paint, false);
                bellLock.bellTile[round[i]] = paint;
            }
            bellLock.tileOff = bellLock.boardOff = dark;
            bellLock.boardLit = Lit("BoardLamp", new Color(0.95f, 0.97f, 1f), 0.8f, 0f, new Color(0.9f, 0.95f, 1f) * 1.6f);

            var board = new GameObject("Board").transform;
            board.SetParent(bellLock.transform, false);
            board.position = at;
            board.rotation = Quaternion.Euler(0f, yaw, 0f);
            var bed = new Vector3(width + 0.3f, 0.05f, depth + 0.3f);
            if (Model("catwalk", "Bed", board, Vector3.zero, bed) == null)
                Prim(PrimitiveType.Cube, "Bed", board, Vector3.up * 0.025f, bed, dark, false);

            // A flat square of the board, or with a turn a diamond
            Renderer Piece(string name, Vector3 local, float size, float turn, Material mat)
            {
                var model = Model("phase_slab", name, board, local, new Vector3(size, 0.09f, size), turn, mat);
                if (model != null) return model.GetComponentInChildren<Renderer>();
                var cube = Prim(PrimitiveType.Cube, name, board, local + Vector3.up * 0.045f, new Vector3(size, 0.09f, size), mat, false);
                cube.transform.localRotation = Quaternion.Euler(0f, turn, 0f);
                return cube.GetComponent<Renderer>();
            }
            bellLock.boardTiles = new Renderer[rows * n];
            bellLock.boardLamps = new Renderer[rows * n];
            for (int k = 0; k < n; k++)
            {
                float x = -width * 0.5f + (k + 0.5f) * step, lampX = -width * 0.5f + n * step + gap + (k + 0.5f) * lampStep;
                for (int d = 0; d <= k; d++)
                    Piece("Stud", new Vector3(x + (d - k * 0.5f) * 0.13f, 0.05f, depth * 0.5f - head * 0.5f), 0.1f, 0f, gold);
                for (int r = 0; r < rows; r++)
                {
                    float z = depth * 0.5f - head - (r + 0.5f) * step;
                    bellLock.boardTiles[r * n + k] = Piece("Tile", new Vector3(x, 0.05f, z), tile, 0f, dark);
                    bellLock.boardLamps[r * n + k] = Piece("Lamp", new Vector3(lampX, 0.05f, z), lamp, 45f, dark);
                }
            }

            // The ground the camera shows from its lookout: the bells and the board
            Vector3 reach = board.rotation * new Vector3(width, 0f, depth) * 0.5f;
            reach = new Vector3(Mathf.Abs(reach.x), 0f, Mathf.Abs(reach.z));
            Vector3 low = at - reach, top = at + reach;
            foreach (Transform bell in bellLock.bells)
            {
                low = Vector3.Min(low, bell.position);
                top = Vector3.Max(top, bell.position);
            }
            Site(bellLock.transform, low - bellLock.transform.position, top - bellLock.transform.position, 1.2f, bellLock);
        }

        static void Level2()
        {
            NightMaterials();
            var size = new Vector3(2.5f, 0.4f, 2.5f);
            var longSlab = new Vector3(2.6f, 0.4f, 4.5f);
            // A locked bridge is three of these, 15 m: a hero who falls a little before the hover and again before
            // the spin's lift flies 12 m, and must reach neither the far island nor the rock under its rim
            var bridgeSlab = new Vector3(2.6f, 0.4f, 5f);
            var none = new PhaseBlock[0];
            var yellow = Lit("PhaseYellow", new Color(1f, 0.78f, 0.2f), 0.4f, 0f, new Color(1f, 0.7f, 0.1f) * 0.4f);
            var yellowGhost = Ghost("PhaseYellowGhost", new Color(1f, 0.78f, 0.2f));
            var green = Lit("PhaseGreen", new Color(0.3f, 0.85f, 0.4f), 0.4f, 0f, new Color(0.2f, 0.9f, 0.3f) * 0.4f);
            var greenGhost = Ghost("PhaseGreenGhost", new Color(0.3f, 0.85f, 0.4f));
            var violet = Lit("PhaseViolet", new Color(0.7f, 0.4f, 1f), 0.4f, 0f, new Color(0.6f, 0.3f, 1f) * 0.4f);
            var violetGhost = Ghost("PhaseVioletGhost", new Color(0.7f, 0.4f, 1f));
            var cyan = Lit("PhaseCyan", new Color(0.3f, 0.85f, 0.95f), 0.4f, 0f, new Color(0.2f, 0.8f, 0.95f) * 0.4f);
            var cyanGhost = Ghost("PhaseCyanGhost", new Color(0.3f, 0.85f, 0.95f));
            const float lip = 0.03f; // walkways sit a hair above the islands they overlap
            const float pipeY = 0.13f; // how high a pipe lies above the ground
            const int Straight = PipeMath.North | PipeMath.South, Elbow = PipeMath.North | PipeMath.East, Tee = PipeMath.North | PipeMath.East | PipeMath.South;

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
            CheckpointAt(new Vector3(21.3f, 0f, 29.6f), 0f);
            FurnaceAt(new Vector3(28.9f, 0f, 24.6f), 3.4f, 270f);

            // 4. A dry vent: four pipe plates to turn until steam runs from the boiler to it, then up to the first cell.
            //    The steam has to go the long way round: east plate straight, then three elbows.
            var firstVent = VentAt(new Vector3(25f, 0f, 29.8f), 6.5f, 0f);
            var firstPipes = PipeGridAt(new Vector3(22.8f, 0f, 24.6f), 2, 2, new[] { Elbow, Straight, Elbow, Elbow }, new[] { 2, 0, 3, 1 }, 1, PipeMath.East);
            Title(firstPipes, "First pipes");
            Pipe(world, new Vector3(27.5f, pipeY, 24.6f), new Vector3(26.1f, pipeY, 24.6f), pipeLive);
            PipeOutlet(firstPipes, 3, PipeMath.North, firstVent, none, new Vector3(25f, pipeY, 28.85f));
            Hint(new Vector3(23.6f, 0f, 25.4f), 3f, "This vent is dry. Stand on a pipe plate and spin (X or E) to turn it. Lead the steam from the boiler to the vent.");
            Hint(new Vector3(25f, 0f, 29.8f), 1.5f, "Steam blows in bursts. Stand on the vent and ride it up.");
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
                FlameRow(new Vector3(25f, 3f + lip, 56f + 4f * i), Vector3.right, 3f, 1.5f, i / 3f);
                Gear(new Vector3(25f, 3.9f, 58f + 4f * i));
            }
            Island("F_Hub", new Vector3(25f, 3f, 73f), new Vector3(11f, 6f, 11f));
            CheckpointAt(new Vector3(28.4f, 3f, 69.5f), 0f);
            SweeperAt(new Vector3(25f, 3f, 73f), 3.3f, 95f, 2, 1.4f);
            Cell(new Vector3(25f, 5.4f, 73f));
            Decor("chimney", new Vector3(29f, 3f, 77f), 8f, 0f);

            // 7. Carried into the fire: the belt pulls towards two burners
            ConveyorAt("F_Belt3", new Vector3(12f, 3f + lip, 73f), new Vector3(15f, 1f, 3f), new Vector3(-3.2f, 0f, 0f));
            Hint(new Vector3(20.6f, 3f, 73f), 1.6f, "The belt will not wait for the flames. Run against it until the way is clear.");
            FlameRow(new Vector3(15f, 3f + lip, 73f), Vector3.forward, 2.6f, 1.3f, 0f);
            FlameRow(new Vector3(9.5f, 3f + lip, 73f), Vector3.forward, 2.6f, 1.3f, 0.5f);
            GearLine(new Vector3(17.5f, 3.9f, 73f), new Vector3(-2.7f, 0f, 0f), 4);

            // 8. Works: bells round a pool
            Island("F_Works", new Vector3(-1f, 3f, 73f), new Vector3(11f, 6f, 11f));
            CheckpointAt(new Vector3(2.8f, 3f, 76f), 270f);
            MoltenAt(new Vector3(-1f, 3f, 73f), 1.4f);
            Bug(new Vector3(-4.6f, 3f, 75.3f), new Vector3(6.5f, 0f, 0f)).speed = 2.2f;
            Bug(new Vector3(-4.4f, 3f, 71f), new Vector3(0f, 0f, 3f), true);
            var works = new PhaseBlock[3];
            for (int i = 0; i < 3; i++)
                works[i] = Slab(new Vector3(-1f, 3f, 81f + 5f * i), bridgeSlab, green, greenGhost, false);
            // No dots this time: the board counts the bells rung in their turn, and the order has to be worked out.
            // It begins at the bell furthest from the way in, and ends at the one by the bridge
            var worksBells = BellLockAt(new[] { new Vector3(-4.7f, 3f, 69.6f), new Vector3(2.6f, 3f, 69.9f), new Vector3(-1f, 3f, 76.6f) }, works,
                new Vector3(-1f, 3f, 69.62f), 270f);
            Title(worksBells, "Bells");
            worksBells.GetComponent<PuzzleSite>().stuckHint = "One lamp: one bell was rung in its turn, so the other two change places. No lamp: every bell takes another turn.";
            Hint(new Vector3(1.6f, 3f, 73.4f), 1.8f, "No dots on these bells. Ring all three (X or E): the board lights a lamp for each bell rung in its turn, and does not say which.");
            GearLine(new Vector3(-1f, 3.8f, 81f), new Vector3(0f, 0f, 5f), 3);

            // 9. The boiler room: three vents share one boiler, so each blows harder the fewer are open. Two valves
            //    stand on the ground; the third sits high on a pole over its own vent, which only reaches it once
            //    one of the others is shut. With that one shut too, a single vent throws to the cell and the step.
            Island("F_Stack", new Vector3(-1f, 3f, 99f), new Vector3(11f, 6f, 11f));
            CheckpointAt(new Vector3(1.4f, 3f, 95.3f), 0f);
            Hint(new Vector3(-1f, 3f, 96.6f), 2.4f, "One boiler feeds three vents. Shut a valve with a spin (X or E) and the others blow harder.");
            var ventA = VentAt(new Vector3(-4.2f, 3f, 98.6f), 2f, 0f);
            var ventB = VentAt(new Vector3(1.8f, 3f, 98.4f), 2f, 0f);
            var ventC = VentAt(new Vector3(-1f, 3f, 102.6f), 2f, 0f);
            BoilerAt(new[] { ventA, ventB, ventC }, new[] { 9f, 4.5f, 9f });
            // For the playtest log: the room is done with once the hero stands on the step the last vent throws to
            SiteAt(new Vector3(-1f, 3f, 99f), new Vector2(5.5f, 5.5f), 11f, new Vector3(-1f, 9f, 108.4f), 2.4f, null).title = "Boiler room";
            ValveAt(new Vector3(-4.6f, 3f, 96.3f), ventA);
            ValveAt(new Vector3(-3.2f, 3f, 103f), ventC);
            ValveAt(new Vector3(3.1f, 3f, 98.4f), ventB, 4.75f);
            Hint(new Vector3(2.9f, 3f, 96.9f), 1.3f, "The valve of this vent sits high on its pole.");
            // Above the west vent, one prize for each strength: a gear, a gear, and the cell
            Gear(new Vector3(-4.2f, 6f, 98.6f));
            Gear(new Vector3(-4.2f, 8.4f, 98.6f));
            Cell(new Vector3(-4.2f, 11f, 98.6f));
            Gear(new Vector3(1.8f, 9f, 98.4f));
            Gear(new Vector3(-1f, 9.6f, 104.2f));
            FurnaceAt(new Vector3(2.9f, 3f, 101.9f), 3f, 200f);
            Pipe(world, new Vector3(1.4f, 3f + pipeY, 102.3f), new Vector3(0.05f, 3f + pipeY, 102.55f), pipeDry);
            Pipe(world, new Vector3(2.4f, 3f + pipeY, 100.4f), new Vector3(2f, 3f + pipeY, 99.45f), pipeDry);
            Pipe(world, new Vector3(1.5f, 3f + pipeY, 101.2f), new Vector3(-3.3f, 3f + pipeY, 99f), pipeDry);
            Decor("pipe_cluster", new Vector3(2.8f, 3f, 95.4f), 1.7f, 20f);

            //    Then the stack: two more vents, each on its own beat, up to the roof
            Iron("F_Step1", new Vector3(-1f, 9f, 108.4f), new Vector3(4.5f, 1f, 4.5f));
            Hint(new Vector3(-1f, 9f, 107.5f), 1.6f, "Each vent keeps its own time. Watch before you step.");
            VentAt(new Vector3(-1f, 9f, 109f), 6f, 0.4f);
            Cell(new Vector3(-1f, 14f, 109f));
            Iron("F_Step2", new Vector3(3.5f, 12f, 111f), new Vector3(4.5f, 1f, 4.5f));
            VentAt(new Vector3(4.2f, 12f, 112f), 6f, 0.7f);

            // 10. Roof: clear the bugs to wake the bridge
            Island("F_Roof", new Vector3(1f, 16f, 119.5f), new Vector3(11f, 6f, 11f));
            CheckpointAt(new Vector3(1f, 16f, 116f), 0f);
            var arena = new[]
            {
                Bug(new Vector3(0f, 16f, 121f), new Vector3(5f, 0f, 0f)),
                Bug(new Vector3(-2.8f, 16f, 117.4f), new Vector3(0f, 0f, 5f)),
                Bug(new Vector3(0f, 16f, 123.4f), new Vector3(5f, 0f, -3f)),
                Bug(new Vector3(5f, 16f, 122.6f), new Vector3(-5.5f, 0f, 0f), true),
            };
            arena[0].speed = 2.6f;
            arena[1].speed = 2.4f;
            arena[2].speed = 3f;
            arena[3].speed = 2.2f;
            var roofBridge = new PhaseBlock[4];
            for (int i = 0; i < 4; i++)
                roofBridge[i] = Slab(new Vector3(8.25f + 3.5f * i, 16f, 119.5f), size, green, greenGhost, false);
            var arenaLock = new GameObject("ArenaLock").AddComponent<ArenaLock>();
            arenaLock.transform.SetParent(world, false);
            arenaLock.bugs = arena;
            arenaLock.opens = roofBridge;
            Hint(new Vector3(4.5f, 16f, 116.4f), 2.2f, "The bridge wakes when every bug here is gone.");
            GearLine(new Vector3(8.25f, 16.8f, 119.5f), new Vector3(3.5f, 0f, 0f), 4);

            // 11. Gantry: a long timed bridge, only just long enough for a clean run
            Island("F_Gantry", new Vector3(25f, 16f, 119.5f), new Vector3(9f, 6f, 9f));
            CheckpointAt(new Vector3(22.3f, 16f, 117f), 0f);
            Cell(new Vector3(27.6f, 17f, 117.2f));
            MoltenAt(new Vector3(27.4f, 16f, 121.2f), 1.2f);
            var dash = new PhaseBlock[4];
            for (int i = 0; i < 4; i++)
                dash[i] = Slab(new Vector3(25f, 16.05f, 126.25f + 4.5f * i), longSlab, yellow, yellowGhost, false);
            PlateAt(new Vector3(24.6f, 16f, 122.3f), yellow, dash, none, 5.5f);
            Hint(new Vector3(24.6f, 16f, 120.6f), 1.8f, "The yellow bridge is long and does not last. Press, then run.");
            GearLine(new Vector3(25f, 16.9f, 126.25f), new Vector3(0f, 0f, 4.5f), 4);

            // 12. Mill: a cell on the sweeper, then crumbling slabs to the west
            Island("F_Mill", new Vector3(25f, 16f, 147.5f), new Vector3(11f, 6f, 11f));
            CheckpointAt(new Vector3(28.3f, 16f, 144.5f), 0f);
            SweeperAt(new Vector3(25f, 16f, 147.5f), 3.3f, 100f, 2, 1.4f);
            Cell(new Vector3(25f, 18.4f, 147.5f));
            FurnaceAt(new Vector3(28.6f, 16f, 151.1f), 4f, 230f);
            for (int i = 0; i < 4; i++)
            {
                Crumble(new Vector3(17.7f - 3.5f * i, 16f, 147.5f));
                Gear(new Vector3(17.7f - 3.5f * i, 16.9f, 147.5f));
            }

            // 13. The pipe yard: nine plates, one boiler, two outlets. One outlet feeds a vent up to a cell, the
            //     other wakes the bridge; the plate with three ends, turned right, feeds both at once.
            Island("F_Pipes", new Vector3(-1.5f, 16f, 147.5f), new Vector3(14f, 6f, 12f));
            CheckpointAt(new Vector3(4f, 16f, 149.8f), 270f);
            FurnaceAt(new Vector3(-6.9f, 16f, 147.5f), 3.2f, 90f);
            var pipeBridge = new PhaseBlock[3];
            for (int i = 0; i < 3; i++)
                pipeBridge[i] = Slab(new Vector3(-1.5f, 16f, 156f + 5f * i), bridgeSlab, violet, violetGhost, false);
            var ledgeVent = VentAt(new Vector3(3.7f, 16f, 145.3f), 6.5f, 0f);
            Iron("F_PipeLedge", new Vector3(3.7f, 21f, 139.6f), new Vector3(5f, 1f, 5f));
            Cell(new Vector3(3.7f, 22f, 139.6f));
            Gear(new Vector3(3.7f, 20.4f, 144.1f));
            Gear(new Vector3(3.7f, 22.2f, 142.8f));
            var pipeYard = PipeGridAt(new Vector3(-3.7f, 16f, 145.3f), 3, 3,
                new[] { Elbow, Elbow, Straight, Straight, Tee, Elbow, Elbow, Straight, Elbow },
                new[] { 1, 2, 0, 0, 0, 3, 2, 1, 0 }, 3, PipeMath.West);
            Pipe(world, new Vector3(-5.5f, 16f + pipeY, 147.5f), new Vector3(-4.8f, 16f + pipeY, 147.5f), pipeLive);
            PipeOutlet(pipeYard, 2, PipeMath.East, ledgeVent, none, new Vector3(2.75f, 16f + pipeY, 145.3f));
            PipeOutlet(pipeYard, 7, PipeMath.North, null, pipeBridge, new Vector3(-1.5f, 16f + pipeY, 152.9f));
            Hint(new Vector3(3.2f, 16f, 148f), 2.2f, "Two outlets here: one feeds a vent, one wakes the bridge.");
            Title(pipeYard, "Pipe yard");
            pipeYard.GetComponent<PuzzleSite>().stuckHint = "A pipe with three ends can feed both outlets at once.";
            GearLine(new Vector3(-1.5f, 16.9f, 156f), new Vector3(0f, 0f, 5f), 3);
            Decor("pipe_cluster", new Vector3(-6.4f, 16f, 151.3f), 1.8f, 120f);
            Decor("chimney", new Vector3(-6.6f, 16f, 143.6f), 7f, 0f);

            // 14. The shunting yard: three carts on one line with two short sidings. Red and blue must change ends past
            //     yellow, and a cart only moves when the hero can stand behind it. So yellow and blue wait in the
            //     sidings while red crosses; parking red instead leaves it with blue behind it, and no way out.
            Island("F_Shunt", new Vector3(-1.5f, 16f, 174.5f), new Vector3(15f, 6f, 12f));
            CheckpointAt(new Vector3(-6.4f, 16f, 170.2f), 0f);
            var shuntBridge = new PhaseBlock[3];
            for (int i = 0; i < 3; i++)
                shuntBridge[i] = Slab(new Vector3(-1.5f, 16f, 183f + 5f * i), bridgeSlab, cyan, cyanGhost, false);
            Title(CartYardAt(new Vector3(-5.5f, 16f, 172.7f), 5, 2, new[] { 0, 1, 2, 3, 4, 6, 7 }, new[] { 0, 2, 4 }, new[] { 4, 2, 0 },
                new[] { new Color(1f, 0.25f, 0.2f), new Color(1f, 0.8f, 0.15f), new Color(0.25f, 0.5f, 1f) }, shuntBridge, new Vector3(4.2f, 16f, 170.2f)), "Cart yard");
            Hint(new Vector3(-1.5f, 16f, 169.4f), 1.5f, "Walk into a cart to push it along its rails. You have to stand behind it.");
            Hint(new Vector3(-1.5f, 16f, 171.4f), 1.5f, "Park each cart on the plate of its own colour. The red wheel sets them all back.");
            Hint(new Vector3(4.2f, 16f, 170.2f), 1.7f, "Stuck? Spin (X or E) beside this wheel to send the carts back.");
            Decor("chimney", new Vector3(3.9f, 16f, 178.4f), 7f, 0f);
            Decor("ingot_stack", new Vector3(-7.3f, 16f, 178.3f), 1.2f, 10f);
            GearLine(new Vector3(-1.5f, 16.9f, 183f), new Vector3(0f, 0f, 5f), 3);

            // 15. Crown: the last cell over a pool, one more vent, and the beacon
            Island("F_Crown", new Vector3(-1.5f, 16f, 201f), new Vector3(11f, 6f, 11f));
            CheckpointAt(new Vector3(-4.9f, 16f, 198f), 0f);
            MoltenAt(new Vector3(-1.5f, 16f, 201f), 1.3f);
            Cell(new Vector3(-1.5f, 17.7f, 201f));
            Bug(new Vector3(-4.9f, 16f, 203.5f), new Vector3(6.8f, 0f, 0f), true);
            Bug(new Vector3(2.1f, 16f, 198.5f), new Vector3(0f, 0f, 5f), true);
            VentAt(new Vector3(-1.5f, 16f, 204.9f), 6f, 0.2f);
            Iron("F_Top", new Vector3(-1.5f, 20.5f, 210f), new Vector3(5f, 1f, 5f));
            GearLine(new Vector3(-1.5f, 21.6f, 213.5f), new Vector3(0f, 0f, 1.5f), 3);
            Island("F_BeaconRock", new Vector3(-1.5f, 20.5f, 221.5f), new Vector3(9f, 7f, 9f));
            BeaconAt(new Vector3(-1.5f, 20.5f, 223.5f));
            Decor("chimney", new Vector3(1.7f, 20.5f, 224.1f), 8f, 0f);
            Decor("chimney", new Vector3(-4.9f, 20.5f, 219.1f), 6f, 0f);
            FurnaceAt(new Vector3(2.1f, 16f, 204.1f), 4f, 220f);
        }
    }
}
