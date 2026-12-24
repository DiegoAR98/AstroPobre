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
        public float runSpeed = 6f;
        public float accelTime = 0.13f;      // 0 -> run speed
        public float decelTime = 0.09f;      // run speed -> 0
        public float turnRate = 1000f;       // degrees per second, visual facing
        public float airAccelFactor = 0.65f;
        public float airDecelFactor = 0.30f;

        // Stick
        public float stickInner = 0.2f;
        public float stickOuter = 0.95f;
        public float stickExponent = 1.3f;

        // Jump
        public float jumpHeight = 2.2f;
        public float timeToApex = 0.36f;
        public float fallGravityMul = 1.6f;
        public float apexHangMul = 0.5f;     // gravity scale near the apex while jump is held
        public float apexThreshold = 1.5f;   // |vy| under this counts as the apex
        public float jumpCutMul = 0.45f;     // vy multiplier when jump is released early
        public float terminalFall = 22f;
        public float coyoteTime = 0.12f;
        public float jumpBuffer = 0.12f;
        public float standingJumpSpeedShare = 0.8f; // a standing jump with full stick starts at this share of run speed

        // Hover (jump pressed in the air): extends distance, adds almost no height
        public float hoverDuration = 1.0f;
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

        public float Gravity => 2f * jumpHeight / (timeToApex * timeToApex);
        public float JumpSpeed => 2f * jumpHeight / timeToApex;
        public float GroundAccel => runSpeed / accelTime;
        public float GroundDecel => runSpeed / decelTime;
    }
}
