using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace TinkerTrek.Tests
{
    /// <summary>The body's spring, driven by the speeds the motor's own rules give the feet.</summary>
    public class BodySwayTests
    {
        readonly MoveTuning t = new MoveTuning();
        const float Dt = 1f / 60f;

        /// <summary>Feet that move as the motor moves them: toward the stick at the ground's rates, the hero turning to face it.</summary>
        class Feet
        {
            public readonly BodySway sway = new BodySway();
            public Vector3 velocity;
            Quaternion facing = Quaternion.identity;
            readonly MoveTuning t;

            public Feet(MoveTuning t) { this.t = t; }

            /// <summary>The lean of the body and of the head along <paramref name="axis"/>, frame by frame, while the stick is held as given.</summary>
            public (List<float> body, List<float> head) Run(System.Func<float, Vector3> stick, Vector3 axis, float seconds, float dt = Dt)
            {
                var body = new List<float>();
                var head = new List<float>();
                int frames = Mathf.RoundToInt(seconds / dt);
                for (int i = 0; i < frames; i++)
                {
                    Vector3 input = stick(i * dt);
                    velocity = MoveMath.Horizontal(velocity, input * t.runSpeed, t.GroundAccel, t.GroundDecel, dt);
                    if (input.sqrMagnitude > 0.01f) facing = Quaternion.RotateTowards(facing, Quaternion.LookRotation(input), t.turnRate * dt);
                    sway.Step(velocity, facing * Vector3.forward, t.runLean * Mathf.Clamp01(velocity.magnitude / t.runSpeed), t, dt);
                    body.Add(Vector3.Dot(sway.Body, axis));
                    head.Add(Vector3.Dot(sway.Head, axis));
                }
                return (body, head);
            }
        }

        [Test]
        public void Spring_SwingsTheSame_AtAnyFrameRate()
        {
            float slow = 0f, slowSpeed = 0f, fast = 0f, fastSpeed = 0f;
            for (int i = 0; i < 15; i++) MoveMath.Spring(ref slow, ref slowSpeed, 10f, 2.6f, 0.45f, 1f / 30f);
            for (int i = 0; i < 120; i++) MoveMath.Spring(ref fast, ref fastSpeed, 10f, 2.6f, 0.45f, 1f / 240f);
            Assert.AreEqual(fast, slow, 0.001f);
            Assert.AreEqual(fastSpeed, slowSpeed, 0.01f);
        }

        [Test]
        public void Spring_PassesTheGoalOnce_ByWhatItsDampingAllows_AndSettlesOnIt()
        {
            float at = 0f, speed = 0f, most = 0f;
            for (int i = 0; i < 600; i++)
            {
                MoveMath.Spring(ref at, ref speed, 10f, 2.6f, 0.45f, 1f / 240f);
                most = Mathf.Max(most, at);
            }
            // The first swing past the goal is e^(-πζ / √(1 - ζ²)) of the way it came
            float pass = Mathf.Exp(-Mathf.PI * 0.45f / Mathf.Sqrt(1f - 0.45f * 0.45f));
            Assert.AreEqual(10f * (1f + pass), most, 0.02f);
            Assert.AreEqual(10f, at, 0.01f, "at rest on the goal after two and a half seconds");
        }

        [Test]
        public void Body_HangsBack_WhenTheFeetStart_ThenSwingsIntoTheRun()
        {
            var (body, _) = new Feet(t).Run(_ => Vector3.forward, Vector3.forward, 1.5f);
            int back = body.IndexOf(body.Min());
            Assert.Less(body[back], -4f, "the feet go and the body is left behind");
            Assert.Less(back * Dt, t.accelTime + 0.05f, "while the feet are still gaining speed");
            Assert.Greater(body.Skip(back).Max(), t.runLean + 1f, "then it swings past the lean of the run, once");
            Assert.AreEqual(t.runLean, body.Last(), 0.1f, "and settles into it");
        }

        [Test]
        public void Body_RocksOn_WhenTheFeetStop_ThenSettlesUpright()
        {
            var feet = new Feet(t);
            feet.Run(_ => Vector3.forward, Vector3.forward, 1.5f);
            var (body, _) = feet.Run(_ => Vector3.zero, Vector3.forward, 1.5f);
            int on = body.IndexOf(body.Max());
            Assert.Greater(body[on], t.runLean + 5f, "the feet stop and the body goes on");
            Assert.Less(body.Skip(on).Min(), -1f, "it swings back past upright, once");
            Assert.AreEqual(0f, body.Last(), 0.1f);
        }

        [Test]
        public void Body_IsThrownBack_WhenTheRunIsTurnedRound()
        {
            var feet = new Feet(t);
            feet.Run(_ => Vector3.forward, Vector3.forward, 1.5f);
            var (body, _) = feet.Run(_ => Vector3.back, Vector3.back, 1.5f);
            Assert.Less(body.Min(), -7f, "the body goes on the old way while the feet turn");
            int turned = Mathf.RoundToInt(2f * t.accelTime / Dt); // to a stop, and up to speed the other way
            Assert.Less(body.Take(turned - 2).Max(), 0f, "and stays behind them until they are up to speed again");
            Assert.AreEqual(t.runLean, body.Last(), 0.1f, "then it is in the run the new way");
        }

        [Test]
        public void Body_HangsOutOfASideStep_ButLeansIntoATurnThatIsHeld()
        {
            // From a stand, off to the right: the body stays where it was
            var (side, _) = new Feet(t).Run(_ => Vector3.right, Vector3.right, 0.2f);
            Assert.Less(side.Min(), -4f);

            // Round a circle of two seconds, either way: the body leans to the inside, as a runner does
            foreach (float way in new[] { 1f, -1f })
            {
                var feet = new Feet(t);
                feet.Run(_ => Vector3.forward, Vector3.forward, 1.5f);
                feet.Run(time => new Vector3(way * Mathf.Sin(Mathf.PI * time), 0f, Mathf.Cos(Mathf.PI * time)), Vector3.zero, 1.5f);
                Vector3 inside = way * Vector3.Cross(Vector3.up, feet.velocity).normalized;
                Assert.Greater(Vector3.Dot(feet.sway.Body, inside), 2f, way > 0f ? "turning right" : "turning left");
            }
        }

        [Test]
        public void Head_HangsFurther_AndComesLater_ThanTheBody()
        {
            var (body, head) = new Feet(t).Run(_ => Vector3.forward, Vector3.forward, 1.5f);
            Assert.Less(head.Min(), body.Min() - 1f);
            Assert.Greater(head.IndexOf(head.Min()), body.IndexOf(body.Min()));
            Assert.AreEqual(body.Last(), head.Last(), 0.2f, "in a steady run the head sits square on the body");
        }

        [Test]
        public void Body_SwaysTheSame_AtThirtyFramesASecond_AsAtTwoHundredAndForty()
        {
            var slow = new Feet(t);
            var fast = new Feet(t);
            slow.Run(_ => Vector3.forward, Vector3.forward, 0.3f, 1f / 30f);
            fast.Run(_ => Vector3.forward, Vector3.forward, 0.3f, 1f / 240f);
            Assert.AreEqual(fast.sway.Body.z, slow.sway.Body.z, 0.3f);
            Assert.AreEqual(fast.sway.Head.z, slow.sway.Head.z, 0.3f);
        }

        [Test]
        public void Body_IsNotThrownAbout_ByTheJumpOfARespawn()
        {
            // Twenty metres in one frame, then still again: the two jolts are capped and undo each other
            var sway = new BodySway();
            sway.Step(Vector3.forward * 20f / Dt, Vector3.forward, 0f, t, Dt);
            float most = 0f;
            for (int i = 0; i < 60; i++)
            {
                sway.Step(Vector3.zero, Vector3.forward, 0f, t, Dt);
                most = Mathf.Max(most, sway.Head.magnitude);
            }
            Assert.Less(most, 1.5f);
        }

        [Test]
        public void Skid_NeedsSpeed_AndTheStickThrownBack()
        {
            Vector3 run = Vector3.forward * t.runSpeed;
            Assert.IsTrue(MoveMath.Skids(run, Vector3.back, false, t));
            Assert.IsTrue(MoveMath.Skids(run, Quaternion.Euler(0f, 150f, 0f) * Vector3.forward, false, t), "back and a little to the side");
            Assert.IsFalse(MoveMath.Skids(run * 0.4f, Vector3.back, false, t), "too slow to skid");
            Assert.IsFalse(MoveMath.Skids(run, Vector3.right, false, t), "a side step is no skid");
            Assert.IsFalse(MoveMath.Skids(run, Vector3.zero, false, t), "letting go of the stick is a stop");
        }

        [Test]
        public void Skid_Lasts_UntilTheFeetHaveStoppedGoingTheOldWay()
        {
            Assert.IsTrue(MoveMath.Skids(Vector3.forward * 0.5f, Vector3.back, true, t), "still sliding the old way, slowly");
            Assert.IsFalse(MoveMath.Skids(Vector3.forward * 0.5f, Vector3.back, false, t), "but that speed does not start one");
            Assert.IsFalse(MoveMath.Skids(Vector3.back * 0.5f, Vector3.back, true, t), "the feet have turned");
            Assert.IsFalse(MoveMath.Skids(Vector3.forward * 3f, Vector3.zero, true, t), "the stick is let go");
        }

        [Test]
        public void Stride_ShortensWithTheSpeed_ButLessThanTheSpeedDoes()
        {
            Assert.AreEqual(0f, MoveMath.Stride(0f), 0.0001f);
            Assert.AreEqual(0.5f, MoveMath.Stride(0.25f), 0.0001f, "at a quarter of the speed, steps half as long at half the pace");
            Assert.AreEqual(1f, MoveMath.Stride(1f), 0.0001f);
            Assert.AreEqual(1f, MoveMath.Stride(3f), 0.0001f, "never longer than the run's own");
        }
    }
}
