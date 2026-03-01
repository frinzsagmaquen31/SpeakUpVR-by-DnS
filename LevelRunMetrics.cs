using UnityEngine;
using UnityEngine.SceneManagement;
using System.IO;

public class LevelRunMetrics : MonoBehaviour
{
    [Header("Scoring")]
    [Range(50f, 100f)] public float passThresholdPercent = 80f;
    public bool freezeFlowOnCompletion = true;
    public bool showCompletionPanel = true;
    public bool debugLogs = true;

    private KaraokeFlow _flow;
    private KaraokePaper _paper;
    private RunSessionState _session;
    private bool _isCompleted;
    private RunResultDto _finalResult;
    private VrResultPanelPresenter _resultPresenter;

    private void Start()
    {
        _flow = FindObjectOfType<KaraokeFlow>();
        _paper = FindObjectOfType<KaraokePaper>();

        if (_flow == null || _paper == null)
        {
            if (debugLogs)
                Debug.LogWarning("[LevelRunMetrics] Missing KaraokeFlow or KaraokePaper in scene.");
            enabled = false;
            return;
        }

        string guestId = GuestIdentityService.EnsureGuestId();
        string sceneName = SceneManager.GetActiveScene().name;
        int difficulty = GameFlowConfig.NormalizeDifficulty(PlayerPrefs.GetInt(GameFlowConfig.DifficultyPrefKey, 1));
        SpeechPassageProvider.ScriptResult resolvedPassage = SpeechPassageProvider.ResolveForScene(sceneName, difficulty);
        string modeName = ResolveModeName(sceneName, difficulty);
        string passageFileName = string.IsNullOrWhiteSpace(resolvedPassage.customFilePath)
            ? ""
            : Path.GetFileName(resolvedPassage.customFilePath);

        _session = new RunSessionState(
            guestId,
            sceneName,
            modeName,
            difficulty,
            _paper.TotalWordCount,
            Time.time,
            resolvedPassage.source,
            passageFileName,
            resolvedPassage.customFileType,
            resolvedPassage.wordCount);

        _flow.OnDecisionCommitted += OnDecisionCommitted;

        if (showCompletionPanel)
            _resultPresenter = VrResultPanelPresenter.EnsureInScene();

        if (debugLogs)
            Debug.Log("[LevelRunMetrics] Tracking run for scene \"" + sceneName + "\".");
    }

    private void OnDestroy()
    {
        if (_flow != null)
            _flow.OnDecisionCommitted -= OnDecisionCommitted;
    }

    private void OnDecisionCommitted(string reason, bool advancedWord, string expectedWord)
    {
        if (_isCompleted || _session == null || _paper == null)
            return;

        int wordIndex = advancedWord ? Mathf.Max(0, _paper.CurrentIndex - 1) : _paper.CurrentIndex;
        _session.RegisterDecision(wordIndex, expectedWord, reason, advancedWord);

        if (_paper.IsComplete)
        {
            CompleteRun();
        }
    }

    private void CompleteRun()
    {
        if (_isCompleted || _session == null)
            return;

        _isCompleted = true;
        _finalResult = _session.BuildResult(passThresholdPercent);

        if (freezeFlowOnCompletion && _flow != null)
        {
            _flow.enabled = false;
            if (_flow.speech != null)
                _flow.speech.StopListening();
        }

        LocalRunStore.Instance.AppendRun(_finalResult);
        SupabaseRestClient.Instance.QueueRunUpload(_finalResult, _session.BuildWordAttempts());
        SupabaseRestClient.Instance.RetryPendingUploads();

        if (showCompletionPanel)
            ShowCompletionPanel();

        if (debugLogs)
            Debug.Log("[LevelRunMetrics] Run completed. accuracy=" + _finalResult.accuracy_percent.ToString("0.0") + "% attempts=" + _finalResult.attempts);
    }

    private void ShowCompletionPanel()
    {
        if (_finalResult == null)
            return;

        if (_resultPresenter == null)
            _resultPresenter = VrResultPanelPresenter.EnsureInScene();

        string currentScene = SceneManager.GetActiveScene().name;
        string nextScene = GameFlowConfig.GetNextLevelScene(currentScene);

        _resultPresenter.Show(
            _finalResult,
            nextScene,
            () => SceneManager.LoadScene(currentScene),
            () =>
            {
                if (!string.IsNullOrEmpty(nextScene))
                    SceneManager.LoadScene(nextScene);
            },
            () => SceneManager.LoadScene(GameFlowConfig.LevelSelectionScene));
    }

    private static string ResolveModeName(string sceneName, int difficulty)
    {
        if (string.Equals(sceneName, GameFlowConfig.ClassroomPracticeScene, System.StringComparison.Ordinal))
            return "PracticeMode-Classroom";

        string difficultyLabel = difficulty <= 0 ? "EasyMode" : difficulty == 1 ? "MediumMode" : "HardMode";
        string sceneLabel;
        if (string.Equals(sceneName, GameFlowConfig.AuditoriumScene, System.StringComparison.Ordinal))
            sceneLabel = "Auditorium";
        else if (string.Equals(sceneName, GameFlowConfig.ClassroomScene, System.StringComparison.Ordinal))
            sceneLabel = "Classroom";
        else if (string.Equals(sceneName, GameFlowConfig.ConferenceRoomScene, System.StringComparison.Ordinal))
            sceneLabel = "ConferenceRoom";
        else
            sceneLabel = sceneName.Replace(" ", string.Empty);

        return difficultyLabel + "-" + sceneLabel;
    }
}
