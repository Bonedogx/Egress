using Blackbox.Core.Extensions;
using Blackbox.Core.Timers;
using Blackbox.Runtime.Movement.ControllerUtils;
using UnityEngine;

namespace Egress.Scripts.Player.Controller {
    public class PlayerMotor {
        #region References

        private readonly PlayerCtx _ctx;

        private PlayerControllerData _data => _ctx.Data;
        private Rigidbody _rb => _ctx.Rigidbody;

        #endregion

        #region Combat Movement Fields

        private bool _combatMovementActive;

        private Transform _combatTarget;
        private Transform _combatTargetPoint;

        private float _combatStopDistance;
        private float _combatApproachSpeed;
        private float _combatApproachAcceleration;
        private float _combatTurnSpeed;

        #endregion

        #region Constructor

        public PlayerMotor(PlayerCtx ctx) {
            _ctx = ctx;
        }

        #endregion

        #region Properties

        public bool IsCombatMovementActive => _combatMovementActive;

        #endregion

        #region Always On

        /// <summary>
        /// Rotates the body to face the camera.
        /// </summary>
        public void FaceCamera() {
            _rb.MoveRotation(
                Quaternion.Euler(0f, _ctx.Orientation.eulerAngles.y, 0f)
            );
        }

        /// <summary>
        /// Snaps the capsule to its initial height.
        /// Call once during controller initialization.
        /// </summary>
        public void SnapCapsule() {
            float height = Mathf.Max(_ctx.TargetHeight, 2f * _ctx.CapCollider.radius);

            ApplyCollider(height);
            ApplyFollowers(height);
        }

        /// <summary>
        /// Eases the capsule toward the height selected by the active state.
        /// The capsule bottom remains aligned with the player pivot.
        /// </summary>
        public void ResizeCapsule(float dt) {
            CapsuleCollider col = _ctx.CapCollider;

            float target = Mathf.Max(_ctx.TargetHeight, 2f * col.radius);

            // Never grow into a ceiling.
            if (target > col.height && !_ctx.HasHeadClearance)
                target = col.height;

            float height = Mathf.MoveTowards(col.height, target, _data.capsuleResizeSpeed * dt);

            if (!Mathf.Approximately(height, col.height))
                ApplyCollider(height);

            ApplyFollowers(height);
        }

        private void ApplyCollider(float newHeight) {
            CapsuleCollider col = _ctx.CapCollider;

            float oldHeight = col.height;

            Vector3 newCenter = new Vector3(
                0f,
                newHeight * 0.5f,
                0f
            );

            if (newHeight > oldHeight) {
                // Growing: move the center up before increasing height.
                col.center = newCenter;
                col.height = newHeight;
            }
            else {
                // Shrinking: reduce height before moving the center down.
                col.height = newHeight;
                col.center = newCenter;
            }
        }

        private void ApplyFollowers(float height) {
            if (_ctx.CameraTarget != null) {
                Vector3 position = _ctx.CameraTarget.localPosition;

                position.y = Mathf.Max(
                    height - _data.eyeOffsetFromTop,
                    0.1f
                );

                _ctx.CameraTarget.localPosition = position;
            }

            if (_ctx.CapsuleVisual != null) {
                // Default Unity capsule mesh:
                // two metres tall with its pivot at the center.
                Vector3 scale = _ctx.CapsuleVisual.localScale;
                Vector3 position = _ctx.CapsuleVisual.localPosition;

                _ctx.CapsuleVisual.localScale = new Vector3(
                    scale.x,
                    height * 0.5f,
                    scale.z
                );

                _ctx.CapsuleVisual.localPosition = new Vector3(
                    position.x,
                    height * 0.5f,
                    position.z
                );
            }
        }

        #endregion

        #region Ground Movement

        public void Walk(float dt) {
            Ground(_data.walkSpeed, dt);
        }

        public void Sprint(float dt) {
            Ground(_data.sprintSpeed, dt);
        }

        public void Crouch(float dt) {
            Ground(_data.crouchSpeed, dt);
        }

