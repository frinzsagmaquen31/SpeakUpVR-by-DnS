using System;
using UnityEngine;

public class AndroidTtsBridge : MonoBehaviour
{
    private static AndroidTtsBridge _instance;

    public static AndroidTtsBridge Instance
    {
        get
        {
            EnsureInstance();
            return _instance;
        }
    }

    public static void EnsureInstance()
    {
        if (_instance != null) return;
        _instance = FindObjectOfType<AndroidTtsBridge>();
        if (_instance != null) return;

        GameObject go = new GameObject("AndroidTtsBridge");
        _instance = go.AddComponent<AndroidTtsBridge>();
    }

#if UNITY_ANDROID && !UNITY_EDITOR
    private AndroidJavaObject _activity;
    private AndroidJavaClass _plugin;
    private bool _initialized;
#endif

    private void Awake()
    {
        if (_instance != null && _instance != this)
        {
            Destroy(gameObject);
            return;
        }

        _instance = this;
        DontDestroyOnLoad(gameObject);
        InitializePlugin();
    }

    private void OnDestroy()
    {
#if UNITY_ANDROID && !UNITY_EDITOR
        if (_plugin != null)
        {
            try { _plugin.CallStatic("shutdown"); } catch { }
        }
#endif
    }

    public void Speak(string text, string languageTag, float rate)
    {
        if (string.IsNullOrWhiteSpace(text))
            return;

#if UNITY_ANDROID && !UNITY_EDITOR
        if (!_initialized || _plugin == null)
        {
            InitializePlugin();
            if (!_initialized || _plugin == null)
                return;
        }

        try
        {
            _plugin.CallStatic("speak", text, string.IsNullOrWhiteSpace(languageTag) ? "en-US" : languageTag, Mathf.Clamp(rate, 0.5f, 1.5f));
        }
        catch (Exception ex)
        {
            Debug.LogWarning("[AndroidTtsBridge] speak failed: " + ex.Message);
        }
#else
        Debug.Log("[AndroidTtsBridge] (Editor) Speak: " + text + " [" + languageTag + "] rate=" + rate.ToString("0.00"));
#endif
    }

    public void StopSpeaking()
    {
#if UNITY_ANDROID && !UNITY_EDITOR
        if (_plugin == null) return;
        try { _plugin.CallStatic("stop"); } catch { }
#endif
    }

    private void InitializePlugin()
    {
#if UNITY_ANDROID && !UNITY_EDITOR
        if (_initialized) return;
        try
        {
            _activity = new AndroidJavaClass("com.unity3d.player.UnityPlayer")
                .GetStatic<AndroidJavaObject>("currentActivity");
            _plugin = new AndroidJavaClass("com.speakupvr.tts.SpeakUpTtsPlugin");
            _plugin.CallStatic("init", _activity);
            _initialized = true;
        }
        catch (Exception ex)
        {
            _initialized = false;
            Debug.LogWarning("[AndroidTtsBridge] init failed: " + ex.Message);
        }
#endif
    }
}
