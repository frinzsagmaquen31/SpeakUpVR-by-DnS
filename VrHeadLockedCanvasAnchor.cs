using UnityEngine;

public class VrHeadLockedCanvasAnchor : MonoBehaviour
{
    [Min(0.5f)] public float distance = 2.0f;
    [Range(-1.5f, 1.5f)] public float horizontalOffset = 0f;
    [Range(-1.5f, 1.5f)] public float verticalOffset = 0f;

    private Transform _cameraTransform;

    private void OnEnable()
    {
        AttachToMainCamera();
    }

    private void LateUpdate()
    {
        if (_cameraTransform == null || transform.parent != _cameraTransform)
            AttachToMainCamera();

        if (_cameraTransform == null)
            return;

        transform.localPosition = new Vector3(horizontalOffset, verticalOffset, distance);
        transform.localRotation = Quaternion.identity;
    }

    public void AttachToMainCamera()
    {
        Camera cam = Camera.main;
        if (cam == null)
        {
            cam = FindObjectOfType<Camera>();
        }

        if (cam == null)
            return;

        _cameraTransform = cam.transform;
        transform.SetParent(_cameraTransform, false);
        transform.localPosition = new Vector3(horizontalOffset, verticalOffset, distance);
        transform.localRotation = Quaternion.identity;
    }
}
