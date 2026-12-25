using System.Collections;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace TinkerTrek.Tests
{
    /// <summary>
    /// The hero's body in the real level. What the spring does has to reach the skeleton, and none of it may change
    /// where the hero goes.
    /// </summary>
    public class BodyTests
    {
        InputFrame frame;
        GameManager gm;
        PlayerVisuals body;
        MoveTuning t;
        Vector3 start;
        const float Dt = 1f / 60f;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            Time.captureDeltaTime = Dt;
            frame = default;
            PlayerInput.Override = () => frame;
            yield return SceneManager.LoadSceneAsync("Level01");
            yield return null;
            gm = GameManager.Instance;
            gm.Begin();
            body = gm.player.GetComponent<PlayerVisuals>();
            t = gm.player.tuning;
            // The camera turns to follow a run. Held still, up on the stick is the same way all through a test.
            gm.cam.yaw = 0f;
            gm.cam.recentreSpeed = 0f;
            yield return Wait(0.5f);
            start = gm.player.transform.position;
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            PlayerInput.Override = null;
            Time.captureDeltaTime = 0f;
            Time.timeScale = 1f;
            yield return null;
        }

        static IEnumerator Wait(float seconds)
        {
            for (float time = 0f; time < seconds; time += Dt) yield return null;
        }

        /// <summary>
        /// A start from rest, with the animation at the same point each time: how far the neck is ahead of the feet
        /// along the run, frame by frame.
        /// </summary>
        IEnumerator StartRun(List<float> ahead, float seconds)
        {
            frame.move = Vector2.zero;
            gm.player.Teleport(start, Quaternion.identity);
            yield return Wait(1f); // the body comes to rest
            body.animator.Play("Ground", 0, 0f);
            body.animator.Play("Run", 1, 0f);
            yield return null;
            frame.move = Vector2.up;
            for (float time = 0f; time < seconds; time += Dt)
            {
                yield return null;
                ahead.Add(body.rig.neck.position.z - gm.player.transform.position.z);
            }
            frame.move = Vector2.zero;
        }

        [UnityTest]
        public IEnumerator Start_LeavesTheHeadBehindTheFeet_ThenBringsItBackOverThem()
        {
            // The same start twice: once with a body that has no weight, once as tuned. The run's own animation is the
            // same in both, so the difference between them is what the spring does to the skeleton.
            var stiff = new List<float>();
            var loose = new List<float>();
            float hang = t.bodyHang, headHang = t.headHang;
            t.bodyHang = t.headHang = 0f;
            yield return StartRun(stiff, 1.2f);
            t.bodyHang = hang;
            t.headHang = headHang;
            yield return StartRun(loose, 1.2f);

            var behind = loose.Zip(stiff, (a, b) => a - b).ToList();
            int most = behind.IndexOf(behind.Min());
            Assert.Less(behind[most], -0.03f, "the neck is left some centimetres behind");
            Assert.Less(most * Dt, t.accelTime + 0.1f, "while the feet are gaining speed");
            Assert.AreEqual(0f, behind.Last(), 0.005f, "and is back where a stiff body has it once the run is steady");
        }

        /// <summary>Notes how the Animator has posed a bone each frame, before PlayerVisuals leans it.</summary>
        [DefaultExecutionOrder(-100)]
        class Posed : MonoBehaviour
        {
            public Transform bone;
            public Quaternion pose;
            void LateUpdate() => pose = bone.rotation;
        }

        [UnityTest]
        public IEnumerator Pause_LeavesTheBodyAsItLeans()
        {
            var hips = body.gameObject.AddComponent<Posed>();
            hips.bone = body.rig.spine[0];
            frame.move = Vector2.up;
            for (int i = 0; i < 60 && body.Sway.Body.magnitude < 4f; i++) yield return null;
            Assert.Greater(body.Sway.Body.magnitude, 4f, "caught in the middle of a lean");

            frame.pauseDown = true;
            yield return null;
            frame.pauseDown = false;
            Assert.IsTrue(gm.Paused);
            for (int i = 0; i < 5; i++) yield return null;

            // The Animator poses the bones again while time stands still; each bone of the spine must still be turned
            // from that pose by its share of the lean, or a pause would straighten the hero
            float share = body.Sway.Body.magnitude * (1f - t.feetShare) / body.rig.spine.Length;
            Assert.AreEqual(share, Quaternion.Angle(hips.pose, hips.bone.rotation), 0.05f);
        }

        /// <summary>Where the neck is over the feet, in the hero's own frame, with the idle at its first frames.</summary>
        IEnumerator NeckAtRest(System.Action<Vector3> give)
        {
            body.animator.Play("Ground", 0, 0f);
            yield return null;
            yield return null;
            give(gm.player.transform.InverseTransformPoint(body.rig.neck.position));
        }

        [UnityTest]
        public IEnumerator Wiggle_ThenRest_LeavesTheHeroStandingAsBefore()
        {
            Vector3 before = default, after = default;
            yield return NeckAtRest(p => before = p);
            float most = 0f;
            for (int i = 0; i < 120; i++)
            {
                frame.move = i / 18 % 2 == 0 ? Vector2.right : Vector2.left;
                yield return null;
                most = Mathf.Max(most, body.Sway.Body.magnitude);
            }
            Assert.Greater(most, 6f, "thrown from side to side");
            frame.move = Vector2.zero;
            yield return Wait(2f);
            yield return NeckAtRest(p => after = p);
            Assert.Less(body.Sway.Body.magnitude, 0.1f, "the spring is at rest");
            Assert.Less(Vector3.Angle(body.rig.root.up, Vector3.up), 0.1f);
            Assert.Less(Vector3.Distance(before, after), 0.003f, "no lean is left in the bones");
        }

        [UnityTest]
        public IEnumerator Respawn_DoesNotThrowTheBodyAbout()
        {
            gm.player.Teleport(start + new Vector3(3f, 0f, 0f), Quaternion.identity);
            float most = 0f;
            for (int i = 0; i < 40; i++)
            {
                yield return null;
                most = Mathf.Max(most, body.Sway.Head.magnitude);
            }
            Assert.Less(most, 1.5f);
        }

        [UnityTest]
        public IEnumerator StickThrownBack_AtARun_Skids_AndTurnsTheHeroRoundNoSlower()
        {
            frame.move = Vector2.up;
            yield return Wait(0.8f);
            Assert.IsFalse(body.Skidding);
            Assert.AreEqual(1f, body.animator.GetLayerWeight(1), 0.02f, "the legs at a full run");
            int dust = body.dust.particleCount;

            frame.move = Vector2.down;
            yield return null;
            yield return null;
            Assert.IsTrue(body.Skidding, "thrown back at a run");
            yield return Wait(0.1f);
            Assert.IsTrue(body.Skidding, "still sliding the old way");
            Assert.Greater(gm.player.Velocity.z, 0f);
            Assert.GreaterOrEqual(body.dust.particleCount, dust + 5, "dust off the feet");
            Assert.Less(body.animator.GetLayerWeight(1), 0.5f, "the feet are planted, not running");

            // To a stop and up to speed the other way takes the motor twice its time to speed, skid or no skid
            yield return Wait(2f * t.accelTime - 0.1f);
            Assert.IsFalse(body.Skidding, "over once the feet go the new way");
            Assert.Less(gm.player.Velocity.z, -(t.runSpeed - 0.01f));

            frame.move = Vector2.right;
            for (int i = 0; i < 30; i++)
            {
                yield return null;
                Assert.IsFalse(body.Skidding, "a side step at a run is no skid");
            }
        }

        [UnityTest]
        public IEnumerator Legs_TakeTheStrideOfTheSpeed_AndAreStillInTheAir()
        {
            var legs = body.animator;
            Assert.AreEqual(0f, legs.GetLayerWeight(1), 0.01f, "standing: none of the run in the pose");

            frame.move = new Vector2(0f, 0.6f); // part of the way on the stick: a walk
            yield return Wait(0.8f);
            float share = gm.player.Velocity.magnitude / t.runSpeed;
            Assert.That(share, Is.InRange(0.2f, 0.8f));
            Assert.AreEqual(Mathf.Sqrt(share), legs.GetLayerWeight(1), 0.02f, "shorter steps");
            Assert.AreEqual(t.stepRate * Mathf.Sqrt(share), legs.GetFloat("Rate"), 0.01f, "at a slower pace");

            frame.move = Vector2.up;
            yield return Wait(0.6f);
            Assert.AreEqual(1f, legs.GetLayerWeight(1), 0.02f);
            Assert.AreEqual(t.stepRate, legs.GetFloat("Rate"), 0.01f);

            frame.jumpDown = frame.jumpHeld = true;
            yield return null;
            frame.jumpDown = false;
            yield return Wait(0.3f);
            Assert.IsFalse(gm.player.Grounded);
            Assert.Less(legs.GetLayerWeight(1), 0.05f, "in the air the legs do not run");
        }
    }
}
