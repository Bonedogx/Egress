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

        #region Debug Fields

        private struct CapsuleCastDebug {
            public Vector3 Point1;
            public Vector3 Point2;
            public float Radius;
            public Vector3 Direction;
            public float Distance;
            public bool HasHit;
            public RaycastHit Hit;
        }

        private readonly CapsuleCastDebug[] _collisionDebugCasts;
        private int _collisionDebugCount;

        // Ground probe.
        private Vector3 _groundProbeOrigin;
        private Vector3 _groundProbeDirection;
        private float _groundProbeDistance;
        private bool _groundProbeHit;
        private bool _groundProbeWalkable;
        private Vector3 _groundProbeHitPoint;
        private Vector3 _groundProbeNormal;

        // Ceiling probe.
        private bool _ceilingProbeValid;
        private Vector3 _ceilingProbeOrigin;
        private Vector3 _ceilingProbeDirection;
        private float _ceilingProbeDistance;
        private bool _ceilingProbeHit;
        private Vector3 _ceilingProbeHitPoint;
        private Vector3 _ceilingProbeNormal;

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

            _collisionDebugCasts = new CapsuleCastDebug[
                Mathf.Max(1, _data.maxCollisionIterations)
            ];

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
                crouchCenter.y -=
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

            float targetSpeed;

            if (_ctx.IsCrouching) {
                targetSpeed = _data.crouchMoveSpeed;
            }
            else if (_ctx.IsSprinting) {
                targetSpeed = _data.sprintSpeed;
            }
            else {
                targetSpeed = _data.moveSpeed;
            }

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

            // Only display the casts from the latest movement tick.
            _collisionDebugCount = 0;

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

                float castDistance = distance + _data.skinWidth;

                bool hasHit = TryGetClosestHit(
                    point1,
                    point2,
                    radius,
                    direction,
                    castDistance,
                    out RaycastHit hit
                );

                RecordCollisionCast(
                    point1,
                    point2,
                    radius,
                    direction,
                    castDistance,
                    hasHit,
                    hit
                );

                if (!hasHit) {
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

            GetCapsulePoints(_rigidbody.position, _rigidbody.rotation, out _, out Vector3 point2, out float radius);

            Vector3 capsuleUp = _rigidbody.rotation * Vector3.up;

            Vector3 capsuleBottom = point2 - capsuleUp * radius;

            Vector3 rayOrigin =
                capsuleBottom + capsuleUp * _data.skinWidth;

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

            // Cache the latest ground probe for gizmos.
            _groundProbeOrigin = rayOrigin;
            _groundProbeDirection = -capsuleUp;
            _groundProbeDistance = groundSensor.castLength;
            _groundProbeHit = foundGround;
            _groundProbeWalkable = walkableSlope;
            _groundProbeHitPoint = foundGround
                ? groundSensor.GetPosition()
                : Vector3.zero;
            _groundProbeNormal = groundNormal;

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

        #endregion

        #region Crouching

        private bool HasStandingClearance() {
            // No clearance check is needed if we're already standing.
            _ceilingProbeValid = false;

            if (!_ctx.IsCrouching)
                return true;

            GetCapsulePoints(
                _rigidbody.position,
                _rigidbody.rotation,
                out Vector3 point1,
                out _,
                out float radius
            );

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
            ceilingSensor.castLength =
                requiredClearance + _data.skinWidth;

            // Start just outside the current capsule.
            Vector3 rayOrigin = crouchTop + up * _data.skinWidth;

            ceilingSensor.SetCastOrigin(rayOrigin);
            ceilingSensor.Cast();

            bool hasHit = ceilingSensor.HasDetectedHit();

            // Cache the latest ceiling probe for gizmos.
            _ceilingProbeValid = true;
            _ceilingProbeOrigin = rayOrigin;
            _ceilingProbeDirection = _transform.up;
            _ceilingProbeDistance = ceilingSensor.castLength;
            _ceilingProbeHit = hasHit;
            _ceilingProbeHitPoint = hasHit
                ? ceilingSensor.GetPosition()
                : Vector3.zero;
            _ceilingProbeNormal = hasHit
                ? ceilingSensor.GetNormal()
                : Vector3.up;

            return !hasHit;
        }

        #endregion

        #region Debug Recording

        private void RecordCollisionCast(
            Vector3 point1,
            Vector3 point2,
            float radius,
            Vector3 direction,
            float distance,
            bool hasHit,
            RaycastHit hit) {

            if (_collisionDebugCount >= _collisionDebugCasts.Length)
                return;

            _collisionDebugCasts[_collisionDebugCount] = new CapsuleCastDebug {
                Point1 = point1,
                Point2 = point2,
                Radius = radius,
                Direction = direction,
                Distance = distance,
                HasHit = hasHit,
                Hit = hit
            };

            _collisionDebugCount++;
        }

        #endregion

        #region Gizmos

        public void DrawGizmos(bool drawCollisionCasts = false) {
            if (_rigidbody == null || _capsule == null)
                return;

            Color previousColor = Gizmos.color;

            // Current character capsule.
            GetCapsulePoints(
                _rigidbody.position,
                _rigidbody.rotation,
                out Vector3 point1,
                out Vector3 point2,
                out float radius
            );

            Gizmos.color = _ctx.IsCrouching
                ? Color.cyan
                : Color.white;

            DrawWireCapsule(point1, point2, radius);

            // Standing capsule preview while crouched.
            if (_ctx.IsCrouching) {
                GetCapsulePoints(
                    _rigidbody.position,
                    _rigidbody.rotation,
                    _standingCapsuleHeight,
                    _standingCapsuleCenter,
                    out Vector3 standingPoint1,
                    out Vector3 standingPoint2,
                    out float standingRadius
                );

                Gizmos.color = new Color(1f, 0.65f, 0.1f);
                DrawWireCapsule(
                    standingPoint1,
                    standingPoint2,
                    standingRadius
                );
            }

            // Ground probe.
            Color groundColor;

            if (!_groundProbeHit) {
                groundColor = Color.red;
            }
            else if (_groundProbeWalkable) {
                groundColor = Color.green;
            }
            else {
                groundColor = Color.yellow;
            }

            DrawDebugRay(
                _groundProbeOrigin,
                _groundProbeDirection,
                _groundProbeDistance,
                groundColor,
                _groundProbeHit,
                _groundProbeHitPoint
            );

            if (_groundProbeHit) {
                Gizmos.color = Color.magenta;

                DrawArrow(
                    _groundProbeHitPoint,
                    _groundProbeNormal * 0.5f,
                    0.12f
                );
            }

            // Ceiling clearance probe.
            if (_ceilingProbeValid) {
                Color ceilingColor = _ceilingProbeHit
                    ? Color.red
                    : Color.cyan;

                DrawDebugRay(
                    _ceilingProbeOrigin,
                    _ceilingProbeDirection,
                    _ceilingProbeDistance,
                    ceilingColor,
                    _ceilingProbeHit,
                    _ceilingProbeHitPoint
                );

                if (_ceilingProbeHit) {
                    Gizmos.color = Color.magenta;

                    DrawArrow(
                        _ceilingProbeHitPoint,
                        _ceilingProbeNormal * 0.35f,
                        0.1f
                    );
                }
            }

            // Velocity.
            Gizmos.color = Color.blue;

            DrawArrow(
                _rigidbody.position + Vector3.up * 0.15f,
                _velocity * 0.2f,
                0.15f
            );

            // Movement input.
            if (_ctx.MoveInput.sqrMagnitude > 0.0001f) {
                Gizmos.color = Color.yellow;

                DrawArrow(
                    _rigidbody.position + Vector3.up * 0.1f,
                    _ctx.MoveInput.normalized * 0.75f,
                    0.15f
                );
            }

            // Facing direction.
            if (_hasFacingDirection) {
                Gizmos.color = Color.white;

                DrawArrow(
                    _rigidbody.position + Vector3.up * 0.2f,
                    _facingDirection * 0.8f,
                    0.15f
                );
            }

            // Optional capsule casts used for collision resolution.
            if (drawCollisionCasts) {
                DrawCollisionGizmos();
            }

            Gizmos.color = previousColor;
        }

        private void DrawCollisionGizmos() {
            for (int i = 0; i < _collisionDebugCount; i++) {
                CapsuleCastDebug cast = _collisionDebugCasts[i];

                Color castColor = cast.HasHit
                    ? Color.red
                    : new Color(0.6f, 0.6f, 0.6f, 0.5f);

                Vector3 endPoint1 =
                    cast.Point1 + cast.Direction * cast.Distance;

                Vector3 endPoint2 =
                    cast.Point2 + cast.Direction * cast.Distance;

                // Starting capsule.
                Gizmos.color = castColor;

                DrawWireCapsule(
                    cast.Point1,
                    cast.Point2,
                    cast.Radius
                );

                // Ending capsule.
                DrawWireCapsule(
                    endPoint1,
                    endPoint2,
                    cast.Radius
                );

                // Connect the start and end positions to show
                // the direction and distance of the cast.
                Gizmos.DrawLine(cast.Point1, endPoint1);
                Gizmos.DrawLine(cast.Point2, endPoint2);

                // Display the collision result.
                if (cast.HasHit) {
                    Gizmos.color = Color.red;

                    Gizmos.DrawSphere(
                        cast.Hit.point,
                        0.06f
                    );

                    Gizmos.color = Color.magenta;

                    DrawArrow(
                        cast.Hit.point,
                        cast.Hit.normal * 0.4f,
                        0.1f
                    );
                }
            }
        }

        private void DrawDebugRay(
            Vector3 origin,
            Vector3 direction,
            float distance,
            Color color,
            bool hasHit,
            Vector3 hitPoint) {

            Gizmos.color = color;

            Vector3 endPoint = origin + direction.normalized * distance;

            Gizmos.DrawLine(origin, endPoint);
            Gizmos.DrawSphere(origin, 0.025f);

            if (hasHit) {
                Gizmos.DrawSphere(hitPoint, 0.06f);
                Gizmos.DrawLine(origin, hitPoint);
            }
        }

        private void DrawWireCapsule(
            Vector3 point1,
            Vector3 point2,
            float radius) {

            // Draw the two hemispheres.
            Gizmos.DrawWireSphere(point1, radius);
            Gizmos.DrawWireSphere(point2, radius);

            // Draw four lines connecting the hemispheres.
            Vector3 axis = (point1 - point2).normalized;

            Vector3 right = Vector3.Cross(axis, Vector3.right);

            if (right.sqrMagnitude < 0.001f) {
                right = Vector3.Cross(axis, Vector3.forward);
            }

            right.Normalize();

            Vector3 forward = Vector3.Cross(axis, right).normalized;

            Vector3 rightOffset = right * radius;
            Vector3 forwardOffset = forward * radius;

            Gizmos.DrawLine(
                point1 + rightOffset,
                point2 + rightOffset
            );

            Gizmos.DrawLine(
                point1 - rightOffset,
                point2 - rightOffset
            );

            Gizmos.DrawLine(
                point1 + forwardOffset,
                point2 + forwardOffset
            );

            Gizmos.DrawLine(
                point1 - forwardOffset,
                point2 - forwardOffset
            );
        }

        private void DrawArrow(
            Vector3 origin,
            Vector3 vector,
            float headLength) {

            if (vector.sqrMagnitude <= 0.0001f)
                return;

            Vector3 direction = vector.normalized;
            Vector3 endPoint = origin + vector;

            Gizmos.DrawLine(origin, endPoint);

            float arrowHeadSize = Mathf.Min(
                headLength,
                vector.magnitude * 0.35f
            );

            Vector3 side = Vector3.Cross(direction, Vector3.up);

            if (side.sqrMagnitude < 0.001f) {
                side = Vector3.Cross(direction, Vector3.right);
            }

            side.Normalize();

            Vector3 back = -direction;

            Vector3 left = (
                back * Mathf.Cos(25f * Mathf.Deg2Rad) +
                side * Mathf.Sin(25f * Mathf.Deg2Rad)
            ).normalized;

            Vector3 right = (
                back * Mathf.Cos(25f * Mathf.Deg2Rad) -
                side * Mathf.Sin(25f * Mathf.Deg2Rad)
            ).normalized;

            Gizmos.DrawLine(
                endPoint,
                endPoint + left * arrowHeadSize
            );

            Gizmos.DrawLine(
                endPoint,
                endPoint + right * arrowHeadSize
            );
        }

        #endregion
    }
}