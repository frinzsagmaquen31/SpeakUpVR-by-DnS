using UnityEngine;

public static class UtilitySceneSanitizer
{
    public static void Apply(string sceneName)
    {
        if (!IsUtilityScene(sceneName))
            return;

        DisableLegacyCanvasesKeepReticleOnly();
        DisableLegacyUtilityRoots();
        DisableLegacyUtilityInteractables();
    }

    private static bool IsUtilityScene(string sceneName)
    {
        return sceneName == GameFlowConfig.StatisticsScene ||
               sceneName == GameFlowConfig.DictionaryScene ||
               sceneName == GameFlowConfig.SettingsScene;
    }

    private static void DisableLegacyCanvasesKeepReticleOnly()
    {
        Canvas[] canvases = Object.FindObjectsOfType<Canvas>(true);
        for (int i = 0; i < canvases.Length; i++)
        {
            Canvas canvas = canvases[i];
            if (canvas == null)
                continue;

            // Keep reticle canvases and our runtime VR canvases (names starting with "Vr")
            bool isReticleCanvas = IsReticleCanvas(canvas);
            bool isVrRuntimeCanvas = IsVrRuntimeCanvas(canvas);
            // Also keep any canvas that is an ancestor of a known reticle object so we never
            // accidentally disable the hierarchy branch that holds the gaze progress ring.
            bool ancestorsReticle = IsAncestorOfReticle(canvas);
            bool keepCanvasObject = isReticleCanvas || isVrRuntimeCanvas || ancestorsReticle;
            canvas.gameObject.SetActive(keepCanvasObject);

            // Preserve full reticle hierarchy exactly as authored (Background/Foundation/Progress).
            // Do not prune reticle canvas children, otherwise existing gaze visuals can disappear.
        }
    }

    // Returns true when the canvas's own transform is a parent of a known reticle object.
    private static bool IsAncestorOfReticle(Canvas canvas)
    {
        if (canvas == null) return false;

        // Check the two known hierarchy paths for the reticle progress image.
        GameObject reticleProgress =
            GameObject.Find("Player/Main Camera/Reticle/Canvas/Reticle Progress") ??
            GameObject.Find("Main Camera/Reticle/Canvas/Reticle Progress") ??
            GameObject.Find("Player/Main Camera/Reticle/Reticle Progress") ??
            GameObject.Find("Reticle Progress");

        if (reticleProgress == null) return false;

        Transform cursor = reticleProgress.transform;
        while (cursor != null)
        {
            if (cursor == canvas.transform)
                return true;
            cursor = cursor.parent;
        }
        return false;
    }

    private static bool IsVrRuntimeCanvas(Canvas canvas)
    {
        if (canvas == null)
            return false;
        string canvasName = canvas.gameObject.name ?? string.Empty;
        return canvasName.StartsWith("Vr", System.StringComparison.Ordinal);
    }

    private static bool IsReticleCanvas(Canvas canvas)
    {
        if (canvas == null)
            return false;

        string canvasName = (canvas.gameObject.name ?? string.Empty).ToLowerInvariant();
        if (canvasName.Contains("reticle"))
            return true;

        return HasReticleNamedDescendantOrSelf(canvas.transform);
    }

    private static void KeepOnlyReticleContent(Transform root)
    {
        if (root == null)
            return;

        for (int i = 0; i < root.childCount; i++)
        {
            Transform child = root.GetChild(i);
            if (child == null)
                continue;

            // Keep the branch if it IS a reticle node, CONTAINS one anywhere in its subtree,
            // or is itself the direct parent of such a node (ancestor guard).
            bool keepBranch = HasReticleNamedDescendantOrSelf(child);
            child.gameObject.SetActive(keepBranch);
            if (keepBranch)
                KeepOnlyReticleContent(child);
        }
    }

    // True if this transform or any descendant has "reticle" in its name.
    private static bool HasReticleNamedDescendantOrSelf(Transform root)
    {
        if (root == null)
            return false;

        string n = (root.name ?? string.Empty).ToLowerInvariant();
        if (n.Contains("reticle"))
            return true;

        for (int i = 0; i < root.childCount; i++)
        {
            if (HasReticleNamedDescendantOrSelf(root.GetChild(i)))
                return true;
        }
        return false;
    }

    private static void DisableLegacyUtilityRoots()
    {
        // Disable legacy world-mesh roots; do NOT disable the Vr* runtime canvases
        DisableByName("StatisticsCanvas");
        DisableByName("DictionaryCanvas");
        DisableByName("SettingsCanvas");
        DisableByName("StatisticsWorldRoot");
        DisableByName("DictionaryWorldRoot");
        DisableByName("SettingsWorldRoot");
        DisableByName("SpeakUpUtilityReticleCanvas");
        DisableByName("SpeakUpRuntimeReticleCanvas");
        DisableByName("SpeakUpUtilityReticleProgress");
        DisableByName("StatisticsPanelRoot");
        DisableByName("DictionaryPanelRoot");
        DisableByName("SettingsPanelRoot");
        DisableByName("StartButton");
        DisableByPath("Player/Main Camera/Reticle/ReticleCanvas");
        DisableByPath("Main Camera/Reticle/ReticleCanvas");
    }

    private static void DisableByName(string name)
    {
        if (string.IsNullOrWhiteSpace(name))
            return;

        GameObject target = GameObject.Find(name);
        if (target != null)
            target.SetActive(false);
    }

    private static void DisableByPath(string path)
    {
        if (string.IsNullOrWhiteSpace(path))
            return;

        GameObject target = GameObject.Find(path);
        if (target != null)
            target.SetActive(false);
    }

    private static void DisableLegacyUtilityInteractables()
    {
        VRInteractable[] interactables = Object.FindObjectsOfType<VRInteractable>(true);
        for (int i = 0; i < interactables.Length; i++)
        {
            VRInteractable interactable = interactables[i];
            if (interactable == null)
                continue;

            if (interactable.GetComponent<VrButtonGazeBridge>() != null)
                continue;

            Transform t = interactable.transform;
            if (IsReticleBranch(t))
                continue;

            interactable.enabled = false;
            Collider collider = interactable.GetComponent<Collider>();
            if (collider != null)
                collider.enabled = false;
        }
    }

    private static bool IsReticleBranch(Transform t)
    {
        return HasNameInParentChain(t, "reticle");
    }

    private static bool HasNameInParentChain(Transform t, string token)
    {
        if (t == null || string.IsNullOrWhiteSpace(token))
            return false;

        Transform cursor = t;
        while (cursor != null)
        {
            string n = cursor.name ?? string.Empty;
            if (n.IndexOf(token, System.StringComparison.OrdinalIgnoreCase) >= 0)
                return true;
            cursor = cursor.parent;
        }

        return false;
    }
}
