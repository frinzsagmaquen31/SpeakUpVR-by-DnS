using UnityEngine;
using UnityEngine.UI;
using System.Collections.Generic;
using System.Linq;

public class SpeechHMM : MonoBehaviour
{
    [Header("Connections")]
    public AudioAnalyzer analyzer;
    public Slider engagementMeter;
    public Image fillImage;

    [Header("HMM Configuration")]
    public float updateInterval = 0.5f; // How often we observe (Time Step)
    
    // THE MATRICES (The "Brain" of the HMM)
    
    // 1. Transition Matrix: P(Next State | Current State)
    // [0,0] = Boring->Boring, [0,1] = Boring->Dynamic
    // [1,0] = Dynamic->Boring, [1,1] = Dynamic->Dynamic
    private float[,] transitionProbability = new float[,] {
        { 0.8f, 0.2f }, 
        { 0.4f, 0.6f }  
    };

    // 2. Emission Matrix: P(Observation | State)
    // Rows: States (0=Boring, 1=Dynamic)
    // Cols: Observations (0=LowVar, 1=MedVar, 2=HighVar)
    private float[,] emissionProbability = new float[,] {
        { 0.7f, 0.2f, 0.1f }, // Boring usually produces Low Variance (0)
        { 0.1f, 0.3f, 0.6f }  // Dynamic usually produces High Variance (2)
    };

    // Current Probability of being in each state [Boring, Dynamic]
    private float[] currentBelief = new float[] { 0.5f, 0.5f };

    private List<float> pitchHistory = new List<float>();
    private float timer;

    void Update()
    {
        // 1. Collect Data
        if (analyzer.currentVolume > 0.05f)
        {
            pitchHistory.Add(analyzer.currentPitch);
        }

        // 2. The HMM Step (Forward Algorithm)
        timer += Time.deltaTime;
        if (timer >= updateInterval)
        {
            int observation = GetObservationFromPitch();
            UpdateHMM(observation);
            
            timer = 0;
            pitchHistory.Clear();
            
            // 3. Update UI based on the Probability of State 1 (Dynamic)
            UpdateUI();
        }
    }

    // Convert raw pitch data into a Discrete Observation Symbol (0, 1, or 2)
    int GetObservationFromPitch()
    {
        if (pitchHistory.Count < 3) return 0; // Silence counts as Low Variance

        float min = pitchHistory.Min();
        float max = pitchHistory.Max();
        float variance = max - min;

        // Discretize the variance (Quantization)
        if (variance < 20.0f) return 0;      // Low Variance
        else if (variance < 50.0f) return 1; // Medium Variance
        else return 2;                       // High Variance
    }

    // The Forward Algorithm: Updates beliefs based on new observation
    void UpdateHMM(int observation)
    {
        float[] newBelief = new float[2];
        float sum = 0;

        // Loop through target states (Next State)
        for (int nextState = 0; nextState < 2; nextState++)
        {
            float probability = 0;

            // Loop through source states (Previous State)
            for (int prevState = 0; prevState < 2; prevState++)
            {
                // Belief = PreviousBelief * Transition * Emission
                probability += currentBelief[prevState] * transitionProbability[prevState, nextState] * emissionProbability[nextState, observation];
            }
            newBelief[nextState] = probability;
            sum += probability;
        }

        // Normalize (ensure probabilities sum to 1.0)
        if (sum > 0)
        {
            for (int i = 0; i < 2; i++)
            {
                currentBelief[i] = newBelief[i] / sum;
            }
        }
    }

    void UpdateUI()
    {
        if (engagementMeter != null)
        {
            // We visualize the probability of State 1 (Dynamic)
            float engagementScore = currentBelief[1] * 100f;
            
            engagementMeter.value = Mathf.Lerp(engagementMeter.value, engagementScore, Time.deltaTime * 5);

            if (fillImage != null)
            {
                // Simple color lerp based on probability
                fillImage.color = Color.Lerp(Color.red, Color.green, currentBelief[1]);
            }
        }
    }
}