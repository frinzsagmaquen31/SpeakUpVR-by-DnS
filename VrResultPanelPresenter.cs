using System;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;

public class VrResultPanelPresenter : MonoBehaviour
{
    private static VrResultPanelPresenter _instance;

    private Canvas _canvas;
    private GameObject _root;
    private Text _titleText;
    private Text _metricsText;
    private Button _retryButton;
    private Button _nextButton;
    private Button _levelSelectButton;
    private Button _mainMenuButton;

    private Action _onRetry;
    private Action _onNext;
    private Action _onLevelSelect;
    private string _nextSceneName = "";

    public static VrResultPanelPresenter EnsureInScene()
    {
        VrResultPanelPresenter existing = FindObjectOfType<VrResultPanelPresenter>();
        if (existing != null)
            return existing;

        GameObject go = new GameObject("VrResultPanelPresenter");
        return go.AddComponent<VrResultPanelPresenter>();
    }

    private void Awake()
    {
        if (_instance != null && _instance != this)
        {
            Destroy(gameObject);
            return;
        }

        _instance = this;
        BuildUi();
        Hide();
    }

    public void Show(RunResultDto result, string nextSceneName, Action onRetry, Action onNext, Action onLevelSelect)
    {
        if (result == null)
            return;

        _onRetry = onRetry;
        _onNext = onNext;
        _onLevelSelect = onLevelSelect;
        _nextSceneName = nextSceneName ?? "";

        string stars = GetStars(result.accuracy_percent);
        string mmss = FormatDuration(result.duration_seconds);

        _titleText.text = "Level Complete";
        _metricsText.text =
            "Score: " + Mathf.RoundToInt(result.accuracy_percent) + "% (" + GetGrade(result.accuracy_percent) + ")\n" +
            "Time: " + mmss + "\n" +
            "Stars: " + stars + "\n" +
            "Result: " + (result.pass ? "PASS" : "RETRY") + "\n" +
            "Attempts: " + result.attempts + " (Correct " + result.correct_commits + ")";

        bool hasNext = !string.IsNullOrEmpty(_nextSceneName);
        _nextButton.gameObject.SetActive(hasNext);
        _nextButton.interactable = hasNext;
        VrUiFactory.SetButtonLabel(_nextButton, "Next Level");

        VrUiFactory.EnsureSceneGazeController();
        Canvas.ForceUpdateCanvases();
        VrGazeButtonAutoWire.ApplyToScene();
        CenterPanelToCamera();
        _root.SetActive(true);
    }

    public void Hide()
    {
        if (_root != null)
            _root.SetActive(false);
    }

    private void BuildUi()
    {
        UtilityPanelLayoutConfig.PanelPose pose = UtilityPanelLayoutConfig.Resolve().resultPanel;
        _canvas = VrUiFactory.CreateUtilitySceneCanvas("VrResultCanvas", pose.size, pose.distance, pose.verticalOffset, pose.horizontalOffset, pose.scale);
        _canvas.overrideSorting = true;
        _canvas.sortingOrder = 350;
        RectTransform panel = VrUiFactory.CreatePanel(_canvas.transform, "Panel", new Color(0.03f, 0.10f, 0.14f, 0.88f));
        Image panelImage = panel.GetComponent<Image>();
        if (panelImage != null)
            panelImage.color = new Color(0.03f, 0.10f, 0.14f, 0.88f);

        Outline panelOutline = panel.GetComponent<Outline>();
        if (panelOutline == null)
            panelOutline = panel.gameObject.AddComponent<Outline>();
        panelOutline.effectColor = new Color(0.52f, 0.95f, 1f, 0.70f);
        panelOutline.effectDistance = new Vector2(2f, -2f);
        panelOutline.useGraphicAlpha = true;

        GameObject glow = new GameObject("TopBand", typeof(RectTransform), typeof(Image));
        glow.transform.SetParent(panel, false);
        RectTransform glowRect = glow.GetComponent<RectTransform>();
        glowRect.anchorMin = new Vector2(0f, 1f);
        glowRect.anchorMax = new Vector2(1f, 1f);
        glowRect.pivot = new Vector2(0.5f, 1f);
        glowRect.sizeDelta = new Vector2(0f, 64f);
        glowRect.anchoredPosition = Vector2.zero;
        Image glowImage = glow.GetComponent<Image>();
        glowImage.color = new Color(0.32f, 0.80f, 0.95f, 0.26f);

        RectTransform content = VrUiFactory.CreateVerticalLayout(panel, "Content", new RectOffset(24, 24, 24, 24), 12f);

        _titleText = VrUiFactory.CreateText(content, "Title", "Level Complete", 34, TextAnchor.MiddleCenter, new Color(0.83f, 0.97f, 1f, 1f), FontStyle.Bold, 52f);
        _metricsText = VrUiFactory.CreateText(content, "Metrics", "", 24, TextAnchor.UpperLeft, new Color(0.85f, 0.96f, 1f, 1f), FontStyle.Normal, 280f);
        AddNeonTextOutline(_titleText, true);
        AddNeonTextOutline(_metricsText, false);

        RectTransform row = VrUiFactory.CreateRow(content, "Buttons", 70f, 10f);
        _retryButton = VrUiFactory.CreateButton(row, "RetryButton", "Retry", () => _onRetry?.Invoke(), 150f, 56f);
        _nextButton = VrUiFactory.CreateButton(row, "NextButton", "Next Level", () =>
        {
            if (!string.IsNullOrEmpty(_nextSceneName))
            {
                _onNext?.Invoke();
            }
        }, 160f, 56f);
        _levelSelectButton = VrUiFactory.CreateButton(row, "LevelSelectButton", "Level Select", () => _onLevelSelect?.Invoke(), 160f, 56f);
        _mainMenuButton = VrUiFactory.CreateButton(row, "MainMenuButton", "Back to Main Menu", () =>
        {
            SceneManager.LoadScene(GameFlowConfig.MainMenuScene);
        }, 220f, 56f);

        StyleNeonButton(_retryButton);
        StyleNeonButton(_nextButton);
        StyleNeonButton(_levelSelectButton);
        StyleNeonButton(_mainMenuButton);

        _root = panel.gameObject;
    }

