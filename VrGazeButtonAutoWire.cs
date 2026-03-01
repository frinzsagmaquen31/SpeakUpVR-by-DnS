using UnityEngine;
using UnityEngine.UI;

public static class VrGazeButtonAutoWire
{
    public static void ApplyToScene(bool debugLogs = false)
    {
        Button[] buttons = Object.FindObjectsOfType<Button>(true);
        int wired = 0;
        int skippedManual = 0;

        for (int i = 0; i < buttons.Length; i++)
        {
            Button button = buttons[i];
            if (button == null) continue;

            VrButtonGazeBridge existingBridge = button.GetComponent<VrButtonGazeBridge>();
            if (existingBridge != null)
            {
                EnsureColliderForManualButton(button);
                continue;
            }

            VRInteractable manualInteractable = button.GetComponent<VRInteractable>();

            if (manualInteractable != null)
            {
                EnsureColliderForManualButton(button);
                if (manualInteractable.HasClickListeners())
                {
                    skippedManual++;
                    continue;
                }
            }

            button.gameObject.AddComponent<VrButtonGazeBridge>();
            wired++;
        }

        if (debugLogs && (wired > 0 || skippedManual > 0))
        {
            Debug.Log("[VrGazeButtonAutoWire] Added=" + wired + " skippedManual=" + skippedManual + ".");
        }
    }

    private static void EnsureColliderForManualButton(Button button)
    {
        if (button == null) return;

        RectTransform rectTransform = button.transform as RectTransform;
        if (rectTransform == null) return;

        BoxCollider boxCollider = button.GetComponent<BoxCollider>();
        bool created = false;
        if (boxCollider == null)
        {
            boxCollider = button.gameObject.AddComponent<BoxCollider>();
            created = true;
        }

        Rect rect = rectTransform.rect;
        float minWidth = 40f;
        float minHeight = 24f;
        float targetWidth = Mathf.Max(minWidth, rect.width);
        float targetHeight = Mathf.Max(minHeight, rect.height);

        bool invalidSize = boxCollider.size.x < minWidth || boxCollider.size.y < minHeight || boxCollider.size.z < 1f;
        if (!created && !invalidSize)
            return;

        boxCollider.center = new Vector3(rect.center.x, rect.center.y, 0f);
        boxCollider.size = new Vector3(targetWidth, targetHeight, 8f);
    }
}
