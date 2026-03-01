using System;
using UnityEngine;
using System.Collections;

public class AndroidSpeechBridge : MonoBehaviour
{
    public event Action<string> OnWordRecognized;    // final
    public event Action<string> OnPartialRecognized; // partial

    [Header("Android Speech Settings")]
    public bool usePartialResults = true;
    public string languageTag = "en-US";
    public bool autoRestartListening = true;

    [Header("Restart Timing")]
    [Min(0f)] public float restartDelaySeconds = 0.02f;
    [Min(0f)] public float restartJitterSeconds = 0.005f;

    [Header("Watchdog")]
    [Min(1f)] public float watchdogTimeoutSeconds = 8f;
    [Min(0.5f)] public float watchdogCooldownSeconds = 3f;

    [Header("Debug")]
    public bool debugLogs = true;

    [Header("Diagnostics (Read Only)")]
    [SerializeField] private int partialEventCount;
    [SerializeField] private int finalEventCount;
    [SerializeField] private int errorEventCount;
    [SerializeField] private string lastPartialText = "";
    [SerializeField] private string lastFinalText = "";
    [SerializeField] private string lastStateText = "";
    [SerializeField] private int noMatchStreak;

    public int LastErrorCode { get; private set; } = -1;
    public int RestartCount { get; private set; }
    public int PartialEventCount => partialEventCount;
    public int FinalEventCount => finalEventCount;
    public int ErrorEventCount => errorEventCount;
    public string LastPartialText => lastPartialText;
    public string LastFinalText => lastFinalText;
    public string LastStateText => lastStateText;
    public int NoMatchStreak => noMatchStreak;
    public bool IsListening => _isListening;

    // Keep restart/manual-stop state available in all build targets because
    // restart helpers compile in Editor too.
    private bool _manualStopRequested;
    private Coroutine _restartCoroutine;
    private bool _isListening;

#if UNITY_ANDROID && !UNITY_EDITOR
    private AndroidJavaObject _activity;
    private AndroidJavaClass _pluginClass;
    private bool _isInitialized;
    private float _lastCallbackTime = -999f;
    private float _lastWatchdogActionTime = -999f;
    private string _unityCallbackObjectName;
#endif

    void Start()
    {
        languageTag = SpeakUpUserSettings.GetSpeechLanguage(languageTag);
#if UNITY_ANDROID && !UNITY_EDITOR
        _unityCallbackObjectName = gameObject.name;

        if (!UnityEngine.Android.Permission.HasUserAuthorizedPermission(UnityEngine.Android.Permission.Microphone))
        {
            if (debugLogs) Debug.Log("[ASB] Requesting mic permission...");
            UnityEngine.Android.Permission.RequestUserPermission(UnityEngine.Android.Permission.Microphone);
        }

        try
        {
            _activity = new AndroidJavaClass("com.unity3d.player.UnityPlayer")
                .GetStatic<AndroidJavaObject>("currentActivity");

            _pluginClass = new AndroidJavaClass("com.speakupvr.speech.SpeakUpSpeechPlugin");
            _pluginClass.CallStatic("init", _activity, _unityCallbackObjectName);
            _isInitialized = true;
            lastStateText = "initialized";

            if (debugLogs) Debug.Log("[ASB] Plugin initialized.");

            // Keep behavior consistent with existing flow: start as soon as ready.
            StartListening();
        }
        catch (Exception ex)
        {
            _isInitialized = false;
            lastStateText = "plugin_init_failed";
            Debug.LogError("[ASB] Plugin init failed: " + ex.Message);
        }
#endif
    }

    void Update()
    {
#if UNITY_ANDROID && !UNITY_EDITOR
        if (!_isInitialized || !_isListening) return;

        // If plugin goes silent while we think we're listening, restart once.
        if (Time.time - _lastCallbackTime > watchdogTimeoutSeconds)
        {
            if (Time.time - _lastWatchdogActionTime >= watchdogCooldownSeconds)
            {
                _lastWatchdogActionTime = Time.time;
                if (debugLogs) Debug.LogWarning("[ASB] Watchdog timeout. Restarting recognizer.");
                RestartCount++;
                StopListening();
                StartListening();
            }
        }
#endif
    }

    void OnDestroy()
    {
#if UNITY_ANDROID && !UNITY_EDITOR
        StopListening();
        CancelPendingRestart();

        if (_isInitialized && _pluginClass != null)
        {
            try { _pluginClass.CallStatic("shutdown"); } catch { }
        }

        _pluginClass = null;
        _activity = null;
#endif
    }