        /// <summary>
        /// Moves toward the requested ground speed while preserving momentum.
        /// </summary>
        private void Ground(float groundSpeed, float dt) {
            if (_combatMovementActive)
                return;

            Vector3 wish = Wish();

            Vector3 targetVelocity =
                VectorMath.RotateVectorOntoPlane(
                    wish * groundSpeed,
                    _ctx.GroundNormal,
                    Vector3.up
                );

            float rate = GroundRate(
                wish.sqrMagnitude > 0.0001f,
                groundSpeed
            );

            _rb.linearVelocity =
                VectorMath.IncrementVectorTowardTargetVector(
                    _rb.linearVelocity,
                    rate,
                    dt,
                    targetVelocity
                );
        }

        private float GroundRate(bool hasInput, float gaitSpeed) {
            if (_ctx.HorizontalSpeed > gaitSpeed + _data.overspeedTolerance)
                return _data.momentumDecay;

            return hasInput
                ? _data.acceleration
                : _data.deceleration;
        }

        /// <summary>
        /// Slows the player to a stop, ignoring movement input.
        /// </summary>
        public void Brake(float dt) {
            Brake(dt, _data.deceleration);
        }

        /// <summary>
        /// Slows the player to a stop using a custom deceleration.
        /// </summary>
        public void Brake(float dt, float deceleration) {
            Vector3 horizontalVelocity = _rb.GetHorizontalVelocity();

            horizontalVelocity = Vector3.MoveTowards(
                horizontalVelocity,
                Vector3.zero,
                deceleration * dt
            );

            _rb.SetHorizontalVelocity(horizontalVelocity);
        }

        #endregion

        #region Sliding

        /// <summary>
        /// Starts a slide using the player's current momentum.
        /// </summary>
        public void StartSlide() {
            if (_combatMovementActive)
                return;

            Vector3 flatVelocity = _rb.GetHorizontalVelocity();

            Vector3 direction = flatVelocity.sqrMagnitude > 0.01f
                ? flatVelocity.normalized
                : _rb.transform.forward;

            float speed = Mathf.Min(
                Mathf.Max(flatVelocity.magnitude, _data.slideSpeed),
                _data.maxSlideSpeed
            );

            _rb.SetHorizontalVelocity(direction * speed);

            _ctx.SlideTimer.Start();
            _ctx.SlideHoldStarted = false;
        }

        /// <summary>
        /// Updates slide momentum, slope acceleration, braking and steering.
        /// </summary>
        public void Slide(float dt) {
            if (_combatMovementActive)
                return;

            Vector3 normal = _ctx.GroundNormal;

            bool downhill = _ctx.IsSlidingDownhill;

            bool uphill =
                !downhill &&
                _ctx.SlopeAngle >= _data.slideMinSlopeAngle;

            UpdateSlideHold(downhill);

            // Slope acceleration.
            Vector3 velocity = Vector3.ProjectOnPlane(
                _rb.linearVelocity,
                normal
            );

            velocity += Vector3.ProjectOnPlane(
                Physics.gravity,
                normal
            ) * (_data.slideSlopeAcceleration * dt);

            float speed = velocity.magnitude;

            // Maintain slide speed during the hold phase.
            if (_ctx.SlideTimer.isRunning) {
                if (!uphill && speed < _data.slideSpeed) {
                    speed = Mathf.MoveTowards(
                        speed,
                        _data.slideSpeed,
                        _data.slideAcceleration * dt
                    );
                }
            }
            // Brake after the hold phase unless sliding downhill.
            else if (!downhill) {
                speed = Mathf.Max(
                    0f,
                    speed - _data.slideDeceleration * dt
                );
            }

            // Steer using the sideways movement input.
            Vector3 direction = speed > 0.01f
                ? velocity.normalized
                : Vector3.zero;

            if (direction != Vector3.zero) {
                float side = Vector3.Dot(
                    Wish(),
                    Vector3.Cross(normal, direction)
                );

                direction = Quaternion.AngleAxis(
                    side * _data.slideSteerSpeed * dt,
                    normal
                ) * direction;
            }

            _rb.linearVelocity =
                direction * Mathf.Min(speed, _data.maxSlideSpeed);
        }

