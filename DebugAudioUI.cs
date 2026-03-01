using UnityEngine;

public class DebugAudioUI : MonoBehaviour
{
    public AudioAnalyzer analyzer;
    public TextMesh textDisplay;

    void Update()
    {
        if (analyzer != null && textDisplay != null)
        {
            string status = "Silent";
            if (analyzer.currentVolume > 0.05f) status = "Speaking";

            textDisplay.text = $"Status: {status}\n" +
                               $"Vol: {analyzer.currentVolume:F3}\n" +
                               $"Pitch: {analyzer.currentPitch:F0} Hz";
        }
    }
}