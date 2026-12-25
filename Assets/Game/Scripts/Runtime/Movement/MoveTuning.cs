using System;

namespace TinkerTrek
{
    /// <summary>
    /// Every number that shapes how the hero moves. Jump gravity and launch speed are derived
    /// from the height and time to apex, so the jump is tuned by what the player sees.
    /// The hero is about 1 metre tall.
    /// </summary>
    [Serializable]
    public class MoveTuning
    {
        // Ground
        public float runSpeed = 5f;
        public float accelTime = 0.2f;      // 0 -> run speed
        public float decelTime = 0.14f;      // run speed -> 0
        public float turnRate = 720f;       // degrees per second, visual facing
        public float airAccelFactor = 0.65f;
        public float airDecelFactor = 0.30f;

        // Stick
        public float stickInner = 0.2f;
        public float stickOuter = 0.95f;
        public float stickExponent = 1.3f;

        // Jump
        public float jumpHeight = 2.2f;
        public float timeToApex = 0.42f;
        public float fallGravityMul = 1.6f;
        public float apexHangMul = 0.5f;     // gravity scale near the apex while jump is held
        public float apexThreshold = 1.5f;   // |vy| under this counts as the apex
        public float jumpCutMul = 0.45f;     // vy multiplier when jump is released early
        public float terminalFall = 20f;
        public float coyoteTime = 0.12f;
        public float jumpBuffer = 0.12f;
        public float standingJumpSpeedShare = 0.8f; // a standing jump with full stick starts at this share of run speed

        // Hover (jump pressed in the air): extends distance, adds almost no height
        public float hoverDuration = 1.15f;
        public float hoverStartVy = 1.2f;
        public float hoverEndVy = -1f;
        public float hoverSpeedShare = 0.85f;
        public float landingGrace = 0.4f;    // a press this close above ground waits for the landing instead of hovering

        // Spin attack
        public float spinActive = 0.35f;
        public float spinCooldown = 0.5f;
        public float spinAirPop = 3f;
        public float spinRadius = 1.2f;

        // Stomp
        public float stompBounceShare = 0.85f; // share of the jump launch speed

        // Ground handling
        public float slopeLimit = 50f;
        public float stepOffset = 0.25f;
        public float snapDistance = 0.3f;

        // Body: how the hero looks under a push. None of these change where the hero goes.
        public float bodyHang = 0.32f;       // degrees the body hangs back for each m/s² the feet gain
        public float bodySpring = 2.6f;      // swings a second on its way back over the feet
        public float bodyDamping = 0.45f;    // 0 swings for ever, toward 1 it comes back without passing
        public float bodyLeanMax = 15f;      // degrees the body is asked to lean at most (a hover at a full run asks for this much); a swing carries it a little past
        public float bodyPushMax = 40f;      // m/s²: a harder jolt, as a landing on a moving platform, counts as this
        public float runLean = 5f;           // degrees forward at a full run
        public float hoverLean = 10f;        // and more under the propeller
        public float bankLean = 0.35f;       // degrees into a turn for each m/s² it pulls sideways...
        public float bankTime = 0.25f;       // ...once it has lasted about this long: a side step is over before the body leans in
        public float feetShare = 0.4f;       // share of a lean the whole body takes about its feet; the spine bends for the rest
        public float headHang = 0.42f;       // the head and cap hang further than the body...
        public float headSpring = 1.9f;      // ...and swing slower, so they come last
        public float headDamping = 0.45f;
        public float headLeanMax = 10f;      // degrees the head tips from the body at most
        public float armTrail = 1.2f;        // the arms swing against the lean, as weights hung from the shoulders: degrees for each degree
        public float skidAngle = 120f;       // the stick thrown this far round from the run makes a skid...
        public float skidSpeedShare = 0.5f;  // ...at this share of the run speed or more
        public float stepRate = 1.25f;       // speed of the run clip at a full run: a small robot takes quick steps

        public float Gravity => 2f * jumpHeight / (timeToApex * timeToApex);
        public float JumpSpeed => 2f * jumpHeight / timeToApex;
        public float GroundAccel => runSpeed / accelTime;
        public float GroundDecel => runSpeed / decelTime;
    }
}
