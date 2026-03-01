using UnityEngine;

public class AudioAnalyzer : MonoBehaviour
{
    [Header("Microphone Settings")]
    public int sampleRate = 44100;
    private AudioClip microphoneClip;
    private string deviceName;
    
    [Header("Analysis Results")]
    public float currentPitch; // The detected frequency (Hz)
    public float currentVolume; // The loudness (0.0 to 1.0)
    
    // Buffer for the Yin Algorithm
    private float[] audioBuffer;
    private int bufferSize = 1024; // Power of 2 for better processing

    void Start()
    {
        // Start the Mic (Looping)
        if (Microphone.devices.Length > 0)
        {
            deviceName = Microphone.devices[0];
            microphoneClip = Microphone.Start(deviceName, true, 2, sampleRate);
            audioBuffer = new float[bufferSize];
        }
    }

    void Update()
    {
        if (Microphone.IsRecording(deviceName))
        {
            AnalyzeSound();
        }
    }

    void AnalyzeSound()
    {
        // 1. Get the latest data from the mic
        int micPosition = Microphone.GetPosition(deviceName) - (bufferSize + 1);
        if (micPosition < 0) return;
        
        microphoneClip.GetData(audioBuffer, micPosition);

        // 2. Calculate Volume (RMS)
        float sum = 0;
        for (int i = 0; i < bufferSize; i++)
        {
            sum += audioBuffer[i] * audioBuffer[i];
        }
        currentVolume = Mathf.Sqrt(sum / bufferSize);

        // 3. Calculate Pitch (Simplified Zero-Crossing/Autocorrelation)
        // Note: Full Yin Algorithm is heavy; this is a lighter approximation for Android
        currentPitch = GetFundamentalFrequency(audioBuffer, sampleRate);
    }

    // A lightweight pitch detection method suitable for mobile VR
    float GetFundamentalFrequency(float[] data, int sampleRate)
    {
        float maxVal = 0;
        int maxIndex = 0;
        
        // Find the rough period
        for(int i = 1; i < data.Length; i++)
        {
            if(data[i] > maxVal)
            {
                maxVal = data[i];
                maxIndex = i;
            }
        }
        
        // Simple Zero Crossing check
        int crossings = 0;
        for (int i = 0; i < data.Length - 1; i++)
        {
            if (Mathf.Sign(data[i]) != Mathf.Sign(data[i + 1]))
                crossings++;
        }

        if (crossings > 0)
        {
             return (float)sampleRate * crossings / (2f * data.Length);
        }
        
        return 0;
    }
}