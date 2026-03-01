using UnityEngine;
using UnityEngine.UI;

public class DictionarySceneView : MonoBehaviour
{
    [Header("Inputs/Texts")]
    [SerializeField] private InputField searchInput;
    [SerializeField] private Text selectedWordText;
    [SerializeField] private Text statusText;
    [SerializeField] private Text listText;
    [SerializeField] private Text detailsText;

    [Header("Buttons")]
    [SerializeField] private Button difficultButton;
    [SerializeField] private Button reloadDifficultyButton;
    [SerializeField] private Button reloadBookmarksButton;
    [SerializeField] private Button prevButton;
    [SerializeField] private Button nextButton;
    [SerializeField] private Button playButton;
    [SerializeField] private Button stopButton;
    [SerializeField] private Button bookmarkButton;
    [SerializeField] private Button backButton;

    private PronunciationGuideController _controller;
    private bool _isBuilt;
    private bool _suppressSearchChange;

    public static DictionarySceneView EnsureInScene()
    {
        DictionarySceneView existing = FindObjectOfType<DictionarySceneView>();
        if (existing == null)
        {
            Debug.LogWarning("[DictionarySceneView] Missing scene-authored DictionarySceneView component.");
            return null;
        }

        existing.EnsureBuilt();
        return existing;
    }

    public void Bind(PronunciationGuideController controller)
    {
        _controller = controller;
        EnsureBuilt();
    }

    public void SetState(string searchQuery, bool difficultOnly, bool isLoading, string status, string list, string details, string selectedWord, bool selectedBookmarked)
    {
        EnsureBuilt();

        if (searchInput != null && !searchInput.isFocused)
        {
            _suppressSearchChange = true;
            searchInput.text = searchQuery ?? string.Empty;
            _suppressSearchChange = false;
        }

        VrUiFactory.SetButtonLabel(difficultButton, difficultOnly ? "Difficult: ON" : "Difficult: OFF");
        VrUiFactory.SetButtonLabel(bookmarkButton, selectedBookmarked ? "Unbookmark" : "Bookmark");

        if (statusText != null)
            statusText.text = isLoading ? "Loading personal difficulty history..." : TrimStatus(status);
        if (listText != null)
            listText.text = list ?? string.Empty;
        if (detailsText != null)
            detailsText.text = details ?? string.Empty;
        if (selectedWordText != null)
            selectedWordText.text = "Selected: " + (string.IsNullOrEmpty(selectedWord) ? "-" : selectedWord);
    }

    private void EnsureBuilt()
    {
        if (_isBuilt)
            return;

        if (searchInput == null || selectedWordText == null || listText == null || detailsText == null)
            BuildDefaultUi();

        WireButtons();
        WireInput();
        VrGazeButtonAutoWire.ApplyToScene();
        _isBuilt = true;
    }

