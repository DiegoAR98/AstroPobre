using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace TinkerTrek.Tests
{
    /// <summary>
    /// Drives the real motor on a small arena built in code, at a fixed 60 frames a second,
    /// and measures what the player would feel: heights, distances, timing windows.
    /// </summary>
    public class MotorTests
    {
        PlayerMotor motor;
        InputFrame frame;
        Scene scene;
        const float Dt = 1f / 60f;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            // A level left loaded by an earlier test would share this space and the input
            scene = SceneManager.CreateScene("MotorArena" + Time.frameCount);
            SceneManager.SetActiveScene(scene);
            var level = SceneManager.GetSceneByName("Level01");
            if (level.isLoaded) yield return SceneManager.UnloadSceneAsync(level);
            Time.captureDeltaTime = Dt;
            frame = default;
            PlayerInput.Override = () => frame;

            Floor("Ground", new Vector3(0f, -0.5f, 0f), new Vector3(60f, 1f, 60f));
            var go = new GameObject("Hero") { layer = 2 };
            go.transform.position = new Vector3(0f, 0.05f, 0f);
            var cc = go.AddComponent<CharacterController>();
            cc.height = 1f;
            cc.radius = 0.3f;
            cc.center = new Vector3(0f, 0.5f, 0f);
            cc.skinWidth = 0.03f;
            motor = go.AddComponent<PlayerMotor>();
            motor.groundMask = ~(1 << 2);
            yield return Wait(0.2f);
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            PlayerInput.Override = null;
            Time.captureDeltaTime = 0f;
            yield return SceneManager.UnloadSceneAsync(scene);
        }

        static GameObject Floor(string name, Vector3 centre, Vector3 size)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.position = centre;
            go.transform.localScale = size;
            return go;
        }

        IEnumerator Wait(float seconds)
        {
            for (float t = 0f; t < seconds; t += Dt) yield return null;
        }

        IEnumerator PressJump(bool keepHeld)
        {
            frame.jumpDown = true;
            frame.jumpHeld = true;
            yield return null;
            frame.jumpDown = false;
            frame.jumpHeld = keepHeld;
        }

        float Y => motor.transform.position.y;

        [UnityTest]
        public IEnumerator Stands_Grounded_OnFlatFloor()
        {
            yield return Wait(0.3f);
            Assert.IsTrue(motor.Grounded);
            Assert.AreEqual(0f, Y, 0.05f);
        }

        [UnityTest]
        public IEnumerator Run_ReachesTopSpeedQuickly_AndStopsQuickly()
        {
            frame.move = Vector2.up;
            yield return Wait(0.25f);
            Assert.AreEqual(motor.tuning.runSpeed, motor.Velocity.magnitude, 0.15f, "top speed within a quarter second");
            frame.move = Vector2.zero;
            yield return Wait(0.15f);
            Assert.Less(motor.Velocity.magnitude, 0.05f, "stopped within 0.15 s");
        }

        [UnityTest]
        public IEnumerator HeldJump_ReachesTheTunedHeight_AndLandsBack()
        {
            yield return PressJump(true);
            float peak = 0f, air = 0f;
            while (!motor.Grounded && air < 3f) { peak = Mathf.Max(peak, Y); air += Dt; yield return null; }
            Assert.That(peak, Is.InRange(2.1f, 2.5f), "jump height in metres");
            Assert.That(air, Is.InRange(0.6f, 0.95f), "air time in seconds");
            Assert.IsTrue(motor.Grounded);
        }

        [UnityTest]
        public IEnumerator TappedJump_IsAShortHop()
        {
            yield return PressJump(false);
            float peak = 0f, air = 0f;
            while (!motor.Grounded && air < 3f) { peak = Mathf.Max(peak, Y); air += Dt; yield return null; }
            Assert.That(peak, Is.InRange(0.3f, 1.1f), "a tap gives well under half the full height");
        }

        [UnityTest]
        public IEnumerator Coyote_JumpStillWorks_JustAfterLeavingALedge()
        {
            // A ledge 3 m up; run off its end
            Floor("Ledge", new Vector3(0f, 2.5f, -20f), new Vector3(4f, 1f, 6f));
            motor.Teleport(new Vector3(0f, 3.05f, -19f), Quaternion.identity);
            yield return Wait(0.2f);
            Assert.IsTrue(motor.Grounded);

            frame.move = Vector2.up;
            while (motor.Grounded) yield return null;
            yield return Wait(0.07f); // inside the 0.12 s window
            yield return PressJump(true);
            yield return null;
            Assert.IsFalse(motor.Hovering, "this press is a jump, not a hover");
            Assert.Greater(motor.Velocity.y, 5f, "launched upward");
        }

        [UnityTest]
        public IEnumerator LatePress_AfterTheCoyoteWindow_BecomesAHover()
        {
            Floor("Ledge", new Vector3(0f, 7.5f, -20f), new Vector3(4f, 1f, 6f));
            motor.Teleport(new Vector3(0f, 8.05f, -19f), Quaternion.identity);
            yield return Wait(0.2f);
            frame.move = Vector2.up;
            while (motor.Grounded) yield return null;
            yield return Wait(0.3f);
            yield return PressJump(true);
            yield return null;
            Assert.IsTrue(motor.Hovering);
        }

        [UnityTest]
        public IEnumerator Buffer_APressJustBeforeLanding_JumpsOnTouchdown()
        {
            motor.Teleport(new Vector3(0f, 3f, 0f), Quaternion.identity);
            while (Y > 0.5f || motor.Velocity.y >= 0f) yield return null;
            yield return PressJump(true);

            bool hovered = false;
            float peakAfter = 0f;
            bool landed = false;
            for (float t = 0f; t < 1f; t += Dt)
            {
                hovered |= motor.Hovering;
                if (motor.Grounded) landed = true;
                if (landed || Y < 0.1f) peakAfter = Mathf.Max(peakAfter, Y);
                yield return null;
            }
            Assert.IsFalse(hovered, "an early press near the ground must not spend the hover");
            Assert.Greater(peakAfter, 1.8f, "the buffered press produced a full jump");
        }

        [UnityTest]
        public IEnumerator Hover_AddsDistance_ButAlmostNoHeight()
        {
            // Plain running jump
            frame.move = Vector2.up;
            yield return Wait(0.3f);
            float startZ = motor.transform.position.z;
            yield return PressJump(true);
            float peakPlain = 0f;
            while (!motor.Grounded) { peakPlain = Mathf.Max(peakPlain, Y); yield return null; }
            float plain = motor.transform.position.z - startZ;

            // Same jump with a hover at the apex
            motor.Teleport(new Vector3(0f, 0.05f, -20f), Quaternion.identity);
            yield return Wait(0.3f);
            startZ = motor.transform.position.z;
            yield return PressJump(true);
            while (motor.Velocity.y > 0.5f) yield return null;
            frame.jumpHeld = false;
            yield return null;
            yield return PressJump(true);
            float peakHover = 0f;
            bool hovered = false;
            while (!motor.Grounded) { hovered |= motor.Hovering; peakHover = Mathf.Max(peakHover, Y); yield return null; }
            float withHover = motor.transform.position.z - startZ;

            Assert.IsTrue(hovered);
            Assert.That(plain, Is.InRange(3.5f, 5.5f), "plain jump distance");
            Assert.That(withHover, Is.InRange(plain + 3.5f, plain + 7f), "hover adds several metres");
            Assert.Less(peakHover, peakPlain + 0.6f, "hover adds almost no height");
        }

        [UnityTest]
        public IEnumerator Hover_IsOnePerAirtime_AndComesBackOnLanding()
        {
            motor.Teleport(new Vector3(0f, 12f, 0f), Quaternion.identity);
            yield return Wait(0.1f);
            yield return PressJump(false);
            yield return null;
            Assert.IsFalse(motor.Hovering, "released at once, so the hover ended");
            yield return PressJump(true);
            yield return null;
            Assert.IsFalse(motor.Hovering, "no second hover in the same fall");

            while (!motor.Grounded) yield return null;
            yield return PressJump(true);
            while (motor.Velocity.y > 0.5f) yield return null;
            frame.jumpHeld = false;
            yield return null;
            yield return PressJump(true);
            yield return null;
            Assert.IsTrue(motor.Hovering, "hover refilled by the landing");
        }

        [UnityTest]
        public IEnumerator Spin_GivesOnePopInTheAir()
        {
            motor.Teleport(new Vector3(0f, 10f, 0f), Quaternion.identity);
            yield return Wait(0.25f);
            Assert.Less(motor.Velocity.y, -3f);
            frame.spinDown = true;
            yield return null;
            frame.spinDown = false;
            Assert.IsTrue(motor.Spinning);
            Assert.Greater(motor.Velocity.y, 1.5f, "the first air spin pops upward");

            yield return Wait(0.6f);
            float before = motor.Velocity.y;
            frame.spinDown = true;
            yield return null;
            frame.spinDown = false;
            Assert.Less(motor.Velocity.y, before + 0.01f, "the second one does not");
        }

        [UnityTest]
        public IEnumerator MovingPlatform_CarriesTheHero()
        {
            var p = Floor("Platform", new Vector3(20f, 0.75f, 0f), new Vector3(3f, 0.5f, 3f));
            var mp = p.AddComponent<MovingPlatform>();
            mp.offset = new Vector3(6f, 0f, 0f);
            mp.period = 4f;
            yield return null;
            motor.Teleport(p.transform.position + Vector3.up * 0.3f, Quaternion.identity);
            yield return Wait(0.2f);
            Assert.IsTrue(motor.Grounded);

            float offset = motor.transform.position.x - p.transform.position.x;
            float worst = 0f;
            float travelled = 0f;
            float lastX = motor.transform.position.x;
            for (float t = 0f; t < 4f; t += Dt)
            {
                yield return null;
                worst = Mathf.Max(worst, Mathf.Abs(motor.transform.position.x - p.transform.position.x - offset));
                travelled += Mathf.Abs(motor.transform.position.x - lastX);
                lastX = motor.transform.position.x;
                Assert.IsTrue(motor.Grounded, "stays grounded on the platform");
            }
            Assert.Greater(travelled, 10f, "rode there and back");
            Assert.Less(worst, 0.02f, "never slides on the platform");
        }

        [UnityTest]
        public IEnumerator RisingPlatform_KeepsTheHeroOnTop()
        {
            var p = Floor("Lift", new Vector3(-20f, 0.75f, 0f), new Vector3(3f, 0.5f, 3f));
            var mp = p.AddComponent<MovingPlatform>();
            mp.offset = new Vector3(0f, 3.5f, 0f);
            mp.period = 4f;
            yield return null;
            motor.Teleport(p.transform.position + Vector3.up * 0.3f, Quaternion.identity);
            yield return Wait(0.2f);
            for (float t = 0f; t < 4f; t += Dt)
            {
                yield return null;
                float top = p.transform.position.y + 0.25f;
                Assert.AreEqual(top, Y, 0.1f, "feet stay on the lift's surface");
            }
        }

        [UnityTest]
        public IEnumerator RunningDownARamp_StaysGrounded()
        {
            // A 25 degree ramp dropping toward +Z
            var ramp = Floor("Ramp", new Vector3(20f, 1.5f, 20f), new Vector3(4f, 0.5f, 12f));
            ramp.transform.rotation = Quaternion.Euler(25f, 0f, 0f);
            Physics.SyncTransforms();
            Physics.Raycast(new Vector3(20f, 10f, 16.5f), Vector3.down, out RaycastHit hit, 20f, ~(1 << 2));
            motor.Teleport(hit.point + Vector3.up * 0.05f, Quaternion.identity);
            yield return Wait(0.2f);
            Assert.IsTrue(motor.Grounded);

            frame.move = Vector2.up;
            int airFrames = 0;
            for (float t = 0f; t < 0.9f; t += Dt)
            {
                yield return null;
                if (!motor.Grounded) airFrames++;
            }
            Assert.AreEqual(0, airFrames, "no hopping down the slope");
        }

        [UnityTest]
        public IEnumerator Stick_IsRelativeToTheCamera()
        {
            var cam = new GameObject("Cam").transform;
            cam.rotation = Quaternion.Euler(20f, 90f, 0f);
            motor.cameraTransform = cam;
            frame.move = Vector2.up;
            yield return Wait(0.3f);
            Assert.Greater(motor.Velocity.x, motor.tuning.runSpeed * 0.9f, "stick up moves away from the camera, here +X");
            Assert.AreEqual(0f, motor.Velocity.z, 0.1f);
            Assert.AreEqual(90f, motor.transform.eulerAngles.y, 2f, "and the hero faces that way");
        }
    }
}
