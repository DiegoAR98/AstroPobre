using UnityEngine;

namespace TinkerTrek
{
    /// <summary>
    /// Everything that makes the motion read: squash and stretch, the sway of the body over the feet
    /// (<see cref="BodySway"/>) laid through the skeleton, a skid, the pace of the legs, a step cycle for
    /// feet and hands, the propeller, dust, sound, rumble and shake.
    /// It only reads the motor; it never changes how the hero moves.
    /// </summary>
    [DefaultExecutionOrder(10)]
    public class PlayerVisuals : MonoBehaviour
    {
        public PlayerMotor motor;
        public HeroRig rig;
        public Animator animator;          // optional: a rigged model
        public ParticleSystem dust;
        public ParticleSystem hoverSparks;
        public OrbitCamera cam;

        // Spring for squash and stretch (1 = rest)
        float stretch = 1f, stretchVel;
        float stepPhase, propSpeed, spinAngle;
        readonly BodySway sway = new BodySway();
        Vector3 lastAt;
        float run; // how far the legs are into the run, 0 to 1
        Vector3 footL0, footR0, handL0, handR0, body0, head0;
        float stepDustTimer;
        Renderer[] bodyRenderers;
        bool shown = true;

        /// <summary>The lean of the body and of the head over the feet.</summary>
        public BodySway Sway => sway;
        /// <summary>Thrown back against the run, the feet scraping.</summary>
        public bool Skidding { get; private set; }

        static readonly int RateId = Animator.StringToHash("Rate");
        static readonly int GroundedId = Animator.StringToHash("Grounded");
        static readonly int VSpeedId = Animator.StringToHash("VSpeed");
        static readonly int HoverId = Animator.StringToHash("Hover");
        static readonly int SpinId = Animator.StringToHash("Spin");
        static readonly int AirTId = Animator.StringToHash("AirT");
        static readonly int WinId = Animator.StringToHash("Win");
        static readonly int HitId = Animator.StringToHash("Hit");

        // Where the jump clip shows the rise, the apex and the way down (share of its length)
        const float AirRise = 0.30f, AirApex = 0.44f, AirFall = 0.52f;

        void Start()
        {
            if (rig != null && rig.footL != null)
            {
                footL0 = rig.footL.localPosition; footR0 = rig.footR.localPosition;
                handL0 = rig.handL.localPosition; handR0 = rig.handR.localPosition;
                body0 = rig.body.localPosition; head0 = rig.head.localPosition;
            }
            if (rig != null)
                bodyRenderers = System.Array.FindAll(rig.root.GetComponentsInChildren<Renderer>(), r => !(r is ParticleSystemRenderer));
            lastAt = motor.transform.position;
            motor.Jumped += () => { Kick(1.15f, 6f); Puff(6); Sfx.Play(Sfx.Jump); };
            motor.Bounced += () => { Kick(1.2f, 7f); Sfx.Play(Sfx.Stomp); };
            motor.Landed += OnLanded;
            motor.HoverStarted += () => { Sfx.SetHover(true); PlayerInput.Rumble(0.1f, 0f, 0.1f); if (hoverSparks) hoverSparks.Play(); };
            motor.HoverEnded += () => { Sfx.SetHover(false); if (hoverSparks) hoverSparks.Stop(); };
            motor.SpinStarted += () => { Sfx.Play(Sfx.Spin); PlayerInput.Rumble(0.15f, 0.3f, 0.08f); };
        }

        void OnLanded(float fallSpeed)
        {
            float k = Mathf.InverseLerp(3f, 20f, fallSpeed);
            Kick(Mathf.Lerp(0.9f, 0.72f, k), -3f - 6f * k);
            Puff(4 + Mathf.RoundToInt(10 * k));
            Sfx.Play(Sfx.Land, 0.5f + 0.5f * k);
            if (fallSpeed > 4f) PlayerInput.Rumble(0.2f + 0.4f * k, 0.1f + 0.2f * k, 0.06f + 0.06f * k);
            if (k > 0.6f && cam) cam.Shake(0.25f * k);
        }

        void Kick(float to, float velocity)
        {
            stretch = to;
            stretchVel = velocity;
        }

        void Puff(int count)
        {
            if (dust == null) return;
            dust.transform.position = motor.transform.position + Vector3.up * 0.05f;
            dust.Emit(count);
        }

