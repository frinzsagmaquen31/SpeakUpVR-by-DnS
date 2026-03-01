using UnityEngine;
using UnityEngine.UI;

public class VrDictionaryPanelPresenter : MonoBehaviour
{
    private static VrDictionaryPanelPresenter _instance;

    private PronunciationGuideController _controller;
    private InputField _searchInput;
    private Button _difficultToggleButton;
    private Button _bookmarkButton;
    private Text _statusText;
    private Text _listText;
    private Text _detailsText;
    private Text _selectedWordText;
    private bool _suppressSearchEvent;

    public static VrDictionaryPanelPresenter EnsureInScene()
    {
        VrDictionaryPanelPresenter existing = FindObjectOfType<VrDictionaryPanelPresenter>();
        if (existing != null)
            return existing;

        GameObject go = new GameObject("VrDictionaryPanelPresenter");
        return go.AddComponent<VrDictionaryPanelPresenter>();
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

    public void Bind(PronunciationGuideController controller)
    {
        _controller = controller;
    }

    private bool TryResolveController()
    {
        if (_controller != null)
            return true;

        _controller = FindObjectOfType<PronunciationGuideController>();
        return _controller != null;
    }

    public void SetState(string searchQuery, bool difficultOnly, bool isLoading, string status, string listText, string detailsText, string selectedWord, bool selectedBookmarked)
    {
        if (_searchInput != null && !_searchInput.isFocused)
        {
            _suppressSearchEvent = true;
            _searchInput.text = searchQuery ?? "";
            _suppressSearchEvent = false;
        }

        VrUiFactory.SetButtonLabel(_difficultToggleButton, difficultOnly ? "Difficult: ON" : "Difficult: OFF");
        VrUiFactory.SetButtonLabel(_bookmarkButton, selectedBookmarked ? "Unbookmark" : "Bookmark");

        if (isLoading)
            _statusText.text = "Loading personal difficulty history...";
        else
            _statusText.text = FormatStatus(status);

        _listText.text = listText ?? "";
        _detailsText.text = detailsText ?? "";
        _selectedWordText.text = "Selected: " + (string.IsNullOrEmpty(selectedWord) ? "-" : selectedWord);
    }

    private void BuildUi()
    {
        UtilityPanelLayoutConfig.PanelPose pose = UtilityPanelLayoutConfig.Resolve().dictionaryPanel;
        Canvas canvas = VrUiFactory.CreateUtilitySceneCanvas("VrDictionaryCanvas", pose.size, pose.distance, pose.verticalOffset, pose.horizontalOffset, pose.scale);
        RectTransform panel = VrUiFactory.CreatePanel(canvas.transform, "Panel", new Color(0.03f, 0.10f, 0.14f, 0.88f));
        StylePanel(panel);
        RectTransform headerBand = VrUiFactory.CreatePanel(panel, "HeaderBand", new Color(0.32f, 0.80f, 0.95f, 0.24f));
        headerBand.anchorMin = new Vector2(0f, 0.88f);
        headerBand.anchorMax = new Vector2(1f, 1f);
        headerBand.offsetMin = Vector2.zero;
        headerBand.offsetMax = Vector2.zero;
        headerBand.SetAsFirstSibling();
        RectTransform content = VrUiFactory.CreateVerticalLayout(panel, "Content", new RectOffset(24, 24, 24, 24), 10f);

        Text title = VrUiFactory.CreateText(content, "Title", "Pronunciation Guide", 39, TextAnchor.MiddleCenter, new Color(0.90f, 0.99f, 1f, 1f), FontStyle.Bold, 52f);
        AddNeonTextOutline(title, true);

        RectTransform searchRow = VrUiFactory.CreateRow(content, "SearchRow", 56f, 8f);
        VrUiFactory.CreateText(searchRow, "SearchLabel", "Search", 24, TextAnchor.MiddleLeft, Color.white, FontStyle.Bold, 54f).GetComponent<LayoutElement>().minWidth = 110f;
        _searchInput = VrUiFactory.CreateInputField(searchRow, "SearchInput", "type a word", 54f);
        _searchInput.onValueChanged.AddListener(value =>
        {
            if (_suppressSearchEvent) return;
            OnSearchChanged(value);
        });

        RectTransform controlsRow = VrUiFactory.CreateRow(content, "ControlsRow", 56f, 8f);
        _difficultToggleButton = VrUiFactory.CreateButton(controlsRow, "DifficultToggle", "Difficult: OFF", OnDifficultTogglePressed, 220f, 54f);
        VrUiFactory.CreateButton(controlsRow, "ReloadButton", "Reload Cloud", OnReloadDifficultyPressed, 210f, 54f);
        VrUiFactory.CreateButton(controlsRow, "ReloadBookmarksButton", "Reload Dictionary", OnReloadBookmarksPressed, 210f, 54f);
        VrUiFactory.CreateButton(controlsRow, "PrevButton", "Prev", OnPrevPressed, 120f, 54f);
        VrUiFactory.CreateButton(controlsRow, "NextButton", "Next", OnNextPressed, 120f, 54f);

        _selectedWordText = VrUiFactory.CreateText(content, "SelectedWord", "Selected: -", 22, TextAnchor.MiddleLeft, new Color(0.88f, 0.95f, 1f, 1f), FontStyle.Bold, 36f);
        _statusText = VrUiFactory.CreateText(content, "Status", "", 19, TextAnchor.UpperLeft, new Color(1f, 0.86f, 0.62f, 1f), FontStyle.Normal, 32f);
        AddNeonTextOutline(_selectedWordText, false);
        AddNeonTextOutline(_statusText, false);

        RectTransform bodyRow = VrUiFactory.CreatePanel(content, "BodyRow", new Color(0f, 0f, 0f, 0f));
        LayoutElement bodyElement = bodyRow.gameObject.AddComponent<LayoutElement>();
        bodyElement.minHeight = 420f;
        bodyElement.preferredHeight = 420f;

        RectTransform listPanel = VrUiFactory.CreatePanel(bodyRow, "ListPanel", new Color(0.10f, 0.15f, 0.20f, 0.58f));
        ConfigureSplitPanel(listPanel, new Vector2(0f, 0f), new Vector2(0.37f, 1f), new Vector2(0f, 0f), new Vector2(-6f, 0f));
        _listText = CreateScrollableTextView(listPanel, "ListText", 18, Color.white);

        RectTransform detailsPanel = VrUiFactory.CreatePanel(bodyRow, "DetailsPanel", new Color(0.10f, 0.15f, 0.20f, 0.58f));
        ConfigureSplitPanel(detailsPanel, new Vector2(0.39f, 0f), new Vector2(1f, 1f), new Vector2(6f, 0f), new Vector2(0f, 0f));
        _detailsText = CreateScrollableTextView(detailsPanel, "DetailsText", 19, new Color(0.92f, 0.96f, 1f, 1f));
        AddNeonTextOutline(_listText, false);
        AddNeonTextOutline(_detailsText, false);

        RectTransform bottomRow = VrUiFactory.CreateRow(content, "BottomRow", 62f, 10f);
        VrUiFactory.CreateButton(bottomRow, "PlayButton", "Play Pronunciation", OnPlayPressed, 260f, 56f);
        VrUiFactory.CreateButton(bottomRow, "StopButton", "Stop Audio", OnStopPressed, 180f, 56f);
        _bookmarkButton = VrUiFactory.CreateButton(bottomRow, "BookmarkButton", "Bookmark", OnBookmarkPressed, 180f, 56f);
        Button backButton = VrUiFactory.CreateButton(bottomRow, "BackButton", "Back", OnBackPressed, 160f, 56f);

        StyleNeonButtons(panel);
        StyleNeonButton(backButton);

        VrUiFactory.EnsureSceneGazeController();
        VrGazeButtonAutoWire.ApplyToScene();
    }

    private static string FormatStatus(string status)
    {
        if (string.IsNullOrWhiteSpace(status))
            return "";

        string trimmed = status.Trim();
        if (trimmed.Length <= 140)
            return trimmed;

        return trimmed.Substring(0, 140) + "...";
    }

    private static void ConfigureSplitPanel(RectTransform panel, Vector2 anchorMin, Vector2 anchorMax, Vector2 offsetMin, Vector2 offsetMax)
    {
        if (panel == null) return;
        panel.anchorMin = anchorMin;
        panel.anchorMax = anchorMax;
        panel.offsetMin = offsetMin;
        panel.offsetMax = offsetMax;
    }

    private static Text CreateScrollableTextView(RectTransform parent, string name, int fontSize, Color color)
    {
        if (parent == null) return null;

        int layer = parent.gameObject.layer;

        GameObject viewportGo = new GameObject("Viewport", typeof(RectTransform), typeof(Image), typeof(Mask));
        viewportGo.layer = layer;
        viewportGo.transform.SetParent(parent, false);
        RectTransform viewportRect = viewportGo.GetComponent<RectTransform>();
        viewportRect.anchorMin = Vector2.zero;
        viewportRect.anchorMax = Vector2.one;
        viewportRect.pivot = new Vector2(0.5f, 0.5f);
        viewportRect.offsetMin = new Vector2(12f, 12f);
        viewportRect.offsetMax = new Vector2(-12f, -12f);

        Image viewportImage = viewportGo.GetComponent<Image>();
        viewportImage.color = new Color(1f, 1f, 1f, 0.03f);
        Mask viewportMask = viewportGo.GetComponent<Mask>();
        viewportMask.showMaskGraphic = false;

        GameObject textGo = new GameObject(name, typeof(RectTransform), typeof(Text), typeof(ContentSizeFitter));
        textGo.layer = layer;
        textGo.transform.SetParent(viewportGo.transform, false);
        RectTransform textRect = textGo.GetComponent<RectTransform>();
        textRect.anchorMin = new Vector2(0f, 1f);
        textRect.anchorMax = new Vector2(1f, 1f);
        textRect.pivot = new Vector2(0.5f, 1f);
        textRect.anchoredPosition = Vector2.zero;
        textRect.sizeDelta = new Vector2(0f, 600f);

        ContentSizeFitter textFitter = textGo.GetComponent<ContentSizeFitter>();
        textFitter.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;
        textFitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        Text text = textGo.GetComponent<Text>();
        text.font = VrUiFactory.GetDefaultFont();
        text.text = "";
        text.fontSize = fontSize;
        text.alignment = TextAnchor.UpperLeft;
        text.fontStyle = FontStyle.Normal;
        text.color = color;
        text.horizontalOverflow = HorizontalWrapMode.Wrap;
        text.verticalOverflow = VerticalWrapMode.Overflow;

        ScrollRect scrollRect = parent.GetComponent<ScrollRect>();
        if (scrollRect == null)
            scrollRect = parent.gameObject.AddComponent<ScrollRect>();

        scrollRect.viewport = viewportRect;
        scrollRect.content = textRect;
        scrollRect.horizontal = false;
        scrollRect.vertical = true;
        scrollRect.movementType = ScrollRect.MovementType.Clamped;
        scrollRect.scrollSensitivity = 40f;

        return text;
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

    private static void StyleNeonButtons(RectTransform root)
    {
        if (root == null)
            return;

        Button[] buttons = root.GetComponentsInChildren<Button>(true);
        for (int i = 0; i < buttons.Length; i++)
            StyleNeonButton(buttons[i]);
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

    private void OnSearchChanged(string value)
    {
        if (!TryResolveController()) return;
        _controller.SetSearchQuery(value);
    }

    private void OnDifficultTogglePressed()
    {
        if (!TryResolveController()) return;
        _controller.ToggleDifficultOnly();
    }

    private void OnReloadDifficultyPressed()
    {
        if (!TryResolveController()) return;
        _controller.ReloadDifficultyFromCloud();
    }

    private void OnReloadBookmarksPressed()
    {
        if (!TryResolveController()) return;
        _controller.ReloadBookmarksFromCloud();
    }

    private void OnPrevPressed()
    {
        if (!TryResolveController()) return;
        _controller.SelectPreviousWord();
    }

    private void OnNextPressed()
    {
        if (!TryResolveController()) return;
        _controller.SelectNextWord();
    }

    private void OnPlayPressed()
    {
        if (!TryResolveController()) return;
        _controller.PlaySelectedWord();
    }

    private void OnStopPressed()
    {
        if (!TryResolveController()) return;
        _controller.StopPlayback();
    }

    private void OnBookmarkPressed()
    {
        if (!TryResolveController()) return;
        _controller.ToggleBookmarkSelectedWord();
    }

    private void OnBackPressed()
    {
        if (!TryResolveController()) return;
        _controller.GoBackToMenu();
    }
}
