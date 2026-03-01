using System;
using System.Text;
using TMPro;
using UnityEngine;

public class DictionaryWorldView : MonoBehaviour
{
    private const int ListLinesPerPage = 8;
    private const int DetailsLinesPerPage = 8;

    private PronunciationGuideController _controller;
    private bool _built;

    private TextMeshPro _selectedWordText;
    private TextMeshPro _statusText;
    private TextMeshPro _listText;
    private TextMeshPro _detailsText;
    private TextMeshPro _pageText;

    private string[] _listLines = Array.Empty<string>();
    private string[] _detailsLines = Array.Empty<string>();
    private int _pageIndex;
    private int _pageCount = 1;

    private VrWorldButton _difficultButton;
    private VrWorldButton _bookmarkButton;

    public static DictionaryWorldView EnsureInScene()
    {
        DictionaryWorldView existing = FindObjectOfType<DictionaryWorldView>();
        if (existing != null)
        {
            existing.EnsureBuilt();
            return existing;
        }

        Camera cameraRef = Camera.main;
        if (cameraRef == null)
            cameraRef = FindObjectOfType<Camera>();

        GameObject root = new GameObject("DictionaryWorldRoot");
        if (cameraRef != null)
            root.transform.SetParent(cameraRef.transform, false);

        root.transform.localPosition = new Vector3(0f, -0.30f, 1.35f);
        root.transform.localRotation = Quaternion.identity;
        root.transform.localScale = Vector3.one;

        DictionaryWorldView created = root.AddComponent<DictionaryWorldView>();
        created.EnsureBuilt();
        return created;
    }

    public void Bind(PronunciationGuideController controller)
    {
        _controller = controller;
        EnsureBuilt();
    }

    public void SetState(string _searchQuery, bool difficultOnly, bool isLoading, string status, string list, string details, string selectedWord, bool selectedBookmarked)
    {
        EnsureBuilt();

        if (_selectedWordText != null)
            _selectedWordText.text = "Selected: " + (string.IsNullOrEmpty(selectedWord) ? "-" : selectedWord);
        if (_statusText != null)
            _statusText.text = isLoading ? "Loading..." : (status ?? string.Empty);

        _listLines = SplitLines(list);
        _detailsLines = SplitLines(details);

        int listPages = Mathf.Max(1, Mathf.CeilToInt(_listLines.Length / (float)ListLinesPerPage));
        int detailPages = Mathf.Max(1, Mathf.CeilToInt(_detailsLines.Length / (float)DetailsLinesPerPage));
        _pageCount = Mathf.Max(listPages, detailPages);
        _pageIndex = Mathf.Clamp(_pageIndex, 0, _pageCount - 1);

        _difficultButton?.SetLabel(difficultOnly ? "[Difficult]" : "Difficult");
        _bookmarkButton?.SetLabel(selectedBookmarked ? "Unbookmark" : "Bookmark");
        RefreshPages();
    }

    private void EnsureBuilt()
    {
        if (_built)
            return;

        BuildWorldUi();
        _built = true;
    }

