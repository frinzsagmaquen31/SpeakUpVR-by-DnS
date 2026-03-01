using UnityEngine;
using UnityEngine.Android; // Crucial for requesting permission on the phone

public class VoiceController : MonoBehaviour
{
    [Header("Settings")]
    public float sensitivity = 100.0f; // Adjust this if the bar is too jumpy
    public Transform loudnessVisualizer; // We will stretch the test cube with this

    private AudioClip microphoneClip;
    private string microphoneDevice;
    private bool isInitialized = false;

    void Start()
    {
        // 1. Ask Android for Permission (Required for APK)
        #if UNITY_ANDROID
        if (!Permission.HasUserAuthorizedPermission(Permission.Microphone))
        {
            Permission.RequestUserPermission(Permission.Microphone);
        }
        #endif

        // 2. Start the Mic
        if (Microphone.devices.Length > 0)
        {
            microphoneDevice = Microphone.devices[0];
            // Start recording (Loop=true, 10sec buffer, 44100Hz)
            microphoneClip = Microphone.Start(microphoneDevice, true, 10, 44100);
            isInitialized = true;
        }
        else
        {
            Debug.LogError("No Microphone detected!");
        }
    }

    void Update()
    {
        if (!isInitialized) return;

        // 3. Get Volume
        float loudness = GetLoudnessFromMicrophone() * sensitivity;

        // 4. Visualize it (Stretch the object based on volume)
        if (loudnessVisualizer != null)
        {
            // Keep Scale X and Z the same, stretch Y (Height)
            // Clamp ensures it doesn't get infinitely big
            float height = Mathf.Clamp(1 + loudness, 1, 5);
            
            Vector3 newScale = new Vector3(1, height, 1);
            
            // Smoothly animate the change
            loudnessVisualizer.localScale = Vector3.Lerp(loudnessVisualizer.localScale, newScale, Time.deltaTime * 10);
        }
    }

    float GetLoudnessFromMicrophone()
    {
        int sampleWindow = 128;
        float[] waveData = new float[sampleWindow];
        int micPosition = Microphone.GetPosition(null) - (sampleWindow + 1); 

        if (micPosition < 0) return 0;

        microphoneClip.GetData(waveData, micPosition);

        // Average out the volume samples (RMS)
        float totalLoudness = 0;
        for (int i = 0; i < sampleWindow; i++)
        {
            totalLoudness += waveData[i] * waveData[i];
        }

        return Mathf.Sqrt(totalLoudness / sampleWindow);
    }
}