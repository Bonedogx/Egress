using System;
using Blackbox.Core.Extensions;
using Blackbox.Core.Timers;
using Blackbox.Core.Utils;
using Blackbox.Runtime.Movement.LedgeSystem;
using UnityEngine;

namespace Egress.Scripts.Player.Controller {
    [Serializable]
    public class PlayerCtx : IDisposable {
        #region References
        public PlayerController Controller;
        public PlayerControllerData Data;
        public Rigidbody Rigidbody;
        public CapsuleCollider CapCollider;
        public Transform Orientation;   // the camera: the player faces it and moves relative to it
        public Transform CameraTarget;  // optional: eye-height child, follows the capsule top
        public Transform CapsuleVisual; // optional: a default Unity capsule mesh, scaled to match the collider
        public PlayerMotor Motor;
        #endregion

        #region Timers & Buffers
        public CountdownTimer CoyoteTimer;
        public CountdownTimer GroundLockTimer;
        public CountdownTimer GroundGraceTimer;   // short "still grounded" window after the ray loses the floor
        public CountdownTimer SlideTimer;         // hold phase of the current slide
        public CountdownTimer SlideCooldownTimer; // blocks slide spam
        public CountdownTimer DiveRecoveryTimer;  // stuck on the ground after a dive landing
        public StopwatchTimer AirTime;

        public TimedInputBuffer JumpBuffer = new();
        public TimedInputBuffer CrouchBuffer = new(); // "crouch was just pressed": slide on ground, dive in air
        #endregion

        #region Sensors
        public RaycastSensor GroundSensor;
        public RaycastSensor HeadSensor;
        public RaycastSensor FrontSensor;
        public RaycastSensor RightSensor;
        public RaycastSensor LeftSensor;
        private LedgeDetector _ledgeDetector;
        #endregion

        #region Input (written by PlayerController)
        public Vector2 MoveInput;
        public bool JumpHeld;
        public bool CrouchHeld;
        public bool SprintHeld;
        #endregion

        #region World State (written by UpdateSensors)
        public bool IsGrounded;
        public Vector3 GroundNormal = Vector3.up;
        public bool HasHeadClearance = true;
        public LedgeInfo Ledge;
        public bool IsDead;
        /// <summary> Set when a dive starts, consumed when the landing enters DiveLanding (or a mantle takes over). </summary>
        public bool DiveLandPending;

        public bool SlideHoldStarted;
        #endregion

        #region Capsule
        /// <summary> Set by states. The motor eases the capsule toward it every step. </summary>
        public float TargetHeight;
        public void SetStandHeight() => TargetHeight = Data.standHeight;
        public void SetCrouchHeight() => TargetHeight = Data.crouchHeight;
        public void SetProneHeight() => TargetHeight = Data.proneHeight;
        #endregion

        #region Derived Values
        public Vector3 Velocity => Rigidbody.linearVelocity;
        public float HorizontalSpeed => Rigidbody.GetHorizontalSpeed();
        public float SlopeAngle => Vector3.Angle(GroundNormal, Vector3.up);

        public bool HasMoveInput => MoveInput.sqrMagnitude > Data.moveDeadzone * Data.moveDeadzone;
        public bool WantsToSprint => SprintHeld && HasMoveInput && !CrouchHeld;

        public bool CanSlide => IsGrounded && !SlideCooldownTimer.isRunning && HorizontalSpeed >= Data.slideMinEntrySpeed;

        // Each of these reads as the question a state asks in GetTransition.
        public bool WantsSlide => CrouchBuffer.HasBuffer && CanSlide;
        public bool WantsDive => CrouchBuffer.HasBuffer && !IsGrounded && AirTime.CurrentTime >= Data.diveMinAirTime;
        public bool WantsGroundDive =>
            Data.diveFromSprint && CrouchBuffer.HasBuffer && IsGrounded && HorizontalSpeed >= Data.diveMinEntrySpeed;
        public bool WantsMantle => Ledge.Found; // Ledge is only searched for while jump is held or buffered

        public bool IsSlidingDownhill {
            get {
                if (!IsGrounded || SlopeAngle < Data.slideMinSlopeAngle) return false;
                Vector3 downhill = Vector3.ProjectOnPlane(Physics.gravity, GroundNormal);
                return Vector3.Dot(Rigidbody.linearVelocity, downhill) >= 0f;
            }
        }
        #endregion
        
        #region Events
        
        #endregion

        #region Constructor
        public PlayerCtx(PlayerController controller, PlayerControllerData data,
            Rigidbody rigidbody, CapsuleCollider capCollider, Transform orientation) {
            Controller = controller;
            Data = data;
            Rigidbody = rigidbody;
            CapCollider = capCollider;
            Orientation = orientation;

            TargetHeight = data.standHeight;
            _ledgeDetector = new LedgeDetector(this);

            SetupTimers();
            SetupBuffers();
            SetupSensors();

            Motor = new PlayerMotor(this);
        }
        #endregion

