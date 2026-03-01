using UnityEngine;
using UnityEngine.UI;

public class SettingsSceneView : MonoBehaviour
{
    [Header("Texts")]
    [SerializeField] private Text languageText;
    [SerializeField] private Text ttsRateText;
    [SerializeField] private Text textScaleText;
    [SerializeField] private Text hudText;
    [SerializeField] private Text micText;
    [SerializeField] private Text statusText;

    [Header("Buttons")]
    [SerializeField] private Button languagePrevButton;
    [SerializeField] private Button languageNextButton;
    [SerializeField] private Button saveSpeechButton;
    [SerializeField] private Button ttsMinusButton;
    [SerializeField] private Button ttsPlusButton;
    [SerializeField] private Button ttsPreviewButton;
    [SerializeField] private Button scaleMinusButton;
    [SerializeField] private Button scalePlusButton;
    [SerializeField] private Button hudToggleButton;
    [SerializeField] private Button saveVisualButton;
    [SerializeField] private Button micButton;
    [SerializeField] private Button resetLocalButton;
    [SerializeField] private Button backButton;

    private SettingsController _controller;
    private bool _isBuilt;

    public static SettingsSceneView EnsureInScene()
    {
        SettingsSceneView existing = FindObjectOfType<SettingsSceneView>();
        if (existing == null)
        {
            Debug.LogWarning("[SettingsSceneView] Missing scene-authored SettingsSceneView component.");
            return null;
        }

        existing.EnsureBuilt();
        return existing;
    }

    public void Bind(SettingsController controller)
    {
        _controller = controller;
        EnsureBuilt();
        RefreshView();
    }

    public void RefreshView()
    {
        if (_controller == null)
            return;

        EnsureBuilt();

        if (languageText != null)
            languageText.text = _controller.CurrentLanguageLabel;
        if (ttsRateText != null)
            ttsRateText.text = _controller.CurrentTtsRate.ToString("0.00");
        if (textScaleText != null)
            textScaleText.text = _controller.CurrentTextScale.ToString("0.00");
        if (hudText != null)
            hudText.text = _controller.CurrentShowHud ? "ON" : "OFF";
        if (micText != null)
            micText.text = "Mic level: " + (_controller.MicLevel * 100f).ToString("0.0") + " | " + (_controller.IsMicTesting ? "Testing" : "Idle");
        if (statusText != null)
            statusText.text = _controller.StatusMessage ?? string.Empty;

        VrUiFactory.SetButtonLabel(hudToggleButton, _controller.CurrentShowHud ? "HUD: ON" : "HUD: OFF");
        VrUiFactory.SetButtonLabel(micButton, _controller.IsMicTesting ? "Stop Mic Test" : "Start Mic Test");
    }

    private void EnsureBuilt()
    {
        if (_isBuilt)
            return;

        if (languageText == null || languagePrevButton == null || backButton == null)
            BuildDefaultUi();

        WireButtons();
        VrGazeButtonAutoWire.ApplyToScene();
        _isBuilt = true;
    }