    private void BuildWorldUi()
    {
        GameObject panel = GameObject.CreatePrimitive(PrimitiveType.Cube);
        panel.name = "DictionaryPanel";
        panel.transform.SetParent(transform, false);
        panel.transform.localPosition = Vector3.zero;
        panel.transform.localScale = new Vector3(1.45f, 0.95f, 0.02f);
        panel.layer = LayerMask.NameToLayer("Ignore Raycast");
        panel.GetComponent<MeshRenderer>().material.color = new Color(0.08f, 0.12f, 0.18f, 1f);
        Collider panelCollider = panel.GetComponent<Collider>();
        if (panelCollider != null)
            panelCollider.enabled = false;

        CreateText("Title", "Pronunciation Guide", new Vector3(0f, 0.43f, 0f), 3.0f, TextAlignmentOptions.Center, out _);
        CreateText("SelectedWord", "Selected: -", new Vector3(-0.55f, 0.34f, 0f), 1.6f, TextAlignmentOptions.Left, out _selectedWordText, new Vector2(6f, 0.9f));
        CreateText("Status", "", new Vector3(0.15f, 0.34f, 0f), 1.4f, TextAlignmentOptions.Left, out _statusText, new Vector2(8f, 0.9f), new Color(1f, 0.84f, 0.55f, 1f));

        CreateText("ListLabel", "List", new Vector3(-0.45f, 0.22f, 0f), 1.6f, TextAlignmentOptions.Left, out _);
        CreateText("DetailsLabel", "Details", new Vector3(0.30f, 0.22f, 0f), 1.6f, TextAlignmentOptions.Left, out _);
        CreateText("ListText", "-", new Vector3(-0.45f, -0.02f, 0f), 1.35f, TextAlignmentOptions.TopLeft, out _listText, new Vector2(5.6f, 6.4f));
        CreateText("DetailsText", "-", new Vector3(0.30f, -0.02f, 0f), 1.35f, TextAlignmentOptions.TopLeft, out _detailsText, new Vector2(5.6f, 6.4f));
        CreateText("PageText", "Page 1/1", new Vector3(0.0f, -0.38f, 0f), 1.2f, TextAlignmentOptions.Center, out _pageText, new Vector2(4.5f, 0.8f));

        _difficultButton = CreateButton("DifficultButton", "Difficult", new Vector3(-0.58f, 0.25f, 0f), new Vector3(0.20f, 0.07f, 0.02f), () => _controller?.ToggleDifficultOnly());
        CreateButton("ReloadDiffButton", "Reload Diff", new Vector3(-0.34f, 0.25f, 0f), new Vector3(0.20f, 0.07f, 0.02f), () => _controller?.ReloadDifficultyFromCloud());
        CreateButton("ReloadDictButton", "Reload Dict", new Vector3(-0.10f, 0.25f, 0f), new Vector3(0.20f, 0.07f, 0.02f), () => _controller?.ReloadBookmarksFromCloud());

        CreateButton("PrevWordButton", "Prev", new Vector3(0.18f, 0.25f, 0f), new Vector3(0.14f, 0.07f, 0.02f), () => _controller?.SelectPreviousWord());
        CreateButton("NextWordButton", "Next", new Vector3(0.35f, 0.25f, 0f), new Vector3(0.14f, 0.07f, 0.02f), () => _controller?.SelectNextWord());
        CreateButton("PlayButton", "Play", new Vector3(0.52f, 0.25f, 0f), new Vector3(0.14f, 0.07f, 0.02f), () => _controller?.PlaySelectedWord());
        CreateButton("StopButton", "Stop", new Vector3(0.69f, 0.25f, 0f), new Vector3(0.14f, 0.07f, 0.02f), () => _controller?.StopPlayback());

        _bookmarkButton = CreateButton("BookmarkButton", "Bookmark", new Vector3(-0.52f, -0.42f, 0f), new Vector3(0.20f, 0.07f, 0.02f), () => _controller?.ToggleBookmarkSelectedWord());
        CreateButton("BackButton", "Back", new Vector3(-0.29f, -0.42f, 0f), new Vector3(0.16f, 0.07f, 0.02f), () => _controller?.GoBackToMenu());
        CreateButton("PagePrevButton", "Page -", new Vector3(0.38f, -0.42f, 0f), new Vector3(0.18f, 0.07f, 0.02f), OnPrevPage);
        CreateButton("PageNextButton", "Page +", new Vector3(0.61f, -0.42f, 0f), new Vector3(0.18f, 0.07f, 0.02f), OnNextPage);
    }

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
        if (_listText != null)
            _listText.text = BuildPagedText(_listLines, ListLinesPerPage);
        if (_detailsText != null)
            _detailsText.text = BuildPagedText(_detailsLines, DetailsLinesPerPage);
        if (_pageText != null)
            _pageText.text = "Page " + (_pageIndex + 1) + "/" + _pageCount;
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

    private void CreateText(string name, string text, Vector3 localPos, float fontSize, TextAlignmentOptions align, out TextMeshPro textMesh, Vector2? rectSize = null, Color? color = null)
    {
        GameObject go = new GameObject(name, typeof(TextMeshPro));
        go.transform.SetParent(transform, false);
        go.transform.localPosition = new Vector3(localPos.x, localPos.y, -0.02f);
        go.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
        go.transform.localScale = Vector3.one * 0.06f;

        textMesh = go.GetComponent<TextMeshPro>();
        textMesh.text = text ?? string.Empty;
        textMesh.fontSize = fontSize;
        textMesh.alignment = align;
        textMesh.color = color ?? Color.white;
        textMesh.enableWordWrapping = true;
        textMesh.overflowMode = TextOverflowModes.Overflow;
        textMesh.rectTransform.sizeDelta = rectSize ?? new Vector2(8f, 1f);
    }
}