        #region Sensors API
        /// <summary> Call once per FixedUpdate, before the state machine ticks. </summary>
        public void UpdateSensors() {
            UpdateGround();
            UpdateHead();
            UpdateLedge();
        }

        private void UpdateGround() {
            GroundSensor.Cast();

            bool hit = GroundSensor.HasDetectedHit();
            if (hit) {
                GroundNormal = GroundSensor.GetNormal();
                if (SlopeAngle > Data.maxSlopeAngle) hit = false; // too steep to stand on
            }

            if (GroundLockTimer.isRunning) {
                hit = false;                // just jumped / dived: don't re-ground
                GroundGraceTimer.Stop();
            } else if (hit) {
                GroundGraceTimer.Start();   // keep the grace window fresh while the floor is visible
            } else if (IsGrounded && GroundGraceTimer.isRunning) {
                hit = true;                 // one or two missed rays (capsule resize, bump): stay grounded
            }

            IsGrounded = hit;
            if (!IsGrounded) GroundNormal = Vector3.up;
            if (IsGrounded) CoyoteTimer.Stop();
        }

        /// <summary> Is there room above to grow back to standing height? </summary>
        private void UpdateHead() {
            float current = CapCollider.height;
            if (current >= Data.standHeight - 0.01f) {
                HasHeadClearance = true; // already standing
                return;
            }

            Transform root = Controller.transform;
            HeadSensor.castLength = Data.standHeight - current + Data.headCheckSkin;
            HeadSensor.SetCastOrigin(root.position + Vector3.up * (current - Data.headCheckSkin));
            HeadSensor.Cast();
            HasHeadClearance = !HeadSensor.HasDetectedHit();
        }

        /// <summary> Only looks for a ledge while the player is asking to climb, so it costs nothing otherwise. </summary>
        private void UpdateLedge() {
            bool asking = JumpHeld || JumpBuffer.HasBuffer;
            Ledge = asking ? _ledgeDetector.Detect() : LedgeInfo.None;
        }
        #endregion

        #region Setup
        private void SetupTimers() {
            CoyoteTimer = new CountdownTimer(Data.coyoteTime);
            GroundLockTimer = new CountdownTimer(Data.jumpGroundLockTime);
            GroundGraceTimer = new CountdownTimer(Data.groundGraceTime);
            SlideTimer = new CountdownTimer(Data.slideTime);
            SlideCooldownTimer = new CountdownTimer(Data.slideCooldown);
            DiveRecoveryTimer = new CountdownTimer(Data.diveRecoveryTime);
            AirTime = new StopwatchTimer();
        }

        private void SetupBuffers() {
            JumpBuffer.SetHoldTIme(Data.jumpBufferTime);
            CrouchBuffer.SetHoldTIme(Data.crouchBufferTime);
        }

        private void SetupSensors() {
            Transform root = Controller.transform;
            float wallReach = CapCollider.radius + Data.wallCheckDistance;
            Vector3 wallOrigin = Vector3.up * Data.wallCheckHeight;

            GroundSensor = CreateSensor(root, RaycastSensor.CastDirection.Down,
                Data.groundCheckStartHeight + Data.groundCheckTolerance, Data.groundMask,
                Vector3.up * Data.groundCheckStartHeight);

            HeadSensor = CreateSensor(root, RaycastSensor.CastDirection.Up,
                Data.standHeight - Data.crouchHeight + Data.headCheckSkin, Data.headMask,
                Vector3.up * (CapCollider.height - Data.headCheckSkin));

            FrontSensor = CreateSensor(root, RaycastSensor.CastDirection.Forward, wallReach, Data.wallMask, wallOrigin);
            RightSensor = CreateSensor(root, RaycastSensor.CastDirection.Right, wallReach, Data.wallMask, wallOrigin);
            LeftSensor = CreateSensor(root, RaycastSensor.CastDirection.Left, wallReach, Data.wallMask, wallOrigin);
        }

        private static RaycastSensor CreateSensor(Transform root, RaycastSensor.CastDirection direction,
            float length, LayerMask mask, Vector3 originOffset) {
            var sensor = new RaycastSensor(root) { castLength = length, layerMask = mask };
            sensor.SetCastDirection(direction);
            sensor.SetCastOrigin(root.position + originOffset);
            return sensor;
        }
        #endregion

        #region IDisposable
        public void Dispose() {
            CoyoteTimer?.Dispose();
            GroundLockTimer?.Dispose();
            GroundGraceTimer?.Dispose();
            SlideTimer?.Dispose();
            SlideCooldownTimer?.Dispose();
            DiveRecoveryTimer?.Dispose();
            AirTime?.Dispose();
        }
        #endregion
    }
}