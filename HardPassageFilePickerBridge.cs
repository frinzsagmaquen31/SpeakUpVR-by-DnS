using System;
using System.IO;
using UnityEngine;

[DisallowMultipleComponent]
public class HardPassageFilePickerBridge : MonoBehaviour
{
    private const string UnityBridgeObjectName = "SpeakUp_HardPassageFilePickerBridge";
    private const string HardPassagePathPrefKey = "SpeakUpVR_HardPassagePath";

    private static HardPassageFilePickerBridge _instance;

    private Action<string> _pendingSuccess;
    private Action<string> _pendingError;

#if UNITY_ANDROID && !UNITY_EDITOR
    private AndroidJavaObject _activity;
    private AndroidJavaClass _pluginClass;
    private bool _initialized;
#endif

    public static HardPassageFilePickerBridge EnsureInstance()
    {
        if (_instance != null)
            return _instance;

        GameObject existing = GameObject.Find(UnityBridgeObjectName);
        if (existing != null)
        {
            _instance = existing.GetComponent<HardPassageFilePickerBridge>();
            if (_instance == null)
                _instance = existing.AddComponent<HardPassageFilePickerBridge>();
            return _instance;
        }

        GameObject root = new GameObject(UnityBridgeObjectName);
        DontDestroyOnLoad(root);
        _instance = root.AddComponent<HardPassageFilePickerBridge>();
        return _instance;
    }

    private void Awake()
    {
        if (_instance != null && _instance != this)
        {
            Destroy(gameObject);
            return;
        }

        _instance = this;
        gameObject.name = UnityBridgeObjectName;
        DontDestroyOnLoad(gameObject);
    }

    public void PickHardPassage(Action<string> onSuccess, Action<string> onError)
    {
        _pendingSuccess = onSuccess;
        _pendingError = onError;

#if UNITY_ANDROID && !UNITY_EDITOR
        EnsureAndroidPlugin();
        if (!_initialized || _pluginClass == null)
        {
            DispatchError("Uploader is not ready on this device.");
            return;
        }

        try
        {
            _pluginClass.CallStatic("openPicker");
        }
        catch (Exception ex)
        {
            DispatchError("Failed to open file picker: " + ex.Message);
        }
#else
        string[] fallbackCandidates =
        {
            Path.Combine(Application.persistentDataPath, "hard_passage.txt"),
            Path.Combine(Application.persistentDataPath, "hard_passage.pdf"),
            Path.Combine(Application.persistentDataPath, "SpeakUpVR", "hard_passage_uploaded.txt"),
            Path.Combine(Application.persistentDataPath, "SpeakUpVR", "hard_passage_uploaded.pdf")
        };

        string fallback = null;
        for (int i = 0; i < fallbackCandidates.Length; i++)
        {
            if (File.Exists(fallbackCandidates[i]))
            {
                fallback = fallbackCandidates[i];
                break;
            }
        }

        if (!string.IsNullOrWhiteSpace(fallback))
        {
            PlayerPrefs.SetString(HardPassagePathPrefKey, fallback);
            PlayerPrefs.Save();
            DispatchSuccess(fallback);
        }
        else
        {
            DispatchError("Android file picker is available on device build. Editor fallback file not found (.txt/.pdf in persistentDataPath).");
        }
#endif
    }

    // Called from Android plugin via UnitySendMessage
    public void OnHardPassagePickSuccess(string absolutePath)
    {
        if (!string.IsNullOrWhiteSpace(absolutePath))
        {
            PlayerPrefs.SetString(HardPassagePathPrefKey, absolutePath.Trim());
            PlayerPrefs.Save();
        }
        DispatchSuccess(absolutePath);
    }

    // Called from Android plugin via UnitySendMessage
    public void OnHardPassagePickError(string message)
    {
        DispatchError(string.IsNullOrWhiteSpace(message) ? "Upload canceled." : message);
    }

    private void DispatchSuccess(string path)
    {
        Action<string> cb = _pendingSuccess;
        ClearPending();
        cb?.Invoke(path ?? string.Empty);
    }

    private void DispatchError(string error)
    {
        Action<string> cb = _pendingError;
        ClearPending();
        cb?.Invoke(error ?? "Upload failed.");
    }

    private void ClearPending()
    {
        _pendingSuccess = null;
        _pendingError = null;
    }

#if UNITY_ANDROID && !UNITY_EDITOR
    private void EnsureAndroidPlugin()
    {
        if (_initialized)
            return;

        try
        {
            _activity = new AndroidJavaClass("com.unity3d.player.UnityPlayer")
                .GetStatic<AndroidJavaObject>("currentActivity");

            _pluginClass = new AndroidJavaClass("com.speakupvr.files.SpeakUpPassagePickerPlugin");
            _pluginClass.CallStatic("init", _activity, gameObject.name);
            _initialized = true;
        }
        catch (Exception ex)
        {
            Debug.LogError("[HardPassageFilePickerBridge] Android plugin init failed: " + ex.Message);
            _initialized = false;
        }
    }
#endif
}
