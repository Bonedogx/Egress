
using Blackbox.Core.Attributes;
using Egress.Scripts.Player.States.Locomotion;
using UnityEngine;

namespace Egress.Scripts.Player.Controller {
    [RequireComponent(typeof(Rigidbody))]
    [RequireComponent(typeof(CapsuleCollider))]
    public class PlayerController : MonoBehaviour, ICharacterMotor {
        #region Inspector Fields

        [Header("References")]
        [SerializeField] private PlayerControllerData data;
        [SerializeField] private PlayerInputReader inputReader;
        [SerializeField] private Transform cameraOrientation;
        
        [Header("Debug")]
        [SerializeField] private bool drawControllerGizmos = true;
        [SerializeField] private bool drawCollisionCasts = false;

        #endregion
        
        #region Public Fields
        
        public PlayerCtx context;
        
        #endregion

        #region Private Fields

        private Rigidbody _rigidbody;
        private CapsuleCollider _capsule;
        private PlayerControllerMotor _motor;
        
        private PlayerLocomotionStateMachine _locomotion;
        #endregion

        #region Public Properties

        public CharacterMotorState State => _motor != null ? _motor.State : default;

        #endregion

        #region Unity Lifecycle

        private void Awake() {
            if (data == null) {
                Debug.LogError("PlayerControllerData is missing.", this);
                enabled = false;
                return;
            }

            _rigidbody = GetComponent<Rigidbody>();
            _capsule = GetComponent<CapsuleCollider>();

            context = new PlayerCtx(
                data,
                transform,
                _rigidbody,
                _capsule
            );

            _motor = new PlayerControllerMotor(context);
            context.Motor = _motor;

            // Build the HSM after the motor is assigned.
            _locomotion = new PlayerLocomotionStateMachine(context);
        }

        private void OnEnable() {
            if (inputReader == null) {
                Debug.LogError("PlayerInputReader is missing.", this);
                return;
            }

            inputReader.OnJumpEvent += HandleJumpInput;
            inputReader.OnCrouchEvent += HandleCrouchInput;
            inputReader.OnSprintEvent += HandleSprintInput;
            inputReader.Bind();
        }

        private void Update() {
            ReadInput();
            _locomotion?.Tick(Time.deltaTime);
        }

        private void FixedUpdate() {
            _motor?.Tick(Time.fixedDeltaTime);
        }

        private void OnDisable() {
            if (inputReader != null) {
                inputReader.OnJumpEvent -= HandleJumpInput;
                inputReader.OnCrouchEvent -= HandleCrouchInput;
                inputReader.OnSprintEvent -= HandleSprintInput;

                inputReader.UnBind();
            }

            _motor?.SetMovementInput(Vector3.zero);

            if (context != null) {
                context.LookInput = Vector2.zero;
                context.CrouchHeld = false;
                context.SprintHeld = false;
            }
        }

        private void OnDestroy() {
            context?.Dispose();
        }

        #endregion

        #region Input

        private void ReadInput() {
            if (inputReader == null || _motor == null)
                return;

            Vector2 moveInput = inputReader.OnMovePoll;

            context.LookInput = inputReader.OnLookPoll;

            Vector3 worldMovement = GetCameraRelativeMovement(moveInput);

            _motor.SetMovementInput(worldMovement);

            if (worldMovement.sqrMagnitude > 0.0001f) {
                _motor.SetFacingDirection(worldMovement);
            }
        }

        private Vector3 GetCameraRelativeMovement(Vector2 input) {
            if (input.sqrMagnitude <= 0.0001f)
                return Vector3.zero;

            Transform orientation = cameraOrientation != null
                ? cameraOrientation
                : transform;

            Vector3 forward = Vector3.ProjectOnPlane(
                orientation.forward,
                Vector3.up
            );

            if (forward.sqrMagnitude <= 0.0001f) {
                forward = Vector3.ProjectOnPlane(
                    transform.forward,
                    Vector3.up
                );
            }

            forward.Normalize();

            Vector3 right = Vector3.Cross(
                Vector3.up,
                forward
            ).normalized;

            Vector3 direction =
                forward * input.y +
                right * input.x;

            return Vector3.ClampMagnitude(direction, 1f);
        }

        private void HandleJumpInput(bool pressed) {
            if (!pressed || context == null)
                return;

            context.JumpBuffer.Set();
        }
        
        private void HandleCrouchInput(bool pressed) {
            if (context == null)
                return;

            context.CrouchHeld = pressed;
        }
        
        private void HandleSprintInput(bool pressed) {
            if (context == null)
                return;

            context.SprintHeld = pressed;
        }

        #endregion

        #region ICharacterMotor

        public void SetMovementInput(Vector3 direction) {
            _motor?.SetMovementInput(direction);
        }

        public void SetFacingDirection(Vector3 direction) {
            _motor?.SetFacingDirection(direction);
        }
        
        public bool TrySetCrouched(bool crouched) {
            return _motor != null && _motor.TrySetCrouched(crouched);
        }

        public bool TryJump() {
            return _motor != null && _motor.TryJump();
        }

        #endregion
        
        #region Debug
        
        private void OnDrawGizmosSelected() {
            if (!drawControllerGizmos)
                return;

            _motor?.DrawGizmos(drawCollisionCasts);

            // Forward sensor is configured but isn't currently used
            // by the motor, so show it as a reference probe.
            if (data != null) {
                Gizmos.color = Color.gray;

                Vector3 origin = transform.position;
                Vector3 end = origin + transform.forward * data.forwardProbeDistance;

                Gizmos.DrawLine(origin, end);
                Gizmos.DrawWireSphere(end, 0.035f);
            }
        }
        
        #endregion
    }
}
