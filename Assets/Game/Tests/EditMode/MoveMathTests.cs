using NUnit.Framework;
using UnityEngine;

namespace TinkerTrek.Tests
{
    public class MoveMathTests
    {
        readonly MoveTuning t = new MoveTuning();

        [Test]
        public void Stick_IsZeroInsideTheDeadzone_AndHasNoStepAtItsEdge()
        {
            Assert.AreEqual(Vector2.zero, MoveMath.Stick(new Vector2(0.19f, 0f), 0.2f, 0.95f, 1.3f));
            Assert.Less(MoveMath.Stick(new Vector2(0.21f, 0f), 0.2f, 0.95f, 1.3f).magnitude, 0.01f);
        }

        [Test]
        public void Stick_ReachesFullAtTheOuterEdge_AndKeepsDirection()
        {
            Vector2 raw = new Vector2(0.6f, 0.8f); // magnitude 1
            Vector2 s = MoveMath.Stick(raw, 0.2f, 0.95f, 1.3f);
            Assert.AreEqual(1f, s.magnitude, 0.0001f);
            Assert.AreEqual(raw.x / raw.y, s.x / s.y, 0.0001f);
        }

        [Test]
        public void Jump_GravityAndLaunchSpeed_GiveTheTunedHeightAndTime()
        {
            // h = v² / 2g and t = v / g
            Assert.AreEqual(t.jumpHeight, t.JumpSpeed * t.JumpSpeed / (2f * t.Gravity), 0.001f);
            Assert.AreEqual(t.timeToApex, t.JumpSpeed / t.Gravity, 0.001f);
        }

        [Test]
        public void Gravity_IsHeavierFalling_AndLighterAtAHeldApex()
        {
            float rise = MoveMath.GravityFor(8f, true, t);
            float apex = MoveMath.GravityFor(0.5f, true, t);
            float fall = MoveMath.GravityFor(-8f, true, t);
            float apexReleased = MoveMath.GravityFor(0.5f, false, t);
            Assert.AreEqual(t.Gravity, rise, 0.001f);
            Assert.AreEqual(t.Gravity * t.apexHangMul, apex, 0.001f);
            Assert.AreEqual(t.Gravity * t.fallGravityMul, fall, 0.001f);
            Assert.AreEqual(t.Gravity, apexReleased, 0.001f, "no hang without the button");
        }

        [Test]
        public void Horizontal_ReachesRunSpeedInAccelTime_AndStopsInDecelTime()
        {
            Vector3 v = Vector3.zero;
            Vector3 wanted = Vector3.forward * t.runSpeed;
            const float dt = 1f / 120f;
            float time = 0f;
            while (v.magnitude < t.runSpeed - 0.001f && time < 1f) { v = MoveMath.Horizontal(v, wanted, t.GroundAccel, t.GroundDecel, dt); time += dt; }
            Assert.AreEqual(t.accelTime, time, 0.02f);

            time = 0f;
            while (v.magnitude > 0.001f && time < 1f) { v = MoveMath.Horizontal(v, Vector3.zero, t.GroundAccel, t.GroundDecel, dt); time += dt; }
            Assert.AreEqual(t.decelTime, time, 0.02f);
        }

        [Test]
        public void Hover_StartsWithALift_AndEndsSinking()
        {
            Assert.AreEqual(t.hoverStartVy, MoveMath.HoverVy(0f, t), 0.001f);
            Assert.AreEqual(t.hoverEndVy, MoveMath.HoverVy(t.hoverDuration, t), 0.001f);

            // Net height over a whole hover stays small: it extends a jump, it does not replace it
            float h = 0f;
            const float dt = 1f / 120f;
            for (float e = 0f; e < t.hoverDuration; e += dt) h += MoveMath.HoverVy(e, t) * dt;
            Assert.That(h, Is.InRange(0f, 0.8f));
        }

        [Test]
        public void CameraRelative_ForwardOnTheStick_IsAwayFromTheCamera()
        {
            Vector3 dir = MoveMath.CameraRelative(Vector2.up, 90f);
            Assert.AreEqual(1f, dir.x, 0.0001f);
            Assert.AreEqual(0f, dir.z, 0.0001f);
        }
    }
}
