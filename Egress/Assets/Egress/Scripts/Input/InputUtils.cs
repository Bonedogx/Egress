using System;
using Unity.Scripting.LifecycleManagement;
using UnityEngine.InputSystem;

namespace Egress.Scripts.Input {
    [AutoStaticsCleanup]
    public static class InputUtils {
        public static void InvokeBoolAction(InputAction.CallbackContext context, Action<bool> @event) {
            if (context.performed) {
                @event?.Invoke(true);
            }
            else if (context.canceled) {
                @event?.Invoke(false);
            }
        }

        public static void InvokeAction(InputAction.CallbackContext context, Action @event) {
            if (context.performed) {
                @event?.Invoke();
            }
        }
    }
}