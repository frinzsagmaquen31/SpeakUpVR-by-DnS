using UnityEngine;
using UnityEngine.SceneManagement;

public class DifficultyManager : MonoBehaviour
{
    // 0 = Easy, 1 = Medium, 2 = Hard
    public void SetDifficulty(int difficultyLevel)
    {
        // 1. Save the choice permanently
        PlayerPrefs.SetInt(GameFlowConfig.DifficultyPrefKey, difficultyLevel);
        PlayerPrefs.Save();

        Debug.Log("Difficulty set to: " + difficultyLevel);

        // 2. Go to the Scenery Selection screen
        SceneManager.LoadScene(GameFlowConfig.LevelSelectionScene);
    }

    public void StartPracticeMode()
    {
        PlayerPrefs.SetInt(GameFlowConfig.DifficultyPrefKey, 2);
        PlayerPrefs.SetString(GameFlowConfig.NextLevelPrefKey, GameFlowConfig.ClassroomPracticeScene);
        PlayerPrefs.Save();

        Debug.Log("Practice mode selected. Loading tutorial before: " + GameFlowConfig.ClassroomPracticeScene);
        SceneManager.LoadScene(GameFlowConfig.TutorialScene);
    }
}