    private void BuildDefaultUi()
    {
        Canvas canvas = UtilitySceneCanvasHelper.FindOrCreateCanvas("DictionaryCanvas", new Vector2(1300f, 900f));
        ClearCanvasChildren(canvas.transform);
        RectTransform panel = VrUiFactory.CreatePanel(canvas.transform, "DictionaryPanelRoot", new Color(0.07f, 0.11f, 0.16f, 0.94f));
        panel.offsetMin = new Vector2(40f, 40f);
        panel.offsetMax = new Vector2(-40f, -40f);

        RectTransform content = VrUiFactory.CreateVerticalLayout(panel, "Content", new RectOffset(24, 24, 24, 24), 10f);
        VrUiFactory.CreateText(content, "Title", "Pronunciation Guide", 40, TextAnchor.MiddleCenter, Color.white, FontStyle.Bold, 52f);

        RectTransform searchRow = VrUiFactory.CreateRow(content, "SearchRow", 56f, 8f);
        Text searchLabel = VrUiFactory.CreateText(searchRow, "SearchLabel", "Search", 24, TextAnchor.MiddleLeft, Color.white, FontStyle.Bold, 54f);
        searchLabel.GetComponent<LayoutElement>().minWidth = 110f;
        searchInput = VrUiFactory.CreateInputField(searchRow, "SearchInput", "type a word", 54f);

        RectTransform controlsRow = VrUiFactory.CreateRow(content, "ControlsRow", 56f, 8f);
        difficultButton = VrUiFactory.CreateButton(controlsRow, "DifficultToggle", "Difficult: OFF", OnDifficultPressed, 220f, 54f);
        reloadDifficultyButton = VrUiFactory.CreateButton(controlsRow, "ReloadDifficultyButton", "Reload Difficulty", OnReloadDifficultyPressed, 220f, 54f);
        reloadBookmarksButton = VrUiFactory.CreateButton(controlsRow, "ReloadDictionaryButton", "Reload Dictionary", OnReloadDictionaryPressed, 220f, 54f);
        prevButton = VrUiFactory.CreateButton(controlsRow, "PrevButton", "Prev", OnPrevPressed, 120f, 54f);
        nextButton = VrUiFactory.CreateButton(controlsRow, "NextButton", "Next", OnNextPressed, 120f, 54f);

        selectedWordText = VrUiFactory.CreateText(content, "SelectedWord", "Selected: -", 23, TextAnchor.MiddleLeft, new Color(0.88f, 0.95f, 1f, 1f), FontStyle.Bold, 36f);
        statusText = VrUiFactory.CreateText(content, "StatusText", "", 19, TextAnchor.UpperLeft, new Color(1f, 0.84f, 0.56f, 1f), FontStyle.Normal, 34f);

        RectTransform listPanel = VrUiFactory.CreatePanel(content, "ListPanel", new Color(1f, 1f, 1f, 0.06f));
        LayoutElement listPanelElement = listPanel.gameObject.AddComponent<LayoutElement>();
        listPanelElement.minHeight = 180f;
        listText = VrUiFactory.CreateText(listPanel, "ListText", "", 18, TextAnchor.UpperLeft, Color.white, FontStyle.Normal, 180f);
        listText.rectTransform.offsetMin = new Vector2(10f, 10f);
        listText.rectTransform.offsetMax = new Vector2(-10f, -10f);
        listText.verticalOverflow = VerticalWrapMode.Truncate;
        listText.horizontalOverflow = HorizontalWrapMode.Wrap;

        RectTransform detailsPanel = VrUiFactory.CreatePanel(content, "DetailsPanel", new Color(1f, 1f, 1f, 0.06f));
        LayoutElement detailsElement = detailsPanel.gameObject.AddComponent<LayoutElement>();
        detailsElement.minHeight = 220f;
        detailsText = VrUiFactory.CreateText(detailsPanel, "DetailsText", "", 19, TextAnchor.UpperLeft, new Color(0.92f, 0.96f, 1f, 1f), FontStyle.Normal, 220f);
        detailsText.rectTransform.offsetMin = new Vector2(10f, 10f);
        detailsText.rectTransform.offsetMax = new Vector2(-10f, -10f);
        detailsText.verticalOverflow = VerticalWrapMode.Truncate;
        detailsText.horizontalOverflow = HorizontalWrapMode.Wrap;

        RectTransform bottomRow = VrUiFactory.CreateRow(content, "BottomRow", 62f, 10f);
        playButton = VrUiFactory.CreateButton(bottomRow, "PlayButton", "Play", OnPlayPressed, 150f, 56f);
        stopButton = VrUiFactory.CreateButton(bottomRow, "StopButton", "Stop", OnStopPressed, 150f, 56f);
        bookmarkButton = VrUiFactory.CreateButton(bottomRow, "BookmarkButton", "Bookmark", OnBookmarkPressed, 190f, 56f);
        backButton = VrUiFactory.CreateButton(bottomRow, "BackButton", "Back", OnBackPressed, 160f, 56f);
    }

    private void WireInput()
    {
        if (searchInput == null)
            return;

        searchInput.onValueChanged.RemoveListener(OnSearchChanged);
        searchInput.onValueChanged.AddListener(OnSearchChanged);
    }

    private void WireButtons()
    {
        WireButton(difficultButton, OnDifficultPressed);
        WireButton(reloadDifficultyButton, OnReloadDifficultyPressed);
        WireButton(reloadBookmarksButton, OnReloadDictionaryPressed);
        WireButton(prevButton, OnPrevPressed);
        WireButton(nextButton, OnNextPressed);
        WireButton(playButton, OnPlayPressed);
        WireButton(stopButton, OnStopPressed);
        WireButton(bookmarkButton, OnBookmarkPressed);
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

    private void OnSearchChanged(string value)
    {
        if (_suppressSearchChange)
            return;
        _controller?.SetSearchQuery(value);
    }

    private void OnDifficultPressed()
    {
        _controller?.ToggleDifficultOnly();
    }

    private void OnReloadDifficultyPressed()
    {
        _controller?.ReloadDifficultyFromCloud();
    }

    private void OnReloadDictionaryPressed()
    {
        _controller?.ReloadBookmarksFromCloud();
    }

    private void OnPrevPressed()
    {
        _controller?.SelectPreviousWord();
    }

    private void OnNextPressed()
    {
        _controller?.SelectNextWord();
    }

    private void OnPlayPressed()
    {
        _controller?.PlaySelectedWord();
    }

    private void OnStopPressed()
    {
        _controller?.StopPlayback();
    }

    private void OnBookmarkPressed()
    {
        _controller?.ToggleBookmarkSelectedWord();
    }

    private void OnBackPressed()
    {
        _controller?.GoBackToMenu();
    }

    private static string TrimStatus(string status)
    {
        if (string.IsNullOrWhiteSpace(status))
            return string.Empty;

        string trimmed = status.Trim();
        if (trimmed.Length <= 180)
            return trimmed;

        return trimmed.Substring(0, 180) + "...";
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
