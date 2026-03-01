using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;

public class VrSpeechBackButtonPresenter : MonoBehaviour
{
    private static VrSpeechBackButtonPresenter _instance;

    [Header("Layout")]
    public Vector2 panelSize = new Vector2(460f, 140f);
    public float distance = 1.45f;
    public float verticalOffset = -0.12f;
    public float horizontalOffset = 0f;
    public float scale = 0.0025f;
    public Color panelColor = new Color(0.04f, 0.08f, 0.12f, 0.00f);

    private Canvas _canvas;
    private Text _label;
    private Button _button;

    private void Awake()
    {
        if (_instance != null && _instance != this)
        {
            Destroy(gameObject);
            return;
        }

        _instance = this;
        BuildUi();
        ConfigureGazeMask();
    }

    private void BuildUi()
    {
        // Scene-anchored (not head-locked): place once in front of the player's start view.
        _canvas = VrUiFactory.CreateUtilitySceneCanvas("VrSpeechBackCanvas", panelSize, distance, verticalOffset, horizontalOffset, scale);
        _canvas.overrideSorting = true;
        _canvas.sortingOrder = 520;
        RectTransform panel = VrUiFactory.CreatePanel(_canvas.transform, "Panel", panelColor);
        RectTransform row = VrUiFactory.CreateRow(panel, "BackRow", 64f, 0f);
        row.anchorMin = new Vector2(0.5f, 0.5f);
        row.anchorMax = new Vector2(0.5f, 0.5f);
        row.pivot = new Vector2(0.5f, 0.5f);
        row.sizeDelta = new Vector2(420f, 70f);
        row.anchoredPosition = Vector2.zero;

        _button = VrUiFactory.CreateButton(row, "MainMenuButton", "Back to Main Menu", OnMainMenuPressed, 400f, 64f);
        _label = _button.GetComponentInChildren<Text>(true);
        if (_label != null)
        {
            _label.fontSize = 26;
            _label.fontStyle = FontStyle.Bold;
        }

        VrUiFactory.EnsureSceneGazeController();
        VrGazeButtonAutoWire.ApplyToScene();

        VrButtonGazeBridge bridge = _button.GetComponent<VrButtonGazeBridge>();
        if (bridge != null)
            bridge.colliderDepth = 20f;

        StartCoroutine(FinalizeWiringAfterUiBuild());
    }

    private void OnMainMenuPressed()
    {
        SceneManager.LoadScene(GameFlowConfig.MainMenuScene);
    }

    private void ConfigureGazeMask()
    {
        VRGazeController gaze = FindObjectOfType<VRGazeController>();
        if (gaze == null)
            return;

        // Respect scene-configured layer masks; VRGazeController already defaults to all layers when unset.
        gaze.allowChildInteractables = true;
        gaze.ignoreSelfColliders = true;

        int currentMask = gaze.interactableLayers.value;
        int requiredMask = 1 << 0; // Default
        int uiLayer = LayerMask.NameToLayer("UI");
        if (uiLayer >= 0)
            requiredMask |= 1 << uiLayer;

        if (currentMask == 0)
            gaze.interactableLayers = requiredMask;
        else
            gaze.interactableLayers = currentMask | requiredMask;
    }

    private IEnumerator FinalizeWiringAfterUiBuild()
    {
        yield return null;
        VrUiFactory.EnsureSceneGazeController();
        VrGazeButtonAutoWire.ApplyToScene();
    }
}