    void OnApplicationPause(bool pause)
    {
#if UNITY_ANDROID && !UNITY_EDITOR
        if (pause) return;
        if (_manualStopRequested) return;

        if (!_isListening)
        {
            if (debugLogs) Debug.Log("[ASB] App resumed. Ensuring listener is active.");
            StartListening();
        }
#endif
    }

    void OnApplicationFocus(bool hasFocus)
    {
#if UNITY_ANDROID && !UNITY_EDITOR
        if (!hasFocus) return;
        if (_manualStopRequested) return;

        if (!_isListening)
        {
            if (debugLogs) Debug.Log("[ASB] App focused. Ensuring listener is active.");
            StartListening();
        }
#endif
    }

    public void StartListening()
    {
        languageTag = SpeakUpUserSettings.GetSpeechLanguage(languageTag);
#if UNITY_ANDROID && !UNITY_EDITOR
        if (!_isInitialized || _pluginClass == null)
        {
            if (debugLogs) Debug.LogWarning("[ASB] StartListening deferred: plugin not initialized.");
            return;
        }

        _manualStopRequested = false;

        if (!UnityEngine.Android.Permission.HasUserAuthorizedPermission(UnityEngine.Android.Permission.Microphone))
        {
            if (debugLogs) Debug.LogWarning("[ASB] Mic permission not granted yet. Requesting and retrying.");
            UnityEngine.Android.Permission.RequestUserPermission(UnityEngine.Android.Permission.Microphone);
            ScheduleRestart("wait-permission", 0.50f);
            return;
        }

        CancelPendingRestart();

        if (_isListening)
        {
            if (debugLogs) Debug.Log("[ASB] StartListening ignored: already listening.");
            return;
        }

        try
        {
            _pluginClass.CallStatic("startListening", languageTag, usePartialResults);
            _isListening = true;
            _lastCallbackTime = Time.time;
            lastStateText = "start_listening";
            if (debugLogs) Debug.Log("[ASB] startListening()");
        }
        catch (Exception e)
        {
            _isListening = false;
            lastStateText = "start_failed";
            Debug.LogWarning("[ASB] startListening failed: " + e.Message);
            ScheduleRestart("start-failure", 0.25f);
        }
#else
        if (debugLogs) Debug.Log("[ASB] StartListening() called in Editor (no Android recognizer).");
#endif
    }

    public void StopListening()
    {
#if UNITY_ANDROID && !UNITY_EDITOR
        _manualStopRequested = true;
        CancelPendingRestart();

        if (!_isInitialized || _pluginClass == null) return;

        try { _pluginClass.CallStatic("stopListening"); } catch { }
        _isListening = false;
        lastStateText = "stop_listening";
        if (debugLogs) Debug.Log("[ASB] stopListening()");
#endif
    }

    // Called from Java plugin via UnitySendMessage
    public void OnPluginPartial(string text)
    {
#if UNITY_ANDROID && !UNITY_EDITOR
        partialEventCount++;
        _lastCallbackTime = Time.time;
#endif
        noMatchStreak = 0;
        string normalized = NormalizeText(text);
        if (string.IsNullOrEmpty(normalized)) return;

        lastPartialText = normalized;
        if (debugLogs) Debug.Log("[ASB] PARTIAL: " + normalized);
        OnPartialRecognized?.Invoke(normalized);
    }

    // Called from Java plugin via UnitySendMessage
    public void OnPluginFinal(string text)
    {
#if UNITY_ANDROID && !UNITY_EDITOR
        _isListening = false;
        finalEventCount++;
        _lastCallbackTime = Time.time;
#endif
        noMatchStreak = 0;
        string normalized = NormalizeText(text);

        if (string.IsNullOrEmpty(normalized))
        {
            if (debugLogs) Debug.Log("[ASB] Final empty.");
            ScheduleRestart("final-empty");
            return;
        }

        lastFinalText = normalized;
        if (debugLogs) Debug.Log("[ASB] FINAL: " + normalized);

        OnWordRecognized?.Invoke(normalized);
        ScheduleRestart("final");
    }

