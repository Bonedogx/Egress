using System;
using Blackbox.Core.Attributes;
using Blackbox.Core.Timers;
using Blackbox.Core.Utils;
using Blackbox.Runtime.Services.Service_Locator;
using Blackbox.Runtime.StateMachines.HSM.Core;
using Egress.Scripts.Input;
using Egress.Scripts.Player.States;
using UnityEngine;

namespace Egress.Scripts.Player.Controller {
    [RequireComponent(typeof(CapsuleCollider), typeof(Rigidbody))]
    public class PlayerController : MonoBehaviour {
        #region Inspector Fields
        [Title("Player Controller")]
        [Header("References")]
        [Tooltip("Input reader Scriptable Object")]
        [Required("Assign Input SO here!")]
        [SerializeField] private PlayerInputReader inputReader;

        [Required("Assign Controller Data SO here!")]
        [Tooltip("Player Controller Data Scriptable Object")]
        [SerializeField] private PlayerControllerData data;

        [Tooltip("Transform the player faces and moves relative to (the Main Camera). Falls back to Camera.main.")]
        [SerializeField] private Transform orientation;

        [Header("Capsule Followers (optional)")]
        [Tooltip("Eye-height child that the camera tracks. Moves down when the capsule shrinks.")]
        [SerializeField] private Transform cameraTarget;
        [Tooltip("Visible capsule mesh (a default Unity capsule, child of the player). Scaled to match the collider. " +
                 "Its own collider is removed at startup: a second collider scaled every step pushes the body off the ground.")]
        [SerializeField] private Transform capsuleVisual;
        
        [Header("Interaction Input")]
        [SerializeField, Min(0.1f)] private float interactHoldThreshold = 0.35f;
        
        
        [Header("Debug")]
        [Tooltip("Read-only: the active state path, root to leaf.")]
        [SerializeField, ReadOnly] private string currentState;
        [Tooltip("Logs a warning with capsule numbers every time the ground is lost without a jump or dive.")]
        [SerializeField] private bool logUnexpectedGroundLoss;
        #endregion

        #region Private Fields

        private CountdownTimer _interactHoldTimer;
        
        public PlayerCtx _ctx;
        private StateMachine _machine;
        private State _lastLeaf;
        
        private bool _wasGrounded;
        private bool _interactHeld;
        private bool _holdInteractionTriggered;
        #endregion
        
        #region Public Events
        public event Action InteractRequested;
        public event Action DragRequested;
        public event Action DragReleased;
        public event Action AttackRequested;
        #endregion
        
        #region Public Properties
        
        public Vector2 TargetSelectionInput => inputReader != null ? inputReader.OnTargetDirectionPoll : Vector2.zero;
        
        #endregion
        
        #region Unity Lifecycle
        private void Awake() {
            var rb = GetComponent<Rigidbody>();
            rb.constraints = RigidbodyConstraints.FreezeRotation;
            rb.interpolation = RigidbodyInterpolation.Interpolate;
            rb.useGravity = true; // Unity gravity; PlayerMotor only adds the extra fall gravity

            // The visual is only a picture. A collider on it becomes part of the Rigidbody and fights the real capsule.
            if (capsuleVisual != null) {
                foreach (Collider c in capsuleVisual.GetComponentsInChildren<Collider>()) Destroy(c);
            }

            Transform cam = orientation != null ? orientation : Camera.main.transform;
            _ctx = new PlayerCtx(this, data, rb, GetComponent<CapsuleCollider>(), cam) {
                CameraTarget = cameraTarget,
                CapsuleVisual = capsuleVisual
            };
            _ctx.Motor.SnapCapsule(); // height + center correct from frame one
            _machine = new StateMachineBuilder(new PlayerRoot(_ctx)).Build();
            
            _interactHoldTimer = new CountdownTimer(interactHoldThreshold);
        }

        private void OnEnable() {
            inputReader.Bind();
            inputReader.OnJumpEvent += OnJump;
            inputReader.OnCrouchEvent += OnCrouch;
            inputReader.OnSprintEvent += OnSprint;
            inputReader.OnInteractEvent += OnInteract;
        }

        private void Start() {
            _ctx.UpdateSensors(); // so the machine starts in Grounded or Airborne correctly
            _machine.Start();
            UpdateDebugState();
            ServiceLocator.Global.Register(this);
        }

