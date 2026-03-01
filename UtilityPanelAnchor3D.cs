using UnityEngine;

[DisallowMultipleComponent]
public class UtilityPanelAnchor3D : MonoBehaviour
{
    [SerializeField] private bool attachToMainCamera = true;
    [SerializeField] private bool keepAttachedAtRuntime = true;
    [SerializeField] private Vector3 localPosition = new Vector3(0f, -0.40f, 1.15f);
    [SerializeField] private Vector3 localEulerAngles = Vector3.zero;
    [SerializeField] private Vector3 localScale = Vector3.one;

    private void Awake()
    {
        AttachToMainCamera();
        ApplyPose();
    }

    private void OnEnable()
    {
        AttachToMainCamera();
        ApplyPose();
    }

    private void LateUpdate()
    {
        if (!keepAttachedAtRuntime)
            return;

        if (transform.parent == null)
        {
            AttachToMainCamera();
        }

        ApplyPose();
    }

    public void RecenterNow()
    {
        AttachToMainCamera();
        ApplyPose();
    }

    private void AttachToMainCamera()
    {
        if (!attachToMainCamera)
            return;

        Camera cameraRef = Camera.main;
        if (cameraRef == null)
            cameraRef = FindObjectOfType<Camera>();
        if (cameraRef == null)
            return;

        if (transform.parent != cameraRef.transform)
            transform.SetParent(cameraRef.transform, false);
    }

    private void ApplyPose()
    {
        transform.localPosition = localPosition;
        transform.localRotation = Quaternion.Euler(localEulerAngles);
        transform.localScale = localScale;
    }
}

