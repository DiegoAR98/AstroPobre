using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace TinkerTrek.Tests
{
    /// <summary>Level 2 and its own pieces: belts, vents, burners, slag, the steam and cart puzzles, and moving between the levels.</summary>
    public class Level2Tests : SteamLevelTests
    {
        protected override string Scene => "Level02";

        static readonly Vector3 FirstVent = new Vector3(25f, 0f, 29.8f), LedgeVent = new Vector3(3.7f, 16f, 145.3f);
        static readonly Vector3 VentA = new Vector3(-4.2f, 3f, 98.6f), VentB = new Vector3(1.8f, 3f, 98.4f), VentC = new Vector3(-1f, 3f, 102.6f);
        static readonly Vector3 StepVent = new Vector3(-1f, 9f, 109f);

        [UnityTest]
        public IEnumerator Level2_IsTheSecondOfFour_WithEightCells()
        {
            var gm = GameManager.Instance;
            Assert.AreEqual(2, gm.level);
            Assert.AreEqual(4, gm.levelCount);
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

        [UnityTest]
        public IEnumerator Belt_CarriesAHeroWhoStandsStill()
        {
            var gm = Started(new Vector3(0f, 0.1f, 9f));
            yield return Wait(1.5f);
            Assert.Greater(gm.player.transform.position.z, 11.5f, "carried north by the first belt");
        }

        [UnityTest]
        public IEnumerator Vent_ThrowsTheHeroUp_WhenItBlows()
        {
            var gm = Started(StepVent + Vector3.up * 0.1f);
            float top = 0f;
            for (int i = 0; i < 300; i++)
            {
                top = Mathf.Max(top, gm.player.transform.position.y);
                yield return null;
            }
            Assert.Greater(top, StepVent.y + 5f, "one full beat of the vent passed");
        }

        [UnityTest]
        public IEnumerator Burner_CostsAHeart_OnlyWhileItFires()
        {
            var gm = Started(new Vector3(24.25f, 3.1f, 56f));
            for (int i = 0; i < 300 && gm.Hearts == gm.maxHearts; i++) yield return null;
            Assert.AreEqual(gm.maxHearts - 1, gm.Hearts);
        }

        [UnityTest]
        public IEnumerator Slag_CostsAHeart()
        {
            var gm = Started(new Vector3(22.6f, 3.1f, 46.8f));
            for (int i = 0; i < 120 && gm.Hearts == gm.maxHearts; i++) yield return null;
            Assert.AreEqual(gm.maxHearts - 1, gm.Hearts);
        }

        [UnityTest]
        public IEnumerator Title_LeftOrRight_LoadsTheOtherLevel()
        {
            frame.menu = Vector2.right;
            for (int i = 0; i < 600 && (GameManager.Instance == null || GameManager.Instance.level != 3); i++) yield return null;
            Assert.AreEqual(3, GameManager.Instance.level);
            Assert.IsFalse(GameManager.Instance.Started, "the other level shows its title too");
            yield return Wait(0.5f);
            Assert.AreEqual(3, GameManager.Instance.level, "a held direction does not keep switching");
            frame.menu = Vector2.zero;
            yield return null;
            frame.menu = Vector2.left;
            for (int i = 0; i < 600 && (GameManager.Instance == null || GameManager.Instance.level != 2); i++) yield return null;
            Assert.AreEqual(2, GameManager.Instance.level, "and left goes back");
        }

        [UnityTest]
        public IEnumerator SkipTitle_StartsTheLevelAtOnce()
        {
            GameManager.SkipTitle = true;
            yield return SceneManager.LoadSceneAsync("Level02");
            yield return null;
            yield return null;
            Assert.IsTrue(GameManager.Instance.Started);
            Assert.IsFalse(GameManager.SkipTitle);
        }

        [UnityTest]
        public IEnumerator Stack_SecondVent_ReachesTheSecondStep() { yield return RideVent(StepVent, new Vector2(1f, 0.3f), 12f); }

        [UnityTest]
        public IEnumerator Stack_ThirdVent_ReachesTheRoof() { yield return RideVent(new Vector3(4.2f, 12f, 112f), Vector2.up, 16f); }

        [UnityTest]
        public IEnumerator LastVent_ReachesTheTop() { yield return RideVent(new Vector3(-1.5f, 16f, 204.9f), Vector2.up, 20.5f); }

        [UnityTest]
        public IEnumerator LastGap_IsCrossedWithAJumpAndAHover()
        {
            var gm = Started(new Vector3(-1.5f, 20.6f, 209f));
            frame.move = Vector2.up;
            bool jumped = false, hovered = false;
            for (int i = 0; i < 600; i++)
            {
                Vector3 p = gm.player.transform.position;
                frame.jumpDown = false;
                if (!jumped && p.z > 212.1f) { frame.jumpDown = frame.jumpHeld = true; jumped = true; }
                else if (jumped && !hovered && gm.player.Velocity.y < 0.5f && !gm.player.Grounded) { frame.jumpDown = true; hovered = true; }
                if (jumped && gm.player.Grounded && p.z > 216f) break;
                yield return null;
            }
            Assert.IsTrue(gm.player.Grounded);
            Assert.Greater(gm.player.transform.position.z, 216f, "on the beacon rock");
            Assert.Greater(gm.player.transform.position.y, 20f);
        }

        float lowest;
        int ran;

        /// <summary>Holds the stick until <paramref name="there"/> is true of the hero's place, counting the frames and the lowest point.</summary>
        IEnumerator Run(GameManager gm, Vector2 stick, System.Func<Vector3, bool> there)
        {
            frame.move = stick;
            lowest = float.MaxValue;
            for (ran = 0; ran < 900 && !there(gm.player.transform.position); ran++)
            {
                lowest = Mathf.Min(lowest, gm.player.transform.position.y);
                yield return null;
            }
            frame.move = Vector2.zero;
            yield return null;
        }

        [UnityTest]
        public IEnumerator Gantry_TimedBridge_LastsForARunStartedHalfASecondLate()
        {
            var plate = System.Array.Find(Object.FindObjectsByType<Plate>(), p => p.holdSeconds > 0f);
            var gm = Started(plate.transform.position + Vector3.up * 0.1f);
            for (int i = 0; i < 600 && !plate.on[0].solid; i++) yield return null;
            Assert.IsTrue(plate.on[0].solid, "the plate wakes the bridge");
            float far = plate.on[plate.on.Length - 1].GetComponent<Collider>().bounds.max.z + 1f;
            yield return Wait(0.5f);
            yield return Run(gm, Vector2.up, p => p.z > far);
            Assert.Greater(gm.player.transform.position.z, far, "over the bridge");
            Assert.IsTrue(gm.player.Grounded);
            Assert.Greater(lowest, 15.8f, "and never under it");
            Assert.Less(0.5f + ran / 60f, plate.holdSeconds, "before its time is up");
        }

        [UnityTest]
        public IEnumerator Mill_CrumblingSlabs_CarryARunToThePipeYard()
        {
            var gm = Started(new Vector3(20.3f, 16.1f, 147.5f));
            gm.cam.yaw = 270f; // west: the camera follows the hero, so only a run straight away from it stays straight
            gm.cam.SnapTo();
            yield return Run(gm, Vector2.up, p => p.x < 4.5f);
            Assert.Less(gm.player.transform.position.x, 4.5f, "on the pipe yard's island");
            Assert.IsTrue(gm.player.Grounded);
            Assert.Greater(lowest, 15.5f, "without a fall on the way"); // a run dips 0.15 m over each gap
        }

        [UnityTest]
        public IEnumerator BeltAgainstTheHero_CanStillBeWalked()
        {
            var gm = Started(new Vector3(6.5f, 0.1f, 26.5f));
            // The camera turns to follow the hero, which bends a walk steered by a stick held to one side: it looks along the belt
            gm.cam.yaw = 90f;
            gm.cam.SnapTo();
            frame.move = Vector2.up;
            yield return Wait(4f);
            Vector3 at = gm.player.transform.position;
            Assert.Greater(at.y, 0f, "still on the belt");
            Assert.AreEqual(26.5f, at.z, 0.5f, "and in the middle of it");
            Assert.Greater(at.x, 12f, "forward");
            Assert.Less(at.x, 6.5f + gm.player.tuning.runSpeed * 4f - 6f, "but slower than a run");
        }

        // ---- Pipes ----

        static PipeGrid Grid(int width) => System.Array.Find(Object.FindObjectsByType<PipeGrid>(), g => g.width == width);

        [UnityTest]
        public IEnumerator PipeYard_KeepsItsPlan_ForAStuckPlayer()
        {
            yield return null;
            var site = Grid(3).GetComponent<PuzzleSite>();
            StringAssert.Contains("three ends", site.stuckHint, "the yard has a line for a player who is stuck");
            foreach (var hint in Object.FindObjectsByType<HintZone>())
                StringAssert.DoesNotContain("three ends", hint.text, "and no hint gives the plan away on arrival");
        }

        [UnityTest]
        public IEnumerator Pipes_StartDry_AndTakeSeveralTurnsToFeedEveryOutlet()
        {
            yield return null;
            var grids = Object.FindObjectsByType<PipeGrid>();
            Assert.AreEqual(2, grids.Length);
            foreach (var g in grids)
            {
                Assert.Greater(g.outlets.Length, 0);
                foreach (var o in g.outlets)
                {
                    Assert.IsFalse(o.Live, "no outlet has steam at the start");
                    if (o.vent != null) Assert.IsFalse(o.vent.open, "so its vent is dry");
                    foreach (var b in o.opens) Assert.IsFalse(b.solid, "and its bridge is not there");
                }
                int[] turns = Solution(g);
                Assert.IsNotNull(turns, "the plates can be turned so that every outlet has steam at once");
                int spins = 0;
                foreach (int t in turns) spins += t;
                Assert.GreaterOrEqual(spins, 6, "and that takes more than a turn or two");
            }
        }

        [UnityTest]
        public IEnumerator FirstRoom_SpinningOnThePlates_LeadsTheSteamToTheVent()
        {
            var gm = Started(FirstVent + Vector3.up * 0.1f);
            var grid = Grid(2);
            var vent = Near<SteamVent>(FirstVent);
            yield return Wait(4f);
            Assert.Less(gm.player.transform.position.y, 1f, "a dry vent throws nobody");

            int[] turns = Solution(grid);
            for (int cell = 0; cell < turns.Length; cell++)
                for (int n = 0; n < turns[cell]; n++)
                {
                    int before = grid.turns[cell];
                    gm.player.Teleport(grid.transform.position + new Vector3(cell % grid.width, 0f, cell / grid.width) * grid.pitch + Vector3.up * 0.1f, Quaternion.identity);
                    yield return null;
                    yield return Spin(gm);
                    Assert.AreEqual((before + 1) & 3, grid.turns[cell], "a spin on a plate turns it a quarter");
                }
            Assert.IsTrue(grid.outlets[0].Live);
            Assert.IsTrue(vent.open, "steam reaches the vent");
            yield return Ride(gm, FirstVent, Vector2.up, 5f);
        }

        [UnityTest]
        public IEnumerator PipeYard_FedBothWays_WakesTheBridge_AndBlowsTheVentToTheLedge()
        {
            var gm = Started(LedgeVent + Vector3.up * 0.1f);
            var grid = Grid(3);
            Assert.AreEqual(2, grid.outlets.Length);
            int[] turns = Solution(grid);
            for (int cell = 0; cell < turns.Length; cell++)
                for (int n = 0; n < turns[cell]; n++) grid.Turn(cell);
            yield return null;
            foreach (var o in grid.outlets)
            {
                Assert.IsTrue(o.Live);
                foreach (var b in o.opens) Assert.IsTrue(b.solid, "the bridge is there");
            }
            Assert.IsTrue(Near<SteamVent>(LedgeVent).open);
            yield return Ride(gm, LedgeVent, Vector2.down, 21f);

            grid.Turn(grid.sourceCell);
            yield return null;
            foreach (var o in grid.outlets) Assert.IsFalse(o.Live, "turn the first plate away and both run dry again");
        }

        // ---- The bells ----

        [UnityTest]
        public IEnumerator Bells_KeepTheirOrder_AndTheBoardCountsThoseRungInTheirTurn()
        {
            yield return LampBells();
        }

        // ---- The boiler room ----

        [UnityTest]
        public IEnumerator Boiler_BlowsHarder_TheFewerVentsAreOpen()
        {
            SteamVent a = Near<SteamVent>(VentA), b = Near<SteamVent>(VentB), c = Near<SteamVent>(VentC);
            yield return Wait(0.05f);
            Assert.AreEqual(2f, a.height);
            Assert.AreEqual(2f, b.height);
            Assert.AreEqual(2f, c.height);
            a.open = false;
            yield return Wait(0.05f);
            Assert.AreEqual(4.5f, b.height);
            Assert.AreEqual(4.5f, c.height);
            b.open = false;
            yield return Wait(0.05f);
            Assert.AreEqual(9f, c.height, "one vent alone takes all the steam");
            b.open = true;
            c.open = false;
            yield return Wait(0.05f);
            Assert.AreEqual(4.5f, b.height, "the vent under the high valve never blows at full strength");
        }

        [UnityTest]
        public IEnumerator BoilerVent_ThrowsToItsHeight_AndNoHigher()
        {
            yield return Shut(VentA, VentB);
            var gm = Started(VentC + Vector3.up * 0.1f);
            float top = 0f;
            for (int i = 0; i < 360; i++)
            {
                top = Mathf.Max(top, gm.player.transform.position.y - VentC.y);
                yield return null;
            }
            Assert.Greater(top, 8.5f);
            Assert.Less(top, 9.5f, "a vent that never stops does not add throw on throw");
        }

        [UnityTest]
        public IEnumerator Valve_ASpinBesideIt_ShutsItsVent_AndAnotherOpensItAgain()
        {
            var vent = Near<SteamVent>(VentA);
            var valve = ValveOf(vent);
            var gm = Started(new Vector3(valve.transform.position.x + 0.95f, VentA.y + 0.1f, valve.transform.position.z));
            yield return Wait(0.3f);
            Assert.IsTrue(vent.open);
            yield return Spin(gm);
            Assert.IsFalse(vent.open);
            yield return Wait(1f);
            yield return Spin(gm);
            Assert.IsTrue(vent.open);
        }

        /// <summary>
        /// Rides whatever the hero stands on and takes all the height there is at the top of each throw: the pop of
        /// a spin, then the hover, spinning again as soon as it can. Reports the highest the hero got above <paramref name="floor"/>.
        /// </summary>
        IEnumerator ReachUp(GameManager gm, float floor, float seconds, bool jump, System.Action<float> top)
        {
            int stage = 0;
            float best = 0f;
            frame.jumpHeld = true;
            for (float t = 0f; t < seconds; t += 1f / 60f)
            {
                var p = gm.player;
                float y = p.transform.position.y - floor;
                best = Mathf.Max(best, y);
                if (p.Grounded || p.Velocity.y > 3.5f) stage = 0;
                bool atTop = !p.Grounded && p.Velocity.y < 1f && y > 1.2f;
                frame.spinDown = stage == 2;
                frame.jumpDown = jump && p.Grounded;
                if (atTop && stage == 0) { frame.spinDown = true; stage = 1; }
                else if (atTop && stage == 1) { frame.jumpDown = true; stage = 2; }
                yield return null;
            }
            frame.spinDown = frame.jumpDown = frame.jumpHeld = false;
            top(best);
        }

        [UnityTest]
        public IEnumerator HighValve_IsOutOfReach_WhileAllThreeVentsBlow()
        {
            var vent = Near<SteamVent>(VentB);
            Vector3 wheel = ValveOf(vent).transform.position;
            // On the edge of the vent nearest the pole
            var gm = Started(VentB + (new Vector3(wheel.x, VentB.y, wheel.z) - VentB).normalized * 0.9f + Vector3.up * 0.1f);
            float top = 0f;
            yield return ReachUp(gm, VentB.y, 5f, false, y => top = y);
            Assert.Greater(top, 2.2f, "the vent and the hover were used");
            Assert.IsTrue(vent.open, "the wheel is too high for a vent this weak");

            // At the foot of the pole, off the vent, where the hero can stand and jump
            gm.player.Teleport(new Vector3(wheel.x, VentB.y + 0.1f, wheel.z), Quaternion.identity);
            yield return Wait(0.3f);
            yield return ReachUp(gm, VentB.y, 4f, true, y => top = y);
            Assert.Greater(top, 2.3f, "a full jump with all that can be added to it");
            Assert.IsTrue(vent.open, "and too high for a jump");
        }

        [UnityTest]
        public IEnumerator HighValve_IsReached_FromItsOwnVent_OnceAnotherIsShut()
        {
            var vent = Near<SteamVent>(VentB);
            yield return Shut(VentA);
            var gm = Started(VentB + Vector3.up * 0.1f);
            for (int i = 0; i < 600 && vent.open; i++)
            {
                frame.spinDown = gm.player.transform.position.y > VentB.y + 3.9f;
                yield return null;
            }
            frame.spinDown = false;
            Assert.IsFalse(vent.open, "a spin at the top of the stronger vent turns the wheel on the pole");
        }

        [UnityTest]
        public IEnumerator Boiler_OneVentAlone_ThrowsToTheStep()
        {
            // The vent on the step is shut too: it would throw the hero on before they land
            yield return Shut(VentA, VentB, StepVent);
            yield return RideVent(VentC, Vector2.up, 9f);
        }

        [UnityTest]
        public IEnumerator Boiler_OneVentAlone_ReachesTheCellAboveIt()
        {
            yield return Shut(VentB, VentC);
            var gm = Started(VentA + Vector3.up * 0.1f);
            for (int i = 0; i < 300 && gm.Cells == 0; i++) yield return null;
            Assert.AreEqual(1, gm.Cells);
        }

        [UnityTest]
        public IEnumerator Boiler_TwoVentsOpen_ReachNeitherTheCellNorTheStep()
        {
            yield return Shut(VentB);
            var gm = Started(VentA + Vector3.up * 0.1f);
            float top = 0f;
            yield return ReachUp(gm, VentA.y, 5f, false, y => top = y);
            Assert.Greater(top, 4.6f, "the vent and the hover were used");
            Assert.AreEqual(0, gm.Cells, "the cell hangs above what two open vents can do");

            // From the edge of the vent nearest the step, steering for it all the way up
            gm.player.Teleport(VentC + new Vector3(0f, 0.1f, 0.9f), Quaternion.identity);
            float stood = 0f, rose = 0f;
            int stage = 0;
            frame.jumpHeld = true;
            for (int i = 0; i < 150; i++)
            {
                var p = gm.player;
                float y = p.transform.position.y - VentC.y;
                rose = Mathf.Max(rose, y);
                if (p.Grounded) stood = Mathf.Max(stood, y);
                frame.move = y > 1f ? Vector2.up : Vector2.zero;
                bool atTop = !p.Grounded && p.Velocity.y < 1f && y > 1.2f;
                frame.spinDown = frame.jumpDown = false;
                if (atTop && stage == 0) { frame.spinDown = true; stage = 1; }
                else if (atTop && stage == 1) { frame.jumpDown = true; stage = 2; }
                yield return null;
            }
            frame.move = Vector2.zero;
            frame.jumpHeld = false;
            Assert.Greater(rose, 4f, "the vent did throw the hero");
            Assert.Less(stood, 5f, "and so does the step");
        }

        // ---- The shunting yard ----

        [UnityTest]
        public IEnumerator Shunt_TakesManyPushes_AndParkingEveryCartWakesTheBridge()
        {
            var yard = Object.FindAnyObjectByType<CartYard>();
            var gm = Started(yard.CellPosition(0) + new Vector3(0f, 0.1f, -3f));
            yield return null;
            Assert.IsFalse(yard.Solved);
            foreach (var b in yard.opens) Assert.IsFalse(b.solid);

            var pushes = ShuntSolution(yard);
            Assert.IsNotNull(pushes, "the carts can be parked by pushing alone");
            Assert.GreaterOrEqual(pushes.Count, 10, "and not in a few pushes");
            foreach (var p in pushes)
            {
                int before = yard.cartCell[p.x];
                yield return Push(gm, yard, p.x, p.y, p.z);
                Assert.AreNotEqual(before, yard.cartCell[p.x], "cart " + p.x + " rolled when pushed by " + p.y + ", " + p.z);
            }
            Assert.IsTrue(yard.Solved);
            foreach (var b in yard.opens) Assert.IsTrue(b.solid, "the bridge is there");

            // The straight way to the bridge runs into the yellow cart, with an empty siding behind it. A parked yard
            // holds its carts, so that walk does not take the bridge away again
            var site = yard.GetComponent<PuzzleSite>();
            yield return Wait(0.2f);
            Assert.IsTrue(site.Solved);
            int yellow = 1, siding = yard.cartCell[yellow] + yard.width;
            Assert.IsTrue(yard.rail[siding] && System.Array.IndexOf(yard.cartCell, siding) < 0, "the siding behind the yellow cart is free");
            Assert.AreEqual(yard.opens[0].transform.position.x, yard.CellPosition(yard.cartCell[yellow]).x, 0.01f, "and the bridge is straight on past it");
            var parked = (int[])yard.cartCell.Clone();
            yield return Push(gm, yard, yellow, 0, 1);
            CollectionAssert.AreEqual(parked, yard.cartCell, "a parked yard holds its carts");
            foreach (var b in yard.opens) Assert.IsTrue(b.solid, "and the bridge stays");

            // The wheel still sets the carts back, and the yard is then at work again: its rule is back on screen
            gm.player.Teleport(new Vector3(yard.reset.position.x - 0.95f, yard.CellPosition(0).y + 0.1f, yard.reset.position.z), Quaternion.identity);
            yield return Wait(0.9f);
            yield return Spin(gm);
            CollectionAssert.AreEqual(yard.startCell, yard.cartCell);
            Assert.IsFalse(yard.Solved);
            foreach (var b in yard.opens) Assert.IsFalse(b.solid, "the bridge goes with the carts");
            gm.player.Teleport(yard.CellPosition(0) + new Vector3(0f, 0.1f, -1.6f), Quaternion.identity);
            yield return Wait(0.3f);
            Assert.IsFalse(site.Solved, "set back, the yard is at work again");
            Assert.AreEqual(site.rule, gm.hud.tip.text, "with its rule back on screen");
        }

        [UnityTest]
        public IEnumerator Cart_RollsOneSquare_AndStopsAtAnotherCartAndWhereItsRailsEnd()
        {
            var yard = Object.FindAnyObjectByType<CartYard>();
            var gm = Started(yard.CellPosition(0) + new Vector3(0f, 0.1f, -3f));
            yield return null;
            int red = 0, yellow = 1;
            Assert.AreEqual(0, yard.cartCell[red]);
            yield return Push(gm, yard, red, 1, 0);
            Assert.AreEqual(1, yard.cartCell[red], "one square east");
            Assert.AreEqual(yard.CellPosition(1), yard.carts[red].position);
            yield return Push(gm, yard, red, 1, 0);
            Assert.AreEqual(1, yard.cartCell[red], "the yellow cart is in the way");

            yield return Push(gm, yard, yellow, 0, 1);
            Assert.AreEqual(2 + yard.width, yard.cartCell[yellow], "north into the siding");
            yield return Push(gm, yard, yellow, 0, 1);
            Assert.AreEqual(2 + yard.width, yard.cartCell[yellow], "the siding ends here");
        }

        [UnityTest]
        public IEnumerator ResetWheel_SendsTheCartsBack()
        {
            var yard = Object.FindAnyObjectByType<CartYard>();
            var gm = Started(yard.CellPosition(0) + new Vector3(0f, 0.1f, -3f));
            yield return null;
            yield return Push(gm, yard, 1, 0, 1);
            yield return Push(gm, yard, 0, 1, 0);
            CollectionAssert.AreNotEqual(yard.startCell, yard.cartCell);

            Vector3 floor = yard.CellPosition(0);
            gm.player.Teleport(new Vector3(yard.reset.position.x - 0.95f, floor.y + 0.1f, yard.reset.position.z), Quaternion.identity);
            yield return Wait(0.3f);
            yield return Spin(gm);
            CollectionAssert.AreEqual(yard.startCell, yard.cartCell);
            for (int i = 0; i < yard.carts.Length; i++) Assert.AreEqual(yard.CellPosition(yard.startCell[i]), yard.carts[i].position);
        }

        [UnityTest]
        public IEnumerator LockedBridges_AreTooWideToJump()
        {
            // The bugs would only walk into the run-up, and the roof's bridge has to stay asleep without them
            Object.FindAnyObjectByType<ArenaLock>().enabled = false;
            foreach (var bug in Object.FindObjectsByType<RustBug>()) bug.gameObject.SetActive(false);
            var runs = new[]
            {
                (from: new Vector3(0.3f, 3.1f, 75f), dir: Vector3.forward, name: "the bells' bridge"),
                (from: new Vector3(4.5f, 16.1f, 119.5f), dir: Vector3.right, name: "the roof's bridge"),
                (from: new Vector3(-1.5f, 16.1f, 150.5f), dir: Vector3.forward, name: "the pipe yard's bridge"),
                (from: new Vector3(-1.5f, 16.1f, 177f), dir: Vector3.forward, name: "the cart yard's bridge"),
            };
            yield return TooWideToJump(runs);
        }

        [UnityTest]
        public IEnumerator LockedBridges_CarryTheHeroAcross_OnceAwake()
        {
            foreach (var bug in Object.FindObjectsByType<RustBug>()) bug.gameObject.SetActive(false);
            var bridges = new List<PhaseBlock[]>
            {
                Object.FindAnyObjectByType<BellLock>().opens,
                Object.FindAnyObjectByType<ArenaLock>().opens,
                Object.FindAnyObjectByType<CartYard>().opens,
            };
            foreach (var grid in Object.FindObjectsByType<PipeGrid>())
                foreach (var outlet in grid.outlets)
                    if (outlet.opens.Length > 0) bridges.Add(outlet.opens);
            Assert.AreEqual(4, bridges.Count, "the bells', the roof's, the cart yard's and the pipe yard's");

            yield return CarryTheHero(bridges);
        }
    }
}