        private void Update() {
            _ctx.MoveInput = inputReader.OnMovePoll;

            if (_interactHeld && !_holdInteractionTriggered && _interactHoldTimer.isFinished) {
                _holdInteractionTriggered = true;
                DragRequested?.Invoke();
                Debug.Log("PlayerController: Drag requested.", this);
            }
        }

        private void FixedUpdate() {
            float dt = Time.fixedDeltaTime;

            _ctx.UpdateSensors();
            CheckGroundLoss();

            _ctx.Motor.FaceMoveDirection(dt);
            
            _machine.Tick(dt);
            
            _ctx.Motor.TickCombatMovement(dt);
            
            _ctx.Motor.ResizeCapsule(dt);
            
            UpdateDebugState();
        }

        private void OnDisable() {
            inputReader.OnJumpEvent -= OnJump;
            inputReader.OnCrouchEvent -= OnCrouch;
            inputReader.OnSprintEvent -= OnSprint;
            inputReader.OnInteractEvent -= OnInteract;
            inputReader.UnBind();
        }

        private void OnDestroy() {
            _ctx?.Dispose();
            _interactHoldTimer?.Stop();
            _interactHeld = false;
            _holdInteractionTriggered = false;
        }

        #endregion

        #region Public API
        public State CurrentState => _machine?.Root.Leaf();
        
        public void SetDead(bool dead) => _ctx.IsDead = dead;
        #endregion

        #region Input
        private void OnSprint(bool held) => _ctx.SprintHeld = held;

        private void OnJump(bool held) {
            _ctx.JumpHeld = held;
            if (held) _ctx.JumpBuffer.Set();
        }

        private void OnCrouch(bool held) {
            _ctx.CrouchHeld = held;
            if (held) _ctx.CrouchBuffer.Set();
        }
        
        private void OnInteract(bool held) {
            if (held) {
                _interactHeld = true;
                _holdInteractionTriggered = false;

                _interactHoldTimer.Reset(interactHoldThreshold);
                _interactHoldTimer.Start();

                return;
            }

            if (!_interactHeld)
                return;

            _interactHeld = false;
            _interactHoldTimer.Stop();

            bool wasHoldInteraction = _holdInteractionTriggered;
            _holdInteractionTriggered = false;

            if (wasHoldInteraction)
                DragReleased?.Invoke();
            else
                InteractRequested?.Invoke();
        }

        private void OnAttack(bool held) {
            if (held) {
                
            }
        }
        #endregion

        #region Debug
        // Turn on "Log Unexpected Ground Loss" and crouch / slide. The line tells you which of the usual suspects it is:
        //  - capBottomAboveFeet not ~0       -> collider height/center don't match the pivot
        //  - rayHit=False with vy ~ 0        -> the ray genuinely misses (mask / origin / length)
        //  - rayHit=True                     -> slope check (slope above Max Slope Angle) or the ground lock
        private void CheckGroundLoss() {
            bool grounded = _ctx.IsGrounded;
            if (logUnexpectedGroundLoss && _wasGrounded && !grounded && !_ctx.GroundLockTimer.isRunning) {
                CapsuleCollider cap = _ctx.CapCollider;
                Debug.LogWarning(
                    $"[Ground lost] state={currentState} capH={cap.height:F2} capCenterY={cap.center.y:F2} " +
                    $"capBottomAboveFeet={cap.bounds.min.y - transform.position.y:F3} vy={_ctx.Velocity.y:F2} " +
                    $"rayHit={_ctx.GroundSensor.HasDetectedHit()} slope={_ctx.SlopeAngle:F1}", this);
            }
            _wasGrounded = grounded;
        }

        // Only rebuilds the string when the active leaf changes, so it costs nothing on a normal frame.
        private void UpdateDebugState() {
            State leaf = _machine.Root.Leaf();
            if (leaf == _lastLeaf) return;
            _lastLeaf = leaf;

            // PathToRoot walks leaf -> root, so prepend to end up with root -> leaf.
            string path = string.Empty;
            foreach (State state in leaf.PathToRoot()) {
                string name = state.GetType().Name.Replace("State", string.Empty);
                path = path.Length == 0 ? name : name + " > " + path;
            }

            currentState = path;
        }
        #endregion
    }
}