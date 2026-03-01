using UnityEngine;

public class FusionBrain : MonoBehaviour
{
    [Header("Modules")]
    public YinGatekeeper yinScript;
    public SmartPrompter prompterScript;

    [Header("Fusion Tuning")]
    [Tooltip("Keeps Yin 'true' valid for this many seconds to avoid STT latency rejecting good speech.")]
    public float humanVoiceLatchSeconds = 0.8f;

    [Tooltip("Turn ON to debug karaoke without Yin rejecting words.")]
    public bool bypassYin = false;

    private float _lastHumanVoiceTime = -999f;

    void Update()
    {
        if (!bypassYin && yinScript != null && yinScript.isHumanVoiceDetected)
            _lastHumanVoiceTime = Time.time;
    }

    public void OnWordRecognized(string word)
    {
        if (string.IsNullOrWhiteSpace(word)) return;

        bool yinOk =
            bypassYin ||
            yinScript == null ||
            (Time.time - _lastHumanVoiceTime) <= humanVoiceLatchSeconds;

        if (yinOk)
        {
            Debug.Log("<color=green>Brain: CONFIRMED</color> " + word);
            if (prompterScript != null) prompterScript.ProcessWord(word); // ✅ REAL WORD
        }
        else
        {
            Debug.Log("<color=red>Brain: REJECTED (Yin)</color> " + word);
        }
    }
}
