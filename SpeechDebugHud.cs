using UnityEngine;

public class SpeechDebugHud : MonoBehaviour
{
    [Header("References")]
    public AndroidSpeechBridge bridge;
    public KaraokeFlow flow;
    public KaraokePaper paper;

    [Header("Display")]
    public bool showHud = true;
    public bool allowToggle = true;
    public KeyCode toggleKey = KeyCode.BackQuote;
    public int fontSize = 24;
    public Vector2 padding = new Vector2(20f, 20f);

    private GUIStyle _style;
    private bool _isDeveloperBuild;

    void Awake()
    {
        _isDeveloperBuild = Application.isEditor || Debug.isDebugBuild;
        if (!_isDeveloperBuild)
        {
            showHud = false;
            allowToggle = false;
            enabled = false;
            return;
        }

        showHud = SpeakUpUserSettings.GetShowHud(showHud);
        ResolveReferences();
    }

    void Update()
    {
        if (allowToggle && Input.GetKeyDown(toggleKey))
        {
            showHud = !showHud;
            SpeakUpUserSettings.SetShowHud(showHud);
        }

        if (bridge == null || flow == null || paper == null)
            ResolveReferences();
    }

    void OnGUI()
    {
        if (!showHud) return;

        if (_style == null)
        {
            _style = new GUIStyle(GUI.skin.label);
            _style.fontSize = fontSize;
            _style.normal.textColor = Color.white;
            _style.wordWrap = true;
        }

        string expected = paper != null ? paper.GetCurrentWord() : "(no paper)";
        string text =
            "Speech HUD\n" +
            "Bridge state: " + Safe(bridge != null ? bridge.LastStateText : null) + "\n" +
            "Bridge partial/final/error: " +
            (bridge != null ? bridge.PartialEventCount.ToString() : "0") + " / " +
            (bridge != null ? bridge.FinalEventCount.ToString() : "0") + " / " +
            (bridge != null ? bridge.ErrorEventCount.ToString() : "0") + "\n" +
            "Bridge listening: " + (bridge != null && bridge.IsListening ? "yes" : "no") + "\n" +
            "Bridge no-match streak: " + (bridge != null ? bridge.NoMatchStreak.ToString() : "0") + "\n" +
            "Bridge last partial: " + Safe(bridge != null ? bridge.LastPartialText : null) + "\n" +
            "Bridge last final: " + Safe(bridge != null ? bridge.LastFinalText : null) + "\n" +
            "Bridge last error code: " + (bridge != null ? bridge.LastErrorCode.ToString() : "-1") + "\n" +
            "Bridge restart count: " + (bridge != null ? bridge.RestartCount.ToString() : "0") + "\n" +
            "Flow speech/decision: " +
            (flow != null ? flow.SpeechEventCount.ToString() : "0") + " / " +
            (flow != null ? flow.DecisionCount.ToString() : "0") + "\n" +
            "Flow reason: " + Safe(flow != null ? flow.LastDecisionReason : null) + "\n" +
            "Mic owner mode: " + (flow != null && flow.IsSttExclusiveMicMode ? "STT exclusive" : "shared") + "\n" +
            "Expected word: " + Safe(expected);

        float width = Mathf.Min(Screen.width - (padding.x * 2f), 980f);
        Rect rect = new Rect(padding.x, padding.y, width, Screen.height * 0.6f);
        GUI.Box(rect, GUIContent.none);
        GUI.Label(new Rect(rect.x + 12f, rect.y + 12f, rect.width - 24f, rect.height - 24f), text, _style);
    }

    private void ResolveReferences()
    {
        if (bridge == null) bridge = FindObjectOfType<AndroidSpeechBridge>();
        if (flow == null) flow = FindObjectOfType<KaraokeFlow>();
        if (paper == null) paper = FindObjectOfType<KaraokePaper>();
    }

    private static string Safe(string value)
    {
        return string.IsNullOrEmpty(value) ? "(empty)" : value;
    }
}