    private void BuildDefaultUi()
    {
        Canvas canvas = UtilitySceneCanvasHelper.FindOrCreateCanvas("SettingsCanvas", new Vector2(1300f, 920f));
        ClearCanvasChildren(canvas.transform);
        RectTransform panel = VrUiFactory.CreatePanel(canvas.transform, "SettingsPanelRoot", new Color(0.07f, 0.11f, 0.16f, 0.94f));
        panel.offsetMin = new Vector2(40f, 40f);
        panel.offsetMax = new Vector2(-40f, -40f);

        RectTransform content = VrUiFactory.CreateVerticalLayout(panel, "Content", new RectOffset(24, 24, 24, 24), 8f);
        VrUiFactory.CreateText(content, "Title", "Settings", 40, TextAnchor.MiddleCenter, Color.white, FontStyle.Bold, 52f);

        VrUiFactory.CreateText(content, "SpeechHeader", "Speech", 28, TextAnchor.MiddleLeft, Color.white, FontStyle.Bold, 36f);
        RectTransform languageRow = VrUiFactory.CreateRow(content, "LanguageRow", 54f, 8f);
        Text languageLabel = VrUiFactory.CreateText(languageRow, "LanguageLabel", "Language", 22, TextAnchor.MiddleLeft, Color.white, FontStyle.Normal, 50f);
        languageLabel.GetComponent<LayoutElement>().minWidth = 140f;
        languagePrevButton = VrUiFactory.CreateButton(languageRow, "LangPrevButton", "<", OnLanguagePrevPressed, 72f, 50f);
        languageText = VrUiFactory.CreateText(languageRow, "LanguageValue", "en-US", 22, TextAnchor.MiddleCenter, Color.white, FontStyle.Bold, 50f);
        languageText.GetComponent<LayoutElement>().minWidth = 180f;
        languageNextButton = VrUiFactory.CreateButton(languageRow, "LangNextButton", ">", OnLanguageNextPressed, 72f, 50f);
        saveSpeechButton = VrUiFactory.CreateButton(languageRow, "SaveSpeechButton", "Save Speech", OnSaveSpeechPressed, 170f, 50f);

        RectTransform ttsRow = VrUiFactory.CreateRow(content, "TtsRow", 54f, 8f);
        Text ttsLabel = VrUiFactory.CreateText(ttsRow, "TtsLabel", "TTS Rate", 22, TextAnchor.MiddleLeft, Color.white, FontStyle.Normal, 50f);
        ttsLabel.GetComponent<LayoutElement>().minWidth = 140f;
        ttsMinusButton = VrUiFactory.CreateButton(ttsRow, "TtsMinusButton", "-", OnTtsMinusPressed, 72f, 50f);
        ttsRateText = VrUiFactory.CreateText(ttsRow, "TtsRateValue", "1.00", 22, TextAnchor.MiddleCenter, Color.white, FontStyle.Bold, 50f);
        ttsRateText.GetComponent<LayoutElement>().minWidth = 120f;
        ttsPlusButton = VrUiFactory.CreateButton(ttsRow, "TtsPlusButton", "+", OnTtsPlusPressed, 72f, 50f);
        ttsPreviewButton = VrUiFactory.CreateButton(ttsRow, "TtsPreviewButton", "Preview", OnTtsPreviewPressed, 150f, 50f);

        VrUiFactory.CreateText(content, "VisualHeader", "Visual", 28, TextAnchor.MiddleLeft, Color.white, FontStyle.Bold, 36f);
        RectTransform visualRow = VrUiFactory.CreateRow(content, "VisualRow", 54f, 8f);
        Text scaleLabel = VrUiFactory.CreateText(visualRow, "ScaleLabel", "Text Scale", 22, TextAnchor.MiddleLeft, Color.white, FontStyle.Normal, 50f);
        scaleLabel.GetComponent<LayoutElement>().minWidth = 140f;
        scaleMinusButton = VrUiFactory.CreateButton(visualRow, "ScaleMinusButton", "-", OnScaleMinusPressed, 72f, 50f);
        textScaleText = VrUiFactory.CreateText(visualRow, "ScaleValue", "1.00", 22, TextAnchor.MiddleCenter, Color.white, FontStyle.Bold, 50f);
        textScaleText.GetComponent<LayoutElement>().minWidth = 120f;
        scalePlusButton = VrUiFactory.CreateButton(visualRow, "ScalePlusButton", "+", OnScalePlusPressed, 72f, 50f);
        hudToggleButton = VrUiFactory.CreateButton(visualRow, "HudToggleButton", "HUD: ON", OnHudTogglePressed, 170f, 50f);
        hudText = VrUiFactory.CreateText(visualRow, "HudValue", "ON", 22, TextAnchor.MiddleLeft, Color.white, FontStyle.Bold, 50f);
        hudText.GetComponent<LayoutElement>().minWidth = 70f;
        saveVisualButton = VrUiFactory.CreateButton(visualRow, "SaveVisualButton", "Save Visual", OnSaveVisualPressed, 170f, 50f);

        VrUiFactory.CreateText(content, "MicHeader", "Mic Test", 28, TextAnchor.MiddleLeft, Color.white, FontStyle.Bold, 36f);
        RectTransform micRow = VrUiFactory.CreateRow(content, "MicRow", 54f, 8f);
        micText = VrUiFactory.CreateText(micRow, "MicText", "Mic level: 0.0 | Idle", 22, TextAnchor.MiddleLeft, Color.white, FontStyle.Normal, 50f);
        micText.GetComponent<LayoutElement>().minWidth = 420f;
        micButton = VrUiFactory.CreateButton(micRow, "MicButton", "Start Mic Test", OnMicPressed, 210f, 50f);

        RectTransform dataRow = VrUiFactory.CreateRow(content, "DataRow", 54f, 8f);
        resetLocalButton = VrUiFactory.CreateButton(dataRow, "ResetLocalButton", "Reset Local Data", OnResetLocalPressed, 250f, 50f);

        statusText = VrUiFactory.CreateText(content, "StatusText", "", 20, TextAnchor.MiddleLeft, new Color(1f, 0.85f, 0.6f, 1f), FontStyle.Bold, 32f);
        RectTransform bottomRow = VrUiFactory.CreateRow(content, "BottomRow", 58f, 8f);
        backButton = VrUiFactory.CreateButton(bottomRow, "BackButton", "Back", OnBackPressed, 180f, 52f);
    }

