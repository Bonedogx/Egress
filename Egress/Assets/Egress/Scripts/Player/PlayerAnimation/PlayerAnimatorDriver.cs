
using Blackbox.Runtime.StateMachines.HSM.Core;
using Egress.Scripts.Player.Controller;
using Egress.Scripts.Player.States.Locomotion;
using UnityEngine;

namespace Egress.Scripts.Player.PlayerAnimation {
    [RequireComponent(typeof(PlayerAnimationPlayer))]
    public class PlayerAnimatorDriver : MonoBehaviour {
        #region Inspector Fields

        [SerializeField, Min(0f)]
        private float crossFadeDuration = 0.25f;

        #endregion

        #region Private Fields

        private PlayerController _controller;
        private PlayerAnimationPlayer _animationPlayer;

        private State _activeState;

        private PlayerCtx Context => _controller.Context;

        #endregion

        #region Unity Lifecycle

        private void Awake() {
            _controller = GetComponentInParent<PlayerController>();
            _animationPlayer = GetComponent<PlayerAnimationPlayer>();

            if (_controller == null) {
                Debug.LogError(
                    "PlayerController could not be found.",
                    this
                );

                enabled = false;
                return;
            }

            if (_animationPlayer == null) {
                Debug.LogError(
                    "PlayerAnimationPlayer could not be found.",
                    this
                );

                enabled = false;
            }
        }

        private void OnEnable() {
            if (_controller == null)
                return;

            _controller.OnLocomotionStateChanged += HandleStateChanged;
        }

        private void OnDisable() {
            if (_controller != null) {
                _controller.OnLocomotionStateChanged -= HandleStateChanged;
            }

            _activeState = null;
        }

        private void Update() {
            UpdateCrouchAnimation();
        }

        #endregion

        #region State Handling

        private void HandleStateChanged(
            State previousState,
            State currentState
        ) {
            if (currentState == null)
                return;

            _activeState = currentState;

            PlayStateAnimation(currentState);
        }

        private void PlayStateAnimation(State state) {
            if (state is IdleState) {
                Play(PlayerAnimationId.Idle);
            }
            else if (state is MovingState) {
                Play(PlayerAnimationId.Walk);
            }
            else if (state is SprintingState) {
                Play(PlayerAnimationId.Run);
            }
            else if (state is CrouchingState) {
                PlayCrouchAnimation();
            }
            else if (state is RisingState) {
                Play(PlayerAnimationId.JumpStart);
            }
            else if (state is FallingState) {
                Play(PlayerAnimationId.FallLoop);
            }
        }

        #endregion

        #region Animation Selection

        private void UpdateCrouchAnimation() {
            if (!(_activeState is CrouchingState))
                return;

            PlayCrouchAnimation();
        }

        private void PlayCrouchAnimation() {
            bool isMoving = Context.MoveInput.sqrMagnitude > 0.0001f;

            Play(
                isMoving
                    ? PlayerAnimationId.CrouchWalk
                    : PlayerAnimationId.CrouchIdle
            );
        }

        private void Play(PlayerAnimationId animationId) {
            if (_animationPlayer == null)
                return;

            _animationPlayer.Play(
                animationId,
                crossFadeDuration
            );
        }

        #endregion
    }
}
