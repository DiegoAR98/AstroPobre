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
        public IEnumerator Level_HasFiveCells_AndCountsItsGears()
        {
            var gm = GameManager.Instance;
            int gears = 0, cells = 0;
            foreach (var p in Object.FindObjectsByType<Pickup>(FindObjectsInactive.Include))
                if (p.isCell) cells++; else gears++;
            Assert.AreEqual(5, cells);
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
            var bugs = Object.FindObjectsByType<RustBug>();
            Assert.Greater(bugs.Length, 2);
            Vector3 start = gm.player.transform.position;

            gm.player.Teleport(bugs[0].transform.position + new Vector3(0.3f, 0f, 0f), Quaternion.identity);
            yield return null;
            yield return null;
            yield return WaitBackAt(gm, start);
            Assert.Less(Vector3.Distance(gm.player.transform.position, start), 1.5f, "hurt sends the hero to the checkpoint");

            // Park the bug so the fall is straight onto it
            var target = bugs[1];
            target.speed = 0f;
            while (gm.player.Frozen) yield return null; // the respawn fade runs on the wall clock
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
            yield return WaitBackAt(gm, start);
            Assert.Less(Vector3.Distance(gm.player.transform.position, start), 1.5f, "an arm sends the hero back");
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
    }
}