    private void CenterPanelToCamera()
    {
        if (_canvas == null)
            return;

        Camera cam = Camera.main;
        if (cam == null)
            cam = FindObjectOfType<Camera>();
        if (cam == null)
            return;

        Transform t = _canvas.transform;
        Transform c = cam.transform;
        t.SetParent(null, true);
        UtilityPanelLayoutConfig.PanelPose pose = UtilityPanelLayoutConfig.Resolve().resultPanel;
        t.position = c.position + c.forward * pose.distance + c.up * pose.verticalOffset + c.right * pose.horizontalOffset;
        t.rotation = c.rotation;
    }

    private static string GetGrade(float score)
    {
        if (score >= 95f) return "A";
        if (score >= 90f) return "B";
        if (score >= 80f) return "C";
        return "D";
    }

    private static string FormatDuration(float seconds)
    {
        int safe = Mathf.Max(0, Mathf.RoundToInt(seconds));
        int minutes = safe / 60;
        int remainder = safe % 60;
        return minutes.ToString("00") + ":" + remainder.ToString("00");
    }

    private static string GetStars(float accuracy)
    {
        if (accuracy >= 95f) return "*****";
        if (accuracy >= 90f) return "****-";
        if (accuracy >= 80f) return "***--";
        if (accuracy >= 70f) return "**---";
        return "*----";
    }

    private static void AddNeonTextOutline(Text text, bool strong)
    {
        if (text == null)
            return;

        Outline outline = text.GetComponent<Outline>();
        if (outline == null)
            outline = text.gameObject.AddComponent<Outline>();
        outline.effectColor = strong
            ? new Color(0.45f, 0.95f, 1f, 0.58f)
            : new Color(0.30f, 0.80f, 1f, 0.42f);
        outline.effectDistance = strong ? new Vector2(1.3f, -1.3f) : new Vector2(1f, -1f);
        outline.useGraphicAlpha = true;
    }

    private static void StyleNeonButton(Button button)
    {
        if (button == null)
            return;

        Image img = button.GetComponent<Image>();
        if (img != null)
            img.color = new Color(0.06f, 0.23f, 0.33f, 0.96f);

        Outline outline = button.GetComponent<Outline>();
        if (outline == null)
            outline = button.gameObject.AddComponent<Outline>();
        outline.effectColor = new Color(0.52f, 0.95f, 1f, 0.75f);
        outline.effectDistance = new Vector2(2f, -2f);
        outline.useGraphicAlpha = true;

        Text label = button.GetComponentInChildren<Text>(true);
        if (label != null)
        {
            label.fontStyle = FontStyle.Bold;
            label.fontSize = 21;
            label.color = new Color(0.90f, 0.99f, 1f, 1f);
            AddNeonTextOutline(label, false);
        }
    }
}