        void LateUpdate()
        {
            if (motor == null || rig == null) return;
            float dt = Mathf.Min(Time.deltaTime, 1f / 30f);
            if (dt <= 0f)
            {
                Lean(); // paused: nothing moves, but the Animator has posed the bones again
                return;
            }

            Vector3 v = motor.Velocity;
            Vector3 flat = new Vector3(v.x, 0f, v.z);
            float speed = flat.magnitude;
            var t = motor.tuning;
            float speed01 = Mathf.Clamp01(speed / t.runSpeed);

            // Squash and stretch: damped spring back to 1, volume kept by widening as it shortens
            float accel = (1f - stretch) * 420f - stretchVel * 22f;
            stretchVel += accel * dt;
            stretch += stretchVel * dt;
            float airStretch = motor.Grounded ? 0f : Mathf.Clamp(v.y * 0.012f, -0.08f, 0.12f);
            float sy = Mathf.Clamp(stretch + Mathf.Abs(airStretch), 0.6f, 1.35f);
            float sxz = 1f / Mathf.Sqrt(sy);
            rig.root.localScale = new Vector3(sxz, sy, sxz);

            // The body sways over the feet. It answers what the feet really did, so a wall, a belt or a platform counts
            Vector3 moved = motor.transform.position - lastAt;
            lastAt = motor.transform.position;
            moved.y = 0f;
            sway.Step(moved / dt, motor.transform.forward, t.runLean * speed01 + (motor.Hovering ? t.hoverLean : 0f), t, dt);

            // Spin attack whirls the whole body
            spinAngle = motor.Spinning ? spinAngle + 1400f * dt : 0f;
            Lean();

            // A skid: thrown back against the run, the feet plant and scrape until they have stopped going the old way
            bool skid = motor.Grounded && MoveMath.Skids(flat, motor.MoveInput, Skidding, t);
            if (skid && !Skidding)
            {
                Sfx.Play(Sfx.Skid, 0.6f);
                PlayerInput.Rumble(0.15f, 0.25f, 0.12f);
                Puff(5);
                stepDustTimer = 0f;
            }
            Skidding = skid;

            // Propeller: idles, races while hovering
            float wantProp = motor.Hovering ? 2600f : motor.Grounded ? 120f + 300f * speed01 : 700f;
            propSpeed = Mathf.Lerp(propSpeed, wantProp, 1f - Mathf.Exp(-10f * dt));
            if (rig.propeller) rig.propeller.Rotate(0f, propSpeed * dt, 0f, Space.Self);

            // Blink while a hit cannot hurt
            var gm = GameManager.Instance;
            bool show = gm == null || !gm.Invulnerable || Mathf.Repeat(Time.time * 10f, 1f) < 0.6f;
            if (show != shown && bodyRenderers != null)
            {
                shown = show;
                foreach (var r in bodyRenderers) r.enabled = show;
            }

            if (animator != null)
            {
                // The legs: the run is laid over the pose as far as the hero is moving, and its pace follows too.
                // In a skid, in the air and after the win the legs are still.
                float stride = motor.Grounded && !Skidding && (gm == null || !gm.Won) ? MoveMath.Stride(speed01) : 0f;
                run = Mathf.Lerp(run, stride, 1f - Mathf.Exp(-dt / 0.08f));
                animator.SetLayerWeight(1, run);
                animator.SetFloat(RateId, t.stepRate * stride);
                animator.SetBool(GroundedId, motor.Grounded);
                animator.SetFloat(VSpeedId, v.y);
                animator.SetBool(HoverId, motor.Hovering);
                animator.SetBool(SpinId, motor.Spinning);
                float airT = v.y > 0f
                    ? Mathf.Lerp(AirApex, AirRise, Mathf.Clamp01(v.y / motor.tuning.JumpSpeed))
                    : Mathf.Lerp(AirApex, AirFall, Mathf.Clamp01(-v.y / 12f));
                animator.SetFloat(AirTId, airT, 0.05f, dt);
                animator.SetBool(WinId, gm != null && gm.Won);
                animator.SetBool(HitId, motor.Knocked);
            }

            if (rig.footL != null) StepCycle(dt, speed, speed01, v.y);

            // Footstep dust at a run, a trail of it in a skid
            if (motor.Grounded && (speed01 > 0.7f || Skidding))
            {
                stepDustTimer -= dt;
                if (stepDustTimer <= 0f) { Puff(Skidding ? 2 : 1); stepDustTimer = Skidding ? 0.04f : 0.16f; }
            }
        }

