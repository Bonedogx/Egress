using System;
using Blackbox.Attributes;
using Blackbox.HSM.Core;
using Blackbox.Logger;
using Blackbox.Utils;
using UnityEngine;

namespace Egress.Scripts.Player {
    [RequireComponent(typeof(Rigidbody), typeof(CapsuleCollider))]
    public class PlayerController : MonoBehaviour {
        #region Inspector Fields
        [SerializeField] private PlayerControllerData data;
        [SerializeField] private PlayerInputReader inputReader;
        #endregion
        
        #region Private Fields
        
        [SerializeField] private Transform _cameraTransform;
        private Rigidbody _rb;
        private CapsuleCollider _collider;
        private Animator _animator;
        
        private PlayerCtx _ctx;
        private StateMachine _machine;
        private PlayerRoot _root;
        private PlayerMover _mover;
        
        private Vector2 _moveInput;
        #endregion
        
        #region Unity Lifecycle
        
        private void Awake() {
            GetComponentReferences();
            
            Vector3 sensorOrigin = transform.position + Vector3.up * _collider.center.y;

            data.GroundSensor = new RaycastSensor(transform) {
                castLength = data.GroundCastLength,
                layerMask = data.GroundLayerMask
            };
            data.GroundSensor.SetCastOrigin(sensorOrigin);
            data.GroundSensor.SetCastDirection(RaycastSensor.CastDirection.Down);
            
            InitializeClasses();
        }

        private void Start() {
            _machine.Start();
        }

        private void OnEnable() {
            inputReader.Bind();
            inputReader.MoveEvent += OnMove;
            inputReader.OnJumpEvent += OnJump;
            inputReader.OnSprintEvent += OnSprintStarted;
            inputReader.OnSprintCancelledEvent += OnSprintEnded;
        }

        private void OnDisable() {
            inputReader.UnBind();
            inputReader.MoveEvent -= OnMove;
            inputReader.OnJumpEvent -= OnJump;
            inputReader.OnSprintEvent -= OnSprintStarted;
            inputReader.OnSprintCancelledEvent -= OnSprintEnded;
        }

        private void Update() {
            _ctx.Data.GroundSensor.Cast();
            _machine.Tick(Time.deltaTime);
        }

        private void FixedUpdate() {
            _mover.Move(this, _rb, data, _ctx.MoveInput, _cameraTransform);
            _mover.UpdateGravity();
        }
        #endregion
        
        #region Private API

        private void InitializeClasses() {
            _mover = new PlayerMover();
            InitializeContext();

            _root = new PlayerRoot(_ctx, null);
            _machine = new StateMachineBuilder(_root).Build();
        }

        private void InitializeContext() {
            _ctx = new PlayerCtx(data, _mover, _rb, _collider) {
                InputReader = inputReader,
                Animator = _animator,
                player = this
            };
        }

        private void GetComponentReferences() {
            _rb = GetComponent<Rigidbody>();
            _collider = GetComponent<CapsuleCollider>();
            _cameraTransform = Camera.main?.transform;
            _animator = GetComponent<Animator>();
        }

        private void OnMove(Vector2 input) {
            _ctx.MoveInput = input;
            CustomLogger.Log(true, "Player controller now inputting " + input);
        }

        private void OnJump() {
            _ctx.BufferJump();
            CustomLogger.Log(true, "Player controller now buffering jumps");
        }

        private void OnSprintStarted() {
            _ctx.SprintHeld = true;
            CustomLogger.Log(true, "Player controller sprinting started");
        }

        private void OnSprintEnded() => _ctx.SprintHeld = false;

        private void OnAnimatorMove() {
            _mover.ApplyRootMotion(_rb, _animator.deltaPosition);
        }

        #endregion
        
        #region Debug API

        public State CurrentLeafState => _root.Leaf();

        private void OnDrawGizmosSelected() {
            if(data == null) return;

            Vector3 origin = transform.position;
            Vector3 end = origin + Vector3.down * data.GroundCastLength;
            
            bool grounded = Application.isPlaying && data.GroundSensor != null && data.GroundSensor.HasDetectedHit();
            Gizmos.color = grounded ? Color.green : Color.red;
            Gizmos.DrawLine(origin, end);
            Gizmos.DrawWireSphere(grounded ? data.GroundSensor.GetPosition() : end, 0.1f);
        }

        #endregion
    }
}