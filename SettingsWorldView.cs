using TMPro;
using UnityEngine;

public class SettingsWorldView : MonoBehaviour
{
    private SettingsController _controller;
    private bool _built;

    private TextMeshPro _languageText;
    private TextMeshPro _ttsRateText;
    private TextMeshPro _textScaleText;
    private TextMeshPro _hudText;
    private TextMeshPro _micText;
    private TextMeshPro _statusText;

    private VrWorldButton _hudToggleButton;
    private VrWorldButton _micButton;

    public static SettingsWorldView EnsureInScene()
    {
        SettingsWorldView existing = FindObjectOfType<SettingsWorldView>();
        if (existing != null)
        {
            existing.EnsureBuilt();
            return existing;
        }

        Camera cameraRef = Camera.main;
        if (cameraRef == null)
            cameraRef = FindObjectOfType<Camera>();

        GameObject root = new GameObject("SettingsWorldRoot");
        if (cameraRef != null)
            root.transform.SetParent(cameraRef.transform, false);

        root.transform.localPosition = new Vector3(0f, -0.30f, 1.35f);
        root.transform.localRotation = Quaternion.identity;
        root.transform.localScale = Vector3.one;

        SettingsWorldView created = root.AddComponent<SettingsWorldView>();
        created.EnsureBuilt();
        return created;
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

        if (_languageText != null)
            _languageText.text = "Language: " + _controller.CurrentLanguageLabel;
        if (_ttsRateText != null)
            _ttsRateText.text = "TTS Rate: " + _controller.CurrentTtsRate.ToString("0.00");
        if (_textScaleText != null)
            _textScaleText.text = "Text Scale: " + _controller.CurrentTextScale.ToString("0.00");
        if (_hudText != null)
            _hudText.text = "HUD: " + (_controller.CurrentShowHud ? "ON" : "OFF");
        if (_micText != null)
            _micText.text = "Mic: " + (_controller.IsMicTesting ? "Testing " : "Idle ") + (_controller.MicLevel * 100f).ToString("0.0");
        if (_statusText != null)
            _statusText.text = _controller.StatusMessage ?? string.Empty;

        _hudToggleButton?.SetLabel(_controller.CurrentShowHud ? "HUD ON/OFF" : "HUD ON/OFF");
        _micButton?.SetLabel(_controller.IsMicTesting ? "Stop Mic" : "Start Mic");
    }

    private void EnsureBuilt()
    {
        if (_built)
            return;

        BuildWorldUi();
        _built = true;
    }