        /// <summary>
        /// Lays the sway through the skeleton: the whole body takes a share of the lean about its feet and the spine
        /// bends for the rest; the head tips after it, and the arms swing against it. The Animator poses the bones
        /// afresh every frame, also while time stands still, so they are leaned every frame too.
        /// </summary>
        void Lean()
        {
            var t = motor.tuning;
            bool boned = rig.spine != null && rig.spine.Length > 0;
            rig.root.rotation = Tilt(sway.Body * (boned ? t.feetShare : 1f)) * motor.transform.rotation * Quaternion.Euler(0f, spinAngle, 0f);
            if (boned)
            {
                Quaternion bend = Tilt(sway.Body * ((1f - t.feetShare) / rig.spine.Length));
                foreach (var bone in rig.spine) bone.rotation = bend * bone.rotation;
            }
            if (rig.neck) rig.neck.rotation = Tilt(Vector3.ClampMagnitude(sway.Head - sway.Body, t.headLeanMax)) * rig.neck.rotation;
            if (rig.armL && rig.armR)
            {
                Quaternion trail = Tilt(sway.Head * -t.armTrail);
                rig.armL.rotation = trail * rig.armL.rotation;
                rig.armR.rotation = trail * rig.armR.rotation;
            }
        }

        /// <summary>The turn that tips the top of something the way <paramref name="lean"/> points, by its length in degrees.</summary>
        static Quaternion Tilt(Vector3 lean) => Quaternion.AngleAxis(lean.magnitude, Vector3.Cross(Vector3.up, lean));

        void StepCycle(float dt, float speed, float speed01, float vy)
        {
            // Stride length sets the cadence, so the feet do not slide
            const float stride = 0.75f;
            if (motor.Grounded) stepPhase += speed / stride * Mathf.PI * dt;
            float s = Mathf.Sin(stepPhase), c = Mathf.Cos(stepPhase);
            float amp = 0.2f * speed01;

            Vector3 l = footL0, r = footR0, hl = handL0, hr = handR0;
            if (motor.Grounded)
            {
                l += new Vector3(0f, Mathf.Max(0f, c) * 0.14f * speed01, s * amp);
                r += new Vector3(0f, Mathf.Max(0f, -c) * 0.14f * speed01, -s * amp);
                hl += new Vector3(0f, 0f, -s * amp * 0.9f);
                hr += new Vector3(0f, 0f, s * amp * 0.9f);
                float bob = Mathf.Abs(s) * 0.035f * speed01 + Mathf.Sin(Time.time * 2.2f) * 0.008f;
                rig.body.localPosition = body0 + Vector3.up * bob;
                rig.head.localPosition = head0 + Vector3.up * (bob * 1.4f);
            }
            else
            {
                // Tucked on the way up, reaching on the way down; arms out while hovering
                float up = Mathf.Clamp(vy / 8f, -1f, 1f);
                l += new Vector3(0f, 0.08f + 0.06f * up, -0.05f * up);
                r += new Vector3(0f, 0.04f + 0.03f * up, 0.08f * up);
                float armLift = motor.Hovering ? 0.22f : 0.12f * -up + 0.06f;
                hl += new Vector3(-0.08f, armLift, 0f);
                hr += new Vector3(0.08f, armLift, 0f);
            }
            if (motor.Spinning) { hl += new Vector3(-0.16f, 0.05f, 0f); hr += new Vector3(0.16f, 0.05f, 0f); }

            float k = 1f - Mathf.Exp(-25f * dt);
            rig.footL.localPosition = Vector3.Lerp(rig.footL.localPosition, l, k);
            rig.footR.localPosition = Vector3.Lerp(rig.footR.localPosition, r, k);
            rig.handL.localPosition = Vector3.Lerp(rig.handL.localPosition, hl, k);
            rig.handR.localPosition = Vector3.Lerp(rig.handR.localPosition, hr, k);
        }
    }
}
