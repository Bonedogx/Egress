using System;
using Blackbox.Logger;
using UnityEngine;
using UnityEngine.InputSystem;

[CreateAssetMenu(fileName = "PlayerInputReader", menuName = "Egress/Input/PlayerInputReader")]
public class PlayerInputReader : ScriptableObject, InputSystem_Actions.IPlayerActions {
    #region Private Fields
    private InputSystem_Actions _input;
    #endregion
    
    #region Public Events

    public event Action<Vector2> MoveEvent;
    public event Action<Vector2> LookEvent;

    public event Action OnJumpEvent;
    public event Action OnJumpCancelledEvent;
    public event Action OnDodgeEvent;
    public event Action OnSprintEvent;
    public event Action OnSprintCancelledEvent;
    public event Action OnCrouchEvent;
    public event Action OnCrouchCancelledEvent;
    public event Action OnInteractEvent;
    public event Action OnLockOnEvent;
    public event Action OnCameraResetEvent;
    #endregion
    
    #region Unity Lifecycle

    private void OnEnable() {
        Bind();
    }

    private void OnDisable() {
        UnBind();
    }
    #endregion
    
    #region IPlayerActions Implementation
    public void OnMove(InputAction.CallbackContext context) {
        MoveEvent?.Invoke(context.ReadValue<Vector2>());
    }

    public void OnLook(InputAction.CallbackContext context) {
        LookEvent?.Invoke(context.ReadValue<Vector2>());
    }

    public void OnJump(InputAction.CallbackContext context) {
        if (context.performed) {
            OnJumpEvent?.Invoke();
        }else if (context.canceled) {
            OnJumpCancelledEvent?.Invoke();
        }
    }

    public void OnDodge(InputAction.CallbackContext context) {
        if (context.performed) {
            OnDodgeEvent?.Invoke();
        }
    }

    public void OnSprint(InputAction.CallbackContext context) {
        if (context.performed) {
            OnSprintEvent?.Invoke();
        }
        if (context.canceled) {
            OnSprintCancelledEvent?.Invoke();
        }
    }

    public void OnCrouch(InputAction.CallbackContext context) {
        if (context.performed) {
            OnCrouchEvent?.Invoke();
        }
        if (context.canceled) {
            OnCrouchCancelledEvent?.Invoke();
        }
    }

    public void OnInteract(InputAction.CallbackContext context) {
        if (context.performed) {
            OnInteractEvent?.Invoke();
        }
    }

    public void OnLockOn(InputAction.CallbackContext context) {
        if (context.performed) {
            OnLockOnEvent?.Invoke();
        }
    }

    public void OnCameraReset(InputAction.CallbackContext context) {
        if (context.performed) {
            OnCameraResetEvent?.Invoke();
        }
    }
    #endregion
    
    #region Public API

    public void Bind() {
        SetInputCallbacks();
        EnablePlayer();
    }

    public void UnBind() {
        DisablePlayer();
    }

    public void CursorLockState(bool state) {
        Cursor.lockState = state ? CursorLockMode.Locked : CursorLockMode.None;
    }

    public void EnablePlayer() => _input.Player.Enable();
    
    public void DisablePlayer() => _input.Player.Disable();
    #endregion
    
    #region Private API

    private void SetInputCallbacks() {
        _input = new InputSystem_Actions();
        _input.Player.SetCallbacks(this);
        CustomLogger.Log(true, "Player Input Reader has now set up callback to this scriptable object" + name);
    }
    #endregion
}