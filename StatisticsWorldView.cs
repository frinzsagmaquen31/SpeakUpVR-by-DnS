using System;
using System.Text;
using TMPro;
using UnityEngine;

public class StatisticsWorldView : MonoBehaviour
{
    private const int LinesPerPage = 10;

    private StatisticsController _controller;
    private bool _built;
    private string[] _rowLines = Array.Empty<string>();
    private int _pageIndex;
    private int _pageCount = 1;

    private TextMeshPro _summaryText;
    private TextMeshPro _statusText;
    private TextMeshPro _rowsText;
    private TextMeshPro _pageText;

    private VrWorldButton _allButton;
    private VrWorldButton _auditoriumButton;
    private VrWorldButton _classroomButton;
    private VrWorldButton _conferenceButton;

    public static StatisticsWorldView EnsureInScene()
    {
        StatisticsWorldView existing = FindObjectOfType<StatisticsWorldView>();
        if (existing != null)
        {
            existing.EnsureBuilt();
            return existing;
        }

        Camera cameraRef = Camera.main;
        if (cameraRef == null)
            cameraRef = FindObjectOfType<Camera>();

        GameObject root = new GameObject("StatisticsWorldRoot");
        if (cameraRef != null)
            root.transform.SetParent(cameraRef.transform, false);

        root.transform.localPosition = new Vector3(0f, -0.30f, 1.35f);
        root.transform.localRotation = Quaternion.identity;
        root.transform.localScale = Vector3.one;

        StatisticsWorldView created = root.AddComponent<StatisticsWorldView>();
        created.EnsureBuilt();
        return created;
    }

    public void Bind(StatisticsController controller)
    {
        _controller = controller;
        EnsureBuilt();
    }

    public void SetState(string activeFilter, bool isLoading, string status, string summary, string rows)
    {
        EnsureBuilt();

        if (_summaryText != null)
            _summaryText.text = summary ?? string.Empty;
        if (_statusText != null)
            _statusText.text = isLoading ? "Loading..." : (status ?? string.Empty);

        _rowLines = SplitLines(rows);
        _pageCount = Mathf.Max(1, Mathf.CeilToInt(_rowLines.Length / (float)LinesPerPage));
        _pageIndex = Mathf.Clamp(_pageIndex, 0, _pageCount - 1);
        RefreshRowsPage();

        UpdateFilterLabels(activeFilter);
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
        panel.name = "StatisticsPanel";
        panel.transform.SetParent(transform, false);
        panel.transform.localPosition = Vector3.zero;
        panel.transform.localScale = new Vector3(1.40f, 0.95f, 0.02f);
        panel.layer = LayerMask.NameToLayer("Ignore Raycast");
        panel.GetComponent<MeshRenderer>().material.color = new Color(0.08f, 0.12f, 0.18f, 1f);
        Collider panelCollider = panel.GetComponent<Collider>();
        if (panelCollider != null)
            panelCollider.enabled = false;

        CreateText("Title", "Statistics", new Vector3(0f, 0.43f, 0f), 3.2f, TextAlignmentOptions.Center, out _);
        CreateText("Summary", "-", new Vector3(0f, 0.34f, 0f), 1.55f, TextAlignmentOptions.Left, out _summaryText, new Vector2(12f, 1.2f));
        CreateText("Status", "", new Vector3(0f, 0.27f, 0f), 1.35f, TextAlignmentOptions.Left, out _statusText, new Vector2(12f, 0.9f), new Color(1f, 0.84f, 0.55f, 1f));
        CreateText("Rows", "No runs yet.", new Vector3(0f, -0.02f, 0f), 1.45f, TextAlignmentOptions.TopLeft, out _rowsText, new Vector2(12f, 6.8f));
        CreateText("PageText", "Page 1/1", new Vector3(0f, -0.37f, 0f), 1.25f, TextAlignmentOptions.Center, out _pageText, new Vector2(4f, 0.8f));

        _allButton = CreateButton("AllButton", "All", new Vector3(-0.56f, 0.20f, 0f), new Vector3(0.16f, 0.07f, 0.02f), () => _controller?.SetFilterAndRefresh("all"));
        _auditoriumButton = CreateButton("AudButton", "Auditorium", new Vector3(-0.34f, 0.20f, 0f), new Vector3(0.24f, 0.07f, 0.02f), () => _controller?.SetFilterAndRefresh(GameFlowConfig.AuditoriumScene));
        _classroomButton = CreateButton("ClassButton", "Classroom", new Vector3(-0.05f, 0.20f, 0f), new Vector3(0.22f, 0.07f, 0.02f), () => _controller?.SetFilterAndRefresh(GameFlowConfig.ClassroomScene));
        _conferenceButton = CreateButton("ConfButton", "Conference", new Vector3(0.23f, 0.20f, 0f), new Vector3(0.24f, 0.07f, 0.02f), () => _controller?.SetFilterAndRefresh(GameFlowConfig.ConferenceRoomScene));

        CreateButton("RefreshButton", "Refresh", new Vector3(0.52f, 0.20f, 0f), new Vector3(0.18f, 0.07f, 0.02f), () => _controller?.RefreshNow());
        CreateButton("BackButton", "Back", new Vector3(-0.54f, -0.42f, 0f), new Vector3(0.20f, 0.07f, 0.02f), () => _controller?.GoBackToMenu());
        CreateButton("PagePrevButton", "Page -", new Vector3(0.25f, -0.42f, 0f), new Vector3(0.18f, 0.07f, 0.02f), OnPrevPage);
        CreateButton("PageNextButton", "Page +", new Vector3(0.49f, -0.42f, 0f), new Vector3(0.18f, 0.07f, 0.02f), OnNextPage);
    }

    private void UpdateFilterLabels(string activeFilter)
    {
        string filter = string.IsNullOrWhiteSpace(activeFilter) ? "all" : activeFilter;

        _allButton?.SetLabel(filter == "all" ? "[All]" : "All");
        _auditoriumButton?.SetLabel(filter == GameFlowConfig.AuditoriumScene ? "[Auditorium]" : "Auditorium");
        _classroomButton?.SetLabel(filter == GameFlowConfig.ClassroomScene ? "[Classroom]" : "Classroom");
        _conferenceButton?.SetLabel(filter == GameFlowConfig.ConferenceRoomScene ? "[Conference]" : "Conference");
    }

    private void OnPrevPage()
    {
        _pageIndex = Mathf.Max(0, _pageIndex - 1);
        RefreshRowsPage();
    }

    private void OnNextPage()
    {
        _pageIndex = Mathf.Min(_pageCount - 1, _pageIndex + 1);
        RefreshRowsPage();
    }

    private void RefreshRowsPage()
    {
        if (_rowsText == null)
            return;

        if (_rowLines.Length == 0)
        {
            _rowsText.text = "No runs yet.";
            if (_pageText != null)
                _pageText.text = "Page 1/1";
            return;
        }

        int start = _pageIndex * LinesPerPage;
        int end = Mathf.Min(_rowLines.Length, start + LinesPerPage);
        StringBuilder sb = new StringBuilder(1024);
        for (int i = start; i < end; i++)
        {
            sb.AppendLine(_rowLines[i]);
        }

        _rowsText.text = sb.ToString();
        if (_pageText != null)
            _pageText.text = "Page " + (_pageIndex + 1) + "/" + _pageCount;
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
