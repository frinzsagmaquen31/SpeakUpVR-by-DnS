#if UNITY_EDITOR || UNITY_STANDALONE
using UnityEngine;
using UnityEngine.InputSystem; // New Input System namespace

public class MouseLook : MonoBehaviour
{
    public float mouseSensitivity = 60f;
    private float xRotation = 0f;
    private bool cursorLocked = true;

    void Start()
    {
        LockCursor();
    }

    void Update()
    {
        // Disable mouse look when running on Android (VR handles head movement)
        if (Application.platform == RuntimePlatform.Android)
            return;

        // Toggle lock with "B" key
        if (Keyboard.current.bKey.wasPressedThisFrame)
        {
            cursorLocked = !cursorLocked;
            if (cursorLocked) LockCursor();
            else UnlockCursor();
        }

        if (!cursorLocked) return;

        // Read mouse delta from the new Input System
        Vector2 mouseDelta = Mouse.current.delta.ReadValue() * mouseSensitivity * Time.deltaTime;

        // Vertical rotation (up/down)
        xRotation -= mouseDelta.y;
        xRotation = Mathf.Clamp(xRotation, -90f, 90f);
        transform.localRotation = Quaternion.Euler(xRotation, 0f, 0f);

        // Horizontal rotation (left/right)
        transform.parent.Rotate(Vector3.up * mouseDelta.x);
    }

    void LockCursor()
    {
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
    }

    void UnlockCursor()
    {
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }
}
#endif
