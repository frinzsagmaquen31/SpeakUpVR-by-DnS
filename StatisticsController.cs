using System;
using System.Collections.Generic;
using System.Text;
using UnityEngine;
using UnityEngine.SceneManagement;

public class StatisticsController : MonoBehaviour
{
    private readonly List<RunResultDto> _runs = new List<RunResultDto>(64);
    private string _status = "Loading...";
    private string _filter = "all";
    private bool _isLoading;
    private bool _isCloudChecking;
    private LocalDashboardStats _dashboardStats;
    private VrStatisticsPanelPresenter _panelView;

    private void Start()
    {
        UtilitySceneSanitizer.Apply(SceneManager.GetActiveScene().name);
        VrUiFactory.EnsureSceneGazeController();
        VrUiFactory.DisableLegacyUtilityStartButton();

        _panelView = VrStatisticsPanelPresenter.EnsureInScene();
        if (_panelView != null)
            _panelView.Bind(this);
        else
            Debug.LogError("[StatisticsController] Missing VrStatisticsPanelPresenter.");

        Refresh();
        VerifySupabaseConnection();
    }

    private void OnDestroy()
    {
        if (_panelView != null)
            _panelView.Bind(null);
    }

    public void SetFilterAndRefresh(string filter)
    {
        _filter = NormalizeFilter(filter);
        Refresh();
    }

    public void RefreshNow()
    {
        Refresh();
    }

    public void GoBackToMenu()
    {
        SceneManager.LoadScene(GameFlowConfig.MainMenuScene);
    }

    private string NormalizeFilter(string filter)
    {
        if (string.IsNullOrWhiteSpace(filter)) return "all";
        string value = filter.Trim();
        if (value.Equals("all", StringComparison.OrdinalIgnoreCase)) return "all";
        return value;
    }

    private void Refresh()
    {
        _isLoading = true;
        _status = "Loading local progress...";
        RefreshView();

        try
        {
            LocalRunStore store = LocalRunStore.Instance;
            List<RunResultDto> rows = store.GetRecentRuns(_filter, 40);
            _dashboardStats = store.GetDashboardSummary(_filter);
            _runs.Clear();
            if (rows != null)
                _runs.AddRange(rows);
            _status = "";
        }
        catch (Exception ex)
        {
            _runs.Clear();
            _dashboardStats = default;
            _status = "Local load error: " + ex.Message;
        }

        _isLoading = false;
        RefreshView();
    }

    private void RefreshView()
    {
        if (_panelView == null)
            return;

        string summary = BuildSummaryText();
        string rows = BuildRunRowsText(Mathf.Max(40, _runs.Count));
        _panelView.SetState(_filter, _isLoading || _isCloudChecking, _status, summary, rows);
    }

    private void VerifySupabaseConnection()
    {
        _isCloudChecking = true;
        _status = "Checking online services...";
        RefreshView();

        SupabaseRestClient.Instance.TestConnection((ok, err) =>
        {
            _isCloudChecking = false;
            _status = ok ? "" : ("Online services unavailable.");
            RefreshView();
        });
    }

    private string BuildSummaryText()
    {
        if (_dashboardStats.total_runs <= 0)
            return "Overall accuracy: - | First-try: - | Runs: 0 | Best: - | Trend: -";

        string trendText = _dashboardStats.trend_last_7 >= 0f
            ? ("+" + _dashboardStats.trend_last_7.ToString("0.0"))
            : _dashboardStats.trend_last_7.ToString("0.0");

        return "Overall accuracy: " + _dashboardStats.overall_accuracy_avg.ToString("0.0") + "% | " +
               "First-try: " + _dashboardStats.overall_first_try_avg.ToString("0.0") + "% | " +
               "Runs: " + _dashboardStats.total_runs + " | " +
               "Best: " + _dashboardStats.best_accuracy.ToString("0.0") + "% | " +
               "Trend (last 7): " + trendText;
    }

    private string BuildRunRowsText(int maxRows)
    {
        if (_runs.Count == 0)
            return _isLoading ? "Loading local history..." : "No local runs yet.";

        int rows = Mathf.Clamp(maxRows, 1, 100);
        int count = Mathf.Min(rows, _runs.Count);
        StringBuilder sb = new StringBuilder(2048);

        for (int i = 0; i < count; i++)
        {
            RunResultDto r = _runs[i];
            if (r == null) continue;

            string when = string.IsNullOrEmpty(r.completed_at) ? "-" : r.completed_at;
            sb.Append(i + 1).Append(". ")
              .Append(when).Append(" | ")
              .Append(r.scene_name).Append(" | D")
              .Append(r.difficulty)
              .Append(" | ").Append(string.IsNullOrWhiteSpace(r.mode_name) ? "standard" : r.mode_name)
              .Append(" | Acc ").Append(r.accuracy_percent.ToString("0.0")).Append("%")
              .Append(" | FirstTry ").Append(r.first_try_percent.ToString("0.0")).Append("%")
              .Append(" | ").Append(r.pass ? "PASS" : "RETRY")
              .Append(" | ").Append(r.duration_seconds.ToString("0.0")).Append("s");

            string source = string.IsNullOrWhiteSpace(r.passage_source) ? "" : r.passage_source.Trim();
            if (!string.IsNullOrEmpty(source))
            {
                sb.Append(" | Src ").Append(source.Length > 24 ? source.Substring(0, 24) + "..." : source);
            }

            if (!string.IsNullOrWhiteSpace(r.passage_file_type) && !string.Equals(r.passage_file_type, "built-in", StringComparison.OrdinalIgnoreCase))
            {
                sb.Append(" | File ").Append(r.passage_file_type);
            }

            if (r.passage_word_count > 0)
            {
                sb.Append(" | Words ").Append(r.passage_word_count);
            }

            sb.AppendLine();
        }

        if (_runs.Count > count)
            sb.Append("... and ").Append(_runs.Count - count).Append(" more runs");

        return sb.ToString();
    }
}
