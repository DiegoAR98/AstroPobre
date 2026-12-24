using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace TinkerTrek.Tests
{
    /// <summary>Level 2 and its own pieces: belts, vents, burners, slag, and moving between the levels.</summary>
    public class Level2Tests
    {
        InputFrame frame;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            Time.captureDeltaTime = 1f / 60f;
            frame = default;
            PlayerInput.Override = () => frame;
            GameManager.SkipTitle = false;
            yield return SceneManager.LoadSceneAsync("Level02");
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

        static IEnumerator Wait(float seconds)
        {
            for (float t = 0f; t < seconds; t += 1f / 60f) yield return null;
        }

        static GameManager Started(Vector3 at)
        {
            var gm = GameManager.Instance;
            gm.Begin();
            gm.player.Teleport(at, Quaternion.identity);
            return gm;
        }

        [UnityTest]
        public IEnumerator Level2_IsTheSecondOfTwo_WithSixCells()
        {
            var gm = GameManager.Instance;
            Assert.AreEqual(2, gm.level);
            Assert.AreEqual(2, gm.levelCount);
            Assert.AreEqual(6, gm.cellsNeeded);
            Assert.IsFalse(gm.Started, "a level chosen on the title waits behind its own title");
            yield return null;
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
            var gm = Started(new Vector3(25f, 0.1f, 29.8f));
            float top = 0f;
            for (int i = 0; i < 300; i++)
            {
                top = Mathf.Max(top, gm.player.transform.position.y);
                yield return null;
            }
            Assert.Greater(top, 5f, "one full beat of the vent passed");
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
            for (int i = 0; i < 600 && (GameManager.Instance == null || GameManager.Instance.level != 1); i++) yield return null;
            Assert.AreEqual(1, GameManager.Instance.level);
            Assert.IsFalse(GameManager.Instance.Started, "the other level shows its title too");
            yield return Wait(0.5f);
            Assert.AreEqual(1, GameManager.Instance.level, "a held direction does not keep switching");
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

        /// <summary>Stands on a vent until it blows, then steers with <paramref name="stick"/> and reports where the hero lands.</summary>
        IEnumerator RideVent(Vector3 vent, Vector2 stick, float landY)
        {
            var gm = Started(vent + Vector3.up * 0.1f);
            gm.cam.yaw = 0f;
            gm.cam.SnapTo();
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

        [UnityTest]
        public IEnumerator FirstVent_ReachesTheLedge() { yield return RideVent(new Vector3(25f, 0f, 29.8f), Vector2.up, 5f); }

        [UnityTest]
        public IEnumerator Stack_FirstVent_ReachesTheFirstStep() { yield return RideVent(new Vector3(-1f, 3f, 100f), Vector2.up, 7.5f); }

        [UnityTest]
        public IEnumerator Stack_SecondVent_ReachesTheSecondStep() { yield return RideVent(new Vector3(-1f, 7.5f, 106f), new Vector2(1f, 0.3f), 12f); }

        [UnityTest]
        public IEnumerator Stack_ThirdVent_ReachesTheRoof() { yield return RideVent(new Vector3(4.2f, 12f, 109f), Vector2.up, 16f); }

        [UnityTest]
        public IEnumerator LastVent_ReachesTheTop() { yield return RideVent(new Vector3(0f, 16f, 182.9f), Vector2.up, 20.5f); }

        [UnityTest]
        public IEnumerator LastGap_IsCrossedWithAJumpAndAHover()
        {
            var gm = Started(new Vector3(0f, 20.6f, 187f));
            gm.cam.yaw = 0f;
            gm.cam.SnapTo();
            frame.move = Vector2.up;
            bool jumped = false, hovered = false;
            for (int i = 0; i < 600; i++)
            {
                Vector3 p = gm.player.transform.position;
                frame.jumpDown = false;
                if (!jumped && p.z > 190.1f) { frame.jumpDown = frame.jumpHeld = true; jumped = true; }
                else if (jumped && !hovered && gm.player.Velocity.y < 0.5f && !gm.player.Grounded) { frame.jumpDown = true; hovered = true; }
                if (jumped && gm.player.Grounded && p.z > 194f) break;
                yield return null;
            }
            Assert.IsTrue(gm.player.Grounded);
            Assert.Greater(gm.player.transform.position.z, 194f, "on the beacon rock");
            Assert.Greater(gm.player.transform.position.y, 20f);
        }

        [UnityTest]
        public IEnumerator BeltAgainstTheHero_CanStillBeWalked()
        {
            var gm = Started(new Vector3(6.5f, 0.1f, 26.5f));
            gm.cam.yaw = 0f;
            gm.cam.SnapTo();
            frame.move = Vector2.right;
            yield return Wait(4f);
            Assert.Greater(gm.player.transform.position.x, 12f, "slower than a run, but forward");
        }
    }
}