    private void WireButtons()
    {
        WireButton(languagePrevButton, OnLanguagePrevPressed);
        WireButton(languageNextButton, OnLanguageNextPressed);
        WireButton(saveSpeechButton, OnSaveSpeechPressed);
        WireButton(ttsMinusButton, OnTtsMinusPressed);
        WireButton(ttsPlusButton, OnTtsPlusPressed);
        WireButton(ttsPreviewButton, OnTtsPreviewPressed);
        WireButton(scaleMinusButton, OnScaleMinusPressed);
        WireButton(scalePlusButton, OnScalePlusPressed);
        WireButton(hudToggleButton, OnHudTogglePressed);
        WireButton(saveVisualButton, OnSaveVisualPressed);
        WireButton(micButton, OnMicPressed);
        WireButton(resetLocalButton, OnResetLocalPressed);
        WireButton(backButton, OnBackPressed);
    }

    private static void WireButton(Button button, UnityEngine.Events.UnityAction action)
    {
        if (button == null || action == null)
            return;

        button.onClick.RemoveListener(action);
        button.onClick.AddListener(action);

        if (button.GetComponent<VrButtonGazeBridge>() == null)
            button.gameObject.AddComponent<VrButtonGazeBridge>();
    }

    private void OnLanguagePrevPressed() { _controller?.CycleLanguage(-1); }
    private void OnLanguageNextPressed() { _controller?.CycleLanguage(+1); }
    private void OnSaveSpeechPressed() { _controller?.SaveSpeechSettings(); }
    private void OnTtsMinusPressed() { _controller?.AdjustTtsRate(-0.05f); }
    private void OnTtsPlusPressed() { _controller?.AdjustTtsRate(0.05f); }
    private void OnTtsPreviewPressed() { _controller?.PreviewTts(); }
    private void OnScaleMinusPressed() { _controller?.AdjustTextScale(-0.05f); }
    private void OnScalePlusPressed() { _controller?.AdjustTextScale(0.05f); }
    private void OnHudTogglePressed() { _controller?.ToggleHud(); }
    private void OnSaveVisualPressed() { _controller?.SaveVisualSettings(); }
    private void OnMicPressed() { _controller?.ToggleMicTest(); }
    private void OnResetLocalPressed() { _controller?.OnResetLocalPressed(); }
    private void OnBackPressed() { _controller?.GoBackToMenu(); }

    private static void ClearCanvasChildren(Transform parent)
    {
        if (parent == null)
            return;

        for (int i = parent.childCount - 1; i >= 0; i--)
        {
            Transform child = parent.GetChild(i);
            if (child != null)
            {
                if (Application.isPlaying)
                    Object.Destroy(child.gameObject);
                else
                    Object.DestroyImmediate(child.gameObject);
            }
        }
    }
}
