
using System;
using Blackbox.Core.Timers;
using Blackbox.Core.Utils;
using UnityEngine;

namespace Egress.Scripts.Player.Controller {
    /// <summary>
    /// Shared runtime context for the player controller and its HSM states.
    /// Holds references, runtime values, input buffers, timers and sensors.
    /// </summary>
    [Serializable]
    public class PlayerCtx : IDisposable {
        #region References

        public PlayerControllerData Data { get; }

        public Transform Transform { get; }
        public Rigidbody Rigidbody { get; }
        public CapsuleCollider Capsule { get; }

        public ICharacterMotor Motor { get; set; }

        #endregion

        #region Runtime Movement Data

        public Vector3 Velocity { get; set; }
        public Vector3 MoveInput { get; set; }
        public Vector2 LookInput { get; set; }
        public Vector3 FacingDirection { get; set; }
        public bool IsGrounded { get; set; }
        public Vector3 GroundNormal { get; set; } = Vector3.up;
        public Vector3 GroundPoint { get; set; }
        public Collider GroundCollider { get; set; }
        public bool IsJumping { get; set; }
        public bool CrouchHeld { get; set; }
        public bool IsCrouching { get; set; }
        public bool SprintHeld { get; set; }
        public bool IsSprinting { get; set; }

        #endregion

        #region Input Buffers

        public TimedInputBuffer JumpBuffer { get; } = new();

        #endregion

        #region Timers

        /// <summary>
        /// Time remaining for the player to jump after leaving the ground.
        /// </summary>
        public CountdownTimer CoyoteTimer { get; }

        /// <summary>
        /// Tracks elapsed time for the currently active movement state.
        /// </summary>
        public StopwatchTimer StateTimer { get; } = new();

        #endregion

        #region Sensors

        public RaycastSensor GroundSensor { get; }
        public RaycastSensor ForwardSensor { get; }
        public RaycastSensor CeilingSensor { get; }

        #endregion

        #region Constructor

        public PlayerCtx(PlayerControllerData data, Transform transform, Rigidbody rigidbody, CapsuleCollider capsule) {
            Data = data ?? throw new ArgumentNullException(nameof(data));
            Transform = transform ?? throw new ArgumentNullException(nameof(transform));
            Rigidbody = rigidbody ?? throw new ArgumentNullException(nameof(rigidbody));
            Capsule = capsule ?? throw new ArgumentNullException(nameof(capsule));

            // Timers
            CoyoteTimer = new CountdownTimer(Data.coyoteTime);

            // Sensors
            GroundSensor = new RaycastSensor(Transform) {
                castLength = Data.groundProbeDistance,
                layerMask = Data.collisionMask
            };

            GroundSensor.SetCastDirection(RaycastSensor.CastDirection.Down);

            ForwardSensor = new RaycastSensor(Transform) {
                castLength = Data.forwardProbeDistance,
                layerMask = Data.collisionMask
            };

            ForwardSensor.SetCastDirection(RaycastSensor.CastDirection.Forward);

            CeilingSensor = new RaycastSensor(Transform) {
                castLength = Data.ceilingProbeDistance,
                layerMask = Data.collisionMask
            };

            CeilingSensor.SetCastDirection(RaycastSensor.CastDirection.Up);
            
            JumpBuffer.SetHoldTIme(Data.jumpBufferTime);
            
            GroundSensor.castLength = Data.groundProbeDistance + Data.skinWidth;
        }

        #endregion

        #region Timer Helpers

        public void StartCoyoteTimer() {
            CoyoteTimer.Start();
        }

        public void StopCoyoteTimer() {
            CoyoteTimer.Stop();
        }

        public void StartStateTimer() {
            StateTimer.Reset();
            StateTimer.Start();
        }

        public void StopStateTimer() {
            StateTimer.Stop();
        }

        #endregion

        #region Cleanup

        public void Dispose() {
            CoyoteTimer.Dispose();
            StateTimer.Dispose();
        }

        #endregion
    }
}
