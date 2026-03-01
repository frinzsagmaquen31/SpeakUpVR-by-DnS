using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using UnityEngine;

public class LocalRunStore : MonoBehaviour
{
    public static LocalRunStore Instance
    {
        get
        {
            if (_instance == null)
            {
                _instance = FindObjectOfType<LocalRunStore>();
                if (_instance == null)
                {
                    GameObject go = new GameObject("LocalRunStore");
                    _instance = go.AddComponent<LocalRunStore>();
                }
            }
            return _instance;
        }
    }

    public int RunCount
    {
        get
        {
            InitializeIfNeeded();
            return _data != null && _data.runs != null ? _data.runs.Count : 0;
        }
    }

    private const int SchemaVersion = 1;
    private const int MaxRuns = 500;
    private const string FileName = "speakup_progress_v1.json";

    private static LocalRunStore _instance;

    private LocalProgressFile _data;
    private string _filePath;
    private bool _isInitialized;

    private void Awake()
    {
        if (_instance != null && _instance != this)
        {
            Destroy(gameObject);
            return;
        }

        _instance = this;
        DontDestroyOnLoad(gameObject);
        InitializeIfNeeded();
    }

    public void InitializeIfNeeded()
    {
        if (_isInitialized)
            return;

        _filePath = Path.Combine(Application.persistentDataPath, FileName);
        _data = LoadFromDisk();
        EnsureDataShape();
        _isInitialized = true;
    }

    public void AppendRun(RunResultDto run)
    {
        InitializeIfNeeded();
        if (run == null)
            return;

        RunResultDto toSave = CloneRun(run);
        if (string.IsNullOrWhiteSpace(toSave.completed_at))
            toSave.completed_at = DateTime.UtcNow.ToString("o", CultureInfo.InvariantCulture);

        _data.runs.Add(toSave);
        SortRunsNewestFirst(_data.runs);
        if (_data.runs.Count > MaxRuns)
            _data.runs.RemoveRange(MaxRuns, _data.runs.Count - MaxRuns);

        TrySave();
    }

    public List<RunResultDto> GetRecentRuns(string sceneFilter, int limit)
    {
        InitializeIfNeeded();
        int clamped = Mathf.Clamp(limit, 1, MaxRuns);
        string normalized = NormalizeFilter(sceneFilter);

        List<RunResultDto> result = new List<RunResultDto>(Mathf.Min(clamped, _data.runs.Count));
        for (int i = 0; i < _data.runs.Count && result.Count < clamped; i++)
        {
            RunResultDto row = _data.runs[i];
            if (row == null)
                continue;

            if (!SceneMatchesFilter(normalized, row.scene_name))
                continue;

            result.Add(CloneRun(row));
        }

        return result;
    }

    public LocalDashboardStats GetDashboardSummary(string sceneFilter = "all")
    {
        InitializeIfNeeded();
        string normalized = NormalizeFilter(sceneFilter);
        List<RunResultDto> filtered = new List<RunResultDto>(_data.runs.Count);

        for (int i = 0; i < _data.runs.Count; i++)
        {
            RunResultDto row = _data.runs[i];
            if (row == null)
                continue;

            if (!SceneMatchesFilter(normalized, row.scene_name))
                continue;

            filtered.Add(row);
        }

        LocalDashboardStats stats = new LocalDashboardStats
        {
            total_runs = filtered.Count,
            best_accuracy = 0f,
            overall_accuracy_avg = 0f,
            overall_first_try_avg = 0f,
            trend_last_7 = 0f
        };

        if (filtered.Count <= 0)
            return stats;

        float accSum = 0f;
        float firstTrySum = 0f;
        float best = 0f;
        for (int i = 0; i < filtered.Count; i++)
        {
            RunResultDto row = filtered[i];
            accSum += row.accuracy_percent;
            firstTrySum += row.first_try_percent;
            if (row.accuracy_percent > best)
                best = row.accuracy_percent;
        }

        stats.overall_accuracy_avg = accSum / filtered.Count;
        stats.overall_first_try_avg = firstTrySum / filtered.Count;
        stats.best_accuracy = best;
        stats.trend_last_7 = ComputeTrendLastSeven(filtered);
        return stats;
    }

    public void ResetAllLocalProgress()
    {
        InitializeIfNeeded();

        _data.runs.Clear();
        TryDeleteProgressFile();
        TrySave();
    }

    private void EnsureDataShape()
    {
        if (_data == null)
            _data = new LocalProgressFile();

        _data.schema_version = SchemaVersion;
        if (_data.runs == null)
            _data.runs = new List<RunResultDto>(128);
        if (string.IsNullOrWhiteSpace(_data.guest_id))
            _data.guest_id = GuestIdentityService.EnsureGuestId();

        SortRunsNewestFirst(_data.runs);
        if (_data.runs.Count > MaxRuns)
            _data.runs.RemoveRange(MaxRuns, _data.runs.Count - MaxRuns);
    }

