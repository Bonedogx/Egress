
using System;
using Blackbox.Core.Utils;
using UnityEngine;

namespace Egress.Scripts.Player.Controller {
    public sealed class PlayerControllerMotor : ICharacterMotor {
        #region Private Fields

        private readonly PlayerCtx _ctx;
        private readonly PlayerControllerData _data;
        private readonly Rigidbody _rigidbody;
        private readonly CapsuleCollider _capsule;
        private readonly Transform _transform;

        private readonly RaycastHit[] _hitBuffer = new RaycastHit[16];

        private Vector3 _velocity;
        private Vector3 _facingDirection;

        private bool _hasFacingDirection;
        private bool _jumpStartedSinceGroundCheck;

        private readonly float _standingCapsuleHeight;
        private readonly Vector3 _standingCapsuleCenter;

        #endregion

        #region Public Properties

        public CharacterMotorState State { get; private set; }

        #endregion

        #region Constructor

        public PlayerControllerMotor(PlayerCtx context) {
            _ctx = context ?? throw new ArgumentNullException(nameof(context));

            _data = context.Data;
            _rigidbody = context.Rigidbody;
            _capsule = context.Capsule;
            _transform = context.Transform;

            ConfigureRigidbody();
            
            _standingCapsuleHeight = _capsule.height;
            _standingCapsuleCenter = _capsule.center;

            _ctx.GroundSensor.SetCastDirection(
                RaycastSensor.CastDirection.Down
            );

            _ctx.GroundSensor.castLength =
                _data.groundProbeDistance + _data.skinWidth;

            _ctx.GroundSensor.layerMask = _data.collisionMask;

            State = new CharacterMotorState(
                _rigidbody.position,
                _rigidbody.rotation,
                Vector3.zero,
                false,
                Vector3.up,
                Vector3.zero,
                null
            );
            
            UpdateGrounding();
            PublishState();
        }

        #endregion

        #region Initialization

        private void ConfigureRigidbody() {
            _rigidbody.isKinematic = true;
            _rigidbody.useGravity = false;
            _rigidbody.interpolation = RigidbodyInterpolation.Interpolate;

            _rigidbody.constraints |= RigidbodyConstraints.FreezeRotation;

            if (_capsule.direction != 1) {
                Debug.LogWarning(
                    "PlayerControllerMotor requires a Y-axis CapsuleCollider.",
                    _transform
                );
            }
        }

        #endregion

        #region Public API

        public void SetMovementInput(Vector3 direction) {
            _ctx.MoveInput = Vector3.ClampMagnitude(direction, 1f);
        }

        public void SetFacingDirection(Vector3 direction) {
            direction.y = 0f;

            if (direction.sqrMagnitude <= 0.0001f) {
                _hasFacingDirection = false;
                return;
            }

            _facingDirection = direction.normalized;
            _hasFacingDirection = true;

            _ctx.FacingDirection = _facingDirection;
        }

        public bool TryJump() {
            if (!CanJump())
                return false;

            ApplyJump();

            // Publish the jump immediately so the HSM sees the
            // new velocity before the next physics update.
            State = new CharacterMotorState(
                _rigidbody.position,
                _rigidbody.rotation,
                _velocity,
                false,
                Vector3.up,
                Vector3.zero,
                null
            );

            PublishState();

            return true;
        }

        public void Tick(float deltaTime) {
            if (deltaTime <= 0f)
                return;

            UpdateGrounding();

            UpdateRotation(deltaTime);
            UpdateVelocity(deltaTime, State.IsGrounded);

            Vector3 displacement = _velocity * deltaTime;

            Vector3 actualDisplacement = MoveWithCollisions(
                _rigidbody.position,
                _rigidbody.rotation,
                displacement
            );

            _rigidbody.MovePosition(
                _rigidbody.position + actualDisplacement
            );

            UpdateGrounding();
            PublishState();
        }
        
