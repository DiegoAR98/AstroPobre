using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace TinkerTrek.Tests
{
    /// <summary>Level 3: rusted plates, twin plates and a leak in the pipe yards, a boiler with four vents, and a yard of four carts.</summary>
    public class Level3Tests : SteamLevelTests
    {
        protected override string Scene => "Level03";

        const float High = 15.4f;
        static readonly Vector3 RustYard = new Vector3(-2.2f, 0f, 24.8f), TwinYard = new Vector3(25.8f, 0f, 52.6f);
        static readonly Vector3 LeakYard = new Vector3(-8.2f, High, 90.8f), GreatYard = new Vector3(21.2f, High, 150.7f);
        static readonly Vector3 TwinVent = new Vector3(28f, 0f, 60.6f), LastVent = new Vector3(31f, High, 157.3f);
        static readonly Vector3 VentA = new Vector3(22.6f, 5f, 93f), VentB = new Vector3(27f, 5f, 98f), VentC = new Vector3(33.8f, 5f, 95f), VentD = new Vector3(29f, 5f, 89.6f);
        const float LowLedge = 8.4f, HighLedge = 11.4f;

        static Vector3 Plate(PipeGrid g, int cell) => g.transform.position + new Vector3(cell % g.width, 0f, cell / g.width) * g.pitch + Vector3.up * 0.1f;

        static void Solve(PipeGrid g)
        {
            int[] turns = Solution(g);
            Assert.IsNotNull(turns, "the yard at " + g.transform.position + " can be solved");
            for (int cell = 0; cell < turns.Length; cell++)
                for (int n = 0; n < turns[cell]; n++) g.Turn(cell);
        }

        [UnityTest]
        public IEnumerator Level3_IsTheThirdOfFour_WithEightCells()
        {
            var gm = GameManager.Instance;
            Assert.AreEqual(3, gm.level);
            Assert.AreEqual(4, gm.levelCount);
            Assert.AreEqual("Frostpipe Heights", gm.levelName);
            int gears = 0, cells = 0;
            foreach (var p in Object.FindObjectsByType<Pickup>(FindObjectsInactive.Include))
                if (p.isCell) cells++; else gears++;
            Assert.AreEqual(8, cells);
            Assert.AreEqual(gm.cellsNeeded, cells);
            Assert.AreEqual(gm.GearsTotal, gears);
            Assert.IsFalse(gm.Started, "a level chosen on the title waits behind its own title");
            yield return null;
        }

        [UnityTest]
        public IEnumerator Title_Right_GoesOnToTheFourthLevel()
        {
            frame.menu = Vector2.right;
            for (int i = 0; i < 600 && (GameManager.Instance == null || GameManager.Instance.level != 4); i++) yield return null;
            Assert.AreEqual(4, GameManager.Instance.level);
        }

        [UnityTest]
        public IEnumerator Beacon_NeedsAllEightCells_ThenWins()
        {
            var beacon = Object.FindAnyObjectByType<Beacon>();
            Vector3 atBeacon = beacon.transform.position + new Vector3(0f, 0.1f, -1.8f);
            var gm = Started(atBeacon);
            yield return Wait(0.5f);
            Assert.IsFalse(gm.Won, "no win without the cells");

            foreach (var p in Object.FindObjectsByType<Pickup>())
            {
                if (!p.isCell) continue;
                gm.player.Teleport(p.transform.position + Vector3.down * 0.4f, Quaternion.identity);
                yield return Wait(0.15f);
            }
            Assert.AreEqual(gm.cellsNeeded, gm.Cells);

            gm.player.Teleport(atBeacon, Quaternion.identity);
            yield return Wait(0.5f);
            Assert.IsTrue(gm.Won);
        }

        // ---- The pipe yards ----

        [UnityTest]
        public IEnumerator Yards_StartDry_AndTakeManyTurnsToSolve()
        {
            yield return null;
            var grids = Object.FindObjectsByType<PipeGrid>();
            Assert.AreEqual(4, grids.Length);
            foreach (var g in grids)
            {
                foreach (var o in g.outlets)
                {
                    Assert.IsFalse(o.Live, "no outlet has steam at the start");
                    if (o.vent != null) Assert.IsFalse(o.vent.open, "so its vent is dry");
                    foreach (var b in o.opens) Assert.IsFalse(b.solid, "and its bridge is not there");
                }
                int[] turns = Solution(g);
                Assert.IsNotNull(turns, "the yard at " + g.transform.position + " can be solved");
                int spins = 0;
                foreach (int t in turns) spins += t;
                Assert.GreaterOrEqual(spins, 7, "and not in a few turns: the yard at " + g.transform.position);
            }
        }

        [UnityTest]
        public IEnumerator EveryYard_Solved_FeedsItsOutlets_AndKeepsItsLeakDry()
        {
            yield return null;
            foreach (var g in Object.FindObjectsByType<PipeGrid>())
            {
                Solve(g);
                yield return null;
                foreach (var o in g.outlets)
                {
                    Assert.AreEqual(!o.drain, o.Live, "outlet of plate " + o.cell + " in the yard at " + g.transform.position);
                    if (o.vent != null) Assert.IsTrue(o.vent.open);
                    foreach (var b in o.opens) Assert.IsTrue(b.solid, "the bridge is there");
                }
            }
        }

        [UnityTest]
        public IEnumerator RustedPlate_DoesNotTurn_UnderASpin()
        {
            var grid = Near<PipeGrid>(RustYard);
            var gm = Started(Plate(grid, 2));
            Assert.IsTrue(grid.Locked(2));
            int before = grid.turns[2];
            yield return null;
            yield return Spin(gm);
            Assert.AreEqual(before, grid.turns[2], "a rusted plate stays as it lies");

            before = grid.turns[0];
            gm.player.Teleport(Plate(grid, 0), Quaternion.identity);
            yield return null;
            yield return Spin(gm);
            Assert.AreEqual((before + 1) & 3, grid.turns[0], "a free plate still turns");
        }

        [UnityTest]
        public IEnumerator Twins_TurnTogether()
        {
            var grid = Near<PipeGrid>(TwinYard);
            Assert.AreEqual(4, grid.Partner(0));
            Assert.AreEqual(0, grid.Partner(4));
            var gm = Started(Plate(grid, 0));
            int a = grid.turns[0], b = grid.turns[4], other = grid.turns[2];
            yield return null;
            yield return Spin(gm);
            Assert.AreEqual((a + 1) & 3, grid.turns[0]);
            Assert.AreEqual((b + 1) & 3, grid.turns[4], "the twin turned with it");
            Assert.AreEqual(other, grid.turns[2], "and no other plate did");
        }

        [UnityTest]
        public IEnumerator Leak_TakesThePressureFromTheBridge()
        {
            yield return null;
            var grid = Near<PipeGrid>(LeakYard);
            Solve(grid);
            yield return null;
            var bridge = System.Array.Find(grid.outlets, o => !o.drain);
            var drain = System.Array.Find(grid.outlets, o => o.drain);
            Assert.IsTrue(bridge.Live);

            grid.Turn(drain.cell); // the plate by the crack now opens towards it, and still feeds the bridge's side
            yield return null;
            Assert.IsTrue(drain.Live, "steam reaches the cracked pipe");
            Assert.IsFalse(bridge.Live, "so the bridge has no pressure");
            foreach (var b in bridge.opens) Assert.IsFalse(b.solid);

            for (int i = 0; i < 3; i++) grid.Turn(drain.cell);
            yield return null;
            Assert.IsFalse(drain.Live);
            Assert.IsTrue(bridge.Live, "turned back, the bridge wakes again");
        }

        [UnityTest]
        public IEnumerator TwinYard_Solved_BlowsTheVentToTheLedge()
        {
            var gm = Started(TwinVent + Vector3.up * 0.1f);
            yield return Wait(4f);
            Assert.Less(gm.player.transform.position.y, 1f, "a dry vent throws nobody");
            Solve(Near<PipeGrid>(TwinYard));
            yield return Ride(gm, TwinVent, Vector2.up, 5f);
        }

        [UnityTest]
        public IEnumerator GreatYard_Solved_BlowsTheVentToTheLastLedge()
        {
            var gm = Started(LastVent + Vector3.up * 0.1f);
            Solve(Near<PipeGrid>(GreatYard));
            yield return Ride(gm, LastVent, Vector2.up, High + 5f);
        }

        [UnityTest]
        public IEnumerator GreatYard_BridgeLeavesFromTheLedge_WhichOnlyTheVentReaches()
        {
            var grid = Near<PipeGrid>(GreatYard);
            var bridge = System.Array.Find(grid.outlets, o => o.opens.Length > 0);
            foreach (var slab in bridge.opens)
                Assert.AreEqual(High + 5f, slab.transform.position.y, 0.3f, "the bridge lies at the height of the ledge");

            // The best there is from the ground at the foot of the ledge: a jump with the spin's pop
            var gm = Started(new Vector3(31f, High + 0.2f, 159.4f));
            yield return Wait(0.3f);
            frame.move = Vector2.up;
            frame.jumpDown = frame.jumpHeld = true;
            yield return null;
            frame.jumpDown = false;
            float top = 0f;
            for (int i = 0; i < 240; i++)
            {
                frame.spinDown = i == 20;
                yield return null;
                top = Mathf.Max(top, gm.player.transform.position.y);
            }
            frame = default;
            Assert.Less(top, High + 3.5f, "a jump comes nowhere near the ledge at " + (High + 5f) + ": the vent has to blow while the bridge is awake");
        }

        /// <summary>
        /// The marks of an exam yard. Every setting of the plates is a number: each plate that turns (a pair of twins
        /// counts once) stands one of the ways round it can lie, counted in quarter turns from the start.
        /// </summary>
        [UnityTest]
        public IEnumerator GreatYard_HasFewAnswers_NoIdlePlate_AndIsNotSolvedByFiddling()
        {
            yield return null;
            var g = Near<PipeGrid>(GreatYard);
            int Ways(int shape) => shape == 15 ? 1 : PipeMath.Turn(shape, 2) == shape ? 2 : 4; // a cross looks the same every way, a straight pipe two ways
            var free = new List<int>();
            var ways = new List<int>();
            for (int i = 0; i < g.shape.Length; i++)
            {
                if (g.Locked(i) || (g.Partner(i) >= 0 && g.Partner(i) < i)) continue;
                int w = Mathf.Max(Ways(g.shape[i]), g.Partner(i) >= 0 ? Ways(g.shape[g.Partner(i)]) : 1);
                if (w == 1) continue;
                free.Add(i);
                ways.Add(w);
            }
            var stride = new int[free.Count];
            int settings = 1;
            for (int k = 0; k < free.Count; k++)
            {
                stride[k] = settings;
                settings *= ways[k];
            }
            int Spin(int s, int k)
            {
                int now = s / stride[k] % ways[k];
                return s + ((now + 1) % ways[k] - now) * stride[k];
            }

            var progress = new int[settings];
            var done = new bool[settings];
            var full = new bool[settings];
            var masks = new int[g.shape.Length];
            int answers = 0;
            for (int s = 0; s < settings; s++)
            {
                for (int i = 0; i < masks.Length; i++) masks[i] = PipeMath.Turn(g.shape[i], g.turns[i]);
                for (int k = 0; k < free.Count; k++)
                {
                    int add = s / stride[k] % ways[k], cell = free[k];
                    masks[cell] = PipeMath.Turn(g.shape[cell], g.turns[cell] + add);
                    if (g.Partner(cell) >= 0) masks[g.Partner(cell)] = PipeMath.Turn(g.shape[g.Partner(cell)], g.turns[g.Partner(cell)] + add);
                }
                bool[] live = PipeMath.Flow(g.width, g.depth, masks, g.sourceCell, g.sourceSide);
                int fed = 0, wanted = 0, steam = 0;
                bool leak = false;
                foreach (var o in g.outlets)
                {
                    bool reached = live[o.cell] && (masks[o.cell] & o.side) != 0;
                    if (o.drain) leak |= reached;
                    else
                    {
                        wanted++;
                        if (reached) fed++;
                    }
                }
                foreach (bool l in live)
                    if (l) steam++;
                // What the player sees: outlets with pressure first, then how far the steam has spread; a leak takes the pressure from all
                progress[s] = (leak ? 0 : fed) * 100 + steam - (leak ? 50 : 0);
                done[s] = fed == wanted && !leak;
                full[s] = steam == masks.Length;
                if (done[s]) answers++;
            }
            Assert.That(answers, Is.InRange(1, 4), "settings that feed the vent and the bridge at once and keep the leak dry");

            // The nearest answer, spin by spin
            var spins = new int[settings];
            for (int s = 1; s < settings; s++) spins[s] = -1;
            var todo = new Queue<int>();
            todo.Enqueue(0);
            int nearest = -1;
            while (todo.Count > 0 && nearest < 0)
            {
                int s = todo.Dequeue();
                if (done[s]) nearest = s;
                for (int k = 0; k < free.Count; k++)
                {
                    int next = Spin(s, k);
                    if (spins[next] >= 0) continue;
                    spins[next] = spins[s] + 1;
                    todo.Enqueue(next);
                }
            }
            Assert.IsTrue(full[nearest], "in the answer every plate carries steam: none is there for nothing");
            float fiddled = Fiddled(0, free.Count, Spin, progress, done, spins[nearest]);
            Assert.Less(fiddled, 0.15f, "a player who spins whatever shows most progress is done within " + 2 * spins[nearest] + " spins this often");
        }

        // ---- The boiler room ----

        /// <summary>The highest the feet get in <paramref name="seconds"/> on a vent, steering with <paramref name="stick"/> once in the air.</summary>
        IEnumerator Highest(GameManager gm, Vector3 vent, Vector2 stick, float seconds, System.Action<float> result)
        {
            gm.player.Teleport(vent + Vector3.up * 0.1f, Quaternion.identity);
            float top = vent.y;
            for (float t = 0f; t < seconds; t += 1f / 60f)
            {
                Vector3 p = gm.player.transform.position;
                frame.move = p.y > vent.y + 1f ? stick : Vector2.zero;
                // Back onto the vent after each throw, wherever the stick carried the hero
                if (gm.player.Grounded && new Vector2(p.x - vent.x, p.z - vent.z).magnitude > 0.5f) gm.player.Teleport(vent + Vector3.up * 0.1f, Quaternion.identity);
                top = Mathf.Max(top, p.y);
                yield return null;
            }
            frame.move = Vector2.zero;
            result(top);
        }

        [UnityTest]
        public IEnumerator Boiler_FourVents_BlowHarderTheFewerAreOpen()
        {
            Started(VentD + new Vector3(0f, 0.1f, -2f));
            var a = Near<SteamVent>(VentA);
            yield return Wait(0.1f);
            Assert.AreEqual(2.2f, a.height, 0.01f, "all four open");
            yield return Shut(VentD);
            Assert.AreEqual(4.8f, a.height, 0.01f, "three open");
            yield return Shut(VentC);
            Assert.AreEqual(8f, a.height, 0.01f, "two open");
            yield return Shut(VentB);
            Assert.AreEqual(12f, a.height, 0.01f, "alone");
        }

        [UnityTest]
        public IEnumerator LowLedge_IsOutOfReach_WhileAllFourVentsBlow()
        {
            var gm = Started(VentB + Vector3.up * 0.1f);
            float top = 0f;
            yield return Highest(gm, VentB, Vector2.up, 6f, t => top = t);
            Assert.Less(top, LowLedge, "the north vent does not lift to the low ledge");
        }

        [UnityTest]
        public IEnumerator LowLedge_IsReached_FromTheNorthVent_OnceOneVentIsShut()
        {
            var gm = Started(VentB + Vector3.up * 0.1f);
            yield return Shut(VentA);
            yield return Ride(gm, VentB, Vector2.up, LowLedge);
        }

        [UnityTest]
        public IEnumerator HighLedge_IsOutOfReach_WhileThreeVentsBlow()
        {
            var gm = Started(VentC + Vector3.up * 0.1f);
            yield return Shut(VentA);
            float top = 0f;
            yield return Highest(gm, VentC, Vector2.right, 6f, t => top = t);
            Assert.Less(top, HighLedge, "the east vent does not lift to the high ledge");
        }

        [UnityTest]
        public IEnumerator HighLedge_IsReached_FromTheEastVent_OnceTwoVentsAreShut()
        {
            var gm = Started(VentC + Vector3.up * 0.1f);
            yield return Shut(VentA, VentB);
            yield return Ride(gm, VentC, Vector2.right, HighLedge);
        }

        [UnityTest]
        public IEnumerator WayOut_IsOutOfReach_WhileTwoVentsBlow()
        {
            var gm = Started(VentA + Vector3.up * 0.1f);
            yield return Shut(VentC, VentD);
            float top = 0f;
            yield return Highest(gm, VentA, Vector2.left, 6f, t => top = t);
            Assert.Less(top, High, "the west vent does not lift to the way out");
        }

        [UnityTest]
        public IEnumerator WayOut_IsReached_FromTheWestVentAlone()
        {
            var gm = Started(VentA + Vector3.up * 0.1f);
            yield return Shut(VentB, VentC, VentD);
            yield return Ride(gm, VentA, Vector2.left, High);
        }

        [UnityTest]
        public IEnumerator BoilerCell_IsOutOfReach_WhileTwoVentsBlow()
        {
            var gm = Started(VentA + Vector3.up * 0.1f);
            yield return Shut(VentC, VentD);
            float top = 0f;
            yield return Highest(gm, VentA, Vector2.zero, 6f, t => top = t);
            Assert.Greater(top, VentA.y + 6f, "the west vent did throw the hero");
            Assert.AreEqual(0, gm.Cells, "but not near enough to the cell above it");
        }

        [UnityTest]
        public IEnumerator BoilerCell_IsTaken_FromTheWestVentAlone()
        {
            var gm = Started(VentA + Vector3.up * 0.1f);
            yield return Shut(VentB, VentC, VentD);
            for (int i = 0; i < 600 && gm.Cells == 0; i++) yield return null;
            Assert.AreEqual(1, gm.Cells);
        }

        [UnityTest]
        public IEnumerator Boiler_Lamps_ShowEveryStepOfThePressure()
        {
            Started(VentD + new Vector3(0f, 0.1f, -2f));
            var boiler = Object.FindAnyObjectByType<Boiler>();
            int a = System.Array.IndexOf(boiler.vents, Near<SteamVent>(VentA)), each = boiler.lamps.Length / boiler.vents.Length;
            int Lit()
            {
                int n = 0;
                for (int k = 0; k < each; k++)
                    if (boiler.lamps[a * each + k].sharedMaterial == boiler.lampOn) n++;
                return n;
            }
            yield return Wait(0.1f);
            Assert.AreEqual(1, Lit(), "all four open");
            yield return Shut(VentD);
            Assert.AreEqual(2, Lit(), "three open");
            yield return Shut(VentC);
            Assert.AreEqual(3, Lit(), "two open");
            yield return Shut(VentB);
            Assert.AreEqual(4, Lit(), "alone");
            yield return Shut(VentA);
            Assert.AreEqual(0, Lit(), "shut");
        }

        [UnityTest]
        public IEnumerator LedgeValves_ShutTheEastAndSouthVents_WithASpinBesideThem()
        {
            var gm = Started(new Vector3(27f, LowLedge + 0.1f, 103.2f));
            var c = Near<SteamVent>(VentC);
            var d = Near<SteamVent>(VentD);
            for (int i = 0; i < 120 && !gm.player.Grounded; i++) yield return null;
            yield return Spin(gm);
            Assert.IsFalse(c.open, "the wheel on the low ledge shuts the east vent");
            Assert.IsTrue(d.open);

            gm.player.Teleport(new Vector3(39f, HighLedge + 0.1f, 95f), Quaternion.identity);
            for (int i = 0; i < 120 && !gm.player.Grounded; i++) yield return null;
            yield return Wait(1f); // past the pause of the wheel before
            yield return Spin(gm);
            Assert.IsFalse(d.open, "the wheel on the high ledge shuts the south vent");
        }

        // ---- The long yard ----

        [UnityTest]
        public IEnumerator LongYard_TakesManyPushes_AndParkingEveryCartWakesTheBridge()
        {
            var yard = Object.FindAnyObjectByType<CartYard>();
            foreach (var bug in Object.FindObjectsByType<RustBug>()) bug.gameObject.SetActive(false);
            var gm = Started(yard.CellPosition(0) + new Vector3(0f, 0.1f, -3f));
            yield return null;
            Assert.AreEqual(4, yard.carts.Length);
            Assert.IsFalse(yard.Solved);

            var pushes = ShuntSolution(yard);
            Assert.IsNotNull(pushes, "the carts can be parked by pushing alone");
            Assert.That(pushes.Count, Is.InRange(16, 20), "in about eighteen pushes: enough to need a plan, and not a chore");
            Assert.Less(DeadEnds(yard), 0.05f, "and few of its settings are dead ends that only the wheel gets out of");
            foreach (var p in pushes)
            {
                int before = yard.cartCell[p.x];
                yield return Push(gm, yard, p.x, p.y, p.z);
                Assert.AreNotEqual(before, yard.cartCell[p.x], "cart " + p.x + " rolled when pushed by " + p.y + ", " + p.z);
            }
            Assert.IsTrue(yard.Solved);
            foreach (var b in yard.opens) Assert.IsTrue(b.solid, "the bridge is there");
        }

        // ---- The bells ----

        [UnityTest]
        public IEnumerator Bells_KeepTheirOrder_AndTheBoardCountsThoseRungInTheirTurn()
        {
            yield return LampBells();
        }

        // ---- The playtest log ----

        [UnityTest]
        public IEnumerator PuzzleLog_CountsTheTimeTheMovesAndTheResets_OfThePuzzleTheHeroIsAt()
        {
            var yard = Object.FindAnyObjectByType<CartYard>();
            foreach (var bug in Object.FindObjectsByType<RustBug>()) bug.gameObject.SetActive(false);
            var site = yard.GetComponent<PuzzleSite>();
            var gm = Started(yard.CellPosition(0) + new Vector3(0f, 0.1f, -3f));
            yield return Wait(1f);
            Assert.AreEqual("Long cart yard", site.title);
            Assert.Greater(site.Seconds, 0.5f, "the clock of a puzzle runs while the hero stands at it");
            Assert.AreEqual(0, site.Moves);

            var first = ShuntSolution(yard)[0];
            yield return Push(gm, yard, first.x, first.y, first.z);
            Assert.AreEqual(1, site.Moves, "a push is a move");
            Assert.AreEqual(0, site.Resets);

            Vector3 floor = yard.CellPosition(0);
            gm.player.Teleport(new Vector3(yard.reset.position.x - 0.95f, floor.y + 0.1f, yard.reset.position.z), Quaternion.identity);
            yield return Wait(0.3f);
            yield return Spin(gm);
            CollectionAssert.AreEqual(yard.startCell, yard.cartCell);
            Assert.AreEqual(1, site.Resets, "the wheel sets the yard back, and that is counted apart");
            Assert.AreEqual(1, site.Moves);
            foreach (var other in PuzzleSite.All)
                if (other != site) Assert.AreEqual(0, other.Moves + other.Resets, "nothing is counted at a puzzle the hero has not been to: " + other.title);

            // A solved puzzle is done with: its clock stops
            var rust = Near<PipeGrid>(RustYard);
            var rustSite = rust.GetComponent<PuzzleSite>();
            gm.player.Teleport(Plate(rust, 0), Quaternion.identity);
            yield return Wait(0.5f);
            Solve(rust);
            int spins = rustSite.Moves;
            Assert.GreaterOrEqual(spins, 7, "every turn of a plate is a move");
            yield return Wait(0.2f);
            Assert.IsTrue(rustSite.Solved);
            float seconds = rustSite.Seconds;
            yield return Wait(0.5f);
            Assert.AreEqual(seconds, rustSite.Seconds);
            Assert.IsFalse(rustSite.Hinted, "and no line for a stuck player came up in that time");

            // Turned out of place it is at work again: the clock runs on, and a turn there is a move once more
            int turned = -1;
            for (int cell = 0; cell < rust.shape.Length && rust.Solved; cell++)
                if (rust.shape[cell] != 0 && !rust.Locked(cell)) rust.Turn(turned = cell);
            Assert.IsFalse(rust.Solved, "one more turn of a plate undoes the yard");
            yield return Wait(0.5f);
            Assert.IsFalse(rustSite.Solved, "and its site is at work again");
            Assert.Greater(rustSite.Seconds, seconds, "with the clock running on");
            Assert.AreEqual(spins, rustSite.Moves, "the turn that undid it was made at a solved puzzle");
            rust.Turn(turned);
            Assert.AreEqual(spins + 1, rustSite.Moves, "the next one is a move");
        }

        [UnityTest]
        public IEnumerator PuzzleLog_OpensFromThePauseMenu_ListsEveryPuzzle_AndIsKeptForTheNextLevel()
        {
            var rust = Near<PipeGrid>(RustYard);
            var gm = Started(Plate(rust, 0));
            yield return Wait(1.2f);
            rust.Turn(0);
            rust.Turn(1);
            // A window narrower than the table of the log: the page is 1000 wide
            var scaler = gm.hud.log.GetComponentInParent<Canvas>().rootCanvas.GetComponent<UnityEngine.UI.CanvasScaler>();
            scaler.uiScaleMode = UnityEngine.UI.CanvasScaler.ScaleMode.ConstantPixelSize;
            scaler.scaleFactor = Screen.width / 1000f;
            yield return null;

            yield return OpenLog(gm);
            StringAssert.Contains("Level 3: Frostpipe Heights", gm.hud.logTitle.text);
            CollectionAssert.AreEqual(new[] { "Puzzle", "Rust yard", "Twin yard", "Boiler room", "Leaking yard", "Long cart yard", "Bells", "Great yard" },
                LogColumn(gm, 0), "every puzzle of the level, in the order the level has them");
            Assert.AreEqual("0:01", LogColumn(gm, 1)[1], "the time at the rust yard");
            Assert.AreEqual("2", LogColumn(gm, 2)[1], "and the plates turned there");
            Assert.AreEqual("0", LogColumn(gm, 2)[2], "nothing yet at the yard after it");
            string kept = PlayLog.Now();

            // The whole table is on the page, however narrow the window
            var page = (RectTransform)gm.hud.log.transform;
            Assert.Less(page.rect.width, Hud.LogWidth, "the page is narrower than the table was laid out for");
            var corners = new Vector3[4];
            foreach (var column in gm.hud.logColumns)
            {
                column.rectTransform.GetWorldCorners(corners);
                foreach (var corner in corners)
                    Assert.IsTrue(page.rect.Contains(page.InverseTransformPoint(corner)), "a column of the log reaches past the page, which is " + page.rect.width + " wide");
            }

            // Right turns to the log of the next level and left comes back; the button goes back to the menu
            yield return MenuSide(1);
            StringAssert.Contains("Level 4", gm.hud.logTitle.text);
            yield return MenuSide(-1);
            StringAssert.Contains("Level 3: Frostpipe Heights", gm.hud.logTitle.text);
            frame.jumpDown = true;
            yield return null;
            frame.jumpDown = false;
            yield return null;
            Assert.IsFalse(gm.hud.log.activeSelf);
            Assert.IsTrue(gm.Paused, "back at the pause menu");
            Assert.IsTrue(gm == GameManager.Instance, "and the button did not restart the level");

            // In the next level the log of this one reads as it stood when the game was paused
            Time.timeScale = 1f;
            yield return SceneManager.LoadSceneAsync("Level04");
            yield return null;
            gm = GameManager.Instance;
            Assert.AreEqual(4, gm.level);
            Assert.AreEqual(kept, PlayLog.Of(3));
            gm.Begin();
            yield return null;
            yield return OpenLog(gm);
            StringAssert.Contains("Level 4: Stormlight Spire", gm.hud.logTitle.text);
            yield return MenuSide(-1);
            StringAssert.Contains("Level 3: Frostpipe Heights", gm.hud.logTitle.text);
            Assert.AreEqual("Rust yard", LogColumn(gm, 0)[1]);
            Assert.AreEqual("2", LogColumn(gm, 2)[1]);

            // Start closes the page with the menu
            frame.pauseDown = true;
            yield return null;
            frame.pauseDown = false;
            yield return null;
            Assert.IsFalse(gm.Paused);
            Assert.IsFalse(gm.hud.log.activeSelf);
        }

        // ---- The ways on ----

        [UnityTest]
        public IEnumerator LockedBridges_AreTooWideToJump()
        {
            foreach (var bug in Object.FindObjectsByType<RustBug>()) bug.gameObject.SetActive(false);
            foreach (var arm in Object.FindObjectsByType<Sweeper>()) arm.gameObject.SetActive(false);
            yield return TooWideToJump(new[]
            {
                (from: new Vector3(0.7f, 0.1f, 31f), dir: Vector3.forward, name: "the rust yard's bridge"),
                (from: new Vector3(-6.7f, High + 0.1f, 97f), dir: Vector3.forward, name: "the leaking yard's bridge"),
                (from: new Vector3(-6f, High + 0.1f, 129f), dir: Vector3.forward, name: "the cart yard's bridge"),
                (from: new Vector3(-2.2f, High + 0.1f, 154f), dir: Vector3.right, name: "the bells' bridge"),
                (from: new Vector3(31.7f, High + 5.1f, 161.4f), dir: Vector3.forward, name: "the great yard's bridge"),
            });
        }

        [UnityTest]
        public IEnumerator LockedBridges_CarryTheHeroAcross_OnceAwake()
        {
            foreach (var bug in Object.FindObjectsByType<RustBug>()) bug.gameObject.SetActive(false);
            var bridges = new List<PhaseBlock[]>
            {
                Object.FindAnyObjectByType<BellLock>().opens,
                Object.FindAnyObjectByType<CartYard>().opens,
            };
            foreach (var grid in Object.FindObjectsByType<PipeGrid>())
                foreach (var outlet in grid.outlets)
                    if (outlet.opens.Length > 0) bridges.Add(outlet.opens);
            Assert.AreEqual(5, bridges.Count, "the bells', the cart yard's and three pipe yards'");
            yield return CarryTheHero(bridges);
        }

        [UnityTest]
        public IEnumerator FirstPlatforms_CarryARunToTheRustYard()
        {
            // The two platforms pass each other; a hero who waits for each to come close gets across
            var gm = Started(new Vector3(0f, 0.1f, 5.5f));
            var platforms = new List<MovingPlatform>(Object.FindObjectsByType<MovingPlatform>());
            platforms.Sort((a, b) => a.transform.position.z.CompareTo(b.transform.position.z));
            Assert.AreEqual(2, platforms.Count);
            foreach (var platform in platforms)
            {
                for (int i = 0; i < 900 && Mathf.Abs(platform.transform.position.x) > 0.4f; i++) yield return null;
                frame.move = Vector2.up;
                frame.jumpDown = frame.jumpHeld = true;
                yield return null;
                frame.jumpDown = false;
                bool hovered = false;
                for (int i = 0; i < 300 && !gm.player.Grounded; i++)
                {
                    // Steer to the platform as it moves, with the hover on the way down
                    Vector3 d = platform.transform.position - gm.player.transform.position;
                    frame.move = new Vector2(Mathf.Clamp(d.x, -1f, 1f), Mathf.Clamp(d.z, -1f, 1f));
                    gm.cam.yaw = 0f; // the camera turns to follow the hero; held north, the stick keeps pointing along the world's axes
                    gm.cam.SnapTo();
                    frame.jumpDown = !hovered && gm.player.Velocity.y < 0f;
                    hovered |= frame.jumpDown;
                    yield return null;
                }
                frame = default;
                Assert.Greater(gm.player.transform.position.y, -0.5f, "landed on the platform at z " + platform.transform.position.z);
                yield return Wait(0.2f);
            }
            for (int i = 0; i < 900 && Mathf.Abs(gm.player.transform.position.x) > 1.2f; i++) yield return null;
            frame.move = Vector2.up;
            frame.jumpDown = frame.jumpHeld = true;
            yield return null;
            frame.jumpDown = false;
            for (int i = 0; i < 300 && (!gm.player.Grounded || gm.player.transform.position.z < 19.6f); i++) yield return null;
            frame = default;
            Assert.Greater(gm.player.transform.position.z, 19.5f, "and stands on the rust yard's island");
            Assert.Greater(gm.player.transform.position.y, -0.5f);
        }
    }
}
