using UnityEngine;

public static class GameFlowConfig
{
    public const string MainMenuScene = "Main Menu";
    public const string DifficultySelectionScene = "DifficultySelection";
    public const string LevelSelectionScene = "LevelSelection";
    public const string TutorialScene = "Scene_Tutorial";
    public const string AuditoriumScene = "Auditorium";
    public const string ClassroomScene = "Classroom";
    public const string ClassroomPracticeScene = "ClassroomPractice";
    public const string ConferenceRoomScene = "Conference Room";
    public const string StatisticsScene = "Statistics";
    public const string DictionaryScene = "Dictionary";
    public const string SettingsScene = "Settings";

    public const string DifficultyPrefKey = "GameDifficulty";
    public const string NextLevelPrefKey = "NextLevel";
    public const string GuestIdPrefKey = "SpeakUpVR_GuestId";
    public const string PendingUploadQueuePrefKey = "SpeakUpVR_PendingUploads";

    private static readonly string[] LevelOrder =
    {
        AuditoriumScene,
        ClassroomScene,
        ConferenceRoomScene
    };

    public static bool IsSpeechLevelScene(string sceneName)
    {
        if (string.IsNullOrEmpty(sceneName)) return false;
        if (sceneName == ClassroomPracticeScene) return true;
        for (int i = 0; i < LevelOrder.Length; i++)
        {
            if (LevelOrder[i] == sceneName) return true;
        }
        return false;
    }

    public static string GetNextLevelScene(string currentSceneName)
    {
        if (string.IsNullOrEmpty(currentSceneName)) return null;
        for (int i = 0; i < LevelOrder.Length - 1; i++)
        {
            if (LevelOrder[i] == currentSceneName)
                return LevelOrder[i + 1];
        }
        return null;
    }

    public static int NormalizeDifficulty(int difficulty)
    {
        if (difficulty < 0) return 0;
        if (difficulty > 2) return 2;
        return difficulty;
    }

    public static string NormalizeTargetLevel(string sceneName)
    {
        return IsSpeechLevelScene(sceneName) ? sceneName : AuditoriumScene;
    }
}