        private void UpdateSlideHold(bool downhill) {
            CountdownTimer timer = _ctx.SlideTimer;

            if (downhill) {
                timer.Pause();
                return;
            }

            if (!_ctx.SlideHoldStarted) {
                _ctx.SlideHoldStarted = true;
                timer.Start();
            }
            else if (timer.CurrentTime > 0f) {
                timer.Resume();
            }
        }

        #endregion

        #region Air Movement

        /// <summary>
        /// Applies gravity and air control while airborne.
        /// Combat movement suppresses normal air steering.
        /// </summary>
        public void Air(float dt) {
            Vector3 velocity = _rb.linearVelocity;

            // Unity applies normal gravity.
            // Add extra gravity while falling.
            if (velocity.y < 0f) {
                _rb.AddForce(
                    Physics.gravity * (_data.fallGravityMultiplier - 1f),
                    ForceMode.Acceleration
                );
            }

            velocity.y = Mathf.Max(
                velocity.y,
                -_data.terminalVelocity
            );

            // Normal air steering is disabled during combat movement.
            if (!_combatMovementActive) {
                Vector3 wish = Wish();

                if (wish.sqrMagnitude > 0.0001f) {
                    Vector3 direction = wish.normalized;

                    float alongWish = Vector3.Dot(
                        velocity,
                        direction
                    );

                    float acceleration = Mathf.Clamp(
                        _data.airWishSpeed * wish.magnitude - alongWish,
                        0f,
                        _data.airAcceleration * dt
                    );

                    velocity += direction * acceleration;
                }
            }

            // Hard cap horizontal momentum.
            Vector3 horizontalVelocity = Vector3.ClampMagnitude(
                new Vector3(velocity.x, 0f, velocity.z),
                _data.maxMomentumSpeed
            );

            _rb.linearVelocity = new Vector3(
                horizontalVelocity.x,
                velocity.y,
                horizontalVelocity.z
            );
        }

        /// <summary>
        /// Launches the player upward while preserving horizontal momentum.
        /// </summary>
        public void Jump() {
            if (_combatMovementActive)
                return;

            Vector3 velocity = _rb.linearVelocity;

            velocity.y = Mathf.Sqrt(
                2f * -Physics.gravity.y * _data.jumpHeight
            );

            _rb.linearVelocity = velocity;

            _ctx.IsGrounded = false;
            _ctx.GroundLockTimer.Start();
        }

        /// <summary>
        /// Reduces upward velocity when the jump button is released early.
        /// </summary>
        public void CutJump() {
            if (_combatMovementActive)
                return;

            Vector3 velocity = _rb.linearVelocity;

            if (velocity.y <= 0f)
                return;

            velocity.y *= _data.jumpCutMultiplier;

            _rb.linearVelocity = velocity;
        }

        #endregion

        #region Scripted Movement

        /// <summary>
        /// Rotates the player toward normal movement input.
        /// </summary>
        public void FaceMoveDirection(float dt) {
            if (_combatMovementActive || !_ctx.HasMoveInput)
                return;

            Vector3 wishDirection = Wish();

            if (wishDirection.sqrMagnitude < 0.0001f)
                return;

            Quaternion targetRotation = Quaternion.LookRotation(
                wishDirection,
                Vector3.up
            );

            Quaternion rotation = Quaternion.RotateTowards(
                _rb.rotation,
                targetRotation,
                _data.turnSpeed * dt
            );

            _rb.MoveRotation(rotation);
        }

        /// <summary>
        /// Drives the Rigidbody toward a world position.
        /// Used by scripted traversal such as mantling.
        /// </summary>
        public void MoveTo(Vector3 target, float dt) {
            _rb.linearVelocity = (target - _rb.position) / dt;
        }

        #endregion

        #region Combat Movement

