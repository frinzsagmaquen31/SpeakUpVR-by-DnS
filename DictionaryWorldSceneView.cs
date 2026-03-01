using System;
using System.Text;
using TMPro;
using UnityEngine;

[DisallowMultipleComponent]
public class DictionaryWorldSceneView : MonoBehaviour
{
    private const int ListLinesPerPage = 8;
    private const int DetailsLinesPerPage = 8;

    [Header("Optional scene-authored references")]
    [SerializeField] private UtilityPanelAnchor3D anchor;
    [SerializeField] private UtilityWorldMaterialSet materialSet;
    [SerializeField] private MeshRenderer panelRenderer;
    [SerializeField] private TextMeshPro selectedWordText;
    [SerializeField] private TextMeshPro statusText;
    [SerializeField] private TextMeshPro listText;
    [SerializeField] private TextMeshPro detailsText;
    [SerializeField] private TextMeshPro pageText;
    [SerializeField] private VrWorldButton difficultButton;
    [SerializeField] private VrWorldButton reloadDifficultyButton;
    [SerializeField] private VrWorldButton reloadDictionaryButton;
    [SerializeField] private VrWorldButton prevWordButton;
    [SerializeField] private VrWorldButton nextWordButton;
    [SerializeField] private VrWorldButton playButton;
    [SerializeField] private VrWorldButton stopButton;
    [SerializeField] private VrWorldButton bookmarkButton;
    [SerializeField] private VrWorldButton backButton;
    [SerializeField] private VrWorldButton pagePrevButton;
    [SerializeField] private VrWorldButton pageNextButton;
    [SerializeField] private bool buildFallbackLayoutIfMissing = true;

    private PronunciationGuideController _controller;
    private bool _initialized;
    private string[] _listLines = Array.Empty<string>();
    private string[] _detailsLines = Array.Empty<string>();
    private int _pageIndex;
    private int _pageCount = 1;

    public static DictionaryWorldSceneView EnsureInScene()
    {
        DictionaryWorldSceneView view = FindObjectOfType<DictionaryWorldSceneView>(true);
        if (view == null)
        {
            GameObject root = new GameObject("DictionaryWorldRoot");
            view = root.AddComponent<DictionaryWorldSceneView>();
        }

        view.EnsureInitialized();
        return view;
    }

    public void Bind(PronunciationGuideController controller)
    {
        _controller = controller;
        EnsureInitialized();
        WireButtons();
    }

    public void SetState(bool difficultOnly, bool isLoading, string status, string list, string details, string selectedWord, bool selectedBookmarked)
    {
        EnsureInitialized();

        if (selectedWordText != null)
            selectedWordText.text = "Selected: " + (string.IsNullOrEmpty(selectedWord) ? "-" : selectedWord);
        if (statusText != null)
            statusText.text = isLoading ? "Loading..." : (status ?? string.Empty);

        _listLines = SplitLines(list);
        _detailsLines = SplitLines(details);

        int listPages = Mathf.Max(1, Mathf.CeilToInt(_listLines.Length / (float)ListLinesPerPage));
        int detailPages = Mathf.Max(1, Mathf.CeilToInt(_detailsLines.Length / (float)DetailsLinesPerPage));
        _pageCount = Mathf.Max(listPages, detailPages);
        _pageIndex = Mathf.Clamp(_pageIndex, 0, _pageCount - 1);

        difficultButton?.SetLabel(difficultOnly ? "[Difficult]" : "Difficult");
        bookmarkButton?.SetLabel(selectedBookmarked ? "Unbookmark" : "Bookmark");
        RefreshPages();
    }

    private void EnsureInitialized()
    {
        if (_initialized)
            return;

        if (anchor == null)
            anchor = GetComponent<UtilityPanelAnchor3D>() ?? gameObject.AddComponent<UtilityPanelAnchor3D>();
        materialSet ??= UtilityWorldMaterialSet.Resolve();

        if (MissingCoreReferences() && buildFallbackLayoutIfMissing)
            BuildFallbackLayout();

        ApplyMaterials();
        WireButtons();
        _initialized = true;
    }

    private bool MissingCoreReferences()
    {
        return panelRenderer == null ||
               selectedWordText == null ||
               statusText == null ||
               listText == null ||
               detailsText == null ||
               pageText == null ||
               difficultButton == null ||
               reloadDifficultyButton == null ||
               reloadDictionaryButton == null ||
               prevWordButton == null ||
               nextWordButton == null ||
               playButton == null ||
               stopButton == null ||
               bookmarkButton == null ||
               backButton == null ||
               pagePrevButton == null ||
               pageNextButton == null;
    }