    // Called from Java plugin via UnitySendMessage
    public void OnPluginError(string errorCodeString)
    {
#if UNITY_ANDROID && !UNITY_EDITOR
        _isListening = false;
        errorEventCount++;
        _lastCallbackTime = Time.time;
#endif
        int code;
        if (!int.TryParse(errorCodeString, out code)) code = -1;
        LastErrorCode = code;

        if (code == 7) noMatchStreak++;

        string label = DescribeError(code);
        lastStateText = "error_" + label;
        if (debugLogs) Debug.LogWarning("[ASB] ERROR " + code + " (" + label + ")");

        if (!ShouldRestartOnError(code))
            return;

        ScheduleRestart("error-" + label, GetAdditionalErrorDelay(code));
    }

    // Called from Java plugin via UnitySendMessage
    public void OnPluginState(string state)
    {
#if UNITY_ANDROID && !UNITY_EDITOR
        _lastCallbackTime = Time.time;
#endif
        string s = string.IsNullOrEmpty(state) ? "(empty)" : state;
        lastStateText = s;
        if (debugLogs) Debug.Log("[ASB] STATE: " + s);
    }

    private bool ShouldRestartOnError(int code)
    {
        if (!autoRestartListening || _manualStopRequested)
            return false;

        if (code == 5 && _manualStopRequested)
            return false;

        return true;
    }

    private float GetAdditionalErrorDelay(int code)
    {
        if (code == 7)
        {
            float targetDelay = noMatchStreak >= 5 ? 0.45f : 0.20f;
            return Mathf.Max(0f, targetDelay - restartDelaySeconds);
        }
        if (code == 8) return 0.35f; // recognizer busy
        if (code == 1 || code == 2 || code == 4) return 0.50f; // timeout/network/server
        if (code == 9) return 0.75f; // permission
        return 0f;
    }

    private void ScheduleRestart(string reason, float extraDelay = 0f)
    {
#if UNITY_ANDROID && !UNITY_EDITOR
        if (!autoRestartListening || _manualStopRequested)
            return;

        if (!_isInitialized || _pluginClass == null)
            return;

        if (_isListening)
            return;

        if (_restartCoroutine != null)
            return;

        float jitter = restartJitterSeconds > 0f ? UnityEngine.Random.Range(0f, restartJitterSeconds) : 0f;
        float delay = Mathf.Max(0f, restartDelaySeconds + jitter + extraDelay);
        _restartCoroutine = StartCoroutine(RestartAfterDelay(delay, reason));
#endif
    }

    private IEnumerator RestartAfterDelay(float delay, string reason)
    {
        if (debugLogs) Debug.Log("[ASB] Restart scheduled in " + delay.ToString("0.00") + "s (" + reason + ")");

        if (delay > 0f) yield return new WaitForSeconds(delay);
        else yield return null;

        _restartCoroutine = null;

#if UNITY_ANDROID && !UNITY_EDITOR
        if (_manualStopRequested || _isListening || !_isInitialized || _pluginClass == null)
            yield break;
#endif

        RestartCount++;
        StartListening();
    }

    private void CancelPendingRestart()
    {
        if (_restartCoroutine == null) return;
        StopCoroutine(_restartCoroutine);
        _restartCoroutine = null;
    }

    private static string NormalizeText(string text)
    {
        if (string.IsNullOrWhiteSpace(text)) return "";

        char[] chars = text.ToLowerInvariant().Trim().ToCharArray();
        for (int i = 0; i < chars.Length; i++)
        {
            char c = chars[i];
            if (!char.IsLetterOrDigit(c) && c != ' ')
                chars[i] = ' ';
        }

        string[] parts = new string(chars).Split(new char[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
        return string.Join(" ", parts);
    }

    private static string DescribeError(int code)
    {
        switch (code)
        {
            case 1: return "network-timeout";
            case 2: return "network";
            case 3: return "audio";
            case 4: return "server";
            case 5: return "client";
            case 6: return "speech-timeout";
            case 7: return "no-match";
            case 8: return "recognizer-busy";
            case 9: return "insufficient-permissions";
            case 10: return "too-many-requests";
            default: return "unknown";
        }
    }

#if UNITY_EDITOR
    public void SimulateWord(string wordOrPhrase)
    {
        string t = NormalizeText(wordOrPhrase);
        if (string.IsNullOrEmpty(t)) return;

        lastPartialText = t;
        lastFinalText = t;
        partialEventCount++;
        finalEventCount++;

        if (debugLogs) Debug.Log("[ASB] (Editor) Simulate: " + t);
        OnPartialRecognized?.Invoke(t);
        OnWordRecognized?.Invoke(t);
    }
#endif
}
