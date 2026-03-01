using UnityEngine;

public class SpeechModule : MonoBehaviour
{
    public enum BackendType { Vosk, AndroidSpeechRecognizer }

    [Header("Pick backend (for now keep Vosk)")]
    public BackendType backendType = BackendType.Vosk;

    [Header("Drag the backend components here")]
    public MonoBehaviour voskBackendBehaviour;      // must implement ISpeechToTextBackend
    public MonoBehaviour androidBackendBehaviour;   // later

    public ISpeechToTextBackend Backend { get; private set; }

    void Awake()
    {
        Backend = ResolveBackend();

        if (Backend == null)
        {
            Debug.LogError("[SpeechModule] Chosen backend is missing or does not implement ISpeechToTextBackend.");
            return;
        }

        if (!Backend.IsAvailable)
            Debug.LogWarning("[SpeechModule] Backend not available on this device (still allowed, but will fail when used).");

        Backend.Initialize();
    }

    ISpeechToTextBackend ResolveBackend()
    {
        MonoBehaviour chosen = backendType == BackendType.Vosk
            ? voskBackendBehaviour
            : androidBackendBehaviour;

        return chosen as ISpeechToTextBackend;
    }

    public void StartListening() => Backend?.StartListening();
    public void StopListening() => Backend?.StopListening();

    void OnDestroy()
    {
        Backend?.Shutdown();
    }
}
