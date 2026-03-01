using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public static class SpeakUpRuntimeBootstrap
{
    private static bool _initialized;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Initialize()
    {
        if (_initialized) return;
        _initialized = true;
        SceneManager.sceneLoaded += OnSceneLoaded;
        EnsureCoreServices();
    }

    private static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        EnsureCoreServices();
        string sceneName = scene.name;
        bool isUtilityScene = IsUtilityScene(sceneName);

        if (sceneName == GameFlowConfig.MainMenuScene)
        {
            EnsureUtilitySceneGazeController();
        }
        if (sceneName == GameFlowConfig.DifficultySelectionScene)
        {
            EnsureComponent<DifficultyPracticeButtonPresenter>("SpeakUp_DifficultyPracticeButtonPresenter");
        }
        if (sceneName == GameFlowConfig.TutorialScene)
        {
            EnsureComponent<TutorialSceneGuidePresenter>("SpeakUp_TutorialSceneGuidePresenter");
        }
        if (isUtilityScene)
        {
            UtilitySceneSanitizer.Apply(sceneName);
            VrUiFactory.DisableRuntimeUtilityPanels();
            FinalizeUtilityGazeWiring(sceneName);
            EnsureComponent<UtilitySceneGazeRetryDriver>("SpeakUp_UtilityGazeRetryDriver")
                .ScheduleUtilitySceneRetries(2.0f, 0.2f);
        }

        if (!isUtilityScene)
            VrGazeButtonAutoWire.ApplyToScene();

        if (GameFlowConfig.IsSpeechLevelScene(sceneName))
        {
            EnsureComponent<SpeechSceneContentApplier>("SpeakUp_SpeechSceneContentApplier");
            EnsureComponent<LevelRunMetrics>("SpeakUp_LevelRunMetrics");
            EnsureComponent<VrSpeechBackButtonPresenter>("SpeakUp_SpeechBackButtonPresenter");
            return;
        }

        if (sceneName == GameFlowConfig.StatisticsScene)
        {
            EnsureComponent<StatisticsController>("SpeakUp_StatisticsController");
            return;
        }

        if (sceneName == GameFlowConfig.DictionaryScene)
        {
            EnsureComponent<PronunciationGuideController>("SpeakUp_DictionaryController");
            return;
        }

        if (sceneName == GameFlowConfig.SettingsScene)
        {
            EnsureComponent<SettingsController>("SpeakUp_SettingsController");
            return;
        }
    }

    private static bool IsUtilityScene(string sceneName)
    {
        return sceneName == GameFlowConfig.StatisticsScene ||
               sceneName == GameFlowConfig.DictionaryScene ||
               sceneName == GameFlowConfig.SettingsScene;
    }

    private static void EnsureUtilitySceneGazeController()
    {
        Camera cameraRef = Camera.main;
        if (cameraRef == null)
            cameraRef = Object.FindObjectOfType<Camera>();
        if (cameraRef == null)
        {
            Debug.LogWarning("[SpeakUpRuntimeBootstrap] No camera found for VRGazeController bootstrap.");
            return;
        }

        VRGazeController gaze = cameraRef.GetComponent<VRGazeController>();
        if (gaze == null)
            gaze = cameraRef.gameObject.AddComponent<VRGazeController>();

        gaze.allowChildInteractables = true;
        gaze.ignoreSelfColliders = true;
        gaze.activationTime = 1.5f;
        EnsureUtilityLayerMaskCoverage(gaze);

        EnsureReticleBranchActive(cameraRef.transform);
        Image preferredProgress = FindPreferredReticleProgressImage(cameraRef.transform);
        if (preferredProgress == null)
            preferredProgress = VrUiFactory.EnsureReticleProgressImage();

        if (preferredProgress != null)
        {
            ConfigureProgressImage(preferredProgress);
            gaze.progressImage = preferredProgress;
        }

        if (gaze.progressImage == null && (Application.isEditor || Debug.isDebugBuild))
            Debug.LogWarning("[SpeakUpRuntimeBootstrap] Reticle Progress image not found in utility scene.");
    }

    private static void FinalizeUtilityGazeWiring(string sceneName)
    {
        if (!IsUtilityScene(sceneName))
            return;

        EnsureUtilitySceneGazeController();
        ForceWireRuntimeUtilityButtons();
        VrGazeButtonAutoWire.ApplyToScene();

        if (!Application.isEditor && !Debug.isDebugBuild)
            return;

        int utilityButtons = 0;
        int wiredButtons = 0;
        Button[] allButtons = Object.FindObjectsOfType<Button>(true);
        for (int i = 0; i < allButtons.Length; i++)
        {
            Button button = allButtons[i];
            if (button == null || !IsUnderVrRuntimeCanvas(button.transform))
                continue;

            utilityButtons++;
            bool hasBridge = button.GetComponent<VrButtonGazeBridge>() != null;
            bool hasCollider = button.GetComponent<BoxCollider>() != null;
            if (hasBridge && hasCollider)
                wiredButtons++;
        }

        if (utilityButtons <= 0)
        {
            Debug.LogWarning("[SpeakUpRuntimeBootstrap] No runtime utility buttons found for gaze wiring.");
            return;
        }

        if (wiredButtons < utilityButtons)
            Debug.LogWarning("[SpeakUpRuntimeBootstrap] Utility gaze wiring incomplete. Wired=" + wiredButtons + "/" + utilityButtons + ".");
    }

    private static void ForceWireRuntimeUtilityButtons()
    {
        Button[] allButtons = Object.FindObjectsOfType<Button>(true);
        for (int i = 0; i < allButtons.Length; i++)
        {
            Button button = allButtons[i];
            if (button == null || !IsUnderVrRuntimeCanvas(button.transform))
                continue;

            if (button.GetComponent<VrButtonGazeBridge>() == null)
                button.gameObject.AddComponent<VrButtonGazeBridge>();

            BoxCollider collider = button.GetComponent<BoxCollider>();
            if (collider == null)
                collider = button.gameObject.AddComponent<BoxCollider>();

            RectTransform rt = button.transform as RectTransform;
            if (rt != null)
            {
                Rect r = rt.rect;
                float width = Mathf.Max(40f, Mathf.Abs(r.width));
                float height = Mathf.Max(24f, Mathf.Abs(r.height));
                collider.center = new Vector3(r.center.x, r.center.y, 0f);
                collider.size = new Vector3(width, height, Mathf.Max(1f, collider.size.z));
            }

            if (!button.gameObject.activeInHierarchy)
                button.gameObject.SetActive(true);
        }
    }

    private static bool IsUnderVrRuntimeCanvas(Transform target)
    {
        Transform cursor = target;
        while (cursor != null)
        {
            Canvas canvas = cursor.GetComponent<Canvas>();
            if (canvas != null && canvas.gameObject.name.StartsWith("Vr", System.StringComparison.Ordinal))
                return true;
            cursor = cursor.parent;
        }

        return false;
    }

    private static void EnsureUtilityLayerMaskCoverage(VRGazeController gaze)
    {
        if (gaze == null)
            return;

        int current = gaze.interactableLayers.value;
        if (current == 0)
            return; // Already using Physics.DefaultRaycastLayers at runtime.

        int requiredMask = 1 << 0; // Default layer.
        int uiLayer = LayerMask.NameToLayer("UI");
        if (uiLayer >= 0)
            requiredMask |= 1 << uiLayer;

        gaze.interactableLayers = current | requiredMask;
    }

    private static Image FindReticleProgressImage()
    {
        GameObject exact = GameObject.Find("Reticle Progress");
        if (exact != null)
        {
            Image image = exact.GetComponent<Image>();
            if (image != null) return image;
        }

        Image[] images = Object.FindObjectsOfType<Image>(true);
        for (int i = 0; i < images.Length; i++)
        {
            Image image = images[i];
            if (image == null) continue;

            string name = image.gameObject.name;
            if (name.IndexOf("reticle", System.StringComparison.OrdinalIgnoreCase) >= 0 &&
                name.IndexOf("progress", System.StringComparison.OrdinalIgnoreCase) >= 0)
            {
                return image;
            }
        }

        return null;
    }

    private static void EnsureReticleBranchActive(Transform cameraTransform)
    {
        if (cameraTransform == null)
            return;

        Transform reticle = cameraTransform.Find("Reticle");
        if (reticle == null)
            return;

        Transform canvas = reticle.Find("Canvas");
        Transform progress = canvas != null ? canvas.Find("Reticle Progress") : reticle.Find("Reticle Progress");

        if (!reticle.gameObject.activeSelf) reticle.gameObject.SetActive(true);
        if (canvas != null && !canvas.gameObject.activeSelf) canvas.gameObject.SetActive(true);
        if (progress != null && !progress.gameObject.activeSelf) progress.gameObject.SetActive(true);
    }

    private static Image FindPreferredReticleProgressImage(Transform cameraTransform)
    {
        if (cameraTransform != null)
        {
            Transform exact = cameraTransform.Find("Reticle/Canvas/Reticle Progress");
            if (exact != null)
            {
                Image image = exact.GetComponent<Image>();
                if (image != null) return image;
            }

            Transform alt = cameraTransform.Find("Reticle/Reticle Progress");
            if (alt != null)
            {
                Image image = alt.GetComponent<Image>();
                if (image != null) return image;
            }
        }

        Image[] images = Object.FindObjectsOfType<Image>(true);
        for (int i = 0; i < images.Length; i++)
        {
            Image image = images[i];
            if (image == null) continue;

            string n = image.gameObject.name ?? string.Empty;
            if (n.Equals("Reticle Progress", System.StringComparison.OrdinalIgnoreCase))
                return image;
        }

        return null;
    }

    private static void ConfigureProgressImage(Image image)
    {
        if (image == null)
            return;

        image.enabled = true;
        image.type = Image.Type.Filled;
        image.fillMethod = Image.FillMethod.Radial360;
        image.fillAmount = 0f;
        image.transform.SetAsLastSibling();

        Canvas parentCanvas = image.GetComponentInParent<Canvas>(true);
        if (parentCanvas != null)
        {
            parentCanvas.overrideSorting = true;
            parentCanvas.sortingOrder = Mathf.Max(parentCanvas.sortingOrder, 2000);
            if (parentCanvas.worldCamera == null)
                parentCanvas.worldCamera = Camera.main;
        }

        Color color = image.color;
        if (color.a < 0.85f)
            color.a = 0.95f;
        if (color.r < 0.1f && color.g < 0.1f && color.b < 0.1f)
            color = new Color(0.12f, 0.95f, 0.3f, color.a);
        image.color = color;
    }

    private static void EnsureCoreServices()
    {
        if (!Application.isEditor && !Debug.isDebugBuild)
            SpeakUpUserSettings.ClearSupabaseOverrides();

        LocalRunStore.Instance.InitializeIfNeeded();
        SupabaseRestClient.Instance.InitializeIfNeeded();
        SupabaseAnonymousAuthService.Instance.InitializeIfNeeded(
            SupabaseClientConfig.ResolveRuntimeConfig(),
            GuestIdentityService.EnsureGuestId());
        AndroidTtsBridge.EnsureInstance();
    }

    private static T EnsureComponent<T>(string gameObjectName) where T : Component
    {
        T existing = Object.FindObjectOfType<T>();
        if (existing != null) return existing;

        GameObject go = new GameObject(gameObjectName);
        return go.AddComponent<T>();
    }

    private sealed class UtilitySceneGazeRetryDriver : MonoBehaviour
    {
        private Coroutine _retryCoroutine;

        public void ScheduleUtilitySceneRetries(float durationSeconds, float intervalSeconds)
        {
            if (_retryCoroutine != null)
                StopCoroutine(_retryCoroutine);

            _retryCoroutine = StartCoroutine(RetryRoutine(durationSeconds, intervalSeconds));
        }

        private IEnumerator RetryRoutine(float durationSeconds, float intervalSeconds)
        {
            float endAt = Time.unscaledTime + Mathf.Max(0f, durationSeconds);
            float wait = Mathf.Max(0.05f, intervalSeconds);

            while (Time.unscaledTime <= endAt)
            {
                string sceneName = SceneManager.GetActiveScene().name;
                UtilitySceneSanitizer.Apply(sceneName);
                VrUiFactory.DisableRuntimeUtilityPanels();
                FinalizeUtilityGazeWiring(sceneName);
                yield return new WaitForSecondsRealtime(wait);
            }

            _retryCoroutine = null;
        }
    }
}
