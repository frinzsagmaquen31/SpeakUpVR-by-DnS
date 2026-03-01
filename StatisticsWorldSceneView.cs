using System;
using System.Text;
using TMPro;
using UnityEngine;

[DisallowMultipleComponent]
public class StatisticsWorldSceneView : MonoBehaviour
{
    private const int LinesPerPage = 10;

    [Header("Optional scene-authored references")]
    [SerializeField] private UtilityPanelAnchor3D anchor;
    [SerializeField] private UtilityWorldMaterialSet materialSet;
    [SerializeField] private MeshRenderer panelRenderer;
    [SerializeField] private TextMeshPro summaryText;
    [SerializeField] private TextMeshPro statusText;
    [SerializeField] private TextMeshPro rowsText;
    [SerializeField] private TextMeshPro pageText;
    [SerializeField] private VrWorldButton allButton;
    [SerializeField] private VrWorldButton auditoriumButton;
    [SerializeField] private VrWorldButton classroomButton;
    [SerializeField] private VrWorldButton conferenceButton;
    [SerializeField] private VrWorldButton refreshButton;
    [SerializeField] private VrWorldButton backButton;
    [SerializeField] private VrWorldButton pagePrevButton;
    [SerializeField] private VrWorldButton pageNextButton;
    [SerializeField] private bool buildFallbackLayoutIfMissing = true;

    private StatisticsController _controller;
    private string[] _rowLines = Array.Empty<string>();
    private int _pageIndex;
    private int _pageCount = 1;
    private bool _initialized;

    public static StatisticsWorldSceneView EnsureInScene()
    {
        StatisticsWorldSceneView view = FindObjectOfType<StatisticsWorldSceneView>(true);
        if (view == null)
        {
            GameObject root = new GameObject("StatisticsWorldRoot");
            view = root.AddComponent<StatisticsWorldSceneView>();
        }

        view.EnsureInitialized();
        return view;
    }

    public void Bind(StatisticsController controller)
    {
        _controller = controller;
        EnsureInitialized();
        WireButtons();
    }

    public void SetState(string activeFilter, bool isLoading, string status, string summary, string rows)
    {
        EnsureInitialized();

        if (summaryText != null)
            summaryText.text = summary ?? string.Empty;
        if (statusText != null)
            statusText.text = isLoading ? "Loading..." : (status ?? string.Empty);

        _rowLines = SplitLines(rows);
        _pageCount = Mathf.Max(1, Mathf.CeilToInt(_rowLines.Length / (float)LinesPerPage));
        _pageIndex = Mathf.Clamp(_pageIndex, 0, _pageCount - 1);
        RefreshRowsPage();
        UpdateFilterLabels(activeFilter);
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
               summaryText == null ||
               statusText == null ||
               rowsText == null ||
               pageText == null ||
               allButton == null ||
               refreshButton == null ||
               backButton == null ||
               pagePrevButton == null ||
               pageNextButton == null;
    }