    private LocalProgressFile LoadFromDisk()
    {
        try
        {
            if (!File.Exists(_filePath))
                return new LocalProgressFile { schema_version = SchemaVersion, guest_id = GuestIdentityService.EnsureGuestId() };

            string raw = File.ReadAllText(_filePath, Encoding.UTF8);
            if (string.IsNullOrWhiteSpace(raw))
                return new LocalProgressFile { schema_version = SchemaVersion, guest_id = GuestIdentityService.EnsureGuestId() };

            LocalProgressFile parsed = JsonUtility.FromJson<LocalProgressFile>(raw);
            if (parsed == null)
                return new LocalProgressFile { schema_version = SchemaVersion, guest_id = GuestIdentityService.EnsureGuestId() };

            return parsed;
        }
        catch (Exception ex)
        {
            Debug.LogWarning("[LocalRunStore] Failed to load local progress. Using empty store. " + ex.Message);
            return new LocalProgressFile { schema_version = SchemaVersion, guest_id = GuestIdentityService.EnsureGuestId() };
        }
    }

    private void TrySave()
    {
        try
        {
            string directory = Path.GetDirectoryName(_filePath);
            if (!string.IsNullOrEmpty(directory) && !Directory.Exists(directory))
                Directory.CreateDirectory(directory);

            string json = JsonUtility.ToJson(_data, true);
            string tempPath = _filePath + ".tmp";
            string backupPath = _filePath + ".bak";

            File.WriteAllText(tempPath, json, Encoding.UTF8);

            if (!File.Exists(_filePath))
            {
                File.Move(tempPath, _filePath);
                return;
            }

            try
            {
                File.Replace(tempPath, _filePath, backupPath, true);
                if (File.Exists(backupPath))
                    File.Delete(backupPath);
            }
            catch
            {
                File.Copy(tempPath, _filePath, true);
                if (File.Exists(tempPath))
                    File.Delete(tempPath);
                if (File.Exists(backupPath))
                    File.Delete(backupPath);
            }
        }
        catch (Exception ex)
        {
            Debug.LogWarning("[LocalRunStore] Failed to save local progress. " + ex.Message);
        }
    }

    private void TryDeleteProgressFile()
    {
        try
        {
            if (File.Exists(_filePath))
                File.Delete(_filePath);

            string tempPath = _filePath + ".tmp";
            if (File.Exists(tempPath))
                File.Delete(tempPath);

            string backupPath = _filePath + ".bak";
            if (File.Exists(backupPath))
                File.Delete(backupPath);
        }
        catch (Exception ex)
        {
            Debug.LogWarning("[LocalRunStore] Failed deleting local progress file. " + ex.Message);
        }
    }

    private static string NormalizeFilter(string sceneFilter)
    {
        if (string.IsNullOrWhiteSpace(sceneFilter))
            return "all";

        string value = sceneFilter.Trim();
        return value.Equals("all", StringComparison.OrdinalIgnoreCase) ? "all" : value;
    }

    private static bool SceneMatchesFilter(string normalizedFilter, string sceneName)
    {
        if (normalizedFilter == "all")
            return true;

        if (string.Equals(sceneName, normalizedFilter, StringComparison.Ordinal))
            return true;

        // Treat Practice runs as part of Classroom trend cards/filter.
        if (string.Equals(normalizedFilter, GameFlowConfig.ClassroomScene, StringComparison.Ordinal) &&
            string.Equals(sceneName, GameFlowConfig.ClassroomPracticeScene, StringComparison.Ordinal))
            return true;

        return false;
    }

    private static void SortRunsNewestFirst(List<RunResultDto> runs)
    {
        if (runs == null || runs.Count <= 1)
            return;

        runs.Sort((a, b) =>
        {
            long ta = ParseCompletedAtTicks(a != null ? a.completed_at : null);
            long tb = ParseCompletedAtTicks(b != null ? b.completed_at : null);
            return tb.CompareTo(ta);
        });
    }

    private static long ParseCompletedAtTicks(string timestamp)
    {
        if (string.IsNullOrWhiteSpace(timestamp))
            return 0;

        DateTimeOffset parsed;
        if (DateTimeOffset.TryParse(timestamp, CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal, out parsed))
            return parsed.UtcDateTime.Ticks;

        return 0;
    }

    private static float ComputeTrendLastSeven(List<RunResultDto> runs)
    {
        if (runs == null || runs.Count < 2)
            return 0f;

        int recentCount = Mathf.Min(7, runs.Count);
        float recent = 0f;
        for (int i = 0; i < recentCount; i++)
            recent += runs[i].accuracy_percent;
        recent /= recentCount;

        int olderStart = recentCount;
        int olderCount = Mathf.Min(7, runs.Count - olderStart);
        if (olderCount <= 0)
            return 0f;

        float older = 0f;
        for (int i = olderStart; i < olderStart + olderCount; i++)
            older += runs[i].accuracy_percent;
        older /= olderCount;

        return recent - older;
    }

    private static RunResultDto CloneRun(RunResultDto source)
    {
        if (source == null)
            return null;

        return new RunResultDto
        {
            id = source.id,
            guest_id = source.guest_id,
            scene_name = source.scene_name,
            mode_name = source.mode_name,
            difficulty = source.difficulty,
            total_words = source.total_words,
            correct_commits = source.correct_commits,
            wrong_commits = source.wrong_commits,
            attempts = source.attempts,
            accuracy_percent = source.accuracy_percent,
            first_try_words = source.first_try_words,
            first_try_percent = source.first_try_percent,
            pass = source.pass,
            duration_seconds = source.duration_seconds,
            passage_source = source.passage_source,
            passage_file_name = source.passage_file_name,
            passage_file_type = source.passage_file_type,
            passage_word_count = source.passage_word_count,
            completed_at = source.completed_at
        };
    }
}
