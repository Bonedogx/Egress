using System;
using Blackbox.Logger;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Egress.Scripts.Input {
    [CreateAssetMenu(fileName = "CoffinInputReader", menuName = "Egress/Input/CoffinInputReader")]
    public class CoffinInputReader : ScriptableObject, InputSystem_Actions.ICoffinActions {
        #region Private Fields
        private InputSystem_Actions _input;
        #endregion
        
        #region Public Events

        public event Action<Vector2> OnPullEvent;
        public event Action OnPushEvent;
        public event Action OnAttachEvent;
        public event Action OnDetachEvent;
        public event Action OnRecallEvent;
        public event Action OnThrowEvent;
        public event Action OnCoffinActionEvent;
        #endregion
        
        #region Unity Lifecycle

        private void OnEnable() {
            SetInputCallbacks();
            EnableCoffin();
        }

        private void OnDisable() {
            DisableCoffin();
        }
        #endregion
        
        #region ICoffinActions Implementation
        public void OnAttach(InputAction.CallbackContext context) {
            if (context.performed) {
                OnAttachEvent?.Invoke();
                CustomLogger.Log(true, "OnAttach Invoked");
            }
        }

        public void OnDetach(InputAction.CallbackContext context) {
            if (context.performed) {
                OnDetachEvent?.Invoke();
                CustomLogger.Log(true, "Detach Invoked");
            }
        }

        public void OnPull(InputAction.CallbackContext context) {
            OnPullEvent?.Invoke(context.ReadValue<Vector2>());
            CustomLogger.Log(true, "OnPull Invoked");
        }

        public void OnPush(InputAction.CallbackContext context) {
            OnPushEvent?.Invoke();
            CustomLogger.Log(true, "OnPush Invoked");
            //TODO: is this needed here?
        }

        public void OnRecall(InputAction.CallbackContext context) {
            if (context.performed) {
                OnRecallEvent?.Invoke();
                CustomLogger.Log(true, "OnRecall Invoked");
            }
        }

        public void OnThrow(InputAction.CallbackContext context) {
            if (context.performed) {
                OnThrowEvent?.Invoke();
                CustomLogger.Log(true, "OnThrow Invoked");
            }
        }

        public void OnCoffinAction(InputAction.CallbackContext context) {
            if (context.performed) {
                OnCoffinActionEvent?.Invoke();
                CustomLogger.Log(true, "OnCoffinAction Invoked");
            }
        }
        #endregion
        
        #region Public API

        public void Bind() {
            SetInputCallbacks();
            EnableCoffin();
        }

        public void UnBind() {
            DisableCoffin();
        }

        public void EnableCoffin() => _input.Coffin.Enable();
        public void DisableCoffin() => _input.Coffin.Disable();
        
        #endregion
        
        #region Private API

        private void SetInputCallbacks() {
            _input = new InputSystem_Actions();
            _input.Coffin.SetCallbacks(this);
        }
        #endregion
    }
}