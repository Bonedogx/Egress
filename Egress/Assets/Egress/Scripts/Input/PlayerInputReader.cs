using System;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Egress.Scripts.Input {
    [CreateAssetMenu(fileName = "PlayerInputReader", menuName = "Egress/Input/PlayerInputReader")]
    public class PlayerInputReader : ScriptableObject, InputControls.IPlayerActions {

        #region Public Events & Properties
        public Vector2 OnMovePoll { get; private set; }
        public Vector2 OnLookPoll { get; private set; }
        public Vector2 OnTargetDirectionPoll { get; private set; }

        public event Action<bool> OnJumpEvent;
        public event Action<bool> OnCrouchEvent;
        public event Action<bool> OnSprintEvent;
        public event Action<bool> OnInteractEvent;
        public event Action<bool> OnAttackEvent;

        public event Action OnPauseEvent;
        #endregion

        #region Private Fields
        private InputControls _input;
        #endregion

        #region Public API
        public void Bind() {
            UnBind();
            _input = new InputControls();
            _input.Player.SetCallbacks(this);
            EnablePlayerInput();
            CursorLock(true);
        }

        public void UnBind() {
            if (_input == null) return;

            DisablePlayerInput();
            _input.Dispose();
            _input = null;

            CursorLock(false);

            OnMovePoll = Vector2.zero;
            OnLookPoll = Vector2.zero;
            OnTargetDirectionPoll = Vector2.zero;
        }

        public void CursorLock(bool value) {
            Cursor.lockState = value ? CursorLockMode.Locked : CursorLockMode.None;
        }

        public void OnDestroy() {
            UnBind();
        }
        #endregion

        #region IPlayerActions Implementation

        public void OnMove(InputAction.CallbackContext context) {
            OnMovePoll = context.ReadValue<Vector2>();
            OnTargetDirectionPoll = OnMovePoll;
        }

        public void OnLook(InputAction.CallbackContext context) {
            Vector2 value = context.ReadValue<Vector2>();
            OnLookPoll = value;
        }

        public void OnJump(InputAction.CallbackContext context) =>
            InputUtils.InvokeBoolAction(context, OnJumpEvent);

        public void OnCrouch(InputAction.CallbackContext context) =>
            InputUtils.InvokeBoolAction(context, OnCrouchEvent);

        public void OnSprint(InputAction.CallbackContext context) =>
            InputUtils.InvokeBoolAction(context, OnSprintEvent);

        public void OnPause(InputAction.CallbackContext context) =>
            InputUtils.InvokeAction(context, OnPauseEvent);

        public void OnAction(InputAction.CallbackContext context) {
            InputUtils.InvokeBoolAction(context, OnInteractEvent);
            InputUtils.InvokeBoolAction(context, OnAttackEvent);
            // if (context.started) {
            //     OnInteractEvent?.Invoke(true);
            //     OnAttackEvent?.Invoke(true);
            // }
            // else if (context.canceled) {
            //     OnInteractEvent?.Invoke(false);
            //     OnAttackEvent?.Invoke(false);
            // }
        }

        #endregion

        #region Private API

        private void EnablePlayerInput() {
            if (!_input.Player.enabled)
                _input.Player.Enable();
        }

        private void DisablePlayerInput() {
            if (_input.Player.enabled)
                _input.Player.Disable();
        }
        #endregion
    }
}
