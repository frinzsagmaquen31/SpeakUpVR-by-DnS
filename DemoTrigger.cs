using UnityEngine;

public class DemoTrigger : MonoBehaviour
{
    [Header("Connections")]
    public YinGatekeeper yinScript;      // Listens for volume/pitch
    public SmartPrompter prompterScript; // The text on the paper

    [Header("Settings")]
    public float triggerCooldown = 0.5f; // Prevent double-jumps
    private float lastTriggerTime = 0;

    void Update()
    {
        // 1. Is the microphone detecting a human voice?
        if (yinScript.isHumanVoiceDetected)
        {
            // 2. Have we waited long enough since the last word?
            if (Time.time - lastTriggerTime > triggerCooldown)
            {
                TriggerNextWord();
                lastTriggerTime = Time.time;
            }
        }
    }

    void TriggerNextWord()
    {
        // MAGIC TRICK: We don't verify the word. We just force the game to advance.
        // We assume that if you are talking, you are reading the correct line.
        Debug.Log("Demo Trigger: Voice Detected -> Advancing Text");
        
        // Use a special keyword that we will teach SmartPrompter to accept
        // OR simply call the logic that advances the text.
        // Since I don't have your Prompter code, we will try the most common method:
        
        prompterScript.ProcessWord("DEMO_BYPASS"); 
    }
}