        public bool TrySetCrouched(bool crouched) {
            if (crouched) {
                if (_ctx.IsCrouching)
                    return true;

                float minimumHeight = _capsule.radius * 2f;

                float targetHeight = Mathf.Clamp(
                    _data.crouchHeight,
                    minimumHeight,
                    _standingCapsuleHeight
                );

                // Don't enter a crouch stance if the configured
                // height is effectively the same as standing.
                if (targetHeight >= _standingCapsuleHeight - 0.001f)
                    return false;

                Vector3 crouchCenter = _standingCapsuleCenter;

                // Preserve the bottom of the original capsule.
                crouchCenter.y +=
                    (_standingCapsuleHeight - targetHeight) * 0.5f;

                _capsule.height = targetHeight;
                _capsule.center = crouchCenter;

                _ctx.IsCrouching = true;
                return true;
            }

            if (!_ctx.IsCrouching)
                return true;

            // Do not stand up through ceilings or other obstacles.
            if (!HasStandingClearance())
                return false;

            _capsule.height = _standingCapsuleHeight;
            _capsule.center = _standingCapsuleCenter;

            _ctx.IsCrouching = false;
            return true;
        }

        #endregion

        #region Jumping

        private bool CanJump() {
            bool grounded = State.IsGrounded;

            bool withinCoyoteTime =
                _ctx.CoyoteTimer.isRunning &&
                !_ctx.CoyoteTimer.isFinished;

            return grounded || withinCoyoteTime;
        }

        private void ApplyJump() {
            float jumpVelocity = Mathf.Sqrt(
                _data.jumpHeight * -2f * _data.gravity
            );

            // Preserve horizontal momentum while applying
            // an upward jump velocity.
            Vector3 horizontalVelocity = Vector3.ProjectOnPlane(
                _velocity,
                Vector3.up
            );

            _velocity = horizontalVelocity +
                        Vector3.up * jumpVelocity;

            _ctx.CoyoteTimer.Stop();
            _ctx.IsJumping = true;

            _jumpStartedSinceGroundCheck = true;
        }

        #endregion

        #region Movement

        private void UpdateVelocity(float deltaTime, bool grounded) {
            if (grounded) {
                UpdateGroundMovement(deltaTime);
            }
            else {
                UpdateAirMovement(deltaTime);
            }
        }

        private void UpdateGroundMovement(float deltaTime) {
            Vector3 groundNormal = State.GroundNormal;

            // Project input onto the detected slope.
            Vector3 desiredDirection = Vector3.ProjectOnPlane(
                _ctx.MoveInput,
                groundNormal
            );

            if (desiredDirection.sqrMagnitude > 0.0001f) {
                desiredDirection.Normalize();
            }

            float targetSpeed = _ctx.IsCrouching
                ? _data.crouchMoveSpeed
                : _data.moveSpeed;

            Vector3 desiredVelocity = desiredDirection * targetSpeed;

            // Keep current movement tangent to the slope.
            Vector3 currentGroundVelocity = Vector3.ProjectOnPlane(
                _velocity,
                groundNormal
            );

            _velocity = Vector3.MoveTowards(
                currentGroundVelocity,
                desiredVelocity,
                _data.groundAcceleration * deltaTime
            );
        }

        private void UpdateAirMovement(float deltaTime) {
            Vector3 desiredDirection = Vector3.ProjectOnPlane(
                _ctx.MoveInput,
                Vector3.up
            );

            if (desiredDirection.sqrMagnitude > 0.0001f) {
                desiredDirection.Normalize();
            }

            Vector3 desiredVelocity =
                desiredDirection * _data.moveSpeed;

            Vector3 currentHorizontalVelocity = Vector3.ProjectOnPlane(
                _velocity,
                Vector3.up
            );

            Vector3 newHorizontalVelocity = Vector3.MoveTowards(
                currentHorizontalVelocity,
                desiredVelocity,
                _data.airAcceleration * deltaTime
            );

            float verticalVelocity =
                _velocity.y + _data.gravity * deltaTime;

            verticalVelocity = Mathf.Max(
                verticalVelocity,
                -_data.terminalVelocity
            );

            _velocity = newHorizontalVelocity +
                        Vector3.up * verticalVelocity;
        }

