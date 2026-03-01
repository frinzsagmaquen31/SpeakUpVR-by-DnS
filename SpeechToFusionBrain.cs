using System;
using UnityEngine;

public class SpeechToFusionBrain : MonoBehaviour
{
    [Header("References")]
    public SpeechModule speechModule;   // on VoiceManager
    public FusionBrain fusionBrain;     // on VoiceManager

    [Header("Behavior")]
    public bool splitIntoWords = true;

    void Awake()
    {
        // Auto-find if placed on the same object as SpeechModule/FusionBrain
        if (speechModule == null) speechModule = GetComponent<SpeechModule>();
        if (fusionBrain == null) fusionBrain = GetComponent<FusionBrain>();
    }

    void Start()
    {
        if (speechModule == null || speechModule.Backend == null)
        {
            Debug.LogError("[SpeechToFusionBrain] Missing SpeechModule or Backend not ready.");
            return;
        }

        if (fusionBrain == null)
        {
            Debug.LogError("[SpeechToFusionBrain] Missing FusionBrain reference.");
            return;
        }

        speechModule.Backend.OnFinalResult += HandleFinalText;
        speechModule.Backend.OnError += HandleError;

        // Start listening (if you want the module to control it)
        speechModule.StartListening();
    }

    void OnDestroy()
    {
        if (speechModule?.Backend == null) return;
        speechModule.Backend.OnFinalResult -= HandleFinalText;
        speechModule.Backend.OnError -= HandleError;
    }

    void HandleFinalText(string text)
    {
        if (string.IsNullOrWhiteSpace(text)) return;

        if (!splitIntoWords)
        {
            fusionBrain.OnWordRecognized(text.Trim());
            return;
        }

        // Split by whitespace
        string[] words = text.Split(new[] { ' ', '\t', '\n', '\r' }, StringSplitOptions.RemoveEmptyEntries);

        foreach (var w in words)
        {
            // Optional: skip tiny junk tokens
            if (w.Length < 1) continue;
            fusionBrain.OnWordRecognized(w);
        }
    }

    void HandleError(string err)
    {
        Debug.LogWarning("[SpeechToFusionBrain] STT Error: " + err);
    }
}
