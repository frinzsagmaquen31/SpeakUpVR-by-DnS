using TMPro;
using UnityEngine;
using UnityEngine.UI;

[DisallowMultipleComponent]
public class DifficultyPracticeButtonPresenter : MonoBehaviour
{
    [Header("Scene Targets")]
    [SerializeField] private string hardButtonName = "HardButton";
    [SerializeField] private string practiceButtonName = "PracticeModeButton";
    [SerializeField] private string practiceLabel = "PRACTICE MODE";
    [SerializeField] private float verticalOffsetFromHard = -120f;
    [SerializeField] private float widthMultiplierFromHard = 2.8f;

    private bool _initialized;

    private void Start()
    {
        EnsurePracticeButton();
    }

    private void OnEnable()
    {
        EnsurePracticeButton();
    }

    private void EnsurePracticeButton()
    {
        if (_initialized)
            return;

        if (Application.isPlaying && UnityEngine.SceneManagement.SceneManager.GetActiveScene().name != GameFlowConfig.DifficultySelectionScene)
            return;

        DifficultyManager difficultyManager = FindObjectOfType<DifficultyManager>(true);
        if (difficultyManager == null)
        {
            Debug.LogWarning("[DifficultyPracticeButtonPresenter] DifficultyManager not found.");
            return;
        }

        GameObject existing = GameObject.Find(practiceButtonName);
        if (existing != null)
        {
            SetButtonLabel(existing, practiceLabel);
            ExpandButtonWidth(existing.transform as RectTransform, null);
            WirePracticeAction(existing, difficultyManager);
            _initialized = true;
            return;
        }

        GameObject hardButton = GameObject.Find(hardButtonName);
        if (hardButton == null)
        {
            Debug.LogWarning("[DifficultyPracticeButtonPresenter] HardButton not found.");
            return;
        }

        RectTransform hardRect = hardButton.transform as RectTransform;
        if (hardRect == null)
        {
            Debug.LogWarning("[DifficultyPracticeButtonPresenter] HardButton has no RectTransform.");
            return;
        }

        GameObject practiceButton = Instantiate(hardButton, hardRect.parent);
        practiceButton.name = practiceButtonName;

        RectTransform practiceRect = practiceButton.transform as RectTransform;
        if (practiceRect != null)
        {
            practiceRect.anchorMin = hardRect.anchorMin;
            practiceRect.anchorMax = hardRect.anchorMax;
            practiceRect.pivot = hardRect.pivot;
            practiceRect.sizeDelta = new Vector2(hardRect.sizeDelta.x, hardRect.sizeDelta.y);
            practiceRect.anchoredPosition = hardRect.anchoredPosition + new Vector2(0f, verticalOffsetFromHard);
            practiceRect.localRotation = Quaternion.identity;
            practiceRect.localScale = Vector3.one;
            ExpandButtonWidth(practiceRect, hardRect);
        }

        SetButtonLabel(practiceButton, practiceLabel);
        WirePracticeAction(practiceButton, difficultyManager);
        _initialized = true;
    }

    private static void SetButtonLabel(GameObject root, string label)
    {
        if (root == null)
            return;

        TMP_Text tmp = root.GetComponentInChildren<TMP_Text>(true);
        if (tmp != null)
        {
            tmp.text = label;
            tmp.enableWordWrapping = false;
            tmp.overflowMode = TextOverflowModes.Overflow;
            tmp.enableAutoSizing = true;
            tmp.fontSizeMin = 24f;
            tmp.fontSizeMax = 52f;
            tmp.alignment = TextAlignmentOptions.Center;
        }

        Text legacy = root.GetComponentInChildren<Text>(true);
        if (legacy != null)
        {
            legacy.text = label;
            legacy.resizeTextForBestFit = true;
            legacy.resizeTextMinSize = 20;
            legacy.resizeTextMaxSize = 52;
            legacy.horizontalOverflow = HorizontalWrapMode.Overflow;
            legacy.verticalOverflow = VerticalWrapMode.Truncate;
            legacy.alignment = TextAnchor.MiddleCenter;
        }
    }

    private void ExpandButtonWidth(RectTransform practiceRect, RectTransform hardRect)
    {
        if (practiceRect == null)
            return;

        float baseWidth = hardRect != null ? hardRect.sizeDelta.x : practiceRect.sizeDelta.x;
        float targetWidth = Mathf.Max(Mathf.Max(baseWidth, baseWidth * Mathf.Max(1f, widthMultiplierFromHard)), 640f);
        practiceRect.sizeDelta = new Vector2(targetWidth, practiceRect.sizeDelta.y);
    }

    private static void WirePracticeAction(GameObject buttonRoot, DifficultyManager manager)
    {
        if (buttonRoot == null || manager == null)
            return;

        // Remove cloned persistent gaze event and rebuild as runtime-only.
        VRInteractable oldInteractable = buttonRoot.GetComponent<VRInteractable>();
        if (oldInteractable != null)
        {
            oldInteractable.enabled = false;
            Object.Destroy(oldInteractable);
        }

        VRInteractable interactable = buttonRoot.AddComponent<VRInteractable>();
        interactable.EnsureEventsInitialized();
        interactable.OnGazeClick.AddListener(manager.StartPracticeMode);
        interactable.RegisterRuntimeClickListener();

        Button button = buttonRoot.GetComponent<Button>();
        if (button != null)
        {
            button.onClick.RemoveAllListeners();
            button.onClick.AddListener(manager.StartPracticeMode);
        }

        BoxCollider collider = buttonRoot.GetComponent<BoxCollider>();
        RectTransform rect = buttonRoot.transform as RectTransform;
        if (rect != null && collider != null)
        {
            Rect r = rect.rect;
            collider.center = new Vector3(r.center.x, r.center.y, 0f);
            collider.size = new Vector3(Mathf.Max(40f, Mathf.Abs(r.width)), Mathf.Max(24f, Mathf.Abs(r.height)), 1f);
        }
    }
}
