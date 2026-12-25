using UnityEngine;

namespace TinkerTrek
{
    /// <summary>
    /// Third-person orbit camera. It does not follow every jump: height tracks the last ground the hero
    /// stood on until they leave a dead zone. It drifts behind the hero when the stick is left alone,
    /// and pulls in quickly, out slowly, when something is in the way.
    /// Over the board of a puzzle it becomes a lookout: it rises, squares up to the board and stands back until
    /// all of it is in frame. When a puzzle comes right it glances over at what woke. The stick stays live through both.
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
        public float yawSpeed = 130f, pitchSpeed = 80f;
        public float stickRamp = 0.25f;
        public float mouseSensitivity = 0.12f;
        public float dampXZ = 0.22f, dampYGround = 0.35f, dampYAir = 0.6f;
        public float deadZoneUp = 1.5f, deadZoneDown = 0.5f;
        public float lookAhead = 1.2f, lookAheadTime = 0.8f;
        public float recentreDelay = 1.3f, recentreSpeed = 35f;
        public float collisionRadius = 0.25f, pullInTime = 0.05f, easeOutTime = 0.4f;
        public float speedPullBack = 0.5f;
        public LayerMask collisionMask = ~0;
        public float lookoutTime = 0.9f;        // to rise over a board, and to come back down from it
        public float farthest = 26f;            // a lookout or a glance never stands further back than this
        public float headroom = 2.8f;           // a hero higher than this over a board takes the lookout up with them: a full jump does not
        public float glanceIn = 0.45f, glanceHold = 1f, glanceOut = 0.6f, glancePitch = 38f;

        Vector3 pivot, pivotVel, ahead, aheadVel;
        float yVel, lastLookTime = -10f, currentDistance, distVel, stickGain;
        float trauma;
        Vector3 shakeOffset;

        Camera lens;
        PuzzleSite board, shown;    // the lookout the hero stands on, and the last one, which the camera may still be coming down from
        float rise, riseFrom, pitchFrom, homePitch;
        bool autoPitch, autoYaw;    // the camera turns by itself on the way up and down, until the player takes the stick
        Vector3 glanceAt;
        float glance = -1f;         // seconds into a glance; negative when there is none

        /// <summary>1 when the camera stands over a board, 0 when it follows the hero.</summary>
        public float Rise => rise;
        public bool Glancing => glance >= 0f;

        public void Shake(float amount) => trauma = Mathf.Clamp01(trauma + amount);

        /// <summary>A lookout says when the hero steps onto its board and when they step off.</summary>
        public void Lookout(PuzzleSite site, bool on)
        {
            if (on ? board == site : board != site) return;
            if (on && rise <= 0f) homePitch = pitch;
            board = on ? site : null;
            if (on) shown = site;
            riseFrom = rise;
            pitchFrom = pitch;
            autoPitch = autoYaw = true;
        }

        /// <summary>A look at something that has just changed: the camera leans over to it, holds, and comes back.</summary>
        public void Glance(Vector3 at)
        {
            glanceAt = at;
            glance = glance < 0f ? 0f : Mathf.Min(glance, glanceIn);
        }

        public void SnapTo()
        {
            if (target == null) return;
            pivot = target.transform.position + Vector3.up * pivotHeight;
            pivotVel = aheadVel = ahead = Vector3.zero;
            yVel = 0f;
            // The hero may have been put down somewhere else: no lookout or glance carries over
            if (board != null && !board.Holds(target.transform.position, 0f)) board = null;
            if (board == null && rise > 0f) pitch = homePitch;
            rise = board != null ? 1f : 0f;
            glance = -1f;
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

            // On the way up to a lookout the camera tilts down at the board and squares up to it; on the way back it
            // tilts to where it was. Either stops as soon as the player turns the camera that way themselves.
            float goal = board != null ? 1f : 0f;
            if (rise != goal)
            {
                if (look.y != 0f || Mathf.Abs(input.lookDelta.y) > 0.1f) autoPitch = false;
                if (look.x != 0f || Mathf.Abs(input.lookDelta.x) > 0.1f) autoYaw = false;
                rise = Mathf.MoveTowards(rise, goal, dt / lookoutTime);
                float done = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(riseFrom, goal, rise));
                if (autoPitch) pitch = Mathf.Lerp(pitchFrom, board != null ? board.lookPitch : homePitch, done);
                if (autoYaw && board != null) yaw = Mathf.MoveTowardsAngle(yaw, Mathf.Round(yaw / 90f) * 90f, 90f * dt);
            }

            // Drift behind the hero when running sideways to the view, never when running at the camera,
            // and never over a board, where the view should hold still
            Vector3 v = target.Velocity; v.y = 0f;
            if (rise <= 0f && Time.unscaledTime - lastLookTime > recentreDelay && v.magnitude > 1.5f)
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
            float speed01 = target != null ? Mathf.Clamp01(new Vector2(target.Velocity.x, target.Velocity.z).magnitude / target.tuning.runSpeed) : 0f;
            Vector3 about = pivot, lead = ahead; // what the camera turns about, and how far it looks ahead of that
            float wantDist = distance + speedPullBack * speed01, tilt = pitch;

            // Something in the way pulls the camera that follows the hero in. It is tested from the real pivot, not the
            // look-ahead point. A lookout and a glance stand high over open ground, and are left as they are: what
            // stands on a board would otherwise pull them in whenever they turn about a point beside it.
            if (Physics.SphereCast(pivot, collisionRadius, Quaternion.Euler(pitch, yaw, 0f) * Vector3.back, out RaycastHit hit, wantDist, collisionMask, QueryTriggerInteraction.Ignore))
                wantDist = Mathf.Max(0.8f, hit.distance);

