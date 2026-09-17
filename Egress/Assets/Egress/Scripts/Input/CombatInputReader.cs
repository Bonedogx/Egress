using System;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Egress.Scripts.Input {
    [CreateAssetMenu(fileName = "CombatInputReader", menuName = "Egress/Input/CombatInputReader")]
    public class CombatInputReader : ScriptableObject,  InputSystem_Actions.ICombatActions{
        #region Private Fields
        private InputSystem_Actions _input;
        #endregion
        
        #region Public Events

        public event Action<Vector2> OnCombatMoveEvent;
        public event Action<Vector2> OnTargetEvent;

        public event Action OnAttackEvent;
        public event Action OnCounterEvent;
        public event Action OnGrabEvent;
        public event Action OnGadgetEvent;
        public event Action OnEvadeEvent;
        public event Action OnTakeDownEvent;
        public event Action OnTakeDownCancelledEvent;
        
        #endregion
        
        #region Unity Lifecycle

        private void OnEnable() {
            SetInputCallbacks();
            EnableCombat();
        }

        private void OnDisable() {
            DisableCombat();
        }
        #endregion
        
        #region ICombatActions Implementation
        public void OnAttack(InputAction.CallbackContext context) {
            if (context.performed) {
                OnAttackEvent?.Invoke();
            }
        }

        public void OnCounter(InputAction.CallbackContext context) {
            if (context.performed) {
                OnCounterEvent?.Invoke();
            }
        }

        public void OnEvade(InputAction.CallbackContext context) {
            if (context.performed) {
                OnEvadeEvent?.Invoke();
            }
        }

        public void OnGrab(InputAction.CallbackContext context) {
            if (context.performed) {
                OnGrabEvent?.Invoke();
            }
        }

        public void OnTakedown(InputAction.CallbackContext context) {
            if (context.performed) {
                OnTakeDownEvent?.Invoke();
            } 
            if (context.canceled) {
                OnTakeDownCancelledEvent?.Invoke();
            }
        }

        public void OnGadget(InputAction.CallbackContext context) {
            if (context.performed) {
                OnGadgetEvent?.Invoke();
            }
        }

        public void OnTarget(InputAction.CallbackContext context) {
            OnTargetEvent?.Invoke(context.ReadValue<Vector2>());
        }

        public void OnCombatMove(InputAction.CallbackContext context) {
            OnCombatMoveEvent?.Invoke(context.ReadValue<Vector2>());
        }
        #endregion
        
        #region Public API

        public void EnableCombat() => _input.Combat.Enable();
        
        public void DisableCombat() => _input.Combat.Disable();

        #endregion

        #region Private API

        private void SetInputCallbacks() {
            if (_input == null)
                _input = new InputSystem_Actions();
            _input.Combat.SetCallbacks(this);
        }
        #endregion
    }
}