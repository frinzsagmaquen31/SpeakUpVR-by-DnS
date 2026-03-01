using TMPro;
using UnityEngine;

[DisallowMultipleComponent]
public class SettingsWorldSceneView : MonoBehaviour
{
    [Header("Optional scene-authored references")]
    [SerializeField] private UtilityPanelAnchor3D anchor;
    [SerializeField] private UtilityWorldMaterialSet materialSet;
    [SerializeField] private MeshRenderer panelRenderer;
    [SerializeField] private TextMeshPro languageText;
    [SerializeField] private TextMeshPro ttsRateText;
    [SerializeField] private TextMeshPro textScaleText;
    [SerializeField] private TextMeshPro hudText;
    [SerializeField] private TextMeshPro micText;
    [SerializeField] private TextMeshPro statusText;
    [SerializeField] private VrWorldButton langMinusButton;
    [SerializeField] private VrWorldButton langPlusButton;
    [SerializeField] private VrWorldButton saveSpeechButton;
    [SerializeField] private VrWorldButton ttsMinusButton;
    [SerializeField] private VrWorldButton ttsPlusButton;
    [SerializeField] private VrWorldButton previewButton;
    [SerializeField] private VrWorldButton scaleMinusButton;
    [SerializeField] private VrWorldButton scalePlusButton;
    [SerializeField] private VrWorldButton hudToggleButton;
    [SerializeField] private VrWorldButton saveVisualButton;
    [SerializeField] private VrWorldButton micButton;
    [SerializeField] private VrWorldButton resetLocalButton;
    [SerializeField] private VrWorldButton backButton;
    [SerializeField] private bool buildFallbackLayoutIfMissing = true;

    private SettingsController _controller;
    private bool _initialized;

    public static SettingsWorldSceneView EnsureInScene()
    {
        SettingsWorldSceneView view = FindObjectOfType<SettingsWorldSceneView>(true);
        if (view == null)
        {
            GameObject root = new GameObject("SettingsWorldRoot");
            view = root.AddComponent<SettingsWorldSceneView>();
        }

        view.EnsureInitialized();
        return view;
    }

    public void Bind(SettingsController controller)
    {
        _controller = controller;
        EnsureInitialized();
        WireButtons();
        RefreshView();
    }

    public void RefreshView()
    {
        if (_controller == null)
            return;

        EnsureInitialized();

        if (languageText != null)
            languageText.text = "Language: " + _controller.CurrentLanguageLabel;
        if (ttsRateText != null)
            ttsRateText.text = "TTS Rate: " + _controller.CurrentTtsRate.ToString("0.00");
        if (textScaleText != null)
            textScaleText.text = "Text Scale: " + _controller.CurrentTextScale.ToString("0.00");
        if (hudText != null)
            hudText.text = "HUD: " + (_controller.CurrentShowHud ? "ON" : "OFF");
        if (micText != null)
            micText.text = "Mic: " + (_controller.IsMicTesting ? "Testing " : "Idle ") + (_controller.MicLevel * 100f).ToString("0.0");
        if (statusText != null)
            statusText.text = _controller.StatusMessage ?? string.Empty;

        hudToggleButton?.SetLabel(_controller.CurrentShowHud ? "HUD ON/OFF" : "HUD ON/OFF");
        micButton?.SetLabel(_controller.IsMicTesting ? "Stop Mic" : "Start Mic");
    }

    private void EnsureInitialized()
    {
        if (_initialized)
            return;

        if (anchor == null)
            anchor = GetComponent<UtilityPanelAnchor3D>() ?? gameObject.AddComponent<UtilityPanelAnchor3D>();
        materialSet ??= UtilityWorldMaterialSet.Resolve();

        if (MissingCoreReferences() && buildFallbackLayoutIfMissing)
            BuildFallbackLayout();

        ApplyMaterials();
        WireButtons();
        _initialized = true;
    }

    private bool MissingCoreReferences()
    {
        return panelRenderer == null ||
               languageText == null ||
               ttsRateText == null ||
               textScaleText == null ||
               hudText == null ||
               micText == null ||
               statusText == null ||
               langMinusButton == null ||
               langPlusButton == null ||
               saveSpeechButton == null ||
               ttsMinusButton == null ||
               ttsPlusButton == null ||
               previewButton == null ||
               scaleMinusButton == null ||
               scalePlusButton == null ||
               hudToggleButton == null ||
               saveVisualButton == null ||
               micButton == null ||
               resetLocalButton == null ||
               backButton == null;
    }

