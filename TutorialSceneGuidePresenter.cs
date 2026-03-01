using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

[DisallowMultipleComponent]
public class TutorialSceneGuidePresenter : MonoBehaviour
{
    [SerializeField] private bool debugLogs;
    [SerializeField] private string startButtonName = "StartButton";
    [SerializeField] private string uploadButtonName = "UploadPassageButton";
    [SerializeField] private string uploadButtonLabel = "UPLOAD PASSAGE";
    [SerializeField] private float uploadButtonVerticalOffset = -132f;
    [SerializeField] private float uploadButtonWidthMultiplier = 2.1f;
    [SerializeField] private float uploadButtonHeightMultiplier = 1.35f;

    [Header("Hard Upload Colors")]
    [SerializeField] private Color uploadTextColor = Color.white;

    private Text _titleText;
    private Text _bodyText;
    private Text _startText;
    private Button _startButton;
    private Button _uploadButton;
    private string _runtimeStatus = "";
    private string _cachedNextLevel;
    private int _cachedDifficulty;

    private void Start()
    {
        ApplyGuide();
    }

    private void ApplyGuide()
    {
        if (UnityEngine.SceneManagement.SceneManager.GetActiveScene().name != GameFlowConfig.TutorialScene)
            return;

        EnsureViewRefs();

        _cachedNextLevel = PlayerPrefs.GetString(GameFlowConfig.NextLevelPrefKey, GameFlowConfig.AuditoriumScene);
        _cachedDifficulty = GameFlowConfig.NormalizeDifficulty(PlayerPrefs.GetInt(GameFlowConfig.DifficultyPrefKey, 1));

        bool shouldShowUpload = ShouldShowHardUpload(_cachedNextLevel, _cachedDifficulty);
        EnsureUploadButton(shouldShowUpload);
        UpdateStartButtonAvailability();

        SpeechPassageProvider.TutorialGuide guide = SpeechPassageProvider.BuildTutorialGuide(_cachedNextLevel, _cachedDifficulty);

        if (!string.IsNullOrWhiteSpace(_runtimeStatus))
            guide.body = guide.body + "\n\n" + _runtimeStatus;

        if (_titleText != null) _titleText.text = guide.title;
        if (_bodyText != null) _bodyText.text = guide.body;
        if (_startText != null) _startText.text = guide.startLabel;

        if (debugLogs)
        {
            Debug.Log("[TutorialSceneGuidePresenter] Applied guide for level=" + _cachedNextLevel +
                      ", difficulty=" + _cachedDifficulty +
                      ", uploadButton=" + (shouldShowUpload ? "shown" : "hidden") +
                      ", titleTarget=" + NameOrNull(_titleText) +
                      ", bodyTarget=" + NameOrNull(_bodyText) +
                      ", startTarget=" + NameOrNull(_startText));
        }

        UpdateUploadButtonVisualState();
    }

    private void EnsureViewRefs()
    {
        if (_titleText != null && _bodyText != null && _startText != null)
            return;

        Text[] all = FindObjectsOfType<Text>(true);
        int longestBody = -1;
        for (int i = 0; i < all.Length; i++)
        {
            Text t = all[i];
            if (t == null) continue;

            string value = t.text ?? string.Empty;
            string upper = value.Trim().ToUpperInvariant();

            if (upper.Contains("START GAME") || upper.Contains("START PRACTICE"))
            {
                _startText = t;
                continue;
            }

            if (upper == "TUTORIAL")
            {
                _titleText = t;
                continue;
            }

            if (value.Length > longestBody)
            {
                longestBody = value.Length;
                _bodyText = t;
            }
        }

        GameObject startGo = GameObject.Find(startButtonName);
        if (startGo != null)
            _startButton = startGo.GetComponent<Button>();
    }

    private bool ShouldShowHardUpload(string nextLevel, int difficulty)
    {
        if (difficulty != 2)
            return false;
        if (string.Equals(nextLevel, GameFlowConfig.ClassroomPracticeScene, StringComparison.Ordinal))
            return false;
        return true;
    }

