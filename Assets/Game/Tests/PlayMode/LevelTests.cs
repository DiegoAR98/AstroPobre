using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace TinkerTrek.Tests
{
    /// <summary>Loads the generated level and checks the loop closes: start, collect, hurt, win.</summary>
    public class LevelTests
    {
        InputFrame frame;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            Time.captureDeltaTime = 1f / 60f;
            frame = default;
            PlayerInput.Override = () => frame;
            yield return SceneManager.LoadSceneAsync("Level01");
            yield return null;
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            PlayerInput.Override = null;
            Time.captureDeltaTime = 0f;
            Time.timeScale = 1f;
            yield return null;
        }

        /// <summary>The respawn fade runs on the wall clock, so wait for the hero to be back, not for a time.</summary>
        static IEnumerator WaitBackAt(GameManager gm, Vector3 start)
        {
            for (int i = 0; i < 20000; i++)
            {
                if (!gm.player.Frozen && gm.player.Grounded && Vector3.Distance(gm.player.transform.position, start) < 1.5f) yield break;
                yield return null;
            }
        }

        static IEnumerator Wait(float seconds)
        {
            for (float t = 0f; t < seconds; t += 1f / 60f) yield return null;
        }

        [UnityTest]
        public IEnumerator Title_HoldsTheHeroStill_UntilAButtonIsPressed()
        {
            var gm = GameManager.Instance;
            Assert.IsFalse(gm.Started);
            frame.move = Vector2.up;
            yield return Wait(0.5f);
            Assert.Less(gm.player.Velocity.magnitude, 0.01f, "frozen behind the title card");

            frame.jumpDown = true;
            yield return null;
            frame.jumpDown = false;
            yield return Wait(0.5f);
            Assert.IsTrue(gm.Started);
            Assert.Greater(gm.player.Velocity.magnitude, 3f);
        }

        [UnityTest]
        public IEnumerator Level_HasNineCells_AndCountsItsGears()
        {
            var gm = GameManager.Instance;
            int gears = 0, cells = 0;
            foreach (var p in Object.FindObjectsByType<Pickup>(FindObjectsInactive.Include))
                if (p.isCell) cells++; else gears++;
            Assert.AreEqual(9, cells);
            Assert.AreEqual(gm.cellsNeeded, cells);
            Assert.AreEqual(gm.GearsTotal, gears);
            Assert.Greater(gears, 15);
            yield return null;
        }

        [UnityTest]
        public IEnumerator Falling_ReturnsTheHeroToTheStart()
        {
            var gm = GameManager.Instance;
            gm.Begin();
            Vector3 start = gm.player.transform.position;
            gm.player.Teleport(new Vector3(-30f, 0f, -30f), Quaternion.identity);
            yield return WaitBackAt(gm, start);
            Assert.Less(Vector3.Distance(gm.player.transform.position, start), 1.5f);
            Assert.IsTrue(gm.player.Grounded);
        }

        [UnityTest]
        public IEnumerator TouchingABug_FromTheSide_SendsTheHeroBack_AndStompingPopsIt()
        {
            var gm = GameManager.Instance;
            gm.Begin();
            foreach (var every in Object.FindObjectsByType<RustBug>()) every.speed = 0f;
            yield return null; // parked bugs step back to their start
            var bugs = Object.FindObjectsByType<RustBug>();
            Assert.Greater(bugs.Length, 2);
            Vector3 start = gm.player.transform.position;

            gm.player.Teleport(bugs[0].transform.position + new Vector3(0.3f, 0f, 0f), Quaternion.identity);
            yield return null;
            yield return null;
            for (int i = 0; i < 2000 && gm.Hearts == gm.maxHearts; i++) yield return null;
            Assert.AreEqual(gm.maxHearts - 1, gm.Hearts, "a touch costs a heart");
            Assert.Greater(Vector3.Distance(gm.player.transform.position, start), 5f, "but does not send the hero back");
            Assert.IsTrue(gm.Invulnerable);

            // Park a plain bug so the fall is straight onto it
            var target = System.Array.Find(bugs, b => !b.spiked && b != bugs[0]);
            target.speed = 0f;
            yield return null;
            gm.player.Teleport(target.transform.position + Vector3.up * 2.5f, Quaternion.identity);
            // Hit-stop slows the game on the wall clock, so wait on the event, not on a time
            for (int i = 0; i < 2000 && target != null; i++) yield return null;
            float peakAfter = float.MinValue;
            for (int i = 0; i < 20; i++)
            {
                peakAfter = Mathf.Max(peakAfter, gm.player.Velocity.y);
                yield return null;
            }
            Assert.IsTrue(target == null, "the stomped bug is gone");
            Assert.Greater(peakAfter, 5f, "and the hero bounced off it");
        }

        [UnityTest]
        public IEnumerator Beacon_NeedsAllCells_ThenWins()
        {
            var gm = GameManager.Instance;
            gm.Begin();
            var beacon = Object.FindAnyObjectByType<Beacon>();
            Vector3 atBeacon = beacon.transform.position + new Vector3(0f, 0.1f, -1.8f);

            gm.player.Teleport(atBeacon, Quaternion.identity);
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

        static T Nearest<T>(Vector3 to) where T : Component
        {
            T best = null;
            foreach (var c in Object.FindObjectsByType<T>())
                if (best == null || Vector3.Distance(c.transform.position, to) < Vector3.Distance(best.transform.position, to)) best = c;
            return best;
        }

        /// <summary>Stands the hero on a pad with the stick held towards <paramref name="yaw"/> and returns where they come down.</summary>
        IEnumerator RidePad(GameManager gm, BouncePad pad, float yaw)
        {
            gm.cam.yaw = yaw;
            gm.player.Teleport(pad.transform.position + Vector3.up * 0.3f, Quaternion.identity);
            frame.move = Vector2.up;
            frame.jumpHeld = true;
            yield return Wait(0.3f);
            for (int i = 0; i < 600 && !gm.player.Grounded; i++) yield return null;
            frame = default;
        }

        [UnityTest]
        public IEnumerator FirstPad_ThrowsTheHeroUpOntoTheSpringsIsland_WithoutTheHover()
        {
            var gm = GameManager.Instance;
            gm.Begin();
            yield return RidePad(gm, Nearest<BouncePad>(new Vector3(13.2f, 8.5f, 63f)), -90f);
            Assert.AreEqual(13f, gm.player.transform.position.y, 0.3f, "landed on the island above");
            Assert.Less(gm.player.transform.position.x, 11.5f);
        }

        [UnityTest]
        public IEnumerator LastPad_ThrowsTheHeroUpOntoTheSummit_WithoutTheHover()
        {
            var gm = GameManager.Instance;
            gm.Begin();
            yield return RidePad(gm, Nearest<BouncePad>(new Vector3(6.5f, 15.5f, 109.2f)), 0f);
            Assert.AreEqual(20f, gm.player.transform.position.y, 0.3f, "landed on the summit");
        }

        [UnityTest]
        public IEnumerator CrumbleSlab_DropsTheHero_AndComesBack()
        {
            var gm = GameManager.Instance;
            gm.Begin();
            var slab = Nearest<CrumblePlatform>(new Vector3(6.5f, 13f, 70.2f));
            Vector3 home = slab.transform.position;
            gm.player.Teleport(home + Vector3.up * 0.1f, Quaternion.identity);
            yield return Wait(0.5f);
            Assert.IsTrue(gm.player.Grounded, "it holds at first");
            yield return Wait(1f);
            Assert.IsFalse(gm.player.Grounded, "then it drops away");
            Assert.Less(slab.transform.position.y, home.y - 0.2f);
            yield return Wait(slab.respawn + 0.5f);
            Assert.Less(Vector3.Distance(slab.transform.position, home), 0.1f, "and returns");
        }

        [UnityTest]
        public IEnumerator Sweeper_HurtsOnTheGround_ButNotOnItsHub()
        {
            var gm = GameManager.Instance;
            gm.Begin();
            var sw = Object.FindAnyObjectByType<Sweeper>();
            Vector3 start = gm.player.transform.position;

            gm.player.Teleport(sw.transform.position + Vector3.up * 1.5f, Quaternion.identity);
            yield return Wait(360f / sw.speed / sw.arms + 0.5f);
            Assert.Less(Vector3.Distance(gm.player.transform.position, sw.transform.position + Vector3.up * 1.4f), 0.5f, "safe on the hub");

            gm.player.Teleport(sw.transform.position + new Vector3(3f, 0.1f, 0f), Quaternion.identity);
            for (int i = 0; i < 3000 && gm.Hearts == gm.maxHearts; i++) yield return null;
            Assert.AreEqual(gm.maxHearts - 1, gm.Hearts, "an arm costs a heart");
        }

        [UnityTest]
        public IEnumerator Spin_SmashesACrate_AndLetsItsGearsOut()
        {
            var gm = GameManager.Instance;
            gm.Begin();
            var crate = Object.FindAnyObjectByType<Breakable>();
            var inside = crate.contents.GetComponentsInChildren<Pickup>(true);
            Assert.AreEqual(3, inside.Length);
            var sweeper = Object.FindAnyObjectByType<Sweeper>();
            sweeper.enabled = false; // the hero stands inside its reach here
            Vector3 inward = sweeper.transform.position - crate.transform.position;
            gm.player.Teleport(crate.transform.position + inward.normalized * 1.4f + Vector3.up * 0.1f, Quaternion.identity);
            yield return Wait(0.2f);
            Assert.IsTrue(crate != null, "standing next to it does nothing");
            frame.spinDown = true;
            yield return null;
            frame.spinDown = false;
            for (int i = 0; i < 2000 && crate != null; i++) yield return null;
            Assert.IsTrue(crate == null);
            // Hit-stop slows the game on the wall clock, so wait for the gears, not for a time
            for (int i = 0; i < 3000 && System.Array.Exists(inside, g => g != null); i++) yield return null;
            Assert.GreaterOrEqual(gm.Gears, 3);
            foreach (var gear in inside) Assert.IsTrue(gear == null, "its gears were let out and picked up");
        }

        [UnityTest]
        public IEnumerator LosingTheLastHeart_ReturnsTheHero_WithFullHearts()
        {
            var gm = GameManager.Instance;
            gm.Begin();
            Vector3 start = gm.player.transform.position;
            gm.player.Teleport(new Vector3(6.5f, 13.1f, 86f), Quaternion.identity); // on the foundry island
            for (int hit = 0; hit < gm.maxHearts; hit++)
            {
                for (int i = 0; i < 2000 && gm.Invulnerable; i++) yield return null;
                gm.Hurt();
                yield return null;
            }
            yield return WaitBackAt(gm, start);
            Assert.Less(Vector3.Distance(gm.player.transform.position, start), 1.5f);
            Assert.AreEqual(gm.maxHearts, gm.Hearts);
        }

        [UnityTest]
        public IEnumerator SpikedBug_HurtsWhenStomped_AndPopsWhenSpunInto()
        {
            var gm = GameManager.Instance;
            gm.Begin();
            foreach (var every in Object.FindObjectsByType<RustBug>()) every.speed = 0f;
            yield return null; // parked bugs step back to their start
            var spiked = System.Array.Find(Object.FindObjectsByType<RustBug>(), b => b.spiked);
            Assert.IsNotNull(spiked);
            spiked.speed = 0f;
            yield return null;
            gm.player.Teleport(spiked.transform.position + Vector3.up * 2.5f, Quaternion.identity);
            for (int i = 0; i < 2000 && gm.Hearts == gm.maxHearts; i++) yield return null;
            Assert.AreEqual(gm.maxHearts - 1, gm.Hearts, "landing on spikes costs a heart");
            Assert.IsTrue(spiked != null, "and the bug is still there");

            for (int i = 0; i < 2000 && !gm.player.Grounded; i++) yield return null;
            gm.player.Teleport(spiked.transform.position + new Vector3(1.3f, 0.1f, 0f), Quaternion.identity);
            frame.spinDown = true;
            yield return null;
            frame.spinDown = false;
            for (int i = 0; i < 2000 && spiked != null; i++) yield return null;
            Assert.IsTrue(spiked == null, "a spin pops it");
        }

        [UnityTest]
        public IEnumerator Pause_StopsTheGame_AndResumes()
        {
            var gm = GameManager.Instance;
            gm.Begin();
            yield return Wait(0.2f);
            frame.pauseDown = true;
            yield return null;
            frame.pauseDown = false;
            Assert.IsTrue(gm.Paused);
            Assert.AreEqual(0f, Time.timeScale);
            Assert.IsTrue(gm.hud.pause.activeSelf);
            float played = gm.PlayTime;
            for (int i = 0; i < 10; i++) yield return null;
            Assert.AreEqual(played, gm.PlayTime, "the clock holds");

            frame.jumpDown = true; // Resume is the first item
            yield return null;
            frame.jumpDown = false;
            Assert.IsFalse(gm.Paused);
            Assert.AreEqual(1f, Time.timeScale);
            Assert.IsFalse(gm.hud.pause.activeSelf);
        }

        [UnityTest]
        public IEnumerator Hint_ShowsNearItsSpot_AndClearsAway()
        {
            var gm = GameManager.Instance;
            gm.Begin();
            yield return Wait(0.1f);
            Assert.IsNotEmpty(gm.hud.tip.text, "the first hint is on at the start");
            gm.player.Teleport(new Vector3(6.5f, 13.1f, 92f), Quaternion.identity);
            yield return Wait(0.1f);
            Assert.IsEmpty(gm.hud.tip.text);
        }

        [UnityTest]
        public IEnumerator StuckLine_WaitsUntilThePlayerHasBeenStuck_AndGoesOnceThePuzzleIsDone()
        {
            var gm = GameManager.Instance;
            gm.Begin();
            foreach (var b in Object.FindObjectsByType<RustBug>()) b.enabled = false;
            foreach (var s in Object.FindObjectsByType<Sweeper>()) s.enabled = false;
            var site = System.Array.Find(Object.FindObjectsByType<PuzzleSite>(), s => s.stuckHint != null && s.stuckHint.StartsWith("Not quick enough"));
            Assert.IsNotNull(site, "the summit keeps a line for a stuck player");
            Assert.AreEqual(60f, site.stuckAfter, "and keeps it for a minute");
            site.stuckAfter = 1.5f;
            Assert.AreEqual("The yellow plate wakes the bridge, but not for long.", site.rule);
            Vector3 besideThePlate = new Vector3(6.5f, 20.1f, 115.2f);
            var plate = System.Array.Find(Object.FindObjectsByType<Plate>(), p => p.holdSeconds > 0f && Vector3.Distance(p.transform.position, besideThePlate) < 3f);

            gm.player.Teleport(besideThePlate, Quaternion.identity);
            yield return Wait(0.5f);
            Assert.AreEqual(site.rule, gm.hud.tip.text, "the rule shows at once, with no plan in it");
            Assert.IsFalse(gm.hud.marker.gameObject.activeSelf, "and no arrow");
            yield return Wait(1.5f);
            Assert.AreEqual(site.stuckHint, gm.hud.tip.text, "the plan comes once the player has been stuck");
            Assert.IsTrue(gm.hud.marker.gameObject.activeSelf, "with the arrow");
            Assert.IsTrue(site.Next(out Vector3 at, out Vector3 push));
            Assert.Less(Vector3.Distance(at, plate.transform.position), 1f, "on the plate that wakes the bridge");
            Assert.AreEqual(Vector3.zero, push);

            gm.player.Teleport(site.goal + Vector3.up * 0.1f, Quaternion.identity);
            yield return Wait(0.2f);
            Assert.IsTrue(site.Solved, "getting across is what solves it");
            gm.player.Teleport(besideThePlate, Quaternion.identity);
            yield return Wait(0.5f);
            Assert.IsEmpty(gm.hud.tip.text, "and a puzzle that is done says nothing more");
            Assert.IsFalse(gm.hud.marker.gameObject.activeSelf, "and shows no arrow");
        }

        [UnityTest]
        public IEnumerator Advice_TheHelpOfAStuckPlayer_ShowsOverTheHintOfASpot_AndThatOverTheRule()
        {
            var gm = GameManager.Instance;
            gm.Begin();
            foreach (var s in Object.FindObjectsByType<Sweeper>()) s.enabled = false;
            var bells = System.Array.Find(Object.FindObjectsByType<BellLock>(), b => b.bells.Length == 3);
            var site = bells.GetComponent<PuzzleSite>();
            var spot = new GameObject("Spot").AddComponent<HintZone>();
            spot.text = "A hint of this very spot.";
            spot.radius = 1.5f;
            Vector3 beside = bells.bells[0].position + new Vector3(0f, 0.1f, -1.5f);
            spot.transform.position = beside;

            gm.player.Teleport(beside, Quaternion.identity);
            yield return Wait(0.3f);
            Assert.IsTrue(site.HeroHere);
            Assert.AreEqual(spot.text, gm.hud.tip.text, "the hint of the spot shows over the rule of the puzzle");
            spot.transform.position += Vector3.right * 50f;
            yield return null;
            yield return null;
            Assert.AreEqual(site.rule, gm.hud.tip.text, "away from the spot the rule is back, with no gap");
            spot.transform.position = beside;
            site.stuckAfter = 0f;
            yield return null;
            yield return null;
            Assert.AreEqual(site.stuckHint, gm.hud.tip.text, "and the help of a stuck player shows over both");
            gm.player.Teleport(new Vector3(6.5f, 13.1f, 92f), Quaternion.identity);
            yield return null;
            yield return null;
            Assert.IsEmpty(gm.hud.tip.text, "away from them all the line is gone");
        }

        [UnityTest]
        public IEnumerator TwentyGears_WinBackAHeart()
        {
            var gm = GameManager.Instance;
            gm.Begin();
            gm.Hurt();
            yield return null;
            Assert.AreEqual(gm.maxHearts - 1, gm.Hearts);
            for (int i = 0; i < gm.gearsPerHeart; i++) gm.AddGear();
            Assert.AreEqual(gm.maxHearts, gm.Hearts);
        }

        [UnityTest]
        public IEnumerator TouchingABug_DoesNotPopIt_OnTheWayDown()
        {
            var gm = GameManager.Instance;
            gm.Begin();
            foreach (var every in Object.FindObjectsByType<RustBug>()) every.speed = 0f;
            yield return null; // parked bugs step back to their start
            var bug = System.Array.Find(Object.FindObjectsByType<RustBug>(), b => !b.spiked);
            bug.speed = 0f;
            yield return null;
            gm.player.Teleport(bug.transform.position + new Vector3(0.3f, 0f, 0f), Quaternion.identity);
            for (int i = 0; i < 2000 && gm.Hearts == gm.maxHearts; i++) yield return null;
            Assert.AreEqual(gm.maxHearts - 1, gm.Hearts);
            for (int i = 0; i < 2000 && gm.player.Knocked; i++) yield return null;
            Assert.IsFalse(gm.player.Knocked, "the hero landed");
            Assert.IsTrue(bug != null, "the knock-back hop is not a stomp");
        }

        [UnityTest]
        public IEnumerator Pause_WithADirectionHeld_StaysOnResume()
        {
            var gm = GameManager.Instance;
            gm.Begin();
            yield return Wait(0.2f);
            frame.move = frame.menu = Vector2.down;
            frame.pauseDown = true;
            yield return null;
            frame.pauseDown = false;
            for (int i = 0; i < 5; i++) yield return null;
            Assert.IsTrue(gm.Paused);
            frame.jumpDown = true;
            yield return null;
            frame.jumpDown = false;
            frame.move = frame.menu = Vector2.zero;
            yield return null;
            Assert.IsTrue(gm == GameManager.Instance, "the level was not restarted");
            Assert.IsFalse(gm.Paused, "the first item, Resume, was still selected");
        }

        [UnityTest]
        public IEnumerator Paused_APadDoesNotFire()
        {
            var gm = GameManager.Instance;
            gm.Begin();
            yield return Wait(0.2f);
            var pad = Object.FindAnyObjectByType<BouncePad>();
            int bounces = 0;
            gm.player.Bounced += () => bounces++;
            frame.pauseDown = true;
            yield return null;
            frame.pauseDown = false;
            gm.player.Teleport(pad.transform.position, Quaternion.identity);
            for (int i = 0; i < 10; i++) yield return null;
            Assert.AreEqual(0, bounces, "nothing happens while paused");
            frame.pauseDown = true;
            yield return null;
            frame.pauseDown = false;
            for (int i = 0; i < 2000 && bounces == 0; i++) yield return null;
            Assert.AreEqual(1, bounces, "and the pad throws the hero once after resuming");
        }

        [UnityTest]
        public IEnumerator TimedPlate_WakesTheBridge_ThenItGoes()
        {
            var gm = GameManager.Instance;
            gm.Begin();
            foreach (var b in Object.FindObjectsByType<RustBug>()) b.enabled = false;
            var plate = System.Array.Find(Object.FindObjectsByType<Plate>(), p => p.holdSeconds > 0f);
            Assert.IsFalse(plate.on[0].solid, "the bridge starts as a ghost");
            gm.player.Teleport(plate.transform.position + Vector3.up * 0.1f, Quaternion.identity);
            for (int i = 0; i < 600 && !plate.on[0].solid; i++) yield return null;
            Assert.IsTrue(plate.on[0].solid);
            Assert.IsTrue(plate.on[0].GetComponent<Collider>().enabled);
            yield return Wait(plate.holdSeconds + 0.5f);
            Assert.IsFalse(plate.on[0].solid, "and is gone after its time, with the hero still on the plate");
        }

        [UnityTest]
        public IEnumerator SwapPlates_ShareTheirState_AndSwapBack()
        {
            var gm = GameManager.Instance;
            gm.Begin();
            var plates = System.Array.FindAll(Object.FindObjectsByType<Plate>(), p => p.holdSeconds == 0f && !p.flip);
            Assert.AreEqual(2, plates.Length);
            var blue = plates[0].on[0];
            var red = plates[0].off[0];
            Assert.IsTrue(red.solid && !blue.solid, "red is solid at the start");

            gm.player.Teleport(plates[0].transform.position + Vector3.up * 0.1f, Quaternion.identity);
            for (int i = 0; i < 600 && !blue.solid; i++) yield return null;
            Assert.IsTrue(blue.solid && !red.solid, "the first plate swaps them");

            gm.player.Teleport(plates[1].transform.position + Vector3.up * 0.1f, Quaternion.identity);
            for (int i = 0; i < 600 && blue.solid; i++) yield return null;
            Assert.IsTrue(red.solid && !blue.solid, "the other plate swaps them back");
        }

        [UnityTest]
        public IEnumerator Bells_OpenTheBridge_OnlyInOrder()
        {
            var gm = GameManager.Instance;
            gm.Begin();
            foreach (var s in Object.FindObjectsByType<Sweeper>()) s.enabled = false;
            var bells = System.Array.Find(Object.FindObjectsByType<BellLock>(), b => b.bells.Length == 3);
            var site = bells.GetComponent<PuzzleSite>();

            yield return Ring(gm, bells, 1);
            Assert.AreEqual(0, bells.Progress, "the second bell first does nothing");
            yield return Ring(gm, bells, 0);
            Assert.AreEqual(1, bells.Progress);
            yield return Ring(gm, bells, 2);
            Assert.AreEqual(0, bells.Progress, "a wrong bell puts them out");
            Assert.IsFalse(bells.opens[0].solid);

            for (int i = 0; i < 3; i++) yield return Ring(gm, bells, i);
            Assert.IsTrue(bells.Solved);
            Assert.IsTrue(bells.opens[0].solid, "the right order makes the bridge solid");
            Assert.AreEqual(6, site.Moves, "the playtest log counts every bell rung");
            Assert.AreEqual(2, site.Resets, "and the two wrong bells, which put the lock out");
        }

        [UnityTest]
        public IEnumerator PuzzleLog_ListsThePuzzlesOfTheLevel_InTheOrderTheyCome()
        {
            yield return null;
            string[] lines = PlayLog.Now().Split('\n');
            Assert.AreEqual("Level 1: " + GameManager.Instance.levelName, lines[0]);
            var names = new System.Collections.Generic.List<string>();
            for (int i = 1; i < lines.Length; i++) names.Add(lines[i].Split('\t')[0]);
            CollectionAssert.AreEqual(new[] { "Quick bridge", "First bells", "Red and blue", "East stone", "Arena", "Switchboard", "Dash bridge", "Last bells" }, names);
        }

        IEnumerator Ring(GameManager gm, BellLock bells, int index)
        {
            for (int i = 0; i < 600 && gm.player.Spinning; i++) yield return null;
            Vector3 bell = bells.bells[index].position;
            Vector3 inward = (new Vector3(6.5f, bell.y, 141f) - bell).normalized;
            gm.player.Teleport(bell + inward * 0.9f + Vector3.up * 0.1f, Quaternion.identity);
            yield return null;
            frame.spinDown = true; // held until the cooldown of the spin before lets it start
            for (int i = 0; i < 600 && !gm.player.Spinning; i++) yield return null;
            frame.spinDown = false;
            for (int i = 0; i < 600 && gm.player.Spinning; i++) yield return null;
        }

        [UnityTest]
        public IEnumerator Arena_WakesItsBridge_WhenEveryBugIsGone()
        {
            var gm = GameManager.Instance;
            gm.Begin();
            var arena = Object.FindAnyObjectByType<ArenaLock>();
            yield return null;
            Assert.IsFalse(arena.opens[0].solid);
            for (int i = 0; i < arena.bugs.Length - 1; i++) Object.Destroy(arena.bugs[i].gameObject);
            yield return null;
            yield return null;
            Assert.IsFalse(arena.Solved, "one bug left keeps it shut");
            Object.Destroy(arena.bugs[arena.bugs.Length - 1].gameObject);
            for (int i = 0; i < 60 && !arena.Solved; i++) yield return null;
            Assert.IsTrue(arena.Solved);
            Assert.IsTrue(arena.opens[0].solid);
        }

        [UnityTest]
        public IEnumerator FlipPlates_TwoOfThree_MakeTheBridgeWhole()
        {
            var gm = GameManager.Instance;
            gm.Begin();
            var first = GameObject.Find("FlipPlate1").GetComponent<Plate>();
            var second = GameObject.Find("FlipPlate2").GetComponent<Plate>();
            var slabs = new System.Collections.Generic.HashSet<PhaseBlock>(first.on);
            slabs.UnionWith(second.on);
            Assert.AreEqual(5, slabs.Count);
            int solidAtStart = 0;
            foreach (var b in slabs) if (b.solid) solidAtStart++;
            Assert.AreEqual(1, solidAtStart, "only the middle slab is solid at the start");

            gm.player.Teleport(first.transform.position + Vector3.up * 0.1f, Quaternion.identity);
            yield return Wait(0.4f);
            gm.player.Teleport(second.transform.position + Vector3.up * 0.1f, Quaternion.identity);
            yield return Wait(0.4f);
            foreach (var b in slabs) Assert.IsTrue(b.solid, "plates one and two together make every slab solid");
        }

        [UnityTest]
        public IEnumerator FlipPlates_ShowWhichSlabsTheyFlip()
        {
            yield return null;
            var plates = new Plate[3];
            var bridge = new System.Collections.Generic.List<PhaseBlock>();
            for (int i = 0; i < 3; i++)
            {
                plates[i] = GameObject.Find("FlipPlate" + (i + 1)).GetComponent<Plate>();
                foreach (var slab in plates[i].on)
                    if (!bridge.Contains(slab)) bridge.Add(slab);
            }
            bridge.Sort((a, b) => a.transform.position.z.CompareTo(b.transform.position.z)); // the nearest slab first
            Assert.AreEqual(5, bridge.Count);

            Material bright = null, dull = null;
            foreach (var plate in plates)
            {
                float before = float.NegativeInfinity;
                for (int k = 0; k < bridge.Count; k++)
                {
                    var pip = plate.transform.Find("Pip" + k);
                    Assert.IsNotNull(pip, plate.name + " has a pip for slab " + k);
                    Assert.Greater(pip.position.z, before, "the pips lie in the order of the bridge");
                    before = pip.position.z;
                    var mat = pip.GetComponentInChildren<Renderer>().sharedMaterial;
                    if (System.Array.IndexOf(plate.on, bridge[k]) >= 0)
                    {
                        if (bright == null) bright = mat;
                        Assert.AreSame(bright, mat, "pip " + k + " of " + plate.name + " is bright: the plate flips that slab");
                    }
                    else
                    {
                        if (dull == null) dull = mat;
                        Assert.AreSame(dull, mat, "pip " + k + " of " + plate.name + " is dull: the plate leaves that slab alone");
                    }
                }
            }
            Assert.AreNotSame(bright, dull);
        }
    }
}
