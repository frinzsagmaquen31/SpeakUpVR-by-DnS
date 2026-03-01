using UnityEngine;
using UnityEngine.UI;

public class VrStatisticsPanelPresenter : MonoBehaviour
{
    private static VrStatisticsPanelPresenter _instance;

    private StatisticsController _controller;

    private Text _statusText;
    private Text _summaryText;
    private Text _runsText;

    private Button _allButton;
    private Button _auditoriumButton;
    private Button _classroomButton;
    private Button _conferenceButton;

    public static VrStatisticsPanelPresenter EnsureInScene()
    {
        VrStatisticsPanelPresenter existing = FindObjectOfType<VrStatisticsPanelPresenter>();
        if (existing != null)
            return existing;

        GameObject go = new GameObject("VrStatisticsPanelPresenter");
        return go.AddComponent<VrStatisticsPanelPresenter>();
    }

    private void Awake()
    {
        if (_instance != null && _instance != this)
        {
            Destroy(gameObject);
            return;
        }

        _instance = this;
        BuildUi();
    }

    public void Bind(StatisticsController controller)
    {
        _controller = controller;
    }

    private bool TryResolveController()
    {
        if (_controller != null)
            return true;

        _controller = FindObjectOfType<StatisticsController>();
        return _controller != null;
    }

    public void SetState(string activeFilter, bool isLoading, string status, string summary, string runRows)
    {
        _summaryText.text = summary ?? "";
        _runsText.text = runRows ?? "";

        if (isLoading)
            _statusText.text = "Loading runs...";
        else
            _statusText.text = string.IsNullOrEmpty(status) ? "" : status;

        VrUiFactory.SetButtonHighlighted(_allButton, string.IsNullOrEmpty(activeFilter) || activeFilter == "all");
        VrUiFactory.SetButtonHighlighted(_auditoriumButton, activeFilter == GameFlowConfig.AuditoriumScene);
        VrUiFactory.SetButtonHighlighted(_classroomButton, activeFilter == GameFlowConfig.ClassroomScene);
        VrUiFactory.SetButtonHighlighted(_conferenceButton, activeFilter == GameFlowConfig.ConferenceRoomScene);
    }

    private void BuildUi()
    {
        UtilityPanelLayoutConfig.PanelPose pose = UtilityPanelLayoutConfig.Resolve().statisticsPanel;
        Canvas canvas = VrUiFactory.CreateUtilitySceneCanvas("VrStatisticsCanvas", pose.size, pose.distance, pose.verticalOffset, pose.horizontalOffset, pose.scale);
        RectTransform panel = VrUiFactory.CreatePanel(canvas.transform, "Panel", new Color(0.03f, 0.10f, 0.14f, 0.88f));
        StylePanel(panel);
        RectTransform headerBand = VrUiFactory.CreatePanel(panel, "HeaderBand", new Color(0.32f, 0.80f, 0.95f, 0.24f));
        headerBand.anchorMin = new Vector2(0f, 0.88f);
        headerBand.anchorMax = new Vector2(1f, 1f);
        headerBand.offsetMin = Vector2.zero;
        headerBand.offsetMax = Vector2.zero;
        headerBand.SetAsFirstSibling();
        RectTransform content = VrUiFactory.CreateVerticalLayout(panel, "Content", new RectOffset(24, 24, 24, 24), 8f);

        Text title = VrUiFactory.CreateText(content, "Title", "Statistics", 42, TextAnchor.MiddleCenter, new Color(0.90f, 0.99f, 1f, 1f), FontStyle.Bold, 58f);
        AddNeonTextOutline(title, true);

        RectTransform filterRow = VrUiFactory.CreateRow(content, "FilterRow", 62f, 10f);
        _allButton = VrUiFactory.CreateButton(filterRow, "AllButton", "All", OnAllPressed, 130f, 56f);
        _auditoriumButton = VrUiFactory.CreateButton(filterRow, "AudButton", "Auditorium", OnAuditoriumPressed, 200f, 56f);
        _classroomButton = VrUiFactory.CreateButton(filterRow, "ClassButton", "Classroom", OnClassroomPressed, 190f, 56f);
        _conferenceButton = VrUiFactory.CreateButton(filterRow, "ConfButton", "Conference", OnConferencePressed, 200f, 56f);
        Button refreshButton = VrUiFactory.CreateButton(filterRow, "RefreshButton", "Refresh", OnRefreshPressed, 150f, 56f);

        _summaryText = VrUiFactory.CreateText(content, "Summary", "", 23, TextAnchor.UpperLeft, new Color(0.87f, 0.95f, 1f, 1f), FontStyle.Bold, 52f);
        _statusText = VrUiFactory.CreateText(content, "Status", "", 20, TextAnchor.UpperLeft, new Color(1f, 0.86f, 0.62f, 1f), FontStyle.Normal, 34f);
        _runsText = VrUiFactory.CreateText(content, "Runs", "", 20, TextAnchor.UpperLeft, new Color(0.94f, 0.97f, 1f, 1f), FontStyle.Normal, 420f);
        AddNeonTextOutline(_summaryText, false);
        AddNeonTextOutline(_statusText, false);
        AddNeonTextOutline(_runsText, false);

        RectTransform bottomRow = VrUiFactory.CreateRow(content, "BottomRow", 64f, 10f);
        Button backButton = VrUiFactory.CreateButton(bottomRow, "BackButton", "Back", OnBackPressed, 180f, 58f);

        StyleNeonButton(_allButton);
        StyleNeonButton(_auditoriumButton);
        StyleNeonButton(_classroomButton);
        StyleNeonButton(_conferenceButton);
        StyleNeonButton(refreshButton);
        StyleNeonButton(backButton);

        VrUiFactory.EnsureSceneGazeController();
        VrGazeButtonAutoWire.ApplyToScene();
    }

    private static void StylePanel(RectTransform panel)
    {
        if (panel == null)
            return;

        Image panelImage = panel.GetComponent<Image>();
        if (panelImage != null)
            panelImage.color = new Color(0.03f, 0.10f, 0.14f, 0.88f);

        Outline panelOutline = panel.GetComponent<Outline>();
        if (panelOutline == null)
            panelOutline = panel.gameObject.AddComponent<Outline>();
        panelOutline.effectColor = new Color(0.52f, 0.95f, 1f, 0.70f);
        panelOutline.effectDistance = new Vector2(2f, -2f);
        panelOutline.useGraphicAlpha = true;
    }

    private static void AddNeonTextOutline(Text text, bool strong)
    {
        if (text == null)
            return;

        Outline outline = text.GetComponent<Outline>();
        if (outline == null)
            outline = text.gameObject.AddComponent<Outline>();
        outline.effectColor = strong
            ? new Color(0.45f, 0.95f, 1f, 0.58f)
            : new Color(0.30f, 0.80f, 1f, 0.42f);
        outline.effectDistance = strong ? new Vector2(1.3f, -1.3f) : new Vector2(1f, -1f);
        outline.useGraphicAlpha = true;
    }

    private static void StyleNeonButton(Button button)
    {
        if (button == null)
            return;

        Image img = button.GetComponent<Image>();
        if (img != null)
            img.color = new Color(0.06f, 0.23f, 0.33f, 0.96f);

        Outline outline = button.GetComponent<Outline>();
        if (outline == null)
            outline = button.gameObject.AddComponent<Outline>();
        outline.effectColor = new Color(0.52f, 0.95f, 1f, 0.75f);
        outline.effectDistance = new Vector2(2f, -2f);
        outline.useGraphicAlpha = true;

        Text label = button.GetComponentInChildren<Text>(true);
        if (label != null)
        {
            label.fontStyle = FontStyle.Bold;
            label.fontSize = 21;
            label.color = new Color(0.90f, 0.99f, 1f, 1f);
            AddNeonTextOutline(label, false);
        }
    }

    private void OnAllPressed()
    {
        if (!TryResolveController()) return;
        _controller.SetFilterAndRefresh("all");
    }

    private void OnAuditoriumPressed()
    {
        if (!TryResolveController()) return;
        _controller.SetFilterAndRefresh(GameFlowConfig.AuditoriumScene);
    }

    private void OnClassroomPressed()
    {
        if (!TryResolveController()) return;
        _controller.SetFilterAndRefresh(GameFlowConfig.ClassroomScene);
    }

    private void OnConferencePressed()
    {
        if (!TryResolveController()) return;
        _controller.SetFilterAndRefresh(GameFlowConfig.ConferenceRoomScene);
    }

    private void OnRefreshPressed()
    {
        if (!TryResolveController()) return;
        _controller.RefreshNow();
    }

    private void OnBackPressed()
    {
        if (!TryResolveController()) return;
        _controller.GoBackToMenu();
    }
}
