using System;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Egress.Scripts.Input {
    [CreateAssetMenu(fileName = "UIInputReader", menuName = "Egress/Input/PlayerInputReader")]
    public class UIInputReader : ScriptableObject, InputControls.IUIActions {
        
        #region Polling Fields

        public Vector2 OnNavigation { get; private set; }
        public Vector2 OnPointer { get; private set; }
        
        #endregion
        
        #region Public Events
        
        public event Action<bool> OnSubmitEvent;
        public event Action<bool> OnCancelEvent;
        public event Action<bool> OnClickEvent;
        
        #endregion
        
        #region Private Fields
        private InputControls _input;
        #endregion
        
        #region IUIActions Implementation
        public void OnNavigate(InputAction.CallbackContext context) {
            Vector2 value = context.ReadValue<Vector2>();
            OnNavigation = value;
        }

        public void OnSubmit(InputAction.CallbackContext context) {
            InputUtils.InvokeBoolAction(context, OnSubmitEvent);
        }

        public void OnCancel(InputAction.CallbackContext context) {
            InputUtils.InvokeBoolAction(context, OnCancelEvent);
        }

        public void OnPoint(InputAction.CallbackContext context) {
            Vector2 value = context.ReadValue<Vector2>();
            OnPointer = value;
        }

        public void OnClick(InputAction.CallbackContext context) {
            InputUtils.InvokeBoolAction(context, OnClickEvent);
        }
        #endregion
        
        #region Public API

        public void Bind() {
            UnBind();
            _input = new InputControls();
            _input.UI.SetCallbacks(this);
            EnableUIInput();
            CursorLock(false);
        }

        public void UnBind() {
            if (_input == null) return;
            _input.Dispose();
            _input = null;
            
            OnNavigation = Vector2.zero;
            OnPointer = Vector2.zero;
        }
        
        public void CursorLock(bool value) {
            Cursor.lockState = value ? CursorLockMode.Locked : CursorLockMode.None;
        }
        
        #endregion
        
        #region Private Fields

        private void EnableUIInput() {
            if (!_input.UI.enabled) {
                _input.UI.Enable();
            }
        }

        private void DisableUIInput() {
            if (_input.UI.enabled) {
                _input.UI.Disable();
            }
        }
        
        #endregion
    }
}