    private void BuildFallbackLayout()
    {
        ClearChildren();

        GameObject panel = GameObject.CreatePrimitive(PrimitiveType.Cube);
        panel.name = "SettingsPanel";
        panel.transform.SetParent(transform, false);
        panel.transform.localPosition = Vector3.zero;
        panel.transform.localScale = new Vector3(1.45f, 0.95f, 0.02f);
        panelRenderer = panel.GetComponent<MeshRenderer>();
        Collider panelCollider = panel.GetComponent<Collider>();
        if (panelCollider != null)
            panelCollider.enabled = false;

        CreateText("Title", "Settings", new Vector3(0f, 0.43f, -0.02f), 4.0f, TextAlignmentOptions.Center, out _, new Vector2(8f, 1f), materialSet.TextColor, 0.085f);
        CreateText("LanguageText", "Language: en-US", new Vector3(-0.55f, 0.30f, -0.02f), 2.0f, TextAlignmentOptions.Left, out languageText, new Vector2(6f, 0.9f), materialSet.TextColor, 0.08f);
        CreateText("TtsRateText", "TTS Rate: 1.00", new Vector3(-0.55f, 0.24f, -0.02f), 2.0f, TextAlignmentOptions.Left, out ttsRateText, new Vector2(6f, 0.9f), materialSet.TextColor, 0.08f);
        CreateText("ScaleText", "Text Scale: 1.00", new Vector3(-0.55f, 0.18f, -0.02f), 2.0f, TextAlignmentOptions.Left, out textScaleText, new Vector2(6f, 0.9f), materialSet.TextColor, 0.08f);
        CreateText("HudText", "HUD: ON", new Vector3(-0.55f, 0.12f, -0.02f), 2.0f, TextAlignmentOptions.Left, out hudText, new Vector2(6f, 0.9f), materialSet.TextColor, 0.08f);
        CreateText("MicText", "Mic: Idle", new Vector3(-0.55f, 0.06f, -0.02f), 2.0f, TextAlignmentOptions.Left, out micText, new Vector2(6f, 0.9f), materialSet.TextColor, 0.08f);
        CreateText("StatusText", "", new Vector3(0f, -0.30f, -0.02f), 1.7f, TextAlignmentOptions.Center, out statusText, new Vector2(12f, 1.2f), materialSet.StatusTextColor, 0.08f);

        langMinusButton = CreateButton("LangPrevButton", "Lang -", new Vector3(0.35f, 0.30f, 0f), new Vector3(0.16f, 0.07f, 0.02f), OnLangMinusPressed);
        langPlusButton = CreateButton("LangNextButton", "Lang +", new Vector3(0.54f, 0.30f, 0f), new Vector3(0.16f, 0.07f, 0.02f), OnLangPlusPressed);
        saveSpeechButton = CreateButton("SaveSpeechButton", "Save Speech", new Vector3(0.35f, 0.22f, 0f), new Vector3(0.35f, 0.07f, 0.02f), OnSaveSpeechPressed);
        ttsMinusButton = CreateButton("TtsMinusButton", "TTS -", new Vector3(0.35f, 0.13f, 0f), new Vector3(0.16f, 0.07f, 0.02f), OnTtsMinusPressed);
        ttsPlusButton = CreateButton("TtsPlusButton", "TTS +", new Vector3(0.54f, 0.13f, 0f), new Vector3(0.16f, 0.07f, 0.02f), OnTtsPlusPressed);
        previewButton = CreateButton("PreviewButton", "Preview", new Vector3(0.35f, 0.05f, 0f), new Vector3(0.35f, 0.07f, 0.02f), OnPreviewPressed);
        scaleMinusButton = CreateButton("ScaleMinusButton", "Scale -", new Vector3(0.35f, -0.04f, 0f), new Vector3(0.16f, 0.07f, 0.02f), OnScaleMinusPressed);
        scalePlusButton = CreateButton("ScalePlusButton", "Scale +", new Vector3(0.54f, -0.04f, 0f), new Vector3(0.16f, 0.07f, 0.02f), OnScalePlusPressed);
        hudToggleButton = CreateButton("HudToggleButton", "HUD ON/OFF", new Vector3(0.35f, -0.12f, 0f), new Vector3(0.35f, 0.07f, 0.02f), OnHudTogglePressed);
        saveVisualButton = CreateButton("SaveVisualButton", "Save Visual", new Vector3(0.35f, -0.20f, 0f), new Vector3(0.35f, 0.07f, 0.02f), OnSaveVisualPressed);
        micButton = CreateButton("MicButton", "Start Mic", new Vector3(-0.55f, -0.42f, 0f), new Vector3(0.22f, 0.07f, 0.02f), OnMicPressed);
        resetLocalButton = CreateButton("ResetButton", "Reset Local", new Vector3(-0.29f, -0.42f, 0f), new Vector3(0.22f, 0.07f, 0.02f), OnResetLocalPressed);
        backButton = CreateButton("BackButton", "Back", new Vector3(0.56f, -0.42f, 0f), new Vector3(0.18f, 0.07f, 0.02f), OnBackPressed);
    }

