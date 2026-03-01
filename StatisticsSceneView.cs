using UnityEngine;
using UnityEngine.UI;

public class StatisticsSceneView : MonoBehaviour
{
    [Header("Texts")]
    [SerializeField] private Text summaryText;
    [SerializeField] private Text statusText;
    [SerializeField] private Text runsText;

    [Header("Buttons")]
    [SerializeField] private Button allButton;
    [SerializeField] private Button auditoriumButton;
    [SerializeField] private Button classroomButton;
    [SerializeField] private Button conferenceButton;
    [SerializeField] private Button refreshButton;
    [SerializeField] private Button backButton;

    private StatisticsController _controller;
    private bool _isBuilt;

    public static StatisticsSceneView EnsureInScene()
    {
        StatisticsSceneView existing = FindObjectOfType<StatisticsSceneView>();
        if (existing == null)
        {
            Debug.LogWarning("[StatisticsSceneView] Missing scene-authored StatisticsSceneView component.");
            return null;
        }

        existing.EnsureBuilt();
        return existing;
    }

    public void Bind(StatisticsController controller)
    {
        _controller = controller;
        EnsureBuilt();
    }

    public void SetState(string activeFilter, bool isLoading, string status, string summary, string rows)
    {
        EnsureBuilt();

        if (summaryText != null)
            summaryText.text = summary ?? string.Empty;

        if (runsText != null)
            runsText.text = rows ?? string.Empty;

        if (statusText != null)
            statusText.text = isLoading ? "Loading runs..." : (status ?? string.Empty);

        VrUiFactory.SetButtonHighlighted(allButton, string.IsNullOrEmpty(activeFilter) || activeFilter == "all");
        VrUiFactory.SetButtonHighlighted(auditoriumButton, activeFilter == GameFlowConfig.AuditoriumScene);
        VrUiFactory.SetButtonHighlighted(classroomButton, activeFilter == GameFlowConfig.ClassroomScene);
        VrUiFactory.SetButtonHighlighted(conferenceButton, activeFilter == GameFlowConfig.ConferenceRoomScene);
    }

    private void EnsureBuilt()
    {
        if (_isBuilt)
            return;

        if (allButton == null || summaryText == null || runsText == null)
            BuildDefaultUi();

        WireButtons();
        VrGazeButtonAutoWire.ApplyToScene();
        _isBuilt = true;
    }

    private void BuildDefaultUi()
    {
        Canvas canvas = UtilitySceneCanvasHelper.FindOrCreateCanvas("StatisticsCanvas", new Vector2(1300f, 900f));
        ClearCanvasChildren(canvas.transform);
        RectTransform panel = VrUiFactory.CreatePanel(canvas.transform, "StatisticsPanelRoot", new Color(0.07f, 0.11f, 0.16f, 0.94f));
        panel.offsetMin = new Vector2(40f, 40f);
        panel.offsetMax = new Vector2(-40f, -40f);

        RectTransform content = VrUiFactory.CreateVerticalLayout(panel, "Content", new RectOffset(24, 24, 24, 24), 10f);
        VrUiFactory.CreateText(content, "Title", "Statistics", 44, TextAnchor.MiddleCenter, Color.white, FontStyle.Bold, 56f);

        RectTransform filterRow = VrUiFactory.CreateRow(content, "FilterRow", 62f, 10f);
        allButton = VrUiFactory.CreateButton(filterRow, "AllButton", "All", OnAllPressed, 130f, 56f);
        auditoriumButton = VrUiFactory.CreateButton(filterRow, "AuditoriumButton", "Auditorium", OnAuditoriumPressed, 210f, 56f);
        classroomButton = VrUiFactory.CreateButton(filterRow, "ClassroomButton", "Classroom", OnClassroomPressed, 190f, 56f);
        conferenceButton = VrUiFactory.CreateButton(filterRow, "ConferenceButton", "Conference", OnConferencePressed, 210f, 56f);
        refreshButton = VrUiFactory.CreateButton(filterRow, "RefreshButton", "Refresh", OnRefreshPressed, 150f, 56f);

        summaryText = VrUiFactory.CreateText(content, "SummaryText", "", 24, TextAnchor.UpperLeft, Color.white, FontStyle.Normal, 62f);
        statusText = VrUiFactory.CreateText(content, "StatusText", "", 22, TextAnchor.UpperLeft, new Color(1f, 0.82f, 0.5f, 1f), FontStyle.Normal, 40f);
        runsText = VrUiFactory.CreateText(content, "RunsText", "", 21, TextAnchor.UpperLeft, new Color(0.92f, 0.95f, 1f, 1f), FontStyle.Normal, 520f);

        RectTransform bottomRow = VrUiFactory.CreateRow(content, "BottomRow", 64f, 10f);
        backButton = VrUiFactory.CreateButton(bottomRow, "BackButton", "Back", OnBackPressed, 180f, 58f);
    }

    private void WireButtons()
    {
        WireButton(allButton, OnAllPressed);
        WireButton(auditoriumButton, OnAuditoriumPressed);
        WireButton(classroomButton, OnClassroomPressed);
        WireButton(conferenceButton, OnConferencePressed);
        WireButton(refreshButton, OnRefreshPressed);
        WireButton(backButton, OnBackPressed);
    }

    private static void WireButton(Button button, UnityEngine.Events.UnityAction action)
    {
        if (button == null || action == null)
            return;

        button.onClick.RemoveListener(action);
        button.onClick.AddListener(action);

        if (button.GetComponent<VrButtonGazeBridge>() == null)
            button.gameObject.AddComponent<VrButtonGazeBridge>();
    }

    private void OnAllPressed()
    {
        _controller?.SetFilterAndRefresh("all");
    }

    private void OnAuditoriumPressed()
    {
        _controller?.SetFilterAndRefresh(GameFlowConfig.AuditoriumScene);
    }

    private void OnClassroomPressed()
    {
        _controller?.SetFilterAndRefresh(GameFlowConfig.ClassroomScene);
    }

    private void OnConferencePressed()
    {
        _controller?.SetFilterAndRefresh(GameFlowConfig.ConferenceRoomScene);
    }

    private void OnRefreshPressed()
    {
        _controller?.RefreshNow();
    }

    private void OnBackPressed()
    {
        _controller?.GoBackToMenu();
    }

    private static void ClearCanvasChildren(Transform parent)
    {
        if (parent == null)
            return;

        for (int i = parent.childCount - 1; i >= 0; i--)
        {
            Transform child = parent.GetChild(i);
            if (child != null)
            {
                if (Application.isPlaying)
                    Object.Destroy(child.gameObject);
                else
                    Object.DestroyImmediate(child.gameObject);
            }
        }
    }
}
