using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class MainMenuController : MonoBehaviour
{
    private void Start()
    {
        VrUiFactory.EnsureSceneGazeController();
        VrGazeButtonAutoWire.ApplyToScene();

        BindButtonByName("PlayButton", OnPlayClicked);
        BindButtonByName("StatisticsButton", OnStatisticsClicked);
        BindButtonByName("DictionaryButton", OnDictionaryClicked);
        BindButtonByName("SettingsButton", OnSettingsClicked);
    }

    // When "Play" is clicked, go to Difficulty Selection.
    public void OnPlayClicked()
    {
        LoadSceneSafe(GameFlowConfig.DifficultySelectionScene, GameFlowConfig.LevelSelectionScene);
    }

    public void OnStatisticsClicked()
    {
        LoadSceneSafe(GameFlowConfig.StatisticsScene, GameFlowConfig.LevelSelectionScene);
    }

    public void OnDictionaryClicked()
    {
        LoadSceneSafe(GameFlowConfig.DictionaryScene, GameFlowConfig.LevelSelectionScene);
    }

    public void OnSettingsClicked()
    {
        LoadSceneSafe(GameFlowConfig.SettingsScene, GameFlowConfig.LevelSelectionScene);
    }

    private static void LoadSceneSafe(string sceneName, string fallbackScene = null)
    {
        if (!string.IsNullOrEmpty(sceneName) && Application.CanStreamedLevelBeLoaded(sceneName))
        {
            SceneManager.LoadScene(sceneName);
            return;
        }

        if (!string.IsNullOrEmpty(fallbackScene) && Application.CanStreamedLevelBeLoaded(fallbackScene))
        {
            Debug.LogWarning("[MainMenuController] Scene \"" + sceneName + "\" not found, loading fallback \"" + fallbackScene + "\".");
            SceneManager.LoadScene(fallbackScene);
            return;
        }

        Debug.LogError("[MainMenuController] Cannot load scene \"" + sceneName + "\".");
    }

    private void BindButtonByName(string buttonName, UnityEngine.Events.UnityAction action)
    {
        if (string.IsNullOrWhiteSpace(buttonName) || action == null)
            return;

        GameObject buttonObject = GameObject.Find(buttonName);
        if (buttonObject == null)
            return;

        Button button = buttonObject.GetComponent<Button>();
        if (button == null)
            return;

        if (button.GetComponent<VrButtonGazeBridge>() == null)
            button.gameObject.AddComponent<VrButtonGazeBridge>();

        if (button.onClick.GetPersistentEventCount() > 0)
            return;

        button.onClick.RemoveListener(action);
        button.onClick.AddListener(action);

    }
}
