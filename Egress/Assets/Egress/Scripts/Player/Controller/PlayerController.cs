using UnityEngine;

namespace Egress.Scripts.Player.Controller {
    public class PlayerController : MonoBehaviour, ICharacterMotor {
        #region Inspector Fields

        [SerializeField] private PlayerControllerData data;

        #endregion

        #region Private Fields

        private Rigidbody _rigidbody;
        private CapsuleCollider _capsule;

        private Vector3 _movementInput;
        private Vector3 _facingDirection;
        private Vector3 _velocity;

        private bool _hasFacingDirection;

        private readonly RaycastHit[] _hitBuffer = new RaycastHit[16];

        private CharacterMotorState _state;

        #endregion

        #region Public Properties

        // ICharacterMotor Property
        public CharacterMotorState State => _state;

        #endregion

        #region Unity Lifecycle

        private void Awake() {
            _rigidbody = GetComponent<Rigidbody>();
            _capsule = GetComponent<CapsuleCollider>();

            ConfigureRigidbody();

            _state = new CharacterMotorState(
                _rigidbody.position,
                _rigidbody.rotation,
                Vector3.zero,
                false,
                Vector3.up,
                Vector3.zero,
                null
            );
        }

        private void FixedUpdate() {
            float deltaTime = Time.fixedDeltaTime;

            UpdateRotation(deltaTime);
            UpdateVelocity(deltaTime);

            Vector3 displacement = _velocity * deltaTime;

            Vector3 actualDisplacement = MoveWithCollisions(
                _rigidbody.position,
                _rigidbody.rotation,
                displacement
            );

            _rigidbody.MovePosition(
                _rigidbody.position + actualDisplacement
            );

            // Use the movement that was actually achieved.
            _velocity = actualDisplacement / deltaTime;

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
                    "CharacterMotor requires a CapsuleCollider with its direction set to Y.",
                    this
                );
            }
        }

        #endregion


        #region ICharacterMotor Implementation

        public void SetMovementInput(Vector3 direction) {
            _movementInput = Vector3.ClampMagnitude(direction, 1f);
        }

        public void SetFacingDirection(Vector3 direction) {
            direction.y = 0f;

            if (direction.sqrMagnitude <= 0.0001f) {
                _hasFacingDirection = false;
                return;
            }

            _facingDirection = direction.normalized;
            _hasFacingDirection = true;
        }

        public bool TryJump() {
            if (!_state.IsGrounded)
                return false;

            // Calculate the initial velocity needed to reach jumpHeight.
            _velocity.y = Mathf.Sqrt(data.jumpHeight * -2f * data.gravity);

            return true;
        }

        #endregion

        #region Movement

        private void UpdateVelocity(float deltaTime) {
            Vector3 desiredDirection = _movementInput;

            if (_state.IsGrounded) {
                desiredDirection = Vector3.ProjectOnPlane(
                    desiredDirection,
                    _state.GroundNormal
                ).normalized;
            }
            else {
                desiredDirection = Vector3.ProjectOnPlane(
                    desiredDirection,
                    Vector3.up
                ).normalized;
            }

            Vector3 desiredVelocity = desiredDirection * data.moveSpeed;

            Vector3 currentPlanarVelocity = Vector3.ProjectOnPlane(
                _velocity,
                Vector3.up
            );

            float acceleration = _state.IsGrounded
                ? data.groundAcceleration
                : data.airAcceleration;

            Vector3 newPlanarVelocity = Vector3.MoveTowards(
                currentPlanarVelocity,
                desiredVelocity,
                acceleration * deltaTime
            );

            _velocity.x = newPlanarVelocity.x;
            _velocity.z = newPlanarVelocity.z;

            if (!_state.IsGrounded) {
                _velocity.y += data.gravity * deltaTime;
                _velocity.y = Mathf.Max(_velocity.y, -data.terminalVelocity);
            }
            else if (_velocity.y < 0f) {
                _velocity.y = -2f;
            }
        }

        private Vector3 MoveWithCollisions(
            Vector3 position,
            Quaternion rotation,
            Vector3 displacement) {
            Vector3 remainingDisplacement = displacement;
            Vector3 actualDisplacement = Vector3.zero;

            for (int i = 0; i < data.maxCollisionIterations; i++) {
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
                        distance + data.skinWidth,
                        out RaycastHit hit)) {
                    actualDisplacement += remainingDisplacement;
                    break;
                }

                float moveDistance = Mathf.Clamp(
                    hit.distance - data.skinWidth,
                    0f,
                    distance
                );

                Vector3 movement = direction * moveDistance;

                actualDisplacement += movement;

                remainingDisplacement -= movement;

                // Slide the remaining movement along the collision surface.
                remainingDisplacement = Vector3.ProjectOnPlane(
                    remainingDisplacement,
                    hit.normal
                );
            }

            return actualDisplacement;
        }

        #endregion

        #region Ground Detection

        private void UpdateGrounding() {
            GetCapsulePoints(
                _rigidbody.position,
                _rigidbody.rotation,
                out Vector3 point1,
                out Vector3 point2,
                out float radius
            );

            // Start slightly above the current capsule to avoid
            // beginning the cast inside the ground.
            Vector3 offset = Vector3.up * data.skinWidth;

            bool foundGround = TryGetClosestHit(
                point1 + offset,
                point2 + offset,
                radius,
                Vector3.down,
                data.groundProbeDistance + data.skinWidth,
                out RaycastHit hit
            );

            float minimumGroundDot = Mathf.Cos(
                data.slopeLimit * Mathf.Deg2Rad
            );

            bool validGround = foundGround &&
                               Vector3.Dot(hit.normal, Vector3.up) >= minimumGroundDot;

            if (validGround && _velocity.y <= 0f) {
                _velocity.y = -2f;

                _state = new CharacterMotorState(
                    _rigidbody.position,
                    _rigidbody.rotation,
                    _velocity,
                    true,
                    hit.normal,
                    hit.point,
                    hit.collider
                );
            }
            else {
                _state = new CharacterMotorState(
                    _rigidbody.position,
                    _rigidbody.rotation,
                    _velocity,
                    false,
                    Vector3.up,
                    Vector3.zero,
                    null
                );
            }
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
                data.rotationSpeed * deltaTime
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
                data.collisionMask,
                QueryTriggerInteraction.Ignore
            );

            bool foundHit = false;
            float closestDistance = float.MaxValue;

            for (int i = 0; i < hitCount; i++) {
                RaycastHit hit = _hitBuffer[i];

                if (hit.collider == null)
                    continue;

                // Ignore the player's own colliders.
                if (hit.transform == transform ||
                    hit.transform.IsChildOf(transform)) {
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

        private void GetCapsulePoints(Vector3 position, Quaternion rotation, 
            out Vector3 point1, out Vector3 point2, out float radius) {
            Vector3 scale = transform.lossyScale;

            Vector3 center = position + rotation * Vector3.Scale(_capsule.center, scale);

            radius = _capsule.radius * Mathf.Max(Mathf.Abs(scale.x), Mathf.Abs(scale.z));

            float height = Mathf.Max(_capsule.height * Mathf.Abs(scale.y), radius * 2f);

            float halfSegment = (height * 0.5f) - radius;

            Vector3 up = rotation * Vector3.up;

            point1 = center + up * halfSegment;
            point2 = center - up * halfSegment;
        }

        #endregion

        #region State

        private void PublishState() {
            _state = new CharacterMotorState(_rigidbody.position, _rigidbody.rotation,
                _velocity, _state.IsGrounded, _state.GroundNormal, _state.GroundPoint, _state.GroundCollider);
        }

        #endregion
    }
}