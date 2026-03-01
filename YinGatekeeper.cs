using UnityEngine;
using UnityEngine.Android;

public class YinGatekeeper : MonoBehaviour
{
    [Header("Yin Settings")]
    public bool isHumanVoiceDetected = false; // The Fusion Brain reads this

    [Tooltip("Optional: if assigned, we will read audio frames from this (recommended with Vosk).")]
    public VoiceProcessor voiceProcessor;

    [Tooltip("Pitch range considered 'human voice'.")]
    public float minPitchHz = 50f;
    public float maxPitchHz = 600f;

    [Tooltip("Minimum loudness (RMS) required before we even try pitch detection.")]
    public float minRms = 0.01f;

    [Tooltip("YIN threshold. Lower = stricter. Typical: 0.10 - 0.20")]
    [Range(0.01f, 0.5f)]
    public float yinThreshold = 0.15f;

    [Tooltip("Minimum confidence required from YIN to treat pitch as valid.")]
    [Range(0.0f, 1.0f)]
    public float minConfidence = 0.6f;

    [Header("HMM Smoothing (Voice/NoVoice)")]
    [Tooltip("How often (seconds) we update the HMM belief.")]
    public float hmmUpdateInterval = 0.05f;

    [Tooltip("Probability threshold on the HMM 'Voice' state to set isHumanVoiceDetected.")]
    [Range(0.0f, 1.0f)]
    public float voiceProbabilityThreshold = 0.75f;

    [Header("Debug (Read Only)")]
    public float currentPitchHz;
    [Range(0.0f, 1.0f)] public float currentConfidence;
    [Range(0.0f, 1.0f)] public float currentRms;
    [Range(0.0f, 1.0f)] public float voiceProbability;

    // --- Fallback mic path (if voiceProcessor is not assigned) ---
    private AudioClip micClip;
    private string deviceName;
    private const int fallbackSampleRate = 44100;

    // --- Shared analysis buffer (ring) ---
    [SerializeField, Tooltip("Number of samples used for analysis. Bigger = better low pitch, more CPU.")]
    private int analysisWindowSamples = 2048;
    private float[] ring;
    private int ringWritePos;
    private bool ringFilled;

    private float _hmmTimer;

    // HMM states: 0=NoVoice, 1=Voice
    private readonly float[,] transitionProbability = new float[,]
    {
        { 0.95f, 0.05f }, // NoVoice -> {NoVoice, Voice}
        { 0.15f, 0.85f }, // Voice   -> {NoVoice, Voice}
    };

    // Observations: 0=Silence, 1=Noise/Unvoiced, 2=Voiced (pitch in range + confident)
    private readonly float[,] emissionProbability = new float[,]
    {
        { 0.75f, 0.20f, 0.05f }, // NoVoice usually emits Silence/Noise
        { 0.10f, 0.25f, 0.65f }, // Voice usually emits Voiced
    };

    private float[] belief = new float[] { 0.5f, 0.5f };

    void Start()
    {
        ring = new float[Mathf.Max(256, analysisWindowSamples)];

        #if UNITY_ANDROID
        if (!Permission.HasUserAuthorizedPermission(Permission.Microphone))
        {
            Permission.RequestUserPermission(Permission.Microphone);
        }
        #endif

        // If not wired in the Inspector, try to auto-find one (common in your scenes with Vosk).
        if (voiceProcessor == null)
        {
            voiceProcessor = FindObjectOfType<VoiceProcessor>();
        }

        // If VoiceProcessor is present, prefer it (same mic stream as Vosk).
        if (voiceProcessor != null)
        {
            voiceProcessor.OnFrameCaptured += OnFrameCaptured;
        }
        else
        {
            // Fallback: start our own microphone capture
            if (Microphone.devices.Length > 0)
            {
                deviceName = Microphone.devices[0];
                micClip = Microphone.Start(deviceName, true, 2, fallbackSampleRate);
            }
        }
    }

    void OnDestroy()
    {
        if (voiceProcessor != null)
        {
            voiceProcessor.OnFrameCaptured -= OnFrameCaptured;
        }
    }

    void Update()
    {
        // If we're in fallback mic mode, update ring buffer from Microphone.GetData().
        if (voiceProcessor == null)
        {
            CaptureFallbackMicToRing();
        }

        // Update HMM at a fixed interval (prevents flicker + reduces CPU).
        _hmmTimer += Time.deltaTime;
        if (_hmmTimer < hmmUpdateInterval) return;
        _hmmTimer = 0;

        int sampleRate = GetCurrentSampleRate();
        if (!TryGetLatestWindow(out float[] window) || sampleRate <= 0)
        {
            currentPitchHz = 0;
            currentConfidence = 0;
            currentRms = 0;
            UpdateHMM(observation: 0);
            ApplyDecision();
            return;
        }

        currentRms = ComputeRms(window);
        if (currentRms < minRms)
        {
            currentPitchHz = 0;
            currentConfidence = 0;
            UpdateHMM(observation: 0);
            ApplyDecision();
            return;
        }

        if (TryGetPitchYin(window, sampleRate, minPitchHz, maxPitchHz, yinThreshold, out float pitchHz, out float confidence))
        {
            currentPitchHz = pitchHz;
            currentConfidence = confidence;

            bool voiced = pitchHz >= minPitchHz && pitchHz <= maxPitchHz && confidence >= minConfidence;
            UpdateHMM(observation: voiced ? 2 : 1);
        }
        else
        {
            currentPitchHz = 0;
            currentConfidence = 0;
            UpdateHMM(observation: 1);
        }

        ApplyDecision();
    }

    private void ApplyDecision()
    {
        voiceProbability = belief[1];
        isHumanVoiceDetected = voiceProbability >= voiceProbabilityThreshold;
    }

    private int GetCurrentSampleRate()
    {
        if (voiceProcessor != null && voiceProcessor.SampleRate > 0) return voiceProcessor.SampleRate;
        return fallbackSampleRate;
    }

    private void OnFrameCaptured(short[] pcm)
    {
        if (pcm == null || pcm.Length == 0) return;

        // Convert 16-bit PCM to float [-1,1] and push into ring buffer.
        for (int i = 0; i < pcm.Length; i++)
        {
            ring[ringWritePos] = pcm[i] / 32768f;
            ringWritePos++;
            if (ringWritePos >= ring.Length)
            {
                ringWritePos = 0;
                ringFilled = true;
            }
        }
    }

    private void CaptureFallbackMicToRing()
    {
        if (micClip == null || string.IsNullOrEmpty(deviceName)) return;
        if (!Microphone.IsRecording(deviceName)) return;

        int micPos = Microphone.GetPosition(deviceName);
        if (micPos <= 0) return;

        // Pull a block of the most recent samples and feed the ring buffer.
        int block = Mathf.Min(512, ring.Length);
        float[] temp = new float[block];

        // Compute start pos with wrap-around safety.
        int start = micPos - block;
        if (start < 0) start += micClip.samples;

        micClip.GetData(temp, start);
        for (int i = 0; i < temp.Length; i++)
        {
            ring[ringWritePos] = temp[i];
            ringWritePos++;
            if (ringWritePos >= ring.Length)
            {
                ringWritePos = 0;
                ringFilled = true;
            }
        }
    }

    private bool TryGetLatestWindow(out float[] window)
    {
        window = null;
        if (!ringFilled && ringWritePos < analysisWindowSamples) return false;
        if (analysisWindowSamples <= 0 || analysisWindowSamples > ring.Length) return false;

        window = new float[analysisWindowSamples];

        // Oldest sample is at ringWritePos (next write position).
        int start = ringWritePos - analysisWindowSamples;
        if (start < 0) start += ring.Length;

        int idx = start;
        for (int i = 0; i < analysisWindowSamples; i++)
        {
            window[i] = ring[idx];
            idx++;
            if (idx >= ring.Length) idx = 0;
        }

        return true;
    }

    private static float ComputeRms(float[] x)
    {
        if (x == null || x.Length == 0) return 0;
        double sum = 0;
        for (int i = 0; i < x.Length; i++)
        {
            double v = x[i];
            sum += v * v;
        }
        return (float)Mathf.Sqrt((float)(sum / x.Length));
    }

    // --- YIN pitch detection (real YIN: difference + CMND + threshold) ---
    private static bool TryGetPitchYin(
        float[] x,
        int sampleRate,
        float minPitchHz,
        float maxPitchHz,
        float threshold,
        out float pitchHz,
        out float confidence)
    {
        pitchHz = 0;
        confidence = 0;

        if (x == null || x.Length < 64 || sampleRate <= 0) return false;
        if (minPitchHz <= 0 || maxPitchHz <= 0 || maxPitchHz <= minPitchHz) return false;

        int tauMin = Mathf.Max(2, Mathf.FloorToInt(sampleRate / maxPitchHz));
        int tauMax = Mathf.Min(x.Length - 2, Mathf.CeilToInt(sampleRate / minPitchHz));
        if (tauMax <= tauMin) return false;

        int maxTau = tauMax;
        float[] diff = new float[maxTau + 1];
        float[] cmnd = new float[maxTau + 1];

        // Difference function
        for (int tau = 1; tau <= maxTau; tau++)
        {
            double sum = 0;
            int limit = x.Length - tau;
            for (int i = 0; i < limit; i++)
            {
                double d = x[i] - x[i + tau];
                sum += d * d;
            }
            diff[tau] = (float)sum;
        }

        // Cumulative mean normalized difference (CMND)
        cmnd[0] = 1;
        double runningSum = 0;
        for (int tau = 1; tau <= maxTau; tau++)
        {
            runningSum += diff[tau];
            cmnd[tau] = runningSum > 0 ? (float)(diff[tau] * tau / runningSum) : 1f;
        }

        // Absolute threshold
        int tauEstimate = -1;
        for (int tau = tauMin; tau <= tauMax; tau++)
        {
            if (cmnd[tau] < threshold)
            {
                // Seek local minimum
                while (tau + 1 <= tauMax && cmnd[tau + 1] < cmnd[tau]) tau++;
                tauEstimate = tau;
                break;
            }
        }

        if (tauEstimate < 0) return false;

        // Parabolic interpolation around tauEstimate for better precision
        float betterTau = tauEstimate;
        if (tauEstimate > 1 && tauEstimate + 1 <= tauMax)
        {
            float s0 = cmnd[tauEstimate - 1];
            float s1 = cmnd[tauEstimate];
            float s2 = cmnd[tauEstimate + 1];

            float denom = (2f * s1) - s2 - s0;
            if (Mathf.Abs(denom) > 1e-6f)
            {
                float delta = (s2 - s0) / (2f * denom);
                betterTau = tauEstimate + delta;
            }
        }

        pitchHz = sampleRate / betterTau;
        confidence = Mathf.Clamp01(1f - cmnd[tauEstimate]); // heuristic confidence
        return pitchHz > 0;
    }

    // --- HMM forward update (2 states, 3 observations) ---
    private void UpdateHMM(int observation)
    {
        observation = Mathf.Clamp(observation, 0, 2);

        float[] newBelief = new float[2];
        float sum = 0f;

        for (int nextState = 0; nextState < 2; nextState++)
        {
            float prob = 0f;
            for (int prevState = 0; prevState < 2; prevState++)
            {
                prob += belief[prevState] *
                        transitionProbability[prevState, nextState] *
                        emissionProbability[nextState, observation];
            }
            newBelief[nextState] = prob;
            sum += prob;
        }

        if (sum > 0f)
        {
            belief[0] = newBelief[0] / sum;
            belief[1] = newBelief[1] / sum;
        }
    }
}