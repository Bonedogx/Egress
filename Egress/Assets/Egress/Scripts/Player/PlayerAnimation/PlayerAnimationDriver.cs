
using System.Collections;
using Blackbox.Runtime.StateMachines.HSM.Core;
using Egress.Scripts.Player.Controller;
using Egress.Scripts.Player.States;
using UnityEngine;

namespace Egress.Scripts.Player.PlayerAnimation {
    [RequireComponent(typeof(Animator))]
    public class PlayerAnimationDriver : MonoBehaviour {
        #region Inspector Fields

        [SerializeField] private float crossFadeDuration = 0.2f;
        [SerializeField] private float movementDampTime = 0.1f;

        #endregion

        #region Private Fields

        private Animator _animator;
        private PlayerController _playerController;
        private PlayerCtx _ctx;

        private State _lastState;

        #endregion

        #region Animation Hashes

        private static readonly int MoveBlendHash = Animator.StringToHash("Base Layer.Move Blend Tree");
        private static readonly int JumpingUpHash = Animator.StringToHash("Base Layer.JumpingUp");
        private static readonly int FallingIdleHash = Animator.StringToHash("Base Layer.FallingIdle");
        private static readonly int WallMantleHash = Animator.StringToHash("Base Layer.WallMantle");
        private static readonly int MoveSpeedHash = Animator.StringToHash("MoveSpeed");
        private static readonly int MoveXHash = Animator.StringToHash("MoveX");
        private static readonly int MoveYHash = Animator.StringToHash("MoveY");

        #endregion

        #region Unity Lifecycle

        private void Awake() {
            _animator = GetComponent<Animator>();
        }

        private IEnumerator Start() {
            yield return new WaitUntil(() =>_playerController = GetComponentInParent<PlayerController>() );
            // _playerController = GetComponentInParent<PlayerController>();

            if (_playerController == null) {
                Debug.LogError("PlayerAnimationDriver requires a PlayerController in its parent hierarchy.", this);

                enabled = false;
                yield return null;
            }

            _ctx = _playerController._ctx;
        }

        private void Update() {
            UpdateMovementParameters();
            UpdateStateAnimation();
        }

        #endregion

        #region Movement

        private void UpdateMovementParameters() {
            if (_ctx == null)
                return;

            Vector2 input = _ctx.MoveInput;

            _animator.SetFloat(MoveXHash, input.x, movementDampTime, Time.deltaTime);

            _animator.SetFloat(MoveYHash, input.y, movementDampTime, Time.deltaTime);

            float normalizedSpeed = Mathf.Clamp01(_ctx.HorizontalSpeed / _ctx.Data.sprintSpeed);

            _animator.SetFloat(MoveSpeedHash, normalizedSpeed, movementDampTime, Time.deltaTime);
        }

        #endregion

        #region State Animation

        private void UpdateStateAnimation() {
            State currentState = _playerController.CurrentState;

            if (currentState == null || currentState == _lastState)
                return;

            _lastState = currentState;

            HandleStateChanged(currentState);
        }

        private void HandleStateChanged(State state) {
            if (state is WalkingState || state is SprintingState) {
                CrossFadeTo(MoveBlendHash);
            }
            else if (state is JumpingState) {
                CrossFadeTo(JumpingUpHash);
            }
            else if (state is FallingState) {
                CrossFadeTo(FallingIdleHash);
            }
            else if (state is MantlingState) {
                CrossFadeTo(WallMantleHash);
            }
        }

        #endregion

        #region Animation Playback

        private void CrossFadeTo(int animationHash) {
            _animator.CrossFade(animationHash, crossFadeDuration);
        }

        #endregion
    }
}