        private Vector3 MoveWithCollisions(
            Vector3 position,
            Quaternion rotation,
            Vector3 displacement) {

            Vector3 remainingDisplacement = displacement;
            Vector3 actualDisplacement = Vector3.zero;

            for (int i = 0; i < _data.maxCollisionIterations; i++) {
                float distance = remainingDisplacement.magnitude;

                if (distance <= 0.0001f)
                    break;

                Vector3 direction = remainingDisplacement / distance;

                GetCapsulePoints(
                    position + actualDisplacement,
                    rotation,
                    out Vector3 point1,
                    out Vector3 point2,
                    out float radius
                );

                if (!TryGetClosestHit(
                    point1,
                    point2,
                    radius,
                    direction,
                    distance + _data.skinWidth,
                    out RaycastHit hit)) {

                    actualDisplacement += remainingDisplacement;
                    break;
                }

                float moveDistance = Mathf.Clamp(
                    hit.distance - _data.skinWidth,
                    0f,
                    distance
                );

                Vector3 movement = direction * moveDistance;

                actualDisplacement += movement;
                remainingDisplacement -= movement;

                remainingDisplacement = Vector3.ProjectOnPlane(
                    remainingDisplacement,
                    hit.normal
                );

                // Remove velocity into the collision surface.
                _velocity = Vector3.ProjectOnPlane(
                    _velocity,
                    hit.normal
                );
            }

            return actualDisplacement;
        }

        #endregion

        #region Ground Detection

        private void UpdateGrounding() {
            bool wasGrounded = State.IsGrounded;

            GetCapsulePoints(
                _rigidbody.position,
                _rigidbody.rotation,
                out Vector3 point1,
                out Vector3 point2,
                out float radius
            );

            // point2 is the center of the lower capsule hemisphere.
            // Move down by the radius to get the bottom of the capsule.
            Vector3 capsuleBottom = point2 - Vector3.up * radius;

            // Raise the origin slightly so the ray begins above
            // the capsule's bottom surface.
            Vector3 rayOrigin =
                capsuleBottom + Vector3.up * _data.skinWidth;

            RaycastSensor groundSensor = _ctx.GroundSensor;

            groundSensor.castLength =
                _data.groundProbeDistance + _data.skinWidth;

            groundSensor.layerMask = _data.collisionMask;

            groundSensor.SetCastOrigin(rayOrigin);
            groundSensor.Cast();

            bool foundGround = groundSensor.HasDetectedHit();

            Vector3 groundNormal = foundGround
                ? groundSensor.GetNormal()
                : Vector3.up;

            Collider groundCollider = foundGround
                ? groundSensor.GetCollider()
                : null;

            if (groundCollider != null &&
                (groundCollider.transform == _transform ||
                 groundCollider.transform.IsChildOf(_transform))) {
                foundGround = false;
            }

            float minimumGroundDot = Mathf.Cos(
                _data.slopeLimit * Mathf.Deg2Rad
            );

            bool walkableSlope = foundGround &&
                Vector3.Dot(groundNormal, Vector3.up) >= minimumGroundDot;

            // A positive velocity along the ground normal means
            // the character is moving away from the surface.
            float velocityAwayFromGround = Vector3.Dot(
                _velocity,
                groundNormal
            );

            bool movingAwayFromGround =
                velocityAwayFromGround > 0.05f;

            bool grounded = walkableSlope && !movingAwayFromGround;

            if (grounded) {
                _velocity = Vector3.ProjectOnPlane(
                    _velocity,
                    groundNormal
                );

                _ctx.CoyoteTimer.Stop();
                _ctx.IsJumping = false;

                State = new CharacterMotorState(
                    _rigidbody.position,
                    _rigidbody.rotation,
                    _velocity,
                    true,
                    groundNormal,
                    groundSensor.GetPosition(),
                    groundCollider
                );
            }
            else {
                // Only start the coyote timer when leaving the ground,
                // not when a jump itself causes the transition.
                if (wasGrounded &&
                    !_jumpStartedSinceGroundCheck &&
                    !_ctx.CoyoteTimer.isRunning) {
                    _ctx.StartCoyoteTimer();
                }

                State = new CharacterMotorState(
                    _rigidbody.position,
                    _rigidbody.rotation,
                    _velocity,
                    false,
                    Vector3.up,
                    Vector3.zero,
                    null
                );
            }

            _jumpStartedSinceGroundCheck = false;
        }

        #endregion

        #region Rotation

