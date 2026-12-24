using UnityEngine;

namespace TinkerTrek
{
    /// <summary>
    /// Third-person orbit camera. It does not follow every jump: height tracks the last ground the hero
    /// stood on until they leave a dead zone. It drifts behind the hero when the stick is left alone,
    /// and pulls in quickly, out slowly, when something is in the way.
    /// </summary>
    [DefaultExecutionOrder(100)]
    public class OrbitCamera : MonoBehaviour
    {
        public PlayerMotor target;
        public float distance = 6.5f;
        public float pivotHeight = 0.9f;
        public float pitch = 20f;
        public float yaw;
        public float minPitch = -10f, maxPitch = 60f;
        public float yawSpeed = 180f, pitchSpeed = 110f;
        public float stickRamp = 0.18f;
        public float mouseSensitivity = 0.12f;
        public float dampXZ = 0.15f, dampYGround = 0.25f, dampYAir = 0.5f;
        public float deadZoneUp = 1.5f, deadZoneDown = 0.5f;
        public float lookAhead = 1.2f, lookAheadTime = 0.6f;
        public float recentreDelay = 1.0f, recentreSpeed = 50f;
        public float collisionRadius = 0.25f, pullInTime = 0.05f, easeOutTime = 0.4f;
        public float speedPullBack = 0.5f;
        public LayerMask collisionMask = ~0;

        Vector3 pivot, pivotVel, ahead, aheadVel;
        float yVel, lastLookTime = -10f, currentDistance, distVel, stickGain;
        float trauma;
        Vector3 shakeOffset;

        public void Shake(float amount) => trauma = Mathf.Clamp01(trauma + amount);

        public void SnapTo()
        {
            if (target == null) return;
            pivot = target.transform.position + Vector3.up * pivotHeight;
            pivotVel = aheadVel = ahead = Vector3.zero;
            yVel = 0f;
            currentDistance = distance;
            Apply(0f);
        }

        void Start()
        {
            currentDistance = distance;
            SnapTo();
        }

        void LateUpdate()
        {
            if (target == null) return;
            float dt = Time.unscaledDeltaTime > 0f ? Mathf.Min(Time.deltaTime, 1f / 30f) : 0f;
            if (dt <= 0f) return;
            InputFrame input = PlayerInput.Read();

            // Stick look ramps up so small corrections stay small
            Vector2 look = input.look.magnitude > 0.15f ? input.look : Vector2.zero;
            bool looking = look != Vector2.zero || input.lookDelta.sqrMagnitude > 0.01f;
            stickGain = Mathf.MoveTowards(stickGain, look != Vector2.zero ? 1f : 0f, dt / stickRamp);
            yaw += look.x * yawSpeed * stickGain * dt + input.lookDelta.x * mouseSensitivity;
            pitch -= look.y * pitchSpeed * stickGain * dt + input.lookDelta.y * mouseSensitivity;
            pitch = Mathf.Clamp(pitch, minPitch, maxPitch);
            if (looking) lastLookTime = Time.unscaledTime;

            // Drift behind the hero when running sideways to the view, never when running at the camera
            Vector3 v = target.Velocity; v.y = 0f;
            if (Time.unscaledTime - lastLookTime > recentreDelay && v.magnitude > 1.5f)
            {
                float moveYaw = Mathf.Atan2(v.x, v.z) * Mathf.Rad2Deg;
                float diff = Mathf.DeltaAngle(yaw, moveYaw);
                if (Mathf.Abs(diff) < 135f)
                {
                    float rate = recentreSpeed * Mathf.Clamp01(Mathf.Abs(diff) / 60f) * Mathf.Clamp01(v.magnitude / 6f);
                    yaw = Mathf.MoveTowardsAngle(yaw, moveYaw, rate * dt);
                }
            }

            // Pivot follows with a vertical dead zone
            Vector3 p = target.transform.position;
            float wantY = p.y;
            if (!target.Grounded)
            {
                float g = target.LastGroundedY;
                wantY = p.y > g + deadZoneUp ? p.y - deadZoneUp : p.y < g - deadZoneDown ? p.y + deadZoneDown : g;
            }
            Vector3 want = new Vector3(p.x, wantY + pivotHeight, p.z);
            Vector3 flat = Vector3.SmoothDamp(new Vector3(pivot.x, 0f, pivot.z), new Vector3(want.x, 0f, want.z), ref pivotVel, dampXZ, Mathf.Infinity, dt);
            float y = Mathf.SmoothDamp(pivot.y, want.y, ref yVel, target.Grounded ? dampYGround : dampYAir, Mathf.Infinity, dt);
            pivot = new Vector3(flat.x, y, flat.z);

            ahead = Vector3.SmoothDamp(ahead, v / Mathf.Max(0.01f, target.tuning.runSpeed) * lookAhead, ref aheadVel, lookAheadTime, Mathf.Infinity, dt);

            Apply(dt);
        }

        void Apply(float dt)
        {
            Quaternion rot = Quaternion.Euler(pitch, yaw, 0f);
            Vector3 back = rot * Vector3.back;

            float speed01 = target != null ? Mathf.Clamp01(new Vector2(target.Velocity.x, target.Velocity.z).magnitude / target.tuning.runSpeed) : 0f;
            float wantDist = distance + speedPullBack * speed01;

            // Collision is tested from the real pivot, not the look-ahead point
            if (Physics.SphereCast(pivot, collisionRadius, back, out RaycastHit hit, wantDist, collisionMask, QueryTriggerInteraction.Ignore))
                wantDist = Mathf.Max(0.8f, hit.distance);
            currentDistance = dt <= 0f
                ? wantDist
                : Mathf.SmoothDamp(currentDistance, wantDist, ref distVel, wantDist < currentDistance ? pullInTime : easeOutTime, Mathf.Infinity, dt);

            // Shake: squared trauma, decays quickly
            if (dt > 0f) trauma = Mathf.Max(0f, trauma - dt * 3f);
            float s = trauma * trauma;
            float n = Time.unscaledTime * 35f;
            shakeOffset = new Vector3(Mathf.PerlinNoise(n, 0f) - 0.5f, Mathf.PerlinNoise(0f, n) - 0.5f, 0f) * (0.25f * s);

            transform.position = pivot + ahead + back * currentDistance + rot * shakeOffset;
            transform.rotation = rot * Quaternion.Euler(0f, 0f, (Mathf.PerlinNoise(n, n) - 0.5f) * 2f * s);
        }
    }
}
