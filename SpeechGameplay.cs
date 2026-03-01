using UnityEngine;
using UnityEngine.UI;
using System.Collections.Generic;
using System.Linq;

public class SpeechGameplay : MonoBehaviour
{
    [Header("Connections")]
    public AudioAnalyzer analyzer;
    public Slider engagementMeter; // Drag a UI Slider here
    public Image fillImage; // Drag the 'Fill' of the slider to change colors

    [Header("Game Settings")]
    public float checkInterval = 1.0f; // How often we judge the player (seconds)
    public float decayRate = 5.0f; // How fast the bar drops if you are silent
    public float monotoneThreshold = 20.0f; // Hz variation needed to count as "Dynamic"

    private List<float> pitchHistory = new List<float>();
    private float timer;
    private float currentScore = 50.0f; // Start at 50%

    void Update()
    {
        // 1. Collect Data constantly
        if (analyzer.currentVolume > 0.05f) // Only count if they are actually speaking
        {
            pitchHistory.Add(analyzer.currentPitch);
        }

        // 2. Every 1 second, JUDGE the player
        timer += Time.deltaTime;
        if (timer >= checkInterval)
        {
            CalculateScore();
            timer = 0;
            pitchHistory.Clear(); // Reset for the next second
        }

        // 3. Update the Visual Bar
        UpdateUI();
    }

    void CalculateScore()
    {
        if (pitchHistory.Count < 5) 
        {
            // Too few samples? They are probably silent. Penalty!
            currentScore -= decayRate;
        }
        else
        {
            // Calculate the difference between High and Low pitch
            float maxPitch = pitchHistory.Max();
            float minPitch = pitchHistory.Min();
            float variation = maxPitch - minPitch;

            if (variation > monotoneThreshold)
            {
                // Dynamic! Bonus points!
                currentScore += 10.0f;
            }
            else
            {
                // Monotone. Penalty.
                currentScore -= 5.0f;
            }
        }

        // Clamp score between 0 and 100
        currentScore = Mathf.Clamp(currentScore, 0, 100);
    }

    void UpdateUI()
    {
        if (engagementMeter != null)
        {
            // Smoothly move the slider
            engagementMeter.value = Mathf.Lerp(engagementMeter.value, currentScore, Time.deltaTime * 2);

            // Color Coding: Green = Good, Red = Bad
            if (fillImage != null)
            {
                if (currentScore > 60) fillImage.color = Color.green;
                else if (currentScore > 30) fillImage.color = Color.yellow;
                else fillImage.color = Color.red;
            }
        }
    }
}