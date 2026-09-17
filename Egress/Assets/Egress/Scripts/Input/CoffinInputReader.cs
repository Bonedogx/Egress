using System;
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
            }
        }

        public void OnDetach(InputAction.CallbackContext context) {
            if (context.performed) {
                OnDetachEvent?.Invoke();
            }
        }

        public void OnPull(InputAction.CallbackContext context) {
            OnPullEvent?.Invoke(context.ReadValue<Vector2>());
        }

        public void OnPush(InputAction.CallbackContext context) {
            
            //TODO: is this needed here?
        }

        public void OnRecall(InputAction.CallbackContext context) {
            if (context.performed) {
                OnRecallEvent?.Invoke();
            }
        }

        public void OnThrow(InputAction.CallbackContext context) {
            if (context.performed) {
                OnThrowEvent?.Invoke();
            }
        }

        public void OnCoffinAction(InputAction.CallbackContext context) {
            if (context.performed) {
                OnCoffinActionEvent?.Invoke();
            }
        }
        #endregion
        
        #region Public API

        public void EnableCoffin() => _input.Coffin.Enable();
        public void DisableCoffin() => _input.Coffin.Disable();
        
        #endregion
        
        #region Private API

        private void SetInputCallbacks() {
            if (_input == null) {
                _input = new InputSystem_Actions();
            }
            
            _input.Coffin.SetCallbacks(this);
        }
        #endregion
    }
}