        /// <summary>
        /// Starts movement control for an attack.
        /// A null target creates a stationary attack lock that brakes
        /// existing momentum without approaching anyone.
        /// </summary>
        public void BeginCombatMovement(
            Transform target,
            Transform targetPoint,
            float stopDistance,
            float approachSpeed,
            float acceleration,
            float turnSpeed
        ) {
            _combatMovementActive = true;

            _combatTarget = target;

            _combatTargetPoint = targetPoint != null
                ? targetPoint
                : target;

            _combatStopDistance = Mathf.Max(0f, stopDistance);
            _combatApproachSpeed = Mathf.Max(0f, approachSpeed);
            _combatApproachAcceleration = Mathf.Max(0.1f, acceleration);
            _combatTurnSpeed = Mathf.Max(0f, turnSpeed);
        }

        /// <summary>
        /// Updates target-facing, approach movement and braking.
        /// Call after the HSM tick in PlayerController.FixedUpdate.
        /// </summary>
        public void TickCombatMovement(float dt) {
            if (!_combatMovementActive)
                return;

            Vector3 velocity = _rb.linearVelocity;

            Vector3 horizontalVelocity = new Vector3(
                velocity.x,
                0f,
                velocity.z
            );

            Vector3 desiredVelocity = Vector3.zero;

            float acceleration = _combatTarget != null
                ? _combatApproachAcceleration
                : _data.deceleration;

            if (_combatTarget != null && _ctx.IsGrounded) {
                UpdateCombatFacing(dt);

                float distance = GetCombatTargetDistance();

                float remainingDistance =
                    distance - _combatStopDistance;

                // Only approach when outside the stopping distance.
                if (remainingDistance > 0.05f) {
                    Vector3 toTarget =
                        _combatTarget.position - _rb.position;

                    toTarget.y = 0f;

                    Vector3 direction = toTarget.normalized;

                    // Slow down as the player reaches the target.
                    float brakingSpeed = Mathf.Sqrt(
                        2f * _combatApproachAcceleration * remainingDistance
                    );

                    float speed = Mathf.Min(
                        _combatApproachSpeed,
                        brakingSpeed
                    );

                    Vector3 groundDirection =
                        Vector3.ProjectOnPlane(
                            direction,
                            _ctx.GroundNormal
                        ).normalized;

                    desiredVelocity = groundDirection * speed;
                }
            }

            // Move toward the desired velocity.
            // When there is no target or the player has reached
            // the stopping distance, this brakes to a stop.
            horizontalVelocity = Vector3.MoveTowards(
                horizontalVelocity,
                desiredVelocity,
                acceleration * dt
            );

            _rb.linearVelocity = new Vector3(
                horizontalVelocity.x,
                velocity.y,
                horizontalVelocity.z
            );
        }

        private void UpdateCombatFacing(float dt) {
            Transform aimTarget = _combatTargetPoint != null
                ? _combatTargetPoint
                : _combatTarget;

            if (aimTarget == null)
                return;

            Vector3 direction =
                aimTarget.position - _rb.position;

            direction.y = 0f;

            if (direction.sqrMagnitude < 0.0001f)
                return;

            Quaternion targetRotation = Quaternion.LookRotation(
                direction.normalized,
                Vector3.up
            );

            _rb.MoveRotation(
                Quaternion.RotateTowards(
                    _rb.rotation,
                    targetRotation,
                    _combatTurnSpeed * dt
                )
            );
        }

        private float GetCombatTargetDistance() {
            Vector3 toTarget =
                _combatTarget.position - _rb.position;

            toTarget.y = 0f;

            return toTarget.magnitude;
        }

        /// <summary>
        /// Ends combat movement and returns control to normal locomotion.
        /// </summary>
        public void EndCombatMovement() {
            _combatMovementActive = false;

            _combatTarget = null;
            _combatTargetPoint = null;

            _combatStopDistance = 0f;
            _combatApproachSpeed = 0f;
            _combatApproachAcceleration = 0f;
            _combatTurnSpeed = 0f;
        }

        #endregion

        #region Helpers

        /// <summary>
        /// Returns camera-relative movement direction, scaled by stick magnitude.
        /// </summary>
        private Vector3 Wish() {
            return _ctx.Controller.transform.GetWishDirection(
                       _ctx.Orientation,
                       _ctx.MoveInput
                   ) *
                   Mathf.Clamp01(_ctx.MoveInput.magnitude);
        }

        #endregion
    }
}