    private void EnsureUploadButton(bool active)
    {
        if (_startButton == null)
            return;

        if (!active)
        {
            if (_uploadButton != null)
                _uploadButton.gameObject.SetActive(false);
            return;
        }

        if (_uploadButton == null)
            CreateUploadButtonFromStart();

        if (_uploadButton != null)
            _uploadButton.gameObject.SetActive(true);
    }

    private void UpdateStartButtonAvailability()
    {
        if (_startButton == null)
            return;

        bool mustUploadHardPassage =
            _cachedDifficulty == 2 &&
            !string.Equals(_cachedNextLevel, GameFlowConfig.ClassroomPracticeScene, StringComparison.Ordinal);

        bool canStart = true;
        if (mustUploadHardPassage)
        {
            canStart = SpeechPassageProvider.TryLoadCustomHardPassage(out _, out _);
            if (!canStart && string.IsNullOrWhiteSpace(_runtimeStatus))
            {
                _runtimeStatus = "<b><color=#FF6B6B>Upload a valid .txt or .pdf passage (50+ words) to enable START GAME.</color></b>";
            }
        }

        _startButton.interactable = canStart;
        _startButton.enabled = true;

        VRInteractable gazeInteractable = _startButton.GetComponent<VRInteractable>();
        if (gazeInteractable != null)
            gazeInteractable.enabled = canStart;

        Collider col = _startButton.GetComponent<Collider>();
        if (col != null)
            col.enabled = canStart;

        ApplyStartButtonVisualState(canStart, mustUploadHardPassage);
    }

    private void CreateUploadButtonFromStart()
    {
        GameObject existing = GameObject.Find(uploadButtonName);
        if (existing != null)
        {
            _uploadButton = existing.GetComponent<Button>();
            ConfigureUploadButton(_uploadButton);
            return;
        }

        if (_startButton == null)
            return;

        GameObject uploadGo = Instantiate(_startButton.gameObject, _startButton.transform.parent);
        uploadGo.name = uploadButtonName;

        RectTransform startRect = _startButton.transform as RectTransform;
        RectTransform uploadRect = uploadGo.transform as RectTransform;
        if (startRect != null && uploadRect != null)
        {
            uploadRect.anchorMin = startRect.anchorMin;
            uploadRect.anchorMax = startRect.anchorMax;
            uploadRect.pivot = startRect.pivot;
            uploadRect.sizeDelta = new Vector2(
                Mathf.Max(startRect.sizeDelta.x * Mathf.Max(1f, uploadButtonWidthMultiplier), 560f),
                Mathf.Max(startRect.sizeDelta.y * Mathf.Max(1f, uploadButtonHeightMultiplier), 120f));
            uploadRect.anchoredPosition = startRect.anchoredPosition + new Vector2(0f, uploadButtonVerticalOffset);
            uploadRect.localRotation = Quaternion.identity;
            uploadRect.localScale = Vector3.one;
        }

        _uploadButton = uploadGo.GetComponent<Button>();
        ConfigureUploadButton(_uploadButton);
    }

    private void ConfigureUploadButton(Button button)
    {
        if (button == null)
            return;

        Text label = button.GetComponentInChildren<Text>(true);
        if (label != null)
        {
            label.text = uploadButtonLabel;
            label.resizeTextForBestFit = true;
            label.resizeTextMinSize = 18;
            label.resizeTextMaxSize = 48;
            label.color = uploadTextColor;
            label.alignment = TextAnchor.MiddleCenter;
        }

        TMP_Text tmp = button.GetComponentInChildren<TMP_Text>(true);
        if (tmp != null)
        {
            tmp.text = uploadButtonLabel;
            tmp.enableAutoSizing = true;
            tmp.fontSizeMin = 18f;
            tmp.fontSizeMax = 48f;
            tmp.enableWordWrapping = false;
            tmp.overflowMode = TextOverflowModes.Overflow;
            tmp.color = uploadTextColor;
            tmp.alignment = TextAlignmentOptions.Center;
        }

        ColorBlock colors = button.colors;
        Color transparent = new Color(1f, 1f, 1f, 0f);
        colors.normalColor = transparent;
        colors.highlightedColor = transparent;
        colors.pressedColor = transparent;
        colors.selectedColor = transparent;
        colors.disabledColor = transparent;
        colors.colorMultiplier = 1f;
        colors.fadeDuration = 0f;
        button.colors = colors;
        button.transition = Selectable.Transition.None;
        SetButtonVisualTransparent(button);

        button.onClick.RemoveAllListeners();
        button.onClick.AddListener(OnUploadPressed);

        VRInteractable oldInteractable = button.GetComponent<VRInteractable>();
        if (oldInteractable != null)
        {
            oldInteractable.enabled = false;
            Destroy(oldInteractable);
        }

        VRInteractable interactable = button.gameObject.AddComponent<VRInteractable>();
        interactable.EnsureEventsInitialized();

        VrButtonGazeBridge bridge = button.GetComponent<VrButtonGazeBridge>();
        if (bridge != null)
            Destroy(bridge);
        button.gameObject.AddComponent<VrButtonGazeBridge>();
    }

