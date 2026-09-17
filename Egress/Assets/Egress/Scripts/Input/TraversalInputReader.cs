using System;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Egress.Scripts.Input {
    [CreateAssetMenu(fileName = "TraversalInputReader", menuName = "Egress/Input/TraversalInputReader")]
    public class TraversalInputReader : ScriptableObject, InputSystem_Actions.ITraversalActions{
        #region Private Fields
        private InputSystem_Actions _input;
        #endregion
        
        #region Public Events

        public event Action<Vector2> OnTetherAimEvent;

        public event Action OnGrappleEvent;
        public event Action OnGlideEvent;
        public event Action OnGlideCancelledEvent;
        public event Action OnReleaseEvent;
        public event Action OnTetherActionEvent;
        #endregion
        
        #region Unity Lifecycle

        private void OnEnable() {
            SetInputCallbacks();
            EnableTraversal();
        }

        private void OnDisable() {
            DisableTraversal();
        }
        #endregion
        
        #region ITraversalActions Implementation
        public void OnGrapple(InputAction.CallbackContext context) {
            if (context.performed) {
                OnGrappleEvent?.Invoke();
            }
        }

        public void OnGlide(InputAction.CallbackContext context) {
            if (context.performed) {
                OnGlideEvent?.Invoke();
            }

            if (context.canceled) {
                OnGlideCancelledEvent?.Invoke();
            }
        }

        public void OnRelease(InputAction.CallbackContext context) {
            if (context.performed) {
                OnReleaseEvent?.Invoke();
            }
        }

        public void OnAirDodge(InputAction.CallbackContext context) {
            
            // TODO: need to remove this later
        }

        public void OnTetherAction(InputAction.CallbackContext context) {
            if (context.performed) {
                OnTetherActionEvent?.Invoke();
            }
        }

        public void OnTetherAim(InputAction.CallbackContext context) {
            OnTetherAimEvent?.Invoke(context.ReadValue<Vector2>());
        }
        #endregion
        
        #region Public API
        
        public void EnableTraversal() => _input.Traversal.Enable();
        
        public void DisableTraversal() => _input.Traversal.Disable();
        #endregion
        
        #region Private API

        private void SetInputCallbacks() {
            if (_input == null) {
                _input = new InputSystem_Actions();
            }
            _input.Traversal.SetCallbacks(this);
        }
        #endregion
    }
}