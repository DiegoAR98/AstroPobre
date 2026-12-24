using System;
using UnityEngine;

namespace TinkerTrek
{
    /// <summary>
    /// Kinematic character motor on a CharacterController. Runs in Update with a clamped delta time.
    /// Owns: camera-relative run, jump (coyote time, buffer, early-release cut, apex hang),
    /// hover, spin, ground snapping and riding moving platforms.
    /// </summary>
    [RequireComponent(typeof(CharacterController))]
    [DefaultExecutionOrder(-10)]
    public class PlayerMotor : MonoBehaviour
    {
        public MoveTuning tuning = new MoveTuning();
        public Transform cameraTransform;
        public LayerMask groundMask = ~0;

        public Vector3 Velocity { get; private set; }
        public bool Grounded { get; private set; }
        public bool Hovering { get; private set; }
        public bool Spinning => spinTimer > 0f;
        public float LastGroundedY { get; private set; }
        public float HoverLeft01 => hoverUsed && !Hovering ? 0f : 1f - Mathf.Clamp01(hoverElapsed / tuning.hoverDuration);
        public Vector3 MoveInput { get; private set; } // world space, magnitude 0..1
        public bool Frozen { get; set; }
        public bool Knocked { get; private set; }
        /// <summary>Set each frame by the belt under the hero; carries them while grounded.</summary>
        public Vector3 Belt { get; set; }

        public event Action Jumped;
        public event Action<float> Landed;      // fall speed, positive
        public event Action HoverStarted;
        public event Action HoverEnded;
        public event Action SpinStarted;
        public event Action Bounced;

        CharacterController cc;
        float vy;
        Vector3 horizontal;
        float lastGroundedTime = -10f;
        float lastJumpPressTime = -10f;
        bool jumping;          // rising from a jump whose cut is still available
        bool jumpConsumed;     // the ground or coyote jump was used for this airtime
        bool hoverUsed;
        float hoverElapsed;
        float spinTimer;
        float spinCooldown;
        bool spinPopUsed;
        float clock;           // own clock: advances by the clamped delta time

        Transform platform;
        Vector3 platformLocalPoint;
        Vector3 platformVelocity;

        void Awake()
        {
            cc = GetComponent<CharacterController>();
            cc.slopeLimit = tuning.slopeLimit;
            cc.stepOffset = tuning.stepOffset;
            cc.minMoveDistance = 0f;
            LastGroundedY = transform.position.y;
        }

        void Update()
        {
            float dt = Mathf.Min(Time.deltaTime, 1f / 30f);
            if (dt <= 0f) return;
            clock += dt;
            Step(PlayerInput.Read(), dt);
        }

        public void Step(InputFrame input, float dt)
        {
            var t = tuning;
            if (Frozen)
            {
                horizontal = Vector3.zero;
                input = default;
            }

            RidePlatform(dt);

            // Wanted direction, relative to the camera
            Vector2 stick = MoveMath.Stick(input.move, t.stickInner, t.stickOuter, t.stickExponent);
            float camYaw = cameraTransform != null ? cameraTransform.eulerAngles.y : 0f;
            MoveInput = MoveMath.CameraRelative(stick, camYaw);

            if (input.jumpDown) lastJumpPressTime = clock;
            bool buffered = clock - lastJumpPressTime <= t.jumpBuffer;
            bool canGroundJump = !jumpConsumed && (Grounded || clock - lastGroundedTime <= t.coyoteTime);

            // Jump
            if (buffered && canGroundJump)
            {
                if (horizontal.magnitude < t.runSpeed * 0.2f && MoveInput.sqrMagnitude > 0.5f)
                    horizontal = MoveInput.normalized * (t.runSpeed * t.standingJumpSpeedShare);
                vy = t.JumpSpeed + Mathf.Max(0f, platformVelocity.y);
                horizontal += new Vector3(platformVelocity.x, 0f, platformVelocity.z) + Belt;
                Grounded = false;
                jumping = true;
                jumpConsumed = true;
                lastJumpPressTime = -10f;
                platform = null;
                Jumped?.Invoke();
            }
            // Hover: a fresh press in the air, unless the ground is about to arrive (then the buffer takes it)
            else if (input.jumpDown && !Grounded && !canGroundJump && !hoverUsed && !Hovering && !LandingSoon())
            {
                Hovering = true;
                hoverUsed = true;
                hoverElapsed = 0f;
                jumping = false;
                lastJumpPressTime = -10f;
                HoverStarted?.Invoke();
            }

            // Early release cuts the rise
            if (jumping && !input.jumpHeld && vy > 0f)
            {
                vy *= t.jumpCutMul;
                jumping = false;
            }
            if (vy <= 0f) jumping = false;

            // Spin
            spinCooldown -= dt;
            if (spinTimer > 0f) spinTimer -= dt;
            if (input.spinDown && spinCooldown <= 0f)
            {
                spinTimer = t.spinActive;
                spinCooldown = t.spinCooldown;
                if (!Grounded && !spinPopUsed)
                {
                    spinPopUsed = true;
                    vy = Mathf.Max(vy, t.spinAirPop);
                    if (Hovering) EndHover();
                }
                SpinStarted?.Invoke();
            }

            // Horizontal
            float maxSpeed = t.runSpeed * (Hovering ? t.hoverSpeedShare : 1f);
            Vector3 wanted = MoveInput * maxSpeed;
            float accel = t.GroundAccel * (Grounded ? 1f : t.airAccelFactor);
            float decel = t.GroundDecel * (Grounded ? 1f : t.airDecelFactor);
            horizontal = MoveMath.Horizontal(horizontal, wanted, accel, decel, dt);

            // Vertical
            if (Hovering)
            {
                hoverElapsed += dt;
                vy = MoveMath.HoverVy(hoverElapsed, t);
                if (!input.jumpHeld || hoverElapsed >= t.hoverDuration) EndHover();
            }
            else if (!Grounded)
            {
                vy -= MoveMath.GravityFor(vy, input.jumpHeld, t) * dt;
                if (vy < -t.terminalFall) vy = -t.terminalFall;
            }

            // Move
            bool wasGrounded = Grounded;
            float fallSpeed = -vy;
            Vector3 delta = horizontal * dt;
            if (!Grounded) delta.y = vy * dt;
            else delta += Belt * dt;
            Belt = Vector3.zero;
            CollisionFlags flags = cc.Move(delta);

            if ((flags & CollisionFlags.Above) != 0 && vy > 0f)
            {
                vy = 0f;
                jumping = false;
            }

            // Ground: stay glued while walking, land while falling
            bool found = false;
            RaycastHit hit = default;
            if (vy <= 0.01f)
            {
                float reach = wasGrounded ? t.snapDistance : 0.06f;
                found = ProbeGround(reach, out hit);
                if (found && hit.distance > 0.001f) cc.Move(Vector3.down * hit.distance);
            }

            if (found)
            {
                Grounded = true;
                lastGroundedTime = clock;
                LastGroundedY = transform.position.y;
                vy = 0f;
                jumpConsumed = false;
                hoverUsed = false;
                hoverElapsed = 0f;
                spinPopUsed = false;
                if (Hovering) EndHover();
                AttachPlatform(hit);
                Knocked = false;
                if (!wasGrounded) Landed?.Invoke(fallSpeed);
            }
            else
            {
                if (wasGrounded && !jumpConsumed)
                {
                    // Walked off an edge: keep the platform's push
                    horizontal += new Vector3(platformVelocity.x, 0f, platformVelocity.z);
                }
                Grounded = false;
                platform = null;
            }

            Velocity = new Vector3(horizontal.x, vy, horizontal.z);

            // Face where we are going
            Vector3 face = MoveInput.sqrMagnitude > 0.01f ? MoveInput : Vector3.zero;
            if (face != Vector3.zero)
            {
                Quaternion want = Quaternion.LookRotation(face, Vector3.up);
                transform.rotation = Quaternion.RotateTowards(transform.rotation, want, t.turnRate * dt);
            }
        }

        /// <summary>Upward bounce off something stomped. Gives the hover and the air spin back.</summary>
        public void Bounce()
        {
            Lift(tuning.JumpSpeed * tuning.stompBounceShare);
            Bounced?.Invoke();
        }

        /// <summary>Thrown upward to about <paramref name="height"/> metres, as off a bounce pad.</summary>
        public void Launch(float height)
        {
            Lift(Mathf.Sqrt(2f * tuning.Gravity * height));
            Bounced?.Invoke();
        }

        /// <summary>A small hop from taking a hit.</summary>
        /// <summary>The hop after a hit. Until the hero lands again it does not count as a stomp.</summary>
        public void Knock()
        {
            Lift(5f);
            Knocked = true;
        }

        void Lift(float speed)
        {
            vy = speed;
            Grounded = false;
            jumping = false;
            jumpConsumed = true;
            hoverUsed = false;
            hoverElapsed = 0f;
            spinPopUsed = false;
            if (Hovering) EndHover();
        }

        public void Teleport(Vector3 position, Quaternion rotation)
        {
            Knocked = false;
            cc.enabled = false;
            transform.SetPositionAndRotation(position, rotation);
            cc.enabled = true;
            horizontal = Vector3.zero;
            vy = 0f;
            Velocity = Vector3.zero;
            platform = null;
            jumping = false;
            lastGroundedTime = -10f; // no coyote jump out of a teleport
            lastJumpPressTime = -10f;
            if (Hovering) EndHover();
            LastGroundedY = position.y;
        }

        void EndHover()
        {
            Hovering = false;
            HoverEnded?.Invoke();
        }

        bool LandingSoon()
        {
            if (vy >= 0f) return false;
            return ProbeGround(tuning.landingGrace, out _);
        }

        bool ProbeGround(float reach, out RaycastHit hit)
        {
            float r = cc.radius * 0.95f;
            Vector3 origin = transform.position + cc.center + Vector3.down * (cc.height * 0.5f - cc.radius) + Vector3.up * 0.05f;
            float dist = reach + 0.05f + cc.skinWidth;
            if (Physics.SphereCast(origin, r, Vector3.down, out hit, dist, groundMask, QueryTriggerInteraction.Ignore)
                && Vector3.Angle(hit.normal, Vector3.up) <= tuning.slopeLimit + 0.5f)
            {
                hit.distance = Mathf.Max(0f, hit.distance - 0.05f - cc.skinWidth);
                return true;
            }
            return false;
        }

        void AttachPlatform(RaycastHit hit)
        {
            Transform p = hit.collider.GetComponentInParent<MovingPlatform>()?.transform;
            if (p != platform)
            {
                platform = p;
                platformVelocity = Vector3.zero;
            }
            if (platform != null) platformLocalPoint = platform.InverseTransformPoint(transform.position);
        }

        void RidePlatform(float dt)
        {
            if (platform == null)
            {
                platformVelocity = Vector3.zero;
                return;
            }
            Physics.SyncTransforms();
            Vector3 delta = platform.TransformPoint(platformLocalPoint) - transform.position;
            platformVelocity = delta / dt;
            if (delta.sqrMagnitude > 0f) cc.Move(delta);
        }
    }
}
