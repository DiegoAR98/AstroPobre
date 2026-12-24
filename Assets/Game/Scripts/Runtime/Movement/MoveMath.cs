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

        /// <summary>Stick direction on the ground plane, relative to the camera's yaw.</summary>
        public static Vector3 CameraRelative(Vector2 stick, float cameraYawDegrees)
        {
            return Quaternion.Euler(0f, cameraYawDegrees, 0f) * new Vector3(stick.x, 0f, stick.y);
        }
    }
}
