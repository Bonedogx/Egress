using System;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Egress.Scripts.Input {
    [CreateAssetMenu(fileName = "WeaponInputReader", menuName = "Egress/Input/WeaponInputReader")]
    public class WeaponInputReader : ScriptableObject, InputSystem_Actions.IWeaponActions{
        #region Private Fields
        private InputSystem_Actions _input;
        #endregion
        
        #region Public Events

        public event Action<Vector2> OnAimEvent;
        
        public event Action OnFireEvent;
        public event Action OnReloadEvent;
        
        #endregion
        
        #region Unity Lifecycle

        private void OnEnable() {
            SetInputCallbacks();
            EnableWeapon();
        }

        private void OnDisable() {
            DisableWeapon();
        }
        #endregion
        
        #region IWeaponAction Implementation
        public void OnAim(InputAction.CallbackContext context) {
            OnAimEvent?.Invoke(context.ReadValue<Vector2>());
        }

        public void OnFire(InputAction.CallbackContext context) {
            if (context.performed) {
                OnFireEvent?.Invoke();
            }
        }

        public void OnReload(InputAction.CallbackContext context) {
            if (context.performed) {
                OnReloadEvent?.Invoke();
            }
        }
        #endregion
        
        #region Public API

        public void EnableWeapon() => _input.Weapon.Enable();
        public void DisableWeapon() => _input.Weapon.Disable();
        
        #endregion
        
        #region Private API

        private void SetInputCallbacks() {
            if (_input == null) {
                _input = new InputSystem_Actions();
            }
            
            _input.Weapon.SetCallbacks(this);
        }
        #endregion
    }
}