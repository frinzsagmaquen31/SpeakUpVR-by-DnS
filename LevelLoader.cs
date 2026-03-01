using UnityEngine;
using UnityEngine.SceneManagement;

public class LevelLoader : MonoBehaviour
{
    private const string LegacyMainMenuSceneName = "MainMenu";

    // --- BASIC NAVIGATION ---
    
    // Call this to just load a scene directly (e.g., from Menu to Difficulty)
    public void LoadSceneDirectly(string sceneName)
    {
        LoadSceneSafe(sceneName);
    }

    // Call this for the "Back" button
    public void GoBackToMenu()
    {
        // Prefer the actual build-scene name, but keep legacy fallback.
        LoadSceneSafe(GameFlowConfig.MainMenuScene, LegacyMainMenuSceneName);
    }

    // --- TUTORIAL FLOW ---

    // 1. Call this on the AUDITORIUM / CLASSROOM / CONFERENCE buttons
    // It saves your choice and sends you to the Tutorial first.
    public void GoToTutorial(string realLevelName)
    {
        string normalizedLevel = NormalizeTargetLevelName(realLevelName);

        PlayerPrefs.SetString(GameFlowConfig.NextLevelPrefKey, normalizedLevel);
        PlayerPrefs.Save();
        
        // Make sure your tutorial scene is named exactly "Scene_Tutorial"
        LoadSceneSafe(GameFlowConfig.TutorialScene);
    }

    // 2. Call this on the "START" button inside the Tutorial screen
    public void StartActualGame()
    {
        string levelToLoadRaw = PlayerPrefs.GetString(GameFlowConfig.NextLevelPrefKey, GameFlowConfig.AuditoriumScene);
        string levelToLoad = NormalizeTargetLevelName(levelToLoadRaw);
        int difficulty = GameFlowConfig.NormalizeDifficulty(PlayerPrefs.GetInt(GameFlowConfig.DifficultyPrefKey, 1));

        bool hardNeedsUploadedPassage =
            difficulty == 2 &&
            !string.Equals(levelToLoad, GameFlowConfig.ClassroomPracticeScene, System.StringComparison.Ordinal);

        if (hardNeedsUploadedPassage && !SpeechPassageProvider.TryLoadCustomHardPassage(out _, out _))
        {
            Debug.LogWarning("[LevelLoader] Hard mode start blocked: no valid uploaded passage (.txt/.pdf, minimum 50 words).");
            return;
        }

        if (!string.IsNullOrEmpty(levelToLoad))
        {
            LoadSceneSafe(levelToLoad, GameFlowConfig.AuditoriumScene);
        }
        else
        {
            Debug.LogWarning("No level saved. Loading Auditorium as fallback.");
            LoadSceneSafe(GameFlowConfig.AuditoriumScene);
        }
    }

    // Quick test helpers for Inspector/VR button binding.
    public void TestClassroomDirect()
    {
        LoadSceneSafe(GameFlowConfig.ClassroomScene);
    }

    public void TestClassroomViaTutorial()
    {
        GoToTutorial(GameFlowConfig.ClassroomScene);
    }

    public void TestConferenceDirect()
    {
        LoadSceneSafe(GameFlowConfig.ConferenceRoomScene);
    }

    public void TestConferenceViaTutorial()
    {
        GoToTutorial(GameFlowConfig.ConferenceRoomScene);
    }

    public void TestPracticeDirect()
    {
        LoadSceneSafe(GameFlowConfig.ClassroomPracticeScene, GameFlowConfig.ClassroomScene);
    }

    public void TestPracticeViaTutorial()
    {
        GoToTutorial(GameFlowConfig.ClassroomPracticeScene);
    }

    public void GoToPracticeMode()
    {
        GoToTutorial(GameFlowConfig.ClassroomPracticeScene);
    }

    public void GoToPracticeTutorial()
    {
        GoToTutorial(GameFlowConfig.ClassroomPracticeScene);
    }

    public void TestAuditoriumDirect()
    {
        LoadSceneSafe(GameFlowConfig.AuditoriumScene);
    }

    public void GoToStatistics()
    {
        LoadSceneSafe(GameFlowConfig.StatisticsScene, GameFlowConfig.MainMenuScene);
    }

    public void GoToDictionary()
    {
        LoadSceneSafe(GameFlowConfig.DictionaryScene, GameFlowConfig.MainMenuScene);
    }

    public void GoToSettings()
    {
        LoadSceneSafe(GameFlowConfig.SettingsScene, GameFlowConfig.MainMenuScene);
    }

    private void LoadSceneSafe(string sceneName, string fallbackSceneName = null)
    {
        if (CanLoadScene(sceneName))
        {
            SceneManager.LoadScene(sceneName);
            return;
        }

        if (!string.IsNullOrEmpty(fallbackSceneName) && CanLoadScene(fallbackSceneName))
        {
            Debug.LogWarning("Scene \"" + sceneName + "\" not found in Build Settings. Loading fallback \"" + fallbackSceneName + "\".");
            SceneManager.LoadScene(fallbackSceneName);
            return;
        }

        Debug.LogError("Cannot load scene \"" + sceneName + "\". Add it to Build Settings first.");
    }

    private static bool CanLoadScene(string sceneName)
    {
        return !string.IsNullOrEmpty(sceneName) && Application.CanStreamedLevelBeLoaded(sceneName);
    }

    private static string NormalizeTargetLevelName(string rawLevelName)
    {
        if (string.IsNullOrWhiteSpace(rawLevelName))
        {
            return GameFlowConfig.AuditoriumScene;
        }

        string trimmed = rawLevelName.Trim();
        string canonical = Canonicalize(trimmed);

        if (canonical == Canonicalize(GameFlowConfig.AuditoriumScene))
        {
            return GameFlowConfig.AuditoriumScene;
        }

        if (canonical == Canonicalize(GameFlowConfig.ClassroomScene))
        {
            return GameFlowConfig.ClassroomScene;
        }

        if (canonical == Canonicalize(GameFlowConfig.ClassroomPracticeScene) ||
            canonical == "practice" ||
            canonical == "practicemode" ||
            canonical == "classpractice")
        {
            return GameFlowConfig.ClassroomPracticeScene;
        }

        if (canonical == Canonicalize(GameFlowConfig.ConferenceRoomScene) || canonical == "conference")
        {
            return GameFlowConfig.ConferenceRoomScene;
        }

        return GameFlowConfig.AuditoriumScene;
    }

    private static string Canonicalize(string value)
    {
        if (string.IsNullOrEmpty(value))
        {
            return string.Empty;
        }

        return value.Replace(" ", string.Empty)
            .Replace("_", string.Empty)
            .Replace("-", string.Empty)
            .ToLowerInvariant();
    }
}
