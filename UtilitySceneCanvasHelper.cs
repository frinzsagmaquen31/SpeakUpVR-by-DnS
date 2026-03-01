using UnityEngine;
using UnityEngine.UI;

public static class UtilitySceneCanvasHelper
{
    private const float DefaultDistance = 1.35f;
    private const float DefaultVerticalOffset = -0.30f;
    private const float DefaultScale = 0.0026f;

    public static Canvas FindOrCreateCanvas(string preferredName, Vector2 size)
    {
        Canvas canvas = FindNamedCanvas(preferredName);
        if (canvas == null)
            canvas = CreateCanvas(preferredName);

        ConfigureCanvas(canvas, size);
        return canvas;
    }

    public static bool ConfigureNamedCanvas(string preferredName, Vector2 size, bool allowCreate = false)
    {
        Canvas canvas = FindNamedCanvas(preferredName);
        if (canvas == null && allowCreate)
            canvas = CreateCanvas(preferredName);

        if (canvas == null)
            return false;

        ConfigureCanvas(canvas, size);
        return true;
    }

    public static Canvas FindNamedCanvasOnly(string preferredName)
    {
        return FindNamedCanvas(preferredName);
    }

    private static Canvas FindNamedCanvas(string preferredName)
    {
        if (string.IsNullOrWhiteSpace(preferredName))
            return null;

        GameObject named = GameObject.Find(preferredName);
        if (named == null)
            return null;

        Canvas canvas = named.GetComponent<Canvas>();
        if (canvas == null || IsReticleObject(canvas.gameObject))
            return null;

        return canvas;
    }

    private static Canvas CreateCanvas(string preferredName)
    {
        string name = string.IsNullOrWhiteSpace(preferredName) ? "UtilityCanvas" : preferredName;
        GameObject go = new GameObject(name, typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        return go.GetComponent<Canvas>();
    }

    public static void ConfigureCanvas(Canvas canvas, Vector2 size)
    {
        if (canvas == null)
            return;

        if (!canvas.gameObject.activeSelf)
            canvas.gameObject.SetActive(true);
        canvas.enabled = true;
        canvas.renderMode = RenderMode.WorldSpace;
        canvas.sortingOrder = 250;
        VrHeadLockedCanvasAnchor headLockedAnchor = canvas.GetComponent<VrHeadLockedCanvasAnchor>();
        if (headLockedAnchor != null)
            headLockedAnchor.enabled = false;

        Camera cameraRef = Camera.main;
        if (cameraRef == null)
            cameraRef = Object.FindObjectOfType<Camera>();
        canvas.worldCamera = cameraRef;

        CanvasScaler scaler = canvas.GetComponent<CanvasScaler>();
        if (scaler == null)
            scaler = canvas.gameObject.AddComponent<CanvasScaler>();
        scaler.dynamicPixelsPerUnit = 20f;
        scaler.referencePixelsPerUnit = 100f;

        RectTransform rect = canvas.GetComponent<RectTransform>();
        rect.sizeDelta = size;

        if (cameraRef != null)
        {
            Transform t = canvas.transform;
            Vector3 forward = Vector3.ProjectOnPlane(cameraRef.transform.forward, Vector3.up);
            if (forward.sqrMagnitude < 0.0001f)
                forward = cameraRef.transform.forward;
            forward.Normalize();

            Vector3 position = cameraRef.transform.position + forward * DefaultDistance + cameraRef.transform.up * DefaultVerticalOffset;
            t.position = position;
            t.rotation = Quaternion.LookRotation(forward, Vector3.up);
            t.localScale = Vector3.one * DefaultScale;
        }
        else
        {
            canvas.transform.position = new Vector3(0f, 1.25f, 1.35f);
            canvas.transform.localScale = Vector3.one * DefaultScale;
        }
    }

    private static bool IsReticleObject(GameObject gameObject)
    {
        if (gameObject == null)
            return false;

        string name = gameObject.name;
        if (name.IndexOf("reticle", System.StringComparison.OrdinalIgnoreCase) >= 0)
            return true;

        Transform cursor = gameObject.transform;
        while (cursor != null)
        {
            if (cursor.name.IndexOf("reticle", System.StringComparison.OrdinalIgnoreCase) >= 0)
                return true;
            cursor = cursor.parent;
        }

        return false;
    }
}