            // Over a board: from as far back as takes all four corners in. The near edge of a board fills more of the
            // frame than the far edge, so the camera turns about a point on the near side of the middle: both edges
            // then meet the frame at the same distance, which is the least there is.
            float over = Mathf.SmoothStep(0f, 1f, rise);
            if (over > 0f && shown != null)
            {
                Frame(out float top, out float bottom, out _);
                Vector3 forward = Quaternion.Euler(0f, yaw, 0f) * Vector3.forward;
                float reach = Mathf.Abs(forward.x) * shown.half.x + Mathf.Abs(forward.z) * shown.half.y; // half the board, along the view
                float sin = Mathf.Sin(tilt * Mathf.Deg2Rad), cos = Mathf.Cos(tilt * Mathf.Deg2Rad);
                float near = sin > 0.2f ? Mathf.Clamp((2f * cos + sin / bottom - sin / top) / (sin / top + sin / bottom), 0f, 0.45f) : 0.45f;
                Vector3 middle = shown.Focus + Vector3.up * pivotHeight - forward * (reach * near);
                float fit = distance;
                for (int i = 0; i < 4; i++)
                    fit = Mathf.Max(fit, Need(middle, shown.Focus + new Vector3(i % 2 == 0 ? -shown.half.x : shown.half.x, 0f, i < 2 ? -shown.half.y : shown.half.y), tilt));
                // A hero thrown high over the board takes the view up with them, a little faster than they climb, so
                // that at the top of the throw there is room over their head
                if (target != null) middle.y += Mathf.Max(0f, target.transform.position.y - shown.Focus.y - headroom) * 1.25f;
                about = Vector3.Lerp(about, middle, over);
                lead *= 1f - over;
                wantDist = Mathf.Lerp(wantDist, Mathf.Min(fit, farthest), over);
            }

            // A glance: about a point between the hero and what woke, from where both are in frame
            if (glance >= 0f && target != null)
            {
                glance += dt;
                float g = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(Mathf.Min(glance / glanceIn, (glanceIn + glanceHold + glanceOut - glance) / glanceOut)));
                Vector3 hero = target.transform.position + Vector3.up * pivotHeight;
                Vector3 between = Vector3.Lerp(hero, glanceAt, 0.72f);
                float lookTilt = Mathf.Max(tilt, glancePitch);
                float fit = Mathf.Max(wantDist, Mathf.Max(Need(between, hero, lookTilt), Need(between, glanceAt, lookTilt)) + 2f);
                about = Vector3.Lerp(about, between, g);
                lead *= 1f - g;
                wantDist = Mathf.Lerp(wantDist, Mathf.Min(fit, farthest), g);
                tilt = Mathf.Lerp(tilt, lookTilt, g);
                if (glance >= glanceIn + glanceHold + glanceOut) glance = -1f;
            }

            Quaternion rot = Quaternion.Euler(tilt, yaw, 0f);
            Vector3 back = rot * Vector3.back;
            currentDistance = dt <= 0f
                ? wantDist
                : Mathf.SmoothDamp(currentDistance, wantDist, ref distVel, wantDist < currentDistance ? pullInTime : easeOutTime, Mathf.Infinity, dt);

            // Shake: squared trauma, decays quickly
            if (dt > 0f) trauma = Mathf.Max(0f, trauma - dt * 3f);
            float s = trauma * trauma;
            float n = Time.unscaledTime * 35f;
            shakeOffset = new Vector3(Mathf.PerlinNoise(n, 0f) - 0.5f, Mathf.PerlinNoise(0f, n) - 0.5f, 0f) * (0.25f * s);

            transform.position = about + lead + back * currentDistance + rot * shakeOffset;
            transform.rotation = rot * Quaternion.Euler(0f, 0f, (Mathf.PerlinNoise(n, n) - 0.5f) * 2f * s);
        }

        /// <summary>
        /// How much of the picture a board may fill, as the tangent of the angle from the middle of the view to its
        /// top, to its bottom and to either side: room is left for the counters above and for the hint line below.
        /// </summary>
        void Frame(out float top, out float bottom, out float side)
        {
            if (lens == null) lens = GetComponent<Camera>();
            float half = Mathf.Tan((lens != null ? lens.fieldOfView : 58f) * 0.5f * Mathf.Deg2Rad);
            top = half * 0.84f;
            bottom = half * 0.78f;
            side = half * (lens != null ? lens.aspect : 16f / 9f) * 0.92f;
        }

        /// <summary>
        /// How far back from <paramref name="about"/> the camera has to stand, at this tilt and the yaw it has, for a
        /// point of the world to be in frame.
        /// </summary>
        float Need(Vector3 about, Vector3 point, float tilt)
        {
            Frame(out float top, out float bottom, out float side);
            float sin = Mathf.Sin(tilt * Mathf.Deg2Rad), cos = Mathf.Cos(tilt * Mathf.Deg2Rad);
            Vector3 d = Quaternion.Euler(0f, -yaw, 0f) * (point - about); // x to the side of the view, z away along the ground
            float up = d.z * sin + d.y * cos, deep = d.z * cos - d.y * sin;
            return Mathf.Max(up > 0f ? up / top : -up / bottom, Mathf.Abs(d.x) / side) - deep;
        }
    }
}
