using UnityEngine;

namespace TinkerTrek
{
    /// <summary>Movement rules with no scene access, so EditMode tests can pin them.</summary>
    public static class MoveMath
    {
        /// <summary>
        /// Scaled radial deadzone: zero inside <paramref name="inner"/>, one at <paramref name="outer"/>,
        /// with no step at the inner edge, then a response curve on the magnitude.
        /// </summary>
        public static Vector2 Stick(Vector2 raw, float inner, float outer, float exponent)
        {
            float m = raw.magnitude;
            if (m <= inner) return Vector2.zero;
            float t = Mathf.Clamp01((m - inner) / (outer - inner));
            return raw / m * Mathf.Pow(t, exponent);
        }

        /// <summary>Gravity (positive, m/s²) for this moment of a jump or fall.</summary>
        public static float GravityFor(float vy, bool jumpHeld, MoveTuning t)
        {
            float g = t.Gravity;
            if (jumpHeld && Mathf.Abs(vy) < t.apexThreshold) return g * t.apexHangMul;
            if (vy < 0f) return g * t.fallGravityMul;
            return g;
        }

        /// <summary>Moves horizontal velocity toward the wanted one: accel when there is input, decel when not.</summary>
        public static Vector3 Horizontal(Vector3 current, Vector3 wanted, float accel, float decel, float dt)
        {
            float rate = wanted.sqrMagnitude > 0.0001f ? accel : decel;
            return Vector3.MoveTowards(current, wanted, rate * dt);
        }

        /// <summary>Vertical speed during a hover, easing from the start kick to a slow sink.</summary>
        public static float HoverVy(float elapsed, MoveTuning t)
        {
            float k = Mathf.Clamp01(elapsed / t.hoverDuration);
            return Mathf.Lerp(t.hoverStartVy, t.hoverEndVy, k);
        }

        /// <summary>
        /// One step of a damped spring toward <paramref name="goal"/>, exact for any step, so a swing looks the same at
        /// every frame rate. It swings <paramref name="hz"/> times a second; with <paramref name="damping"/> 0 it never
        /// settles, toward 1 it comes back without passing the goal.
        /// </summary>
        public static void Spring(ref float at, ref float speed, float goal, float hz, float damping, float dt)
        {
            float w = 2f * Mathf.PI * hz, z = Mathf.Clamp(damping, 0f, 0.99f);
            float wd = w * Mathf.Sqrt(1f - z * z);
            float a = at - goal, b = (speed + z * w * a) / wd;
            float e = Mathf.Exp(-z * w * dt), c = Mathf.Cos(wd * dt), s = Mathf.Sin(wd * dt);
            at = goal + e * (a * c + b * s);
            speed = e * ((b * wd - z * w * a) * c - (a * wd + z * w * b) * s);
        }

        /// <summary>
        /// A skid: on the way one way at speed, the stick thrown back the other. It lasts until the feet have stopped
        /// going the old way. It is a look only: the motor turns the hero round the same with it or without.
        /// </summary>
        public static bool Skids(Vector3 velocity, Vector3 input, bool skidding, MoveTuning t)
        {
            if (input.sqrMagnitude < 0.01f || Vector3.Dot(velocity, input) >= 0f) return false;
            return skidding || (velocity.magnitude >= t.runSpeed * t.skidSpeedShare && Vector3.Angle(velocity, input) >= t.skidAngle);
        }

        /// <summary>
        /// Share of the run's stride the legs take at this share of the run speed. Steps shorten and slow together,
        /// each by the square root, so the feet keep to the ground covered at a walk as they do at a run.
        /// </summary>
        public static float Stride(float speed01) => Mathf.Sqrt(Mathf.Clamp01(speed01));

        /// <summary>Stick direction on the ground plane, relative to the camera's yaw.</summary>
        public static Vector3 CameraRelative(Vector2 stick, float cameraYawDegrees)
        {
            return Quaternion.Euler(0f, cameraYawDegrees, 0f) * new Vector3(stick.x, 0f, stick.y);
        }
    }
}
