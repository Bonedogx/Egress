
using System;
using Blackbox.Core.Attributes;
using Blackbox.Runtime.StateMachines.HSM.Core;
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

        #region Private Fields
        private PlayerCtx _context;
        private Rigidbody _rigidbody;
        private CapsuleCollider _capsule;
        private PlayerControllerMotor _motor;
        
        private PlayerLocomotionStateMachine _locomotion;
        #endregion

        #region Public Properties

        public CharacterMotorState State => _motor != null ? _motor.State : default;
        public PlayerCtx Context => _context;

        #endregion
        
        #region Public Events

        public event Action<State, State> OnLocomotionStateChanged;
        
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

            _context = new PlayerCtx(data, transform, _rigidbody, _capsule);

            _motor = new PlayerControllerMotor(_context);
            _context.Motor = _motor;

            // Build the HSM after the motor is assigned.
            _locomotion = new PlayerLocomotionStateMachine(_context);
            _locomotion.OnActiveStateChanged += HandleLocomotionStateChanged;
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

            if (_context != null) {
                _context.LookInput = Vector2.zero;
                _context.CrouchHeld = false;
                _context.SprintHeld = false;
            }
        }

        private void OnDestroy() {
            if (_locomotion != null) _locomotion.OnActiveStateChanged -= HandleLocomotionStateChanged;
            _context?.Dispose();
        }

        #endregion

        #region Private API

        private void ReadInput() {
            if (inputReader == null || _motor == null)
                return;

            Vector2 moveInput = inputReader.OnMovePoll;

            _context.LookInput = inputReader.OnLookPoll;

            Vector3 worldMovement = GetCameraRelativeMovement(moveInput);

            _motor.SetMovementInput(worldMovement);

            if (worldMovement.sqrMagnitude > 0.0001f) {
                _motor.SetFacingDirection(worldMovement);
            }
        }

        private Vector3 GetCameraRelativeMovement(Vector2 input) {
            if (input.sqrMagnitude <= 0.0001f)
                return Vector3.zero;

            Transform orientation = cameraOrientation != null ? cameraOrientation : transform;

            Vector3 forward = Vector3.ProjectOnPlane(orientation.forward, Vector3.up);

            if (forward.sqrMagnitude <= 0.0001f) {
                forward = Vector3.ProjectOnPlane(transform.forward, Vector3.up);
            }

            forward.Normalize();

            Vector3 right = Vector3.Cross(Vector3.up, forward).normalized;

            Vector3 direction = forward * input.y + right * input.x;

            return Vector3.ClampMagnitude(direction, 1f);
        }

        private void HandleJumpInput(bool pressed) {
            if (!pressed || _context == null)
                return;

            _context.JumpBuffer.Set();
        }
        
        private void HandleCrouchInput(bool pressed) {
            if (_context == null)
                return;

            _context.CrouchHeld = pressed;
        }
        
        private void HandleSprintInput(bool pressed) {
            if (_context == null)
                return;

            _context.SprintHeld = pressed;
        }
        
        private void HandleLocomotionStateChanged(State previousState, State currentState) {
            OnLocomotionStateChanged?.Invoke(previousState, currentState);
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