    private void BuildFallbackLayout()
    {
        ClearChildren();

        GameObject panel = GameObject.CreatePrimitive(PrimitiveType.Cube);
        panel.name = "StatisticsPanel";
        panel.transform.SetParent(transform, false);
        panel.transform.localPosition = Vector3.zero;
        panel.transform.localScale = new Vector3(1.40f, 0.95f, 0.02f);
        panelRenderer = panel.GetComponent<MeshRenderer>();
        Collider panelCollider = panel.GetComponent<Collider>();
        if (panelCollider != null)
            panelCollider.enabled = false;

        CreateText("Title", "Statistics", new Vector3(0f, 0.43f, -0.02f), 4.2f, TextAlignmentOptions.Center, out _, new Vector2(8f, 1f), materialSet.TextColor, 0.085f);
        CreateText("Summary", "-", new Vector3(0f, 0.34f, -0.02f), 2.25f, TextAlignmentOptions.Left, out summaryText, new Vector2(12f, 1.2f), materialSet.TextColor, 0.08f);
        CreateText("Status", "", new Vector3(0f, 0.27f, -0.02f), 2.0f, TextAlignmentOptions.Left, out statusText, new Vector2(12f, 0.9f), materialSet.StatusTextColor, 0.08f);
        CreateText("Rows", "No runs yet.", new Vector3(0f, -0.02f, -0.02f), 2.05f, TextAlignmentOptions.TopLeft, out rowsText, new Vector2(12f, 6.8f), materialSet.TextColor, 0.08f);
        CreateText("PageText", "Page 1/1", new Vector3(0f, -0.37f, -0.02f), 1.85f, TextAlignmentOptions.Center, out pageText, new Vector2(4f, 0.8f), materialSet.TextColor, 0.08f);

        allButton = CreateButton("AllButton", "All", new Vector3(-0.56f, 0.20f, 0f), new Vector3(0.16f, 0.07f, 0.02f), OnAllPressed);
        auditoriumButton = CreateButton("AudButton", "Auditorium", new Vector3(-0.34f, 0.20f, 0f), new Vector3(0.24f, 0.07f, 0.02f), OnAuditoriumPressed);
        classroomButton = CreateButton("ClassButton", "Classroom", new Vector3(-0.05f, 0.20f, 0f), new Vector3(0.22f, 0.07f, 0.02f), OnClassroomPressed);
        conferenceButton = CreateButton("ConfButton", "Conference", new Vector3(0.23f, 0.20f, 0f), new Vector3(0.24f, 0.07f, 0.02f), OnConferencePressed);
        refreshButton = CreateButton("RefreshButton", "Refresh", new Vector3(0.52f, 0.20f, 0f), new Vector3(0.18f, 0.07f, 0.02f), OnRefreshPressed);
        backButton = CreateButton("BackButton", "Back", new Vector3(-0.54f, -0.42f, 0f), new Vector3(0.20f, 0.07f, 0.02f), OnBackPressed);
        pagePrevButton = CreateButton("PagePrevButton", "Page -", new Vector3(0.25f, -0.42f, 0f), new Vector3(0.18f, 0.07f, 0.02f), OnPrevPage);
        pageNextButton = CreateButton("PageNextButton", "Page +", new Vector3(0.49f, -0.42f, 0f), new Vector3(0.18f, 0.07f, 0.02f), OnNextPage);
    }

    private void ApplyMaterials()
    {
        materialSet ??= UtilityWorldMaterialSet.Resolve();
        if (panelRenderer != null)
            panelRenderer.sharedMaterial = materialSet.GetPanelMaterial();
    }

    private void WireButtons()
    {
        allButton?.SetOnClick(OnAllPressed);
        auditoriumButton?.SetOnClick(OnAuditoriumPressed);
        classroomButton?.SetOnClick(OnClassroomPressed);
        conferenceButton?.SetOnClick(OnConferencePressed);
        refreshButton?.SetOnClick(OnRefreshPressed);
        backButton?.SetOnClick(OnBackPressed);
        pagePrevButton?.SetOnClick(OnPrevPage);
        pageNextButton?.SetOnClick(OnNextPage);
    }

    private void UpdateFilterLabels(string activeFilter)
    {
        string filter = string.IsNullOrWhiteSpace(activeFilter) ? "all" : activeFilter;
        allButton?.SetLabel(filter == "all" ? "[All]" : "All");
        auditoriumButton?.SetLabel(filter == GameFlowConfig.AuditoriumScene ? "[Auditorium]" : "Auditorium");
        classroomButton?.SetLabel(filter == GameFlowConfig.ClassroomScene ? "[Classroom]" : "Classroom");
        conferenceButton?.SetLabel(filter == GameFlowConfig.ConferenceRoomScene ? "[Conference]" : "Conference");
    }

    private void OnAllPressed() => _controller?.SetFilterAndRefresh("all");
    private void OnAuditoriumPressed() => _controller?.SetFilterAndRefresh(GameFlowConfig.AuditoriumScene);
    private void OnClassroomPressed() => _controller?.SetFilterAndRefresh(GameFlowConfig.ClassroomScene);
    private void OnConferencePressed() => _controller?.SetFilterAndRefresh(GameFlowConfig.ConferenceRoomScene);
    private void OnRefreshPressed() => _controller?.RefreshNow();
    private void OnBackPressed() => _controller?.GoBackToMenu();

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
        if (rowsText == null)
            return;

        if (_rowLines.Length == 0)
        {
            rowsText.text = "No runs yet.";
            if (pageText != null)
                pageText.text = "Page 1/1";
            return;
        }

        int start = _pageIndex * LinesPerPage;
        int end = Mathf.Min(_rowLines.Length, start + LinesPerPage);
        StringBuilder sb = new StringBuilder(1024);
        for (int i = start; i < end; i++)
            sb.AppendLine(_rowLines[i]);

        rowsText.text = sb.ToString();
        if (pageText != null)
            pageText.text = "Page " + (_pageIndex + 1) + "/" + _pageCount;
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

