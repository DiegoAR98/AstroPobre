using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace TinkerTrek.Tests
{
    /// <summary>What the tests of the steam levels share: the scene, the input, vents to ride, puzzles to solve and the longest jump.</summary>
    public abstract partial class SteamLevelTests
    {
        protected abstract string Scene { get; }

        protected InputFrame frame;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            Time.captureDeltaTime = 1f / 60f;
            frame = default;
            PlayerInput.Override = () => frame;
            GameManager.SkipTitle = false;
            yield return SceneManager.LoadSceneAsync(Scene);
            yield return null;
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            PlayerInput.Override = null;
            GameManager.SkipTitle = false;
            Time.captureDeltaTime = 0f;
            Time.timeScale = 1f;
            yield return null;
        }

        protected static IEnumerator Wait(float seconds)
        {
            for (float t = 0f; t < seconds; t += 1f / 60f) yield return null;
        }

        protected static GameManager Started(Vector3 at)
        {
            var gm = GameManager.Instance;
            gm.Begin();
            gm.player.Teleport(at, Quaternion.identity);
            gm.cam.yaw = 0f; // the stick then points along the world's axes
            gm.cam.SnapTo();
            return gm;
        }

        protected static T Near<T>(Vector3 at) where T : Component
        {
            foreach (var c in Object.FindObjectsByType<T>())
                if (Vector3.Distance(c.transform.position, at) < 1f) return c;
            Assert.Fail("no " + typeof(T).Name + " at " + at);
            return null;
        }

        /// <summary>A place to stand at a puzzle: open floor at the height of its board, in the room round the board.</summary>
        protected static Vector3 Footing(PuzzleSite site)
        {
            float x = site.half.x + site.margin * 0.5f, z = site.half.y + site.margin * 0.5f;
            var round = new[]
            {
                new Vector3(-x, 0f, -z), new Vector3(x, 0f, -z), new Vector3(-x, 0f, z), new Vector3(x, 0f, z),
                new Vector3(0f, 0f, -z), new Vector3(0f, 0f, z), new Vector3(-x, 0f, 0f), new Vector3(x, 0f, 0f),
            };
            foreach (var offset in round)
            {
                Vector3 at = site.Focus + offset;
                bool floor = Physics.Raycast(at + Vector3.up * 1.5f, Vector3.down, out RaycastHit hit, 2f, ~0, QueryTriggerInteraction.Ignore) && Mathf.Abs(hit.point.y - at.y) < 0.2f;
                if (floor && !Physics.CheckSphere(at + Vector3.up * 0.9f, 0.45f, ~0, QueryTriggerInteraction.Ignore)) return at + Vector3.up * 0.1f;
            }
            Assert.Fail("nowhere to stand round the board of " + site.name);
            return default;
        }

        [UnityTest]
        public IEnumerator Lookouts_RiseOverTheirBoards_TakeThemAllIn_AndComeBackDown()
        {
            var gm = GameManager.Instance;
            gm.Begin();
            Vector3 start = gm.player.transform.position;
            var lens = gm.cam.GetComponent<Camera>();
            int lookouts = 0;
            foreach (var site in Object.FindObjectsByType<PuzzleSite>())
            {
                if (site.lookPitch <= 0f) continue;
                lookouts++;
                gm.player.Teleport(start, Quaternion.identity);
                gm.cam.yaw = 0f;
                gm.cam.SnapTo();
                yield return null;
                float pitch = gm.cam.pitch;
                Assert.AreEqual(0f, gm.cam.Rise, "away from a board the camera follows the hero");

                gm.player.Teleport(Footing(site), Quaternion.identity);
                for (int i = 0; i < 600 && gm.cam.Rise < 1f; i++) yield return null;
                yield return Wait(2f); // it has risen; now it stands back
                Assert.AreEqual(1f, gm.cam.Rise, "the camera rises over the board of " + site.name);
                Assert.AreEqual(site.lookPitch, gm.cam.pitch, 0.01f, "and looks down at it");
                Assert.AreEqual(0f, Mathf.DeltaAngle(0f, gm.cam.yaw), 0.01f, "square to it");
                for (int k = 0; k < 4; k++)
                {
                    Vector3 corner = site.Focus + new Vector3(k % 2 == 0 ? -site.half.x : site.half.x, 0f, k < 2 ? -site.half.y : site.half.y);
                    Vector3 seen = lens.WorldToViewportPoint(corner);
                    Assert.IsTrue(seen.z > 0f && seen.x > 0f && seen.x < 1f && seen.y > 0f && seen.y < 1f,
                        "corner " + k + " of the board of " + site.name + " is in frame, at " + seen);
                }
                Assert.Less(Vector3.Distance(gm.player.transform.position, site.Focus), 40f, "the hero is still at the board");

                gm.player.Teleport(start, Quaternion.identity);
                for (int i = 0; i < 600 && gm.cam.Rise > 0f; i++) yield return null;
                Assert.AreEqual(0f, gm.cam.Rise, "and comes back down when the hero leaves");
                Assert.AreEqual(pitch, gm.cam.pitch, 0.01f, "to the tilt it had");
            }
            Assert.AreEqual(HasLookouts, lookouts > 0, "the level has boards to look over, but for the first");
        }

        [UnityTest]
        public IEnumerator PuzzleLog_NamesEveryPuzzleOfTheLevel()
        {
            yield return null;
            var names = new HashSet<string>();
            foreach (var site in PuzzleSite.All)
            {
                Assert.IsFalse(string.IsNullOrEmpty(site.title), "the puzzle at " + site.Focus + " has a name for the log");
                Assert.IsTrue(names.Add(site.title), "and no other puzzle of the level has it: " + site.title);
            }
            Assert.AreEqual(names.Count + 1, PlayLog.Now().Split('\n').Length, "the log has a line for each, under the name of the level");
        }

        /// <summary>
        /// Nothing the level shows is a bare shape in a plain colour. A slab is the platform model in its colour, solid
        /// or ghost, and a flat face still made of a plain shape (a plate's cap, a twin's frame, a pipe) carries a picture.
        /// </summary>
        [UnityTest]
        public IEnumerator Nothing_IsABareShapeInAPlainColour()
        {
            yield return null;
            var flat = new[] { "Cube", "Cylinder", "Quad", "Plane" };
            foreach (var slab in Object.FindObjectsByType<PhaseBlock>())
            {
                Assert.Less(System.Array.IndexOf(flat, slab.rend.GetComponent<MeshFilter>().sharedMesh.name), 0, "the slab at " + slab.transform.position + " is drawn as a model");
                Assert.IsNotNull(slab.solidMat.GetTexture("_BaseMap"), "solid, it has the steel of the platform");
                Assert.IsNotNull(slab.solidMat.GetTexture("_EmissionMap"), "and glows in its colour where the platform is painted");
                Assert.AreEqual((int)UnityEngine.Rendering.RenderQueue.Transparent, slab.ghostMat.renderQueue, "a ghost is seen through");
                Assert.AreSame(slab.solid ? slab.solidMat : slab.ghostMat, slab.rend.sharedMaterial);
            }
            foreach (var r in Object.FindObjectsByType<MeshRenderer>())
            {
                var mesh = r.GetComponent<MeshFilter>().sharedMesh;
                if (!r.enabled || mesh == null || System.Array.IndexOf(flat, mesh.name) < 0) continue;
                var m = r.sharedMaterial;
                Assert.IsTrue(m.HasProperty("_BaseMap") && m.GetTexture("_BaseMap") != null,
                    r.name + " of " + r.transform.parent.name + " is a plain shape in a plain colour (" + m.name + ")");
            }
        }

        /// <summary>A column of the log page line by line, without its colours.</summary>
        protected static string[] LogColumn(GameManager gm, int column) =>
            System.Text.RegularExpressions.Regex.Replace(gm.hud.logColumns[column].text, "<.*?>", "").Split('\n');

        /// <summary>Pauses the game and opens the log, which is the last item of the pause menu: up from Resume comes round to it.</summary>
        protected IEnumerator OpenLog(GameManager gm)
        {
            frame.pauseDown = true;
            yield return null;
            frame.pauseDown = false;
            frame.menu = Vector2.up;
            yield return null;
            frame.menu = Vector2.zero;
            yield return null;
            Assert.IsTrue(gm.Paused);
            Assert.IsFalse(gm.hud.log.activeSelf, "the log waits for the button");
            frame.jumpDown = true;
            yield return null;
            frame.jumpDown = false;
            yield return null;
            Assert.IsTrue(gm.hud.log.activeSelf, "the last item of the pause menu opens the log");
        }

        /// <summary>One press of the stick to a side in a menu.</summary>
        protected IEnumerator MenuSide(int side)
        {
            frame.menu = new Vector2(side, 0f);
            yield return null;
            frame.menu = Vector2.zero;
            yield return null;
        }

        /// <summary>One spin, from the press to its end.</summary>
        protected IEnumerator Spin(GameManager gm)
        {
            for (int i = 0; i < 600 && gm.player.Spinning; i++) yield return null;
            frame.spinDown = true; // held until the cooldown of the spin before lets it start
            for (int i = 0; i < 600 && !gm.player.Spinning; i++) yield return null;
            frame.spinDown = false;
            for (int i = 0; i < 600 && gm.player.Spinning; i++) yield return null;
        }

        /// <summary>Stands on a vent until it blows, then steers with <paramref name="stick"/> and reports where the hero lands.</summary>
        protected IEnumerator Ride(GameManager gm, Vector3 vent, Vector2 stick, float landY)
        {
            gm.player.Teleport(vent + Vector3.up * 0.1f, Quaternion.identity);
            for (int i = 0; i < 900; i++)
            {
                Vector3 p = gm.player.transform.position;
                frame.move = p.y > vent.y + 1f ? stick : Vector2.zero;
                if (gm.player.Grounded && p.y > landY - 0.3f) break;
                yield return null;
            }
            frame.move = Vector2.zero;
            Assert.IsTrue(gm.player.Grounded, "landed");
            Assert.Greater(gm.player.transform.position.y, landY - 0.3f, "on the higher ground, from the vent at " + vent);
        }

        protected IEnumerator RideVent(Vector3 vent, Vector2 stick, float landY)
        {
            yield return Ride(Started(vent + Vector3.up * 0.1f), vent, stick, landY);
        }

        protected static Valve ValveOf(SteamVent vent) => System.Array.Find(Object.FindObjectsByType<Valve>(), v => v.vent == vent);

        /// <summary>Shuts these vents and gives the boiler a moment to share the steam out again.</summary>
        protected static IEnumerator Shut(params Vector3[] vents)
        {
            foreach (var v in vents) Near<SteamVent>(v).open = false;
            yield return Wait(0.05f);
        }

        /// <summary>A setting of a yard as one number: the square of each cart.</summary>
        static int Code(CartYard y, int[] carts)
        {
            int k = 0;
            for (int i = carts.Length - 1; i >= 0; i--) k = k * y.width * y.depth + carts[i];
            return k;
        }

        /// <summary>
        /// The pushes (cart, x step, z step) open in a setting, each with the setting it leads to, by the rules of
        /// the yard: a cart rolls one square onto free rail, and only if no cart stands on the square behind it,
        /// where the hero has to be.
        /// </summary>
        static IEnumerable<KeyValuePair<Vector3Int, int[]>> Pushes(CartYard y, int[] s)
        {
            bool Cart(int x, int z) => x >= 0 && z >= 0 && x < y.width && z < y.depth && System.Array.IndexOf(s, z * y.width + x) >= 0;
            for (int i = 0; i < s.Length; i++)
                foreach (var d in new[] { new Vector2Int(1, 0), new Vector2Int(-1, 0), new Vector2Int(0, 1), new Vector2Int(0, -1) })
                {
                    int x = s[i] % y.width, z = s[i] / y.width, tx = x + d.x, tz = z + d.y;
                    if (tx < 0 || tz < 0 || tx >= y.width || tz >= y.depth || !y.rail[tz * y.width + tx]) continue;
                    if (Cart(tx, tz) || Cart(x - d.x, z - d.y)) continue;
                    var next = (int[])s.Clone();
                    next[i] = tz * y.width + tx;
                    yield return new KeyValuePair<Vector3Int, int[]>(new Vector3Int(i, d.x, d.y), next);
                }
        }

        /// <summary>The fewest pushes (cart, x step, z step) that park every cart; null when there is no way.</summary>
        protected static List<Vector3Int> ShuntSolution(CartYard y)
        {
            var from = new Dictionary<int, KeyValuePair<int, Vector3Int>>();
            var todo = new Queue<int[]>();
            var start = (int[])y.cartCell.Clone();
            int goal = Code(y, y.homeCell);
            from[Code(y, start)] = new KeyValuePair<int, Vector3Int>(-1, default);
            todo.Enqueue(start);
            while (todo.Count > 0)
            {
                int[] s = todo.Dequeue();
                int code = Code(y, s);
                if (code == goal)
                {
                    var pushes = new List<Vector3Int>();
                    for (; from[code].Key >= 0; code = from[code].Key) pushes.Add(from[code].Value);
                    pushes.Reverse();
                    return pushes;
                }
                foreach (var push in Pushes(y, s))
                {
                    if (from.ContainsKey(Code(y, push.Value))) continue;
                    from[Code(y, push.Value)] = new KeyValuePair<int, Vector3Int>(code, push.Key);
                    todo.Enqueue(push.Value);
                }
            }
            return null;
        }

        /// <summary>
        /// Of the settings of a yard that pushing can bring about, the share with no way left to park every cart:
        /// from those only the wheel helps.
        /// </summary>
        protected static float DeadEnds(CartYard y)
        {
            // Every setting there is, and for each the settings one push leads to it from
            var cameFrom = new Dictionary<int, List<int>>();
            var todo = new Queue<int[]>();
            var start = (int[])y.cartCell.Clone();
            cameFrom[Code(y, start)] = new List<int>();
            todo.Enqueue(start);
            while (todo.Count > 0)
            {
                int[] s = todo.Dequeue();
                foreach (var push in Pushes(y, s))
                {
                    if (!cameFrom.TryGetValue(Code(y, push.Value), out var before))
                    {
                        cameFrom[Code(y, push.Value)] = before = new List<int>();
                        todo.Enqueue(push.Value);
                    }
                    before.Add(Code(y, s));
                }
            }
            // Back from the parked yard: whatever that reaches still has a way
            var alive = new HashSet<int> { Code(y, y.homeCell) };
            var back = new Queue<int>(alive);
            while (back.Count > 0)
                foreach (int before in cameFrom[back.Dequeue()])
                    if (alive.Add(before)) back.Enqueue(before);
            return 1f - alive.Count / (float)cameFrom.Count;
        }

        /// <summary>Walks into a cart from behind until it starts to roll, or for a second if it will not, then waits for it to stop.</summary>
        protected IEnumerator Push(GameManager gm, CartYard yard, int cart, int dx, int dz)
        {
            int at = yard.cartCell[cart];
            gm.player.Teleport(yard.CellPosition(at) - new Vector3(dx, 0f, dz) * 1.2f + Vector3.up * 0.1f, Quaternion.identity);
            frame.move = new Vector2(dx, dz);
            for (int i = 0; i < 60 && yard.cartCell[cart] == at; i++) yield return null;
            frame.move = Vector2.zero;
            Vector3 stop = yard.CellPosition(yard.cartCell[cart]);
            for (int i = 0; i < 300 && yard.carts[cart].position != stop; i++) yield return null;
            yield return null;
        }

        /// <summary>Spins beside a bell, on its side towards the middle of the lock, and waits for the spin to end.</summary>
        protected IEnumerator Ring(GameManager gm, BellLock bells, int index)
        {
            for (int i = 0; i < 600 && gm.player.Spinning; i++) yield return null;
            Vector3 middle = Vector3.zero, bell = bells.bells[index].position;
            foreach (var b in bells.bells) middle += b.position / bells.bells.Length;
            gm.player.Teleport(bell + (middle - bell).normalized * 0.9f + Vector3.up * 0.1f, Quaternion.identity);
            yield return null;
            frame.spinDown = true; // held until the cooldown of the spin before lets it start
            for (int i = 0; i < 600 && !gm.player.Spinning; i++) yield return null;
            frame.spinDown = false;
            for (int i = 0; i < 600 && gm.player.Spinning; i++) yield return null;
        }

        /// <summary>
        /// The bells of a lock with a board: rung round the ring in the order of their colours, which a player might
        /// try first, and then in the right order. Checks what the board shows after each round and what opens.
        /// </summary>
        protected IEnumerator LampBells()
        {
            foreach (var bug in Object.FindObjectsByType<RustBug>()) bug.gameObject.SetActive(false);
            foreach (var arm in Object.FindObjectsByType<Sweeper>()) arm.gameObject.SetActive(false);
            var bells = Object.FindAnyObjectByType<BellLock>();
            int n = bells.bells.Length;
            var gm = Started(bells.bells[0].position + new Vector3(0f, 0.1f, -1.2f));
            yield return null;
            foreach (var bell in bells.bells) Assert.IsNull(bell.Find("Dot"), "no bell shows its turn");
            Assert.AreEqual((2 * n - 3) * n, bells.boardTiles.Length, "the board keeps every round a player who reads it needs");

            // The colours go round the ring, and so does this round
            var round = new List<int>();
            for (int i = 0; i < n; i++) round.Add(i);
            round.Sort((a, b) => string.CompareOrdinal(bells.bellTile[a].name, bells.bellTile[b].name));
            int right = BellLock.InTurn(round);
            Assert.Less(right, n, "the colours do not give the order away");
            if (n > 3)
                for (int from = 0; from < n; from++)
                    foreach (int way in new[] { 1, n - 1 })
                    {
                        bool walk = true;
                        for (int k = 0; k < n; k++) walk &= round[(from + k * way) % n] == k;
                        Assert.IsFalse(walk, "nor does a walk round the ring, from any bell, either way");
                    }

            yield return Ring(gm, bells, round[0]);
            yield return Ring(gm, bells, round[0]);
            Assert.AreEqual(1, bells.Progress, "a bell rung twice in a round takes one turn");
            for (int k = 1; k < n; k++) yield return Ring(gm, bells, round[k]);
            Assert.AreEqual(1, bells.Rounds);
            Assert.AreEqual(right, bells.Lit, "a lamp for each bell rung in its turn");
            Assert.IsFalse(bells.Solved);
            Assert.IsFalse(bells.opens[0].solid);
            Assert.AreEqual(0, bells.Progress, "the bells are quiet again for the next round");
            StringAssert.StartsWith(right == 0 ? "None of the " + n : right + " of the " + n, bells.Tells, "the round's count is said in words");
            yield return null;
            Assert.AreEqual(bells.Tells, gm.hud.tip.text, "and those words are on screen, over the rule and the hint of the spot");
            for (int k = 0; k < n; k++)
            {
                Assert.AreSame(bells.bellTile[round[k]], bells.boardTiles[k].sharedMaterial, "the row shows the bells in the order rung");
                Assert.AreSame(k < right ? bells.boardLit : bells.boardOff, bells.boardLamps[k].sharedMaterial, "the lamps count from one end: they do not say which bells");
                Assert.AreSame(bells.offMat, bells.lamps[k].sharedMaterial);
            }

            for (int i = 0; i < n; i++) yield return Ring(gm, bells, i);
            Assert.IsTrue(bells.Solved);
            Assert.AreEqual(2, bells.Rounds);
            for (int k = 0; k < n; k++) Assert.AreSame(bells.boardLit, bells.boardLamps[n + k].sharedMaterial, "the second row has every lamp lit");
            foreach (var b in bells.opens) Assert.IsTrue(b.solid, "the bridge is there");
        }

        protected float takeoff, reach; // along the run of the last long jump: where the ground ended, and where the feet were last at floor height

        /// <summary>
        /// Runs from <paramref name="from"/> off the ground along <paramref name="dir"/> and flies as far as a hero can: the jump
        /// <paramref name="late"/> frames after the ground ends, the spin's lift on the way down from the top, and
        /// the hover on the way down from that. Three short falls from near rest last longer than one long one, and
        /// these frames are the best of every pair there is: about 12 m of flight, where a hover from the top with
        /// a spin after it gives 10 to 11. Ends on the ground again, or deeper under the floor than any jump climbs back from.
        /// </summary>
        protected IEnumerator LongJump(GameManager gm, Vector3 from, Vector3 dir, int late)
        {
            const int liftFrame = 45, hoverFrame = 72; // counted from the jump
            frame = default;
            gm.player.Teleport(from, Quaternion.identity);
            gm.cam.yaw = Mathf.Atan2(dir.x, dir.z) * Mathf.Rad2Deg; // the camera looks along the run, so it has nothing to turn towards
            gm.cam.SnapTo();
            for (int i = 0; i < 120 && !gm.player.Grounded; i++) yield return null;
            float floor = gm.player.transform.position.y;
            frame.move = Vector2.up;
            for (int i = 0; i < 600 && gm.player.Grounded; i++) yield return null;
            takeoff = reach = Vector3.Dot(gm.player.transform.position, dir);
            for (int i = 0; i < late; i++) yield return null;
            frame.jumpDown = frame.jumpHeld = true;
            yield return null;
            Assert.Greater(gm.player.Velocity.y, 0f, "a jump " + late + " frames after the edge still counts");
            bool lifted = false, hovered = false;
            for (int i = 0; i < 600; i++)
            {
                Vector3 p = gm.player.transform.position;
                if (p.y >= floor - 0.02f) reach = Vector3.Dot(p, dir);
                if (i > 2 && (gm.player.Grounded || p.y < floor - 3.2f)) break;
                if (i == liftFrame) lifted = gm.player.Velocity.y > 0f;
                if (i == hoverFrame) hovered = gm.player.Hovering;
                frame.spinDown = i == liftFrame - 1;
                frame.jumpDown = i == hoverFrame - 1;
                yield return null;
            }
            Assert.IsTrue(lifted, "the spin lifted the hero");
            Assert.IsTrue(hovered, "and the hover came after it");
            frame = default;
        }

        /// <summary>Where along <paramref name="dir"/> the ground begins again after the first gap ahead of <paramref name="from"/>.</summary>
        protected static float GroundAgain(Vector3 from, Vector3 dir)
        {
            bool gap = false;
            for (float d = 0f; d < 30f; d += 0.05f)
            {
                bool ground = Physics.Raycast(from + dir * d + Vector3.up, Vector3.down, 1.3f, ~0, QueryTriggerInteraction.Ignore);
                if (!ground) gap = true;
                else if (gap) return Vector3.Dot(from + dir * d, dir);
            }
            return float.PositiveInfinity;
        }

        /// <summary>
        /// For each plate, the quarter turns still to make so that every outlet has steam at once and no cracked
        /// pipe does, with the fewest spins in all; null when no turning of the plates does it. A rusted plate is
        /// left as it lies, and a spin on a plate turns its twin as well, so a pair costs one spin for both.
        /// </summary>
        protected static int[] Solution(PipeGrid g)
        {
            int n = g.shape.Length, fewest = int.MaxValue;
            var free = new List<int>(); // one plate for each thing that can be turned: a single plate, or the first of a pair
            for (int i = 0; i < n; i++)
                if (!g.Locked(i) && (g.Partner(i) < 0 || g.Partner(i) > i)) free.Add(i);
            int[] best = null, add = new int[n], masks = new int[n];
            for (int code = 0; code < 1 << (2 * free.Count); code++)
            {
                int spins = 0;
                System.Array.Clear(add, 0, n);
                for (int k = 0; k < free.Count; k++)
                {
                    int turns = (code >> (2 * k)) & 3, cell = free[k];
                    spins += turns;
                    add[cell] = turns;
                    if (g.Partner(cell) >= 0) add[g.Partner(cell)] = turns;
                }
                if (spins >= fewest) continue;
                for (int i = 0; i < n; i++) masks[i] = PipeMath.Turn(g.shape[i], g.turns[i] + add[i]);
                bool[] live = PipeMath.Flow(g.width, g.depth, masks, g.sourceCell, g.sourceSide);
                bool all = true;
                foreach (var o in g.outlets) all &= (live[o.cell] && (masks[o.cell] & o.side) != 0) != o.drain;
                if (!all) continue;
                fewest = spins;
                best = (int[])add.Clone();
            }
            if (best == null) return null;
            foreach (int cell in free) // the spins to make: on one plate of each pair only
                if (g.Partner(cell) >= 0) best[g.Partner(cell)] = 0;
            return best;
        }

        /// <summary>
        /// How often a player who never plans is done within twice the <paramref name="best"/> answer. From
        /// <paramref name="start"/> they make the move that shows the most progress, at random among equals, and any
        /// move at all when none shows more. A setting of the puzzle is a number, and <paramref name="step"/> gives
        /// the setting after one of its <paramref name="moves"/>. The tries are the same on every run of the tests.
        /// </summary>
        protected static float Fiddled(int start, int moves, System.Func<int, int, int> step, int[] progress, bool[] done, int best, int tries = 300)
        {
            var chance = new System.Random(1);
            var top = new List<int>();
            int won = 0;
            for (int t = 0; t < tries; t++)
            {
                int s = start;
                for (int made = 0; made < 2 * best && !done[s]; made++)
                {
                    int most = int.MinValue;
                    for (int m = 0; m < moves; m++)
                    {
                        int next = step(s, m);
                        if (progress[next] > most)
                        {
                            most = progress[next];
                            top.Clear();
                        }
                        if (progress[next] == most) top.Add(next);
                    }
                    s = most > progress[s] ? top[chance.Next(top.Count)] : step(s, chance.Next(moves));
                }
                if (done[s]) won++;
            }
            return won / (float)tries;
        }

        /// <summary>The longest jump there is, from each run-up, ends under the floor well short of the far side.</summary>
        protected IEnumerator TooWideToJump((Vector3 from, Vector3 dir, string name)[] runs)
        {
            foreach (var run in runs)
            {
                var gm = Started(run.from);
                float far = GroundAgain(run.from, run.dir);
                foreach (int late in new[] { 0, 5 })
                {
                    yield return LongJump(gm, run.from, run.dir, late);
                    Assert.IsFalse(gm.player.Grounded, "fell into the gap of " + run.name + ", past any rock to stand on");
                    Assert.Less(reach, far - 0.5f, "under the floor well before the far side of " + run.name + ", jumping " + late + " frames late");
                }
            }
        }

        /// <summary>Wakes each bridge and walks it from the island before it to the island after it.</summary>
        protected IEnumerator CarryTheHero(List<PhaseBlock[]> bridges)
        {
            foreach (var slabs in bridges)
            {
                foreach (var slab in slabs) slab.Set(true);
                Physics.SyncTransforms();
                Bounds near = slabs[0].GetComponent<Collider>().bounds;
                Vector3 first = slabs[0].transform.position, last = slabs[slabs.Length - 1].transform.position;
                Vector3 dir = (last - first).normalized;
                float half = Mathf.Abs(Vector3.Dot(near.extents, dir));
                // From the island a step before the first slab to the island a step past the last
                Vector3 from = first - dir * (half + 0.6f), to = last + dir * (half + 1f);
                var gm = Started(new Vector3(from.x, near.max.y + 0.1f, from.z));
                gm.cam.yaw = Mathf.Atan2(dir.x, dir.z) * Mathf.Rad2Deg;
                gm.cam.SnapTo();
                for (int i = 0; i < 120 && !gm.player.Grounded; i++) yield return null;
                frame.move = Vector2.up;
                float lowest = gm.player.transform.position.y;
                for (int i = 0; i < 900 && Vector3.Dot(gm.player.transform.position - to, dir) < 0f; i++)
                {
                    yield return null;
                    lowest = Mathf.Min(lowest, gm.player.transform.position.y);
                }
                frame = default;
                Assert.GreaterOrEqual(Vector3.Dot(gm.player.transform.position - to, dir), 0f, "walked the whole bridge that starts at " + first);
                Assert.IsTrue(gm.player.Grounded, "and stands on the island past it");
                Assert.Greater(lowest, near.max.y - 0.2f, "with no step down on the way");
            }
        }
    }
}