    private void BuildWorldUi()
    {
        GameObject panel = GameObject.CreatePrimitive(PrimitiveType.Cube);
        panel.name = "SettingsPanel";
        panel.transform.SetParent(transform, false);
        panel.transform.localPosition = Vector3.zero;
        panel.transform.localScale = new Vector3(1.45f, 0.95f, 0.02f);
        panel.layer = LayerMask.NameToLayer("Ignore Raycast");
        panel.GetComponent<MeshRenderer>().material.color = new Color(0.08f, 0.12f, 0.18f, 1f);
        Collider panelCollider = panel.GetComponent<Collider>();
        if (panelCollider != null)
            panelCollider.enabled = false;

        CreateText("Title", "Settings", new Vector3(0f, 0.43f, 0f), 3.0f, TextAlignmentOptions.Center, out _);
        CreateText("LanguageText", "Language: en-US", new Vector3(-0.55f, 0.30f, 0f), 1.5f, TextAlignmentOptions.Left, out _languageText, new Vector2(6f, 0.9f));
        CreateText("TtsRateText", "TTS Rate: 1.00", new Vector3(-0.55f, 0.24f, 0f), 1.5f, TextAlignmentOptions.Left, out _ttsRateText, new Vector2(6f, 0.9f));
        CreateText("ScaleText", "Text Scale: 1.00", new Vector3(-0.55f, 0.18f, 0f), 1.5f, TextAlignmentOptions.Left, out _textScaleText, new Vector2(6f, 0.9f));
        CreateText("HudText", "HUD: ON", new Vector3(-0.55f, 0.12f, 0f), 1.5f, TextAlignmentOptions.Left, out _hudText, new Vector2(6f, 0.9f));
        CreateText("MicText", "Mic: Idle", new Vector3(-0.55f, 0.06f, 0f), 1.5f, TextAlignmentOptions.Left, out _micText, new Vector2(6f, 0.9f));
        CreateText("StatusText", "", new Vector3(0f, -0.30f, 0f), 1.3f, TextAlignmentOptions.Center, out _statusText, new Vector2(12f, 1.2f), new Color(1f, 0.84f, 0.55f, 1f));

        CreateButton("LangPrevButton", "Lang -", new Vector3(0.35f, 0.30f, 0f), new Vector3(0.16f, 0.07f, 0.02f), () => _controller?.CycleLanguage(-1));
        CreateButton("LangNextButton", "Lang +", new Vector3(0.54f, 0.30f, 0f), new Vector3(0.16f, 0.07f, 0.02f), () => _controller?.CycleLanguage(+1));
        CreateButton("SaveSpeechButton", "Save Speech", new Vector3(0.35f, 0.22f, 0f), new Vector3(0.35f, 0.07f, 0.02f), () => _controller?.SaveSpeechSettings());

        CreateButton("TtsMinusButton", "TTS -", new Vector3(0.35f, 0.13f, 0f), new Vector3(0.16f, 0.07f, 0.02f), () => _controller?.AdjustTtsRate(-0.05f));
        CreateButton("TtsPlusButton", "TTS +", new Vector3(0.54f, 0.13f, 0f), new Vector3(0.16f, 0.07f, 0.02f), () => _controller?.AdjustTtsRate(0.05f));
        CreateButton("PreviewButton", "Preview", new Vector3(0.35f, 0.05f, 0f), new Vector3(0.35f, 0.07f, 0.02f), () => _controller?.PreviewTts());

        CreateButton("ScaleMinusButton", "Scale -", new Vector3(0.35f, -0.04f, 0f), new Vector3(0.16f, 0.07f, 0.02f), () => _controller?.AdjustTextScale(-0.05f));
        CreateButton("ScalePlusButton", "Scale +", new Vector3(0.54f, -0.04f, 0f), new Vector3(0.16f, 0.07f, 0.02f), () => _controller?.AdjustTextScale(0.05f));
        _hudToggleButton = CreateButton("HudToggleButton", "HUD ON/OFF", new Vector3(0.35f, -0.12f, 0f), new Vector3(0.35f, 0.07f, 0.02f), () => _controller?.ToggleHud());
        CreateButton("SaveVisualButton", "Save Visual", new Vector3(0.35f, -0.20f, 0f), new Vector3(0.35f, 0.07f, 0.02f), () => _controller?.SaveVisualSettings());

        _micButton = CreateButton("MicButton", "Start Mic", new Vector3(-0.55f, -0.42f, 0f), new Vector3(0.22f, 0.07f, 0.02f), () => _controller?.ToggleMicTest());
        CreateButton("ResetButton", "Reset Local", new Vector3(-0.29f, -0.42f, 0f), new Vector3(0.22f, 0.07f, 0.02f), () => _controller?.OnResetLocalPressed());
        CreateButton("BackButton", "Back", new Vector3(0.56f, -0.42f, 0f), new Vector3(0.18f, 0.07f, 0.02f), () => _controller?.GoBackToMenu());
    }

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

    private void CreateText(string name, string text, Vector3 localPos, float fontSize, TextAlignmentOptions align, out TextMeshPro textMesh, Vector2? rectSize = null, Color? color = null)
    {
        GameObject go = new GameObject(name, typeof(TextMeshPro));
        go.transform.SetParent(transform, false);
        go.transform.localPosition = new Vector3(localPos.x, localPos.y, -0.02f);
        go.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
        go.transform.localScale = Vector3.one * 0.06f;

        textMesh = go.GetComponent<TextMeshPro>();
        textMesh.text = text ?? string.Empty;
        textMesh.fontSize = fontSize;
        textMesh.alignment = align;
        textMesh.color = color ?? Color.white;
        textMesh.enableWordWrapping = true;
        textMesh.overflowMode = TextOverflowModes.Overflow;
        textMesh.rectTransform.sizeDelta = rectSize ?? new Vector2(8f, 1f);
    }
}
