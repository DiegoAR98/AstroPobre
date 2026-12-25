using UnityEngine;

namespace TinkerTrek
{
    /// <summary>
    /// The look of the body over the feet: a weight on a spring. When the feet gain speed the body hangs back, when
    /// they stop it rocks on, and it swings back over them with one pass. A turn that is held is leaned into. The head
    /// and cap are a second, softer weight, so they hang further and come last. No scene access: the speed of the
    /// feet comes in, leans come out. A lean is in world space: it points where the top goes, and its length is degrees.
    /// </summary>
    public class BodySway
    {
        public Vector3 Body { get; private set; }
        public Vector3 Head { get; private set; }

        Vector3 bodySpeed, headSpeed, last;
        float bank;

        /// <param name="velocity">Of the feet over the world, flat.</param>
        /// <param name="facing">Where the hero looks, flat.</param>
        /// <param name="lean">Degrees the run or the hover leans the body the way it faces.</param>
        public void Step(Vector3 velocity, Vector3 facing, float lean, MoveTuning t, float dt)
        {
            // A jolt is capped, so the jump of a respawn is two short pushes that undo each other
            Vector3 push = Vector3.ClampMagnitude((velocity - last) / dt, t.bodyPushMax);
            Vector3 heading = (velocity + last).normalized;
            Vector3 right = new Vector3(heading.z, 0f, -heading.x);
            last = velocity;

            // A turn that lasts is leaned into, as a runner leans; a side step is over before that lean has grown.
            // It is kept as one number across the heading: kept as a direction it would trail behind a turning hero.
            float pull = Vector3.Dot(push, right) * Mathf.Clamp01(velocity.magnitude / t.runSpeed);
            bank = Mathf.Lerp(bank, pull * (t.bankLean + t.bodyHang), 1f - Mathf.Exp(-dt / t.bankTime));

            Vector3 posture = facing * lean + right * bank;
            Body = Swing(Body, ref bodySpeed, Vector3.ClampMagnitude(posture - push * t.bodyHang, t.bodyLeanMax), t.bodySpring, t.bodyDamping, dt);
            Head = Swing(Head, ref headSpeed, Vector3.ClampMagnitude(posture - push * t.headHang, t.bodyLeanMax + t.headLeanMax), t.headSpring, t.headDamping, dt);
        }

        static Vector3 Swing(Vector3 at, ref Vector3 speed, Vector3 goal, float hz, float damping, float dt)
        {
            MoveMath.Spring(ref at.x, ref speed.x, goal.x, hz, damping, dt);
            MoveMath.Spring(ref at.z, ref speed.z, goal.z, hz, damping, dt);
            return at;
        }
    }
}