        private void UpdateRotation(float deltaTime) {
            if (!_hasFacingDirection)
                return;

            Quaternion targetRotation = Quaternion.LookRotation(
                _facingDirection,
                Vector3.up
            );

            Quaternion newRotation = Quaternion.RotateTowards(
                _rigidbody.rotation,
                targetRotation,
                _data.rotationSpeed * deltaTime
            );

            _rigidbody.MoveRotation(newRotation);
        }

        #endregion

        #region Collision Queries

        private bool TryGetClosestHit(
            Vector3 point1,
            Vector3 point2,
            float radius,
            Vector3 direction,
            float distance,
            out RaycastHit closestHit) {

            closestHit = default;

            int hitCount = Physics.CapsuleCastNonAlloc(
                point1,
                point2,
                radius,
                direction,
                _hitBuffer,
                distance,
                _data.collisionMask,
                QueryTriggerInteraction.Ignore
            );

            bool foundHit = false;
            float closestDistance = float.MaxValue;

            for (int i = 0; i < hitCount; i++) {
                RaycastHit hit = _hitBuffer[i];

                if (hit.collider == null)
                    continue;

                if (hit.transform == _transform ||
                    hit.transform.IsChildOf(_transform)) {
                    continue;
                }

                if (hit.distance < closestDistance) {
                    closestDistance = hit.distance;
                    closestHit = hit;
                    foundHit = true;
                }
            }

            return foundHit;
        }

        private void GetCapsulePoints(
            Vector3 position,
            Quaternion rotation,
            out Vector3 point1,
            out Vector3 point2,
            out float radius) {

            GetCapsulePoints(
                position,
                rotation,
                _capsule.height,
                _capsule.center,
                out point1,
                out point2,
                out radius
            );
        }

        private void GetCapsulePoints(
            Vector3 position,
            Quaternion rotation,
            float capsuleHeight,
            Vector3 capsuleCenter,
            out Vector3 point1,
            out Vector3 point2,
            out float radius) {

            Vector3 scale = _transform.lossyScale;

            Vector3 center = position +
                             rotation * Vector3.Scale(capsuleCenter, scale);

            radius = _capsule.radius *
                     Mathf.Max(Mathf.Abs(scale.x), Mathf.Abs(scale.z));

            float height = Mathf.Max(
                capsuleHeight * Mathf.Abs(scale.y),
                radius * 2f
            );

            float halfSegment = (height * 0.5f) - radius;

            Vector3 up = rotation * Vector3.up;

            point1 = center + up * halfSegment;
            point2 = center - up * halfSegment;
        }

        #endregion

        #region State

        private void PublishState() {
            State = new CharacterMotorState(
                _rigidbody.position,
                _rigidbody.rotation,
                _velocity,
                State.IsGrounded,
                State.GroundNormal,
                State.GroundPoint,
                State.GroundCollider
            );

            _ctx.Velocity = _velocity;
            _ctx.IsGrounded = State.IsGrounded;
            _ctx.GroundNormal = State.GroundNormal;
            _ctx.GroundPoint = State.GroundPoint;
            _ctx.GroundCollider = State.GroundCollider;
        }
        
        private bool HasStandingClearance() {
            // No clearance check is needed if we're already standing.
            if (!_ctx.IsCrouching)
                return true;

            GetCapsulePoints(_rigidbody.position, _rigidbody.rotation, out Vector3 point1, out _, out float radius);

            Vector3 up = _rigidbody.rotation * Vector3.up;

            // Find the topmost point of the current crouched capsule.
            Vector3 crouchTop = point1 + up * radius;

            // Calculate how much additional height is needed to stand.
            float requiredClearance =
                (_standingCapsuleHeight - _capsule.height) *
                Mathf.Abs(_transform.lossyScale.y);

            if (requiredClearance <= 0.001f)
                return true;

            RaycastSensor ceilingSensor = _ctx.CeilingSensor;

            ceilingSensor.SetCastDirection(
                RaycastSensor.CastDirection.Up
            );

            ceilingSensor.layerMask = _data.collisionMask;
            ceilingSensor.castLength = requiredClearance + _data.skinWidth;

            // Start just outside the current capsule.
            ceilingSensor.SetCastOrigin(
                crouchTop + up * _data.skinWidth
            );

            ceilingSensor.Cast();

            return !ceilingSensor.HasDetectedHit();
        }

        #endregion
    }
}