    private void OnUploadPressed()
    {
        if (!ShouldShowHardUpload(_cachedNextLevel, _cachedDifficulty))
            return;

        _runtimeStatus = "<b><color=#87CEFA>Opening file picker...</color></b>";
        ApplyGuide();

        HardPassageFilePickerBridge.EnsureInstance().PickHardPassage(
            OnUploadSuccess,
            OnUploadError);
    }

    private void OnUploadSuccess(string absolutePath)
    {
        bool valid = SpeechPassageProvider.TryLoadCustomHardPassage(out _, out string usedPath);
        if (valid)
        {
            string shown = string.IsNullOrWhiteSpace(usedPath) ? absolutePath : usedPath;
            _runtimeStatus = "<b><color=#56D364>Upload complete. Custom passage is active.</color></b>\n" +
                             ShortPath(shown);
        }
        else
        {
            _runtimeStatus = "<b><color=#FF6B6B>Upload accepted, but passage is invalid for hard mode.</color></b>\n" +
                             "Use a readable .txt/.pdf with at least 50 words.";
        }

        ApplyGuide();
    }

    private void OnUploadError(string error)
    {
        _runtimeStatus = "<b><color=#FF6B6B>Upload failed: " + EscapeRichText(error) + "</color></b>";
        ApplyGuide();
    }

    private static string ShortPath(string fullPath)
    {
        if (string.IsNullOrWhiteSpace(fullPath))
            return string.Empty;
        if (fullPath.Length <= 64)
            return EscapeRichText(fullPath);
        return "..." + EscapeRichText(fullPath.Substring(fullPath.Length - 61));
    }

    private static string EscapeRichText(string value)
    {
        if (string.IsNullOrEmpty(value))
            return string.Empty;
        return value.Replace("<", "&lt;").Replace(">", "&gt;");
    }

    private static string NameOrNull(Component c)
    {
        return c == null ? "null" : c.gameObject.name;
    }

    private void UpdateUploadButtonVisualState()
    {
        if (_uploadButton == null || !_uploadButton.gameObject.activeSelf)
            return;
    }

    private void ApplyStartButtonVisualState(bool canStart, bool isHardUploadFlow)
    {
        if (!isHardUploadFlow)
            return;

        if (_startButton == null)
            return;

        Color transparent = new Color(1f, 1f, 1f, 0f);
        ColorBlock colors = _startButton.colors;
        colors.normalColor = transparent;
        colors.highlightedColor = transparent;
        colors.pressedColor = transparent;
        colors.selectedColor = transparent;
        colors.disabledColor = transparent;
        colors.colorMultiplier = 1f;
        colors.fadeDuration = 0f;
        _startButton.colors = colors;
        _startButton.transition = Selectable.Transition.None;

        Image image = _startButton.GetComponent<Image>();
        if (image != null)
            image.color = transparent;

        SetButtonVisualTransparent(_startButton);
    }

    private static void SetButtonVisualTransparent(Button button)
    {
        if (button == null)
            return;

        Image[] images = button.GetComponentsInChildren<Image>(true);
        for (int i = 0; i < images.Length; i++)
        {
            Image img = images[i];
            if (img == null)
                continue;

            Color c = img.color;
            c.a = 0f;
            img.color = c;
        }

        Outline[] outlines = button.GetComponentsInChildren<Outline>(true);
        for (int i = 0; i < outlines.Length; i++)
        {
            if (outlines[i] != null)
                outlines[i].enabled = false;
        }
    }
}