    private void BuildFallbackLayout()
    {
        ClearChildren();

        GameObject panel = GameObject.CreatePrimitive(PrimitiveType.Cube);
        panel.name = "DictionaryPanel";
        panel.transform.SetParent(transform, false);
        panel.transform.localPosition = Vector3.zero;
        panel.transform.localScale = new Vector3(1.45f, 0.95f, 0.02f);
        panelRenderer = panel.GetComponent<MeshRenderer>();
        Collider panelCollider = panel.GetComponent<Collider>();
        if (panelCollider != null)
            panelCollider.enabled = false;

        CreateText("Title", "Pronunciation Guide", new Vector3(0f, 0.43f, -0.02f), 4.0f, TextAlignmentOptions.Center, out _, new Vector2(8f, 1f), materialSet.TextColor, 0.085f);
        CreateText("SelectedWord", "Selected: -", new Vector3(-0.55f, 0.34f, -0.02f), 2.1f, TextAlignmentOptions.Left, out selectedWordText, new Vector2(6f, 0.9f), materialSet.TextColor, 0.08f);
        CreateText("Status", "", new Vector3(0.15f, 0.34f, -0.02f), 1.95f, TextAlignmentOptions.Left, out statusText, new Vector2(8f, 0.9f), materialSet.StatusTextColor, 0.08f);

        CreateText("ListLabel", "List", new Vector3(-0.45f, 0.22f, -0.02f), 2.2f, TextAlignmentOptions.Left, out _, new Vector2(2f, 0.8f), materialSet.TextColor, 0.08f);
        CreateText("DetailsLabel", "Details", new Vector3(0.30f, 0.22f, -0.02f), 2.2f, TextAlignmentOptions.Left, out _, new Vector2(2f, 0.8f), materialSet.TextColor, 0.08f);
        CreateText("ListText", "-", new Vector3(-0.45f, -0.02f, -0.02f), 1.85f, TextAlignmentOptions.TopLeft, out listText, new Vector2(5.6f, 6.4f), materialSet.TextColor, 0.08f);
        CreateText("DetailsText", "-", new Vector3(0.30f, -0.02f, -0.02f), 1.85f, TextAlignmentOptions.TopLeft, out detailsText, new Vector2(5.6f, 6.4f), materialSet.TextColor, 0.08f);
        CreateText("PageText", "Page 1/1", new Vector3(0f, -0.38f, -0.02f), 1.7f, TextAlignmentOptions.Center, out pageText, new Vector2(4.5f, 0.8f), materialSet.TextColor, 0.08f);

        difficultButton = CreateButton("DifficultButton", "Difficult", new Vector3(-0.58f, 0.25f, 0f), new Vector3(0.20f, 0.07f, 0.02f), OnDifficultPressed);
        reloadDifficultyButton = CreateButton("ReloadDiffButton", "Reload Diff", new Vector3(-0.34f, 0.25f, 0f), new Vector3(0.20f, 0.07f, 0.02f), OnReloadDifficultyPressed);
        reloadDictionaryButton = CreateButton("ReloadDictButton", "Reload Dict", new Vector3(-0.10f, 0.25f, 0f), new Vector3(0.20f, 0.07f, 0.02f), OnReloadDictionaryPressed);

        prevWordButton = CreateButton("PrevWordButton", "Prev", new Vector3(0.18f, 0.25f, 0f), new Vector3(0.14f, 0.07f, 0.02f), OnPrevWordPressed);
        nextWordButton = CreateButton("NextWordButton", "Next", new Vector3(0.35f, 0.25f, 0f), new Vector3(0.14f, 0.07f, 0.02f), OnNextWordPressed);
        playButton = CreateButton("PlayButton", "Play", new Vector3(0.52f, 0.25f, 0f), new Vector3(0.14f, 0.07f, 0.02f), OnPlayPressed);
        stopButton = CreateButton("StopButton", "Stop", new Vector3(0.69f, 0.25f, 0f), new Vector3(0.14f, 0.07f, 0.02f), OnStopPressed);

        bookmarkButton = CreateButton("BookmarkButton", "Bookmark", new Vector3(-0.52f, -0.42f, 0f), new Vector3(0.20f, 0.07f, 0.02f), OnBookmarkPressed);
        backButton = CreateButton("BackButton", "Back", new Vector3(-0.29f, -0.42f, 0f), new Vector3(0.16f, 0.07f, 0.02f), OnBackPressed);
        pagePrevButton = CreateButton("PagePrevButton", "Page -", new Vector3(0.38f, -0.42f, 0f), new Vector3(0.18f, 0.07f, 0.02f), OnPrevPage);
        pageNextButton = CreateButton("PageNextButton", "Page +", new Vector3(0.61f, -0.42f, 0f), new Vector3(0.18f, 0.07f, 0.02f), OnNextPage);
    }

    private void ApplyMaterials()
    {
        materialSet ??= UtilityWorldMaterialSet.Resolve();
        if (panelRenderer != null)
            panelRenderer.sharedMaterial = materialSet.GetPanelMaterial();
    }