    private void ApplyMaterials()
    {
        materialSet ??= UtilityWorldMaterialSet.Resolve();
        if (panelRenderer != null)
            panelRenderer.sharedMaterial = materialSet.GetPanelMaterial();
    }

    private void WireButtons()
    {
        langMinusButton?.SetOnClick(OnLangMinusPressed);
        langPlusButton?.SetOnClick(OnLangPlusPressed);
        saveSpeechButton?.SetOnClick(OnSaveSpeechPressed);
        ttsMinusButton?.SetOnClick(OnTtsMinusPressed);
        ttsPlusButton?.SetOnClick(OnTtsPlusPressed);
        previewButton?.SetOnClick(OnPreviewPressed);
        scaleMinusButton?.SetOnClick(OnScaleMinusPressed);
        scalePlusButton?.SetOnClick(OnScalePlusPressed);
        hudToggleButton?.SetOnClick(OnHudTogglePressed);
        saveVisualButton?.SetOnClick(OnSaveVisualPressed);
        micButton?.SetOnClick(OnMicPressed);
        resetLocalButton?.SetOnClick(OnResetLocalPressed);
        backButton?.SetOnClick(OnBackPressed);
    }

    private void OnLangMinusPressed() => _controller?.CycleLanguage(-1);
    private void OnLangPlusPressed() => _controller?.CycleLanguage(+1);
    private void OnSaveSpeechPressed() => _controller?.SaveSpeechSettings();
    private void OnTtsMinusPressed() => _controller?.AdjustTtsRate(-0.05f);
    private void OnTtsPlusPressed() => _controller?.AdjustTtsRate(0.05f);
    private void OnPreviewPressed() => _controller?.PreviewTts();
    private void OnScaleMinusPressed() => _controller?.AdjustTextScale(-0.05f);
    private void OnScalePlusPressed() => _controller?.AdjustTextScale(0.05f);
    private void OnHudTogglePressed() => _controller?.ToggleHud();
    private void OnSaveVisualPressed() => _controller?.SaveVisualSettings();
    private void OnMicPressed() => _controller?.ToggleMicTest();
    private void OnResetLocalPressed() => _controller?.OnResetLocalPressed();
    private void OnBackPressed() => _controller?.GoBackToMenu();

    private VrWorldButton CreateButton(string name, string label, Vector3 localPosition, Vector3 localScale, System.Action onClick)
    {
        GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cube);
        go.name = name;
        go.transform.SetParent(transform, false);
        go.transform.localPosition = localPosition;
        go.transform.localScale = localScale;
        go.layer = 0;

        VrWorldButton button = go.AddComponent<VrWorldButton>();
        button.SetLabel(label);
        button.SetOnClick(() => onClick?.Invoke());
        button.SetEnabled(true);
        return button;
    }

    private void CreateText(string name, string text, Vector3 localPos, float fontSize, TextAlignmentOptions align, out TextMeshPro textMesh, Vector2 rectSize, Color color, float scale)
    {
        GameObject go = new GameObject(name, typeof(TextMeshPro));
        go.transform.SetParent(transform, false);
        go.transform.localPosition = localPos;
        go.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
        go.transform.localScale = Vector3.one * scale;

        textMesh = go.GetComponent<TextMeshPro>();
        textMesh.text = text ?? string.Empty;
        textMesh.fontSize = fontSize;
        textMesh.alignment = align;
        textMesh.color = color;
        textMesh.enableWordWrapping = true;
        textMesh.overflowMode = TextOverflowModes.Overflow;
        textMesh.rectTransform.sizeDelta = rectSize;
    }

    private void ClearChildren()
    {
        for (int i = transform.childCount - 1; i >= 0; i--)
        {
            Transform child = transform.GetChild(i);
            if (child == null)
                continue;

            if (Application.isPlaying)
                Destroy(child.gameObject);
            else
                DestroyImmediate(child.gameObject);
        }
    }
}

