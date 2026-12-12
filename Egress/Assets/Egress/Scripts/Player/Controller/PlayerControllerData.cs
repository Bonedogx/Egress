using Blackbox.Core.Attributes;
using UnityEngine;

namespace Egress.Scripts.Player.Controller {
    [CreateAssetMenu(fileName = "PlayerControllerData", menuName = "Egress/Player/PlayerControllerData")]
    public class PlayerControllerData : ScriptableObject {
        [Title("Controller Data Settings")]
        #region Movement Data
        [Header("Movement")]
        [Tooltip("Walking Speed of the player")]
        [Range(1f, 10f)]
        public float walkSpeed = 5f;

        [Tooltip("Sprinting Speed of the player")] [Range(4f, 15f)]
        public float sprintSpeed = 12f;

        [Tooltip("Crouching Speed of the player")] [Range(1f, 8f)]
        public float crouchSpeed = 3f;

        [Tooltip("How fast the player speeds up toward its gait speed while giving input (m/s per second)")]
        [Range(30f, 100f)]
        public float acceleration = 50f;

        [Tooltip("How fast the player stops when there is no input (m/s per second)")] [Range(30f, 100f)]
        public float deceleration = 60f;

        [Tooltip("Stick values below this are treated as no input")] [Range(0f, 0.5f)]
        public float moveDeadzone = 0.1f;

        [Range(0.2f, 1f)] public float aimingSpeedMultiplier = 0.7f;
        
        [Header("Facing")]
        [Tooltip("How quickly the character rotates toward its movement direction.")]
        [Range(180f, 1080f)]
        public float turnSpeed = 540f;
        #endregion
        
        #region Momentum Data
        [Header("Momentum")]
        [Tooltip(
            "How fast speed ABOVE the gait speed bleeds off on the ground (m/s per second). Low = long glide after a slide, dive or landing. High = momentum dies quickly.")]
        [Range(1f, 30f)]
        public float momentumDecay = 8f;

        [Tooltip("Going faster than the gait speed by more than this counts as carrying momentum")] [Range(0f, 2f)]
        public float overspeedTolerance = 0.5f;

        [Tooltip("Hard cap on horizontal speed from any source (air strafing, bunny hopping, dive)")] [Range(10f, 30f)]
        public float maxMomentumSpeed = 18f;

        [Header("Air")] [Tooltip("How fast air strafing adds speed toward the input (m/s per second)")] [Range(5f, 50f)]
        public float airAcceleration = 25f;

        [Tooltip(
            "Air strafing only adds speed up to this much along the input direction. Low = you can only curve your momentum (Quake style), high = full air control.")]
        [Range(1f, 12f)]
        public float airWishSpeed = 6f;

        [Header("Jump")] [Range(0.75f, 2f)] public float jumpHeight = 1.2f;

        [Tooltip("Extra gravity while falling. 1 = same as going up.")] [Range(1f, 3f)]
        public float fallGravityMultiplier = 1.6f;

        [Range(10f, 100f)] public float terminalVelocity = 50f;

        [Tooltip("Vertical speed multiplier when jump is released early (jump cut)")] [Range(0f, 1f)]
        public float jumpCutMultiplier = 0.5f;

        [Tooltip("Can still jump this long after walking off a ledge")] [Range(0.01f, 0.2f)]
        public float coyoteTime = 0.12f;

        [Tooltip("A jump pressed this early before landing still counts. Bigger = easier bunny hops.")]
        [Range(0.01f, 0.2f)]
        public float jumpBufferTime = 0.12f;

        [Tooltip("Ground check is ignored for this long after a jump so slopes/tolerance can't re-ground you.")]
        [Min(0f)]
        public float jumpGroundLockTime = 0.1f;
        #endregion
        
        #region Crouch Data
        [Header("Crouch Press (slide / dive)")]
        [Tooltip("A crouch press stays fresh this long. Used for slide-on-landing and for diving.")]
        [Range(0.01f, 0.2f)]
        public float crouchBufferTime = 0.12f;

        [Header("Sliding")] [Tooltip("Horizontal speed you need to start a slide.")] [Min(0f)]
        public float slideMinEntrySpeed = 5.5f;

        [Tooltip("Speed the slide launches at (you keep more if you were already faster).")] [Min(0f)]
        public float slideSpeed = 8f;

        [Tooltip("How fast the slide builds up to Slide Speed during the hold phase (not while sliding uphill).")]
        [Min(1f)]
        public float slideAcceleration = 60f;

        [Tooltip("Braking once the hold phase is over. Never applied while sliding downhill.")] [Min(0f)]
        public float slideDeceleration = 20f;

        [Tooltip("Hold phase: seconds the slide keeps its speed before it starts braking.")] [Min(0f)]
        public float slideTime = 1.75f;

        [Tooltip("Top speed a slide can reach. Downhill momentum is capped here.")] [Min(0f)]
        public float maxSlideSpeed = 14f;

        [Tooltip(
            "Slopes at least this steep count as downhill / uphill. Downhill never brakes, so the slide keeps going.")]
        [Range(0f, 89f)]
        public float slideMinSlopeAngle = 6f;

