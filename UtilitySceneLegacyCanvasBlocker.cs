using UnityEngine;

public static class UtilitySceneLegacyCanvasBlocker
{
    public static void Apply(string sceneName)
    {
        if (!IsUtilityScene(sceneName))
            return;

        Canvas[] canvases = Object.FindObjectsOfType<Canvas>(true);
        for (int i = 0; i < canvases.Length; i++)
        {
            Canvas canvas = canvases[i];
            if (canvas == null)
                continue;

            bool keepCanvasObject = IsReticleCanvas(canvas);
            if (keepCanvasObject)
            {
                canvas.gameObject.SetActive(true);
                KeepOnlyReticleContent(canvas.transform);
            }
            else
            {
                canvas.gameObject.SetActive(false);
            }
        }

        GameObject legacyStart = GameObject.Find("StartButton");
        if (legacyStart != null)
            legacyStart.SetActive(false);

        DisableLegacyUtilityRoots();
        DisableLegacyUtilityInteractables();
    }

    private static bool IsUtilityScene(string sceneName)
    {
        return sceneName == GameFlowConfig.StatisticsScene ||
               sceneName == GameFlowConfig.DictionaryScene ||
               sceneName == GameFlowConfig.SettingsScene;
    }

    private static bool IsReticleCanvas(Canvas canvas)
    {
        if (canvas == null)
            return false;

        string canvasName = (canvas.gameObject.name ?? string.Empty).ToLowerInvariant();
        if (canvasName.Contains("reticle"))
            return true;
        return HasReticleNamedChild(canvas.transform);
    }

    private static bool HasReticleNamedChild(Transform root)
    {
        if (root == null)
            return false;

        string n = (root.name ?? string.Empty).ToLowerInvariant();
        if (n.Contains("reticle"))
            return true;

        for (int i = 0; i < root.childCount; i++)
        {
            if (HasReticleNamedChild(root.GetChild(i)))
                return true;
        }

        return false;
    }

    private static void KeepOnlyReticleContent(Transform canvasTransform)
    {
        if (canvasTransform == null)
            return;

        PruneToReticleBranches(canvasTransform);
    }

    private static void PruneToReticleBranches(Transform parent)
    {
        if (parent == null)
            return;

        for (int i = 0; i < parent.childCount; i++)
        {
            Transform child = parent.GetChild(i);
            if (child == null)
                continue;

            bool keepBranch = HasReticleNamedChild(child);
            child.gameObject.SetActive(keepBranch);
            if (keepBranch)
                PruneToReticleBranches(child);
        }
    }

    private static void DisableLegacyUtilityRoots()
    {
        DisableByName("StatisticsCanvas");
        DisableByName("DictionaryCanvas");
        DisableByName("SettingsCanvas");
        DisableByName("StatisticsPanelRoot");
        DisableByName("DictionaryPanelRoot");
        DisableByName("SettingsPanelRoot");
    }

    private static void DisableByName(string name)
    {
        if (string.IsNullOrWhiteSpace(name))
            return;

        GameObject target = GameObject.Find(name);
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

            Transform t = interactable.transform;
            if (IsReticleBranch(t) || IsWorldViewBranch(t))
                continue;

            interactable.enabled = false;
            Collider col = interactable.GetComponent<Collider>();
            if (col != null)
                col.enabled = false;
        }
    }

    private static bool IsReticleBranch(Transform t)
    {
        return HasNameInParentChain(t, "reticle");
    }

    private static bool IsWorldViewBranch(Transform t)
    {
        return HasNameInParentChain(t, "worldroot");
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