    private void WireButtons()
    {
        difficultButton?.SetOnClick(OnDifficultPressed);
        reloadDifficultyButton?.SetOnClick(OnReloadDifficultyPressed);
        reloadDictionaryButton?.SetOnClick(OnReloadDictionaryPressed);
        prevWordButton?.SetOnClick(OnPrevWordPressed);
        nextWordButton?.SetOnClick(OnNextWordPressed);
        playButton?.SetOnClick(OnPlayPressed);
        stopButton?.SetOnClick(OnStopPressed);
        bookmarkButton?.SetOnClick(OnBookmarkPressed);
        backButton?.SetOnClick(OnBackPressed);
        pagePrevButton?.SetOnClick(OnPrevPage);
        pageNextButton?.SetOnClick(OnNextPage);
    }

    private void OnDifficultPressed() => _controller?.ToggleDifficultOnly();
    private void OnReloadDifficultyPressed() => _controller?.ReloadDifficultyFromCloud();
    private void OnReloadDictionaryPressed() => _controller?.ReloadBookmarksFromCloud();
    private void OnPrevWordPressed() => _controller?.SelectPreviousWord();
    private void OnNextWordPressed() => _controller?.SelectNextWord();
    private void OnPlayPressed() => _controller?.PlaySelectedWord();
    private void OnStopPressed() => _controller?.StopPlayback();
    private void OnBookmarkPressed() => _controller?.ToggleBookmarkSelectedWord();
    private void OnBackPressed() => _controller?.GoBackToMenu();

    private void OnPrevPage()
    {
        _pageIndex = Mathf.Max(0, _pageIndex - 1);
        RefreshPages();
    }

    private void OnNextPage()
    {
        _pageIndex = Mathf.Min(_pageCount - 1, _pageIndex + 1);
        RefreshPages();
    }

    private void RefreshPages()
    {
        if (listText != null)
            listText.text = BuildPagedText(_listLines, ListLinesPerPage);
        if (detailsText != null)
            detailsText.text = BuildPagedText(_detailsLines, DetailsLinesPerPage);
        if (pageText != null)
            pageText.text = "Page " + (_pageIndex + 1) + "/" + _pageCount;
    }

    private string BuildPagedText(string[] source, int linesPerPage)
    {
        if (source == null || source.Length == 0)
            return "-";

        int start = _pageIndex * linesPerPage;
        int end = Mathf.Min(source.Length, start + linesPerPage);
        if (start >= source.Length)
            return "-";

        StringBuilder sb = new StringBuilder(512);
        for (int i = start; i < end; i++)
            sb.AppendLine(source[i]);
        return sb.ToString();
    }

    private static string[] SplitLines(string value)
    {
        if (string.IsNullOrEmpty(value))
            return Array.Empty<string>();

        string[] raw = value.Replace("\r\n", "\n").Split('\n');
        int count = 0;
        for (int i = 0; i < raw.Length; i++)
        {
            if (!string.IsNullOrWhiteSpace(raw[i]))
                count++;
        }

        if (count == 0)
            return Array.Empty<string>();

        string[] lines = new string[count];
        int index = 0;
        for (int i = 0; i < raw.Length; i++)
        {
            if (string.IsNullOrWhiteSpace(raw[i]))
                continue;
            lines[index++] = raw[i];
        }
        return lines;
    }

    private VrWorldButton CreateButton(string name, string label, Vector3 localPosition, Vector3 localScale, Action onClick)
    {
        GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cube);
        go.name = name;
        go.transform.SetParent(transform, false);
        go.transform.localPosition = localPosition;
        go.transform.localScale = localScale;
        go.layer = 0;

        VrWorldButton button = go.AddComponent<VrWorldButton>();
        button.SetLabel(label);
        button.SetOnClick(() => onClick?.Invoke());
        button.SetEnabled(true);
        return button;
    }

    private void CreateText(string name, string text, Vector3 localPos, float fontSize, TextAlignmentOptions align, out TextMeshPro textMesh, Vector2 rectSize, Color color, float scale)
    {
        GameObject go = new GameObject(name, typeof(TextMeshPro));
        go.transform.SetParent(transform, false);
        go.transform.localPosition = localPos;
        go.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
        go.transform.localScale = Vector3.one * scale;

        textMesh = go.GetComponent<TextMeshPro>();
        textMesh.text = text ?? string.Empty;
        textMesh.fontSize = fontSize;
        textMesh.alignment = align;
        textMesh.color = color;
        textMesh.enableWordWrapping = true;
        textMesh.overflowMode = TextOverflowModes.Overflow;
        textMesh.rectTransform.sizeDelta = rectSize;
    }

    private void ClearChildren()
    {
        for (int i = transform.childCount - 1; i >= 0; i--)
        {
            Transform child = transform.GetChild(i);
            if (child == null)
                continue;

            if (Application.isPlaying)
                Destroy(child.gameObject);
            else
                DestroyImmediate(child.gameObject);
        }
    }
}