        [Tooltip("Multiplier on gravity along the slope. Higher = more momentum downhill.")] [Min(0f)]
        public float slideSlopeAcceleration = 2.5f;

        [Tooltip("Side-to-side steering in degrees per second at full stick.")] [Min(0f)]
        public float slideSteerSpeed = 60f;

        [Tooltip("The slide ends below this speed (unless it is going downhill).")] [Min(0f)]
        public float slideMinSpeed = 2.5f;

        [Min(0f)] public float slideCooldown = 0.4f;

        [Header("Dive (Black Ops dolphin dive)")]
        [Tooltip(
            "Crouch press while sprinting on the ground launches a dive instead of a slide. The air dive (crouch while airborne) always works.")]
        public bool diveFromSprint = false;

        [Tooltip("Ground speed needed to dive from a sprint.")] [Range(0f, 15f)]
        public float diveMinEntrySpeed = 8f;

        [Tooltip("Horizontal launch speed (you keep more if you were already faster).")] [Range(5f, 20f)]
        public float diveSpeed = 30f;

        [Tooltip("Upward kick when the dive starts from the ground. Sets the height of the arc.")] [Range(0f, 8f)]
        public float diveUpSpeed = 3f;

        [Tooltip("Downward speed when the dive starts in the air.")] [Range(1f, 15f)]
        public float diveDownSpeed = 6f;

        [Tooltip("0 = locked trajectory (Black Ops), 1 = full air strafing.")] [Range(0f, 1f)]
        public float diveAirControl = 0.1f;

        [Tooltip(
            "The player must be airborne this long before a crouch press becomes an air dive. An earlier press just buffers a slide for landing.")]
        [Range(0f, 0.5f)]
        public float diveMinAirTime = 0.15f;

        [Tooltip("How fast the landing skid bleeds speed (m/s per second). Higher = shorter slide.")] [Min(0f)]
        public float diveSkidDeceleration = 30f;

        [Tooltip("Seconds you are stuck on the ground after landing before you can get up.")] [Range(0.1f, 2f)]
        public float diveRecoveryTime = 0.5f;
        #endregion
        
        #region Mantle Data
        [Header("Mantle")]
        [Tooltip("Lowest ledge top (above the feet) the player will climb. Anything lower is just a step.")]
        [Range(0.2f, 1.5f)]
        public float mantleMinHeight = 0.6f;

        [Tooltip("Highest ledge top (above the feet) the player can reach.")] [Range(1f, 10f)]
        public float mantleMaxHeight = 1.9f;

        [Tooltip("How far past the capsule's surface to look for a wall to climb.")] [Range(0.1f, 1.5f)]
        public float mantleReach = 0.6f;

        [Tooltip("Seconds the whole climb takes.")] [Range(0.2f, 1.5f)]
        public float mantleDuration = 0.5f;

        [Tooltip("Share of the climb spent going up the wall. The rest pulls over the ledge.")] [Range(0.2f, 0.8f)]
        public float mantleRiseFraction = 0.6f;

        [Header("Capsule (pivot at feet)")] [Min(0.5f)]
        public float standHeight = 2f;

        [Min(0.5f)] public float crouchHeight = 1f;
        [Min(0f)] public float eyeOffsetFromTop = 0.15f;

        [Tooltip("Capsule is not allowed below 2 x radius, so a prone height under that is clamped.")] [Min(0.5f)]
        public float proneHeight = 0.7f;

        [Tooltip("How fast the capsule (and the camera with it) changes height, in meters per second.")] [Min(0f)]
        public float capsuleResizeSpeed = 8f;
        #endregion
        
        #region Ground Check Data
        [Header("Ground Check")] [Tooltip("All solid world layers. Leave the Player layer out.")]
        public LayerMask groundMask = ~0;

        [Min(0f)] public float groundCheckStartHeight = 0.3f;
        [Min(0f)] public float groundCheckTolerance = 0.1f;
        [Range(0f, 89f)] public float maxSlopeAngle = 50f;

        [Tooltip(
            "After the ground ray loses the floor, still count as grounded this long (unless we just jumped or dived). Hides one-step misses so states don't thrash to Airborne.")]
        [Range(0f, 0.15f)]
        public float groundGraceTime = 0.05f;

        [Header("Head Check (stand-up clearance)")]
        [Tooltip("Layers that block standing up. Leave the Player layer out.")]
        public LayerMask headMask = ~0;

        [Tooltip("The head ray starts this far below the capsule top so the ceiling you're touching isn't counted.")]
        [Range(0f, 0.2f)]
        public float headCheckSkin = 0.05f;

        [Header("Wall Checks (front / left / right)")]
        [Tooltip("Layers that count as walls. Leave the Player layer out.")]
        public LayerMask wallMask = ~0;

        [Tooltip("Height above the feet the rays start from (roughly waist height).")] [Min(0f)]
        public float wallCheckHeight = 0.9f;

        [Tooltip("How far past the capsule's surface each ray reaches.")] [Min(0f)]
        public float wallCheckDistance = 0.3f;
        #endregion
    }
}