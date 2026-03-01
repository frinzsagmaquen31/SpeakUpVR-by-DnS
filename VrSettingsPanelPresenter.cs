using UnityEngine;
using UnityEngine.UI;

public class VrSettingsPanelPresenter : MonoBehaviour
{
    private static VrSettingsPanelPresenter _instance;

    private SettingsController _controller;

    private Text _languageText;
    private Text _ttsRateText;
    private Text _textScaleText;
    private Text _hudText;
    private Text _micText;
    private Text _statusText;

    private Button _micButton;
    private Button _hudToggleButton;

    private float _nextRefreshTime;

    public static VrSettingsPanelPresenter EnsureInScene()
    {
        VrSettingsPanelPresenter existing = FindObjectOfType<VrSettingsPanelPresenter>();
        if (existing != null)
            return existing;

        GameObject go = new GameObject("VrSettingsPanelPresenter");
        return go.AddComponent<VrSettingsPanelPresenter>();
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
    }

    private void Update()
    {
        if (_controller == null)
            return;

        if (Time.time >= _nextRefreshTime)
        {
            _nextRefreshTime = Time.time + 0.15f;
            RefreshView();
        }
    }

    public void Bind(SettingsController controller)
    {
        _controller = controller;
        RefreshView();
    }

    private bool TryResolveController()
    {
        if (_controller != null)
            return true;

        _controller = FindObjectOfType<SettingsController>();
        return _controller != null;
    }

    public void RefreshView()
    {
        if (_controller == null)
            return;

        _languageText.text = _controller.CurrentLanguageLabel;
        _ttsRateText.text = _controller.CurrentTtsRate.ToString("0.00");
        _textScaleText.text = _controller.CurrentTextScale.ToString("0.00");
        _hudText.text = _controller.CurrentShowHud ? "ON" : "OFF";
        VrUiFactory.SetButtonLabel(_hudToggleButton, _controller.CurrentShowHud ? "HUD: ON" : "HUD: OFF");

        _micText.text = "Mic level: " + (_controller.MicLevel * 100f).ToString("0.0") + " | " + (_controller.IsMicTesting ? "Testing" : "Idle");
        VrUiFactory.SetButtonLabel(_micButton, _controller.IsMicTesting ? "Stop Mic Test" : "Start Mic Test");

        _statusText.text = string.IsNullOrEmpty(_controller.StatusMessage) ? "" : _controller.StatusMessage;
    }

    private void BuildUi()
    {
        UtilityPanelLayoutConfig.PanelPose pose = UtilityPanelLayoutConfig.Resolve().settingsPanel;
        Canvas canvas = VrUiFactory.CreateUtilitySceneCanvas("VrSettingsCanvas", pose.size, pose.distance, pose.verticalOffset, pose.horizontalOffset, pose.scale);

        RectTransform panel = VrUiFactory.CreatePanel(canvas.transform, "Panel", new Color(0.03f, 0.10f, 0.14f, 0.88f));
        StylePanel(panel);
        RectTransform headerBand = VrUiFactory.CreatePanel(panel, "HeaderBand", new Color(0.32f, 0.80f, 0.95f, 0.24f));
        headerBand.anchorMin = new Vector2(0f, 0.88f);
        headerBand.anchorMax = new Vector2(1f, 1f);
        headerBand.offsetMin = Vector2.zero;
        headerBand.offsetMax = Vector2.zero;
        headerBand.SetAsFirstSibling();
        RectTransform content = VrUiFactory.CreateVerticalLayout(panel, "Content", new RectOffset(22, 22, 22, 22), 8f);

        Text title = VrUiFactory.CreateText(content, "Title", "Settings", 39, TextAnchor.MiddleCenter, new Color(0.90f, 0.99f, 1f, 1f), FontStyle.Bold, 52f);
        AddNeonTextOutline(title, true);

        VrUiFactory.CreateText(content, "SpeechHeader", "Speech", 27, TextAnchor.MiddleLeft, new Color(0.82f, 0.93f, 1f, 1f), FontStyle.Bold, 36f);
        RectTransform langRow = VrUiFactory.CreateRow(content, "LanguageRow", 54f, 8f);
        VrUiFactory.CreateText(langRow, "LanguageLabel", "Language", 22, TextAnchor.MiddleLeft, Color.white, FontStyle.Normal, 50f).GetComponent<LayoutElement>().minWidth = 140f;
        VrUiFactory.CreateButton(langRow, "LangPrev", "<", OnLangPrevPressed, 72f, 50f);
        _languageText = VrUiFactory.CreateText(langRow, "LanguageValue", "en-US", 22, TextAnchor.MiddleCenter, Color.white, FontStyle.Bold, 50f);
        _languageText.GetComponent<LayoutElement>().minWidth = 180f;
        VrUiFactory.CreateButton(langRow, "LangNext", ">", OnLangNextPressed, 72f, 50f);
        VrUiFactory.CreateButton(langRow, "SaveSpeech", "Save Speech", OnSaveSpeechPressed, 170f, 50f);

        RectTransform ttsRow = VrUiFactory.CreateRow(content, "TtsRow", 54f, 8f);
        VrUiFactory.CreateText(ttsRow, "TtsLabel", "TTS Rate", 22, TextAnchor.MiddleLeft, Color.white, FontStyle.Normal, 50f).GetComponent<LayoutElement>().minWidth = 140f;
        VrUiFactory.CreateButton(ttsRow, "TtsMinus", "-", OnTtsMinusPressed, 72f, 50f);
        _ttsRateText = VrUiFactory.CreateText(ttsRow, "TtsValue", "1.00", 22, TextAnchor.MiddleCenter, Color.white, FontStyle.Bold, 50f);
        _ttsRateText.GetComponent<LayoutElement>().minWidth = 120f;
        VrUiFactory.CreateButton(ttsRow, "TtsPlus", "+", OnTtsPlusPressed, 72f, 50f);
        VrUiFactory.CreateButton(ttsRow, "TtsPreview", "Preview", OnTtsPreviewPressed, 150f, 50f);

        VrUiFactory.CreateText(content, "VisualHeader", "Visual", 27, TextAnchor.MiddleLeft, new Color(0.82f, 0.93f, 1f, 1f), FontStyle.Bold, 36f);
        RectTransform visualRow = VrUiFactory.CreateRow(content, "VisualRow", 54f, 8f);
        VrUiFactory.CreateText(visualRow, "ScaleLabel", "Text Scale", 22, TextAnchor.MiddleLeft, Color.white, FontStyle.Normal, 50f).GetComponent<LayoutElement>().minWidth = 140f;
        VrUiFactory.CreateButton(visualRow, "ScaleMinus", "-", OnScaleMinusPressed, 72f, 50f);
        _textScaleText = VrUiFactory.CreateText(visualRow, "ScaleValue", "1.00", 22, TextAnchor.MiddleCenter, Color.white, FontStyle.Bold, 50f);
        _textScaleText.GetComponent<LayoutElement>().minWidth = 120f;
        VrUiFactory.CreateButton(visualRow, "ScalePlus", "+", OnScalePlusPressed, 72f, 50f);
        _hudToggleButton = VrUiFactory.CreateButton(visualRow, "HudToggle", "HUD: ON", OnHudTogglePressed, 170f, 50f);
        _hudText = VrUiFactory.CreateText(visualRow, "HudState", "ON", 22, TextAnchor.MiddleLeft, Color.white, FontStyle.Bold, 50f);
        _hudText.GetComponent<LayoutElement>().minWidth = 70f;
        VrUiFactory.CreateButton(visualRow, "SaveVisual", "Save Visual", OnSaveVisualPressed, 170f, 50f);

        VrUiFactory.CreateText(content, "MicHeader", "Mic Test", 27, TextAnchor.MiddleLeft, new Color(0.82f, 0.93f, 1f, 1f), FontStyle.Bold, 36f);
        RectTransform micRow = VrUiFactory.CreateRow(content, "MicRow", 54f, 8f);
        _micText = VrUiFactory.CreateText(micRow, "MicValue", "Mic level: 0.0 | Idle", 22, TextAnchor.MiddleLeft, Color.white, FontStyle.Normal, 50f);
        _micText.GetComponent<LayoutElement>().minWidth = 420f;
        _micButton = VrUiFactory.CreateButton(micRow, "MicButton", "Start Mic Test", OnMicPressed, 210f, 50f);

        RectTransform dataRow = VrUiFactory.CreateRow(content, "DataRow", 54f, 8f);
        VrUiFactory.CreateButton(dataRow, "ResetLocalButton", "Reset Local Data", OnResetLocalPressed, 250f, 50f);

        _statusText = VrUiFactory.CreateText(content, "StatusText", "", 19, TextAnchor.MiddleLeft, new Color(1f, 0.86f, 0.62f, 1f), FontStyle.Bold, 32f);
        AddNeonTextOutline(_languageText, false);
        AddNeonTextOutline(_ttsRateText, false);
        AddNeonTextOutline(_textScaleText, false);
        AddNeonTextOutline(_hudText, false);
        AddNeonTextOutline(_micText, false);
        AddNeonTextOutline(_statusText, false);

        RectTransform bottomRow = VrUiFactory.CreateRow(content, "BottomRow", 58f, 8f);
        Button backButton = VrUiFactory.CreateButton(bottomRow, "BackButton", "Back", OnBackPressed, 180f, 52f);

        StyleNeonButtons(panel);
        StyleNeonButton(backButton);

        VrUiFactory.EnsureSceneGazeController();
        VrGazeButtonAutoWire.ApplyToScene();
    }

    private static void StylePanel(RectTransform panel)
    {
        if (panel == null)
            return;

        Image panelImage = panel.GetComponent<Image>();
        if (panelImage != null)
            panelImage.color = new Color(0.03f, 0.10f, 0.14f, 0.88f);

        Outline panelOutline = panel.GetComponent<Outline>();
        if (panelOutline == null)
            panelOutline = panel.gameObject.AddComponent<Outline>();
        panelOutline.effectColor = new Color(0.52f, 0.95f, 1f, 0.70f);
        panelOutline.effectDistance = new Vector2(2f, -2f);
        panelOutline.useGraphicAlpha = true;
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

    private static void StyleNeonButtons(RectTransform root)
    {
        if (root == null)
            return;

        Button[] buttons = root.GetComponentsInChildren<Button>(true);
        for (int i = 0; i < buttons.Length; i++)
            StyleNeonButton(buttons[i]);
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

    private void OnLangPrevPressed()
    {
        if (!TryResolveController()) return;
        _controller.CycleLanguage(-1);
    }

    private void OnLangNextPressed()
    {
        if (!TryResolveController()) return;
        _controller.CycleLanguage(+1);
    }

    private void OnSaveSpeechPressed()
    {
        if (!TryResolveController()) return;
        _controller.SaveSpeechSettings();
    }

    private void OnTtsMinusPressed()
    {
        if (!TryResolveController()) return;
        _controller.AdjustTtsRate(-0.05f);
    }

    private void OnTtsPlusPressed()
    {
        if (!TryResolveController()) return;
        _controller.AdjustTtsRate(0.05f);
    }

    private void OnTtsPreviewPressed()
    {
        if (!TryResolveController()) return;
        _controller.PreviewTts();
    }

    private void OnScaleMinusPressed()
    {
        if (!TryResolveController()) return;
        _controller.AdjustTextScale(-0.05f);
    }

    private void OnScalePlusPressed()
    {
        if (!TryResolveController()) return;
        _controller.AdjustTextScale(0.05f);
    }

    private void OnHudTogglePressed()
    {
        if (!TryResolveController()) return;
        _controller.ToggleHud();
    }

    private void OnSaveVisualPressed()
    {
        if (!TryResolveController()) return;
        _controller.SaveVisualSettings();
    }

    private void OnMicPressed()
    {
        if (!TryResolveController()) return;
        _controller.ToggleMicTest();
    }

    private void OnResetLocalPressed()
    {
        if (!TryResolveController()) return;
        _controller.OnResetLocalPressed();
    }

    private void OnBackPressed()
    {
        if (!TryResolveController()) return;
        _controller.GoBackToMenu();
    }
}
