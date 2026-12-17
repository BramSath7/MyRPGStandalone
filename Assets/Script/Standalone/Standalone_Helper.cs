using UnityEngine;

public static class Standalone_Helper {
    public static void EnableAction(this UnityEngine.InputSystem.InputActionReference reference) {
        if (reference != null && reference.action != null) {
            reference.action.Enable();
        }
    }
    public static void DisableAction(this UnityEngine.InputSystem.InputActionReference reference) {
        if ( reference != null && reference.action != null) {
            reference.action.Disable();
        }
    }
}
