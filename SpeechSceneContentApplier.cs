using UnityEngine;
using UnityEngine.SceneManagement;

[DisallowMultipleComponent]
public class SpeechSceneContentApplier : MonoBehaviour
{
    [SerializeField] private bool debugLogs = true;
    [SerializeField] private bool applyOnlyOnce = true;

    private bool _applied;

    private void Start()
    {
        ApplySceneContent();
    }

    public void ApplySceneContent()
    {
        if (applyOnlyOnce && _applied)
            return;

        string sceneName = SceneManager.GetActiveScene().name;
        if (!GameFlowConfig.IsSpeechLevelScene(sceneName))
            return;

        KaraokePaper paper = FindObjectOfType<KaraokePaper>(true);
        if (paper == null)
        {
            if (debugLogs)
                Debug.LogWarning("[SpeechSceneContentApplier] KaraokePaper not found in " + sceneName + ".");
            return;
        }

        int difficulty = GameFlowConfig.NormalizeDifficulty(PlayerPrefs.GetInt(GameFlowConfig.DifficultyPrefKey, 1));
        SpeechPassageProvider.ScriptResult resolved = SpeechPassageProvider.ResolveForScene(sceneName, difficulty);
        if (string.IsNullOrWhiteSpace(resolved.text))
        {
            if (debugLogs)
                Debug.LogWarning("[SpeechSceneContentApplier] Empty passage resolved for " + sceneName + ".");
            return;
        }

        paper.ResetScript(resolved.text);

        SmartPrompter prompter = FindObjectOfType<SmartPrompter>(true);
        if (prompter != null)
            prompter.fullScript = resolved.text;

        _applied = true;

        if (debugLogs)
            Debug.Log("[SpeechSceneContentApplier] Applied passage (" + resolved.source + ") to " + sceneName + ".");
    }
}
