using System;
using System.Collections.Generic;
using System.Text;
using UnityEngine;
using UnityEngine.SceneManagement;

public class PronunciationGuideController : MonoBehaviour
{
    private class WordGuideEntry
    {
        public string word;
        public string example;
        public readonly HashSet<string> scenes = new HashSet<string>();
        public int wrongCount;
        public int totalCount;

        public float DifficultyRatio => totalCount <= 0 ? 0f : (float)wrongCount / totalCount;
    }

    private readonly Dictionary<string, WordGuideEntry> _entries = new Dictionary<string, WordGuideEntry>(256);
    private readonly List<WordGuideEntry> _filtered = new List<WordGuideEntry>(256);
    private readonly List<WordAttemptDto> _recentAttempts = new List<WordAttemptDto>(512);
    private readonly HashSet<string> _bookmarkedWords = new HashSet<string>();

    private string _search = "";
    private bool _showDifficultOnly;
    private bool _isLoadingDifficulty;
    private bool _isLoadingBookmarks;
    private bool _isSavingBookmark;
    private string _status = "";
    private WordGuideEntry _selected;
    private VrDictionaryPanelPresenter _panelView;

    private void Start()
    {
        UtilitySceneSanitizer.Apply(SceneManager.GetActiveScene().name);
        VrUiFactory.EnsureSceneGazeController();
        VrUiFactory.DisableLegacyUtilityStartButton();
        BuildSeedEntries();
        RebuildFilter();

        _panelView = VrDictionaryPanelPresenter.EnsureInScene();
        if (_panelView != null)
        {
            _panelView.Bind(this);
            RefreshPresenter();
        }
        else
        {
            Debug.LogError("[PronunciationGuideController] Missing VrDictionaryPanelPresenter.");
        }

        LoadDifficultyFromCloud();
        LoadBookmarksFromCloud();
    }

    private void OnDestroy()
    {
        if (_panelView != null)
            _panelView.Bind(null);
    }

    public void SetSearchQuery(string search)
    {
        string next = search ?? "";
        if (next == _search)
            return;

        _search = next;
        RebuildFilter();
    }

    public void ToggleDifficultOnly()
    {
        _showDifficultOnly = !_showDifficultOnly;
        RebuildFilter();
    }

    public void ReloadDifficultyFromCloud()
    {
        LoadDifficultyFromCloud();
    }

    public void ReloadBookmarksFromCloud()
    {
        LoadBookmarksFromCloud();
    }

    public void SelectPreviousWord()
    {
        if (_filtered.Count == 0)
            return;

        int index = GetSelectedIndex();
        index = (index - 1 + _filtered.Count) % _filtered.Count;
        _selected = _filtered[index];
        RefreshPresenter();
    }

    public void SelectNextWord()
    {
        if (_filtered.Count == 0)
            return;

        int index = GetSelectedIndex();
        index = (index + 1) % _filtered.Count;
        _selected = _filtered[index];
        RefreshPresenter();
    }

    public void PlaySelectedWord()
    {
        if (_selected == null || string.IsNullOrWhiteSpace(_selected.word))
            return;

        AndroidTtsBridge.Instance.Speak(
            _selected.word,
            SpeakUpUserSettings.GetSpeechLanguage("en-US"),
            SpeakUpUserSettings.GetTtsRate(1f));
    }

    public void StopPlayback()
    {
        AndroidTtsBridge.Instance.StopSpeaking();
    }

    public void ToggleBookmarkSelectedWord()
    {
        if (_selected == null || string.IsNullOrWhiteSpace(_selected.word))
            return;

        string word = Normalize(_selected.word);
        if (string.IsNullOrWhiteSpace(word))
            return;

        _isSavingBookmark = true;
        _status = "Saving bookmark...";
        RefreshPresenter();

        if (IsBookmarked(word))
        {
            SupabaseRestClient.Instance.DeletePersonalDictionaryWord(word, (ok, err) =>
            {
                _isSavingBookmark = false;
                if (ok)
                {
                    _bookmarkedWords.Remove(word);
                    _status = "Bookmark removed.";
                }
                else
                {
                    _status = "Bookmark remove failed: " + err;
                }
                RefreshPresenter();
            });
            return;
        }

        PersonalDictionaryEntryDto entry = new PersonalDictionaryEntryDto
        {
            guest_id = GuestIdentityService.EnsureGuestId(),
            word = word,
            scene_name = GetAnySceneTag(_selected),
            note = "",
            difficulty_score = Mathf.RoundToInt(_selected.DifficultyRatio * 100f),
            bookmarked = true
        };

        SupabaseRestClient.Instance.UpsertPersonalDictionary(entry, (ok, err) =>
        {
            _isSavingBookmark = false;
            if (ok)
            {
                _bookmarkedWords.Add(word);
                _status = "Bookmarked.";
            }
            else
            {
                _status = "Bookmark save failed: " + err;
            }
            RefreshPresenter();
        });
    }

    public void GoBackToMenu()
    {
        SceneManager.LoadScene(GameFlowConfig.MainMenuScene);
    }

    private void LoadDifficultyFromCloud()
    {
        _isLoadingDifficulty = true;
        _status = "Loading difficulty history...";
        RefreshPresenter();
        SupabaseRestClient.Instance.FetchRecentWordAttempts(600, OnWordAttemptsLoaded);
    }

    private void LoadBookmarksFromCloud()
    {
        _isLoadingBookmarks = true;
        if (string.IsNullOrEmpty(_status))
            _status = "Loading personal dictionary...";
        RefreshPresenter();

        SupabaseRestClient.Instance.FetchPersonalDictionary(400, OnBookmarksLoaded);
    }

    private void OnWordAttemptsLoaded(List<WordAttemptDto> rows, string error)
    {
        _isLoadingDifficulty = false;
        _recentAttempts.Clear();
        if (rows != null)
            _recentAttempts.AddRange(rows);

        if (!string.IsNullOrEmpty(error))
        {
            _status = "Cloud unavailable: " + error;
            RebuildFilter();
            return;
        }

        _status = "";
        ApplyDifficultyHistory();
        RebuildFilter();
    }

    private void OnBookmarksLoaded(List<PersonalDictionaryEntryDto> rows, string error)
    {
        _isLoadingBookmarks = false;
        _bookmarkedWords.Clear();

        if (rows != null)
        {
            for (int i = 0; i < rows.Count; i++)
            {
                PersonalDictionaryEntryDto row = rows[i];
                if (row == null || !row.bookmarked || string.IsNullOrWhiteSpace(row.word))
                    continue;

                _bookmarkedWords.Add(Normalize(row.word));
            }
        }

        if (!string.IsNullOrEmpty(error))
        {
            _status = "Dictionary cloud unavailable: " + error;
            RebuildFilter();
            return;
        }

        if (_status.StartsWith("Dictionary cloud unavailable:", StringComparison.Ordinal))
            _status = "";

        RebuildFilter();
    }

    private void BuildSeedEntries()
    {
        _entries.Clear();
        AddScenePassages(GameFlowConfig.AuditoriumScene);
        AddScenePassages(GameFlowConfig.ClassroomScene);
        AddScenePassages(GameFlowConfig.ConferenceRoomScene);
        AddScenePassages(GameFlowConfig.ClassroomPracticeScene);
    }

    private void AddScenePassages(string sceneName)
    {
        if (string.IsNullOrWhiteSpace(sceneName))
            return;

        if (string.Equals(sceneName, GameFlowConfig.ClassroomPracticeScene, StringComparison.Ordinal))
        {
            SpeechPassageProvider.ScriptResult practice = SpeechPassageProvider.ResolveForScene(sceneName, 2);
            if (!string.IsNullOrWhiteSpace(practice.text))
                AddScriptWords(sceneName, practice.text);
            return;
        }

        for (int difficulty = 0; difficulty <= 2; difficulty++)
        {
            SpeechPassageProvider.ScriptResult resolved = SpeechPassageProvider.ResolveForScene(sceneName, difficulty);
            if (!string.IsNullOrWhiteSpace(resolved.text))
                AddScriptWords(sceneName, resolved.text);
        }
    }

    private void AddScriptWords(string sceneName, string sentence)
    {
        string normalizedSentence = Normalize(sentence);
        string[] tokens = normalizedSentence.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
        for (int i = 0; i < tokens.Length; i++)
        {
            string word = tokens[i];
            if (word.Length < 3) continue;

            if (!_entries.TryGetValue(word, out WordGuideEntry entry))
            {
                entry = new WordGuideEntry
                {
                    word = word,
                    example = sentence
                };
                _entries[word] = entry;
            }

            entry.scenes.Add(sceneName);
        }
    }

    private void ApplyDifficultyHistory()
    {
        foreach (WordGuideEntry entry in _entries.Values)
        {
            entry.totalCount = 0;
            entry.wrongCount = 0;
        }

        for (int i = 0; i < _recentAttempts.Count; i++)
        {
            WordAttemptDto attempt = _recentAttempts[i];
            if (attempt == null || string.IsNullOrWhiteSpace(attempt.expected_word))
                continue;

            string word = Normalize(attempt.expected_word);
            if (!_entries.TryGetValue(word, out WordGuideEntry entry))
            {
                entry = new WordGuideEntry
                {
                    word = word,
                    example = "(captured from your gameplay history)"
                };
                if (!string.IsNullOrWhiteSpace(attempt.scene_name))
                    entry.scenes.Add(attempt.scene_name);
                _entries[word] = entry;
            }

            entry.totalCount++;
            if (string.Equals(attempt.outcome, "wrong", StringComparison.OrdinalIgnoreCase))
                entry.wrongCount++;
            if (!string.IsNullOrWhiteSpace(attempt.scene_name))
                entry.scenes.Add(attempt.scene_name);
        }
    }

    private void RebuildFilter()
    {
        _filtered.Clear();
        string q = Normalize(_search);

        foreach (WordGuideEntry entry in _entries.Values)
        {
            if (!string.IsNullOrEmpty(q) && !entry.word.Contains(q))
                continue;
            if (_showDifficultOnly && entry.DifficultyRatio <= 0f)
                continue;
            _filtered.Add(entry);
        }

        _filtered.Sort((a, b) =>
        {
            int difficulty = b.DifficultyRatio.CompareTo(a.DifficultyRatio);
            if (difficulty != 0) return difficulty;
            return string.CompareOrdinal(a.word, b.word);
        });

        if (_filtered.Count == 0)
        {
            _selected = null;
        }
        else if (_selected == null || !_filtered.Contains(_selected))
        {
            _selected = _filtered[0];
        }

        RefreshPresenter();
    }

    private void RefreshPresenter()
    {
        bool busy = _isLoadingDifficulty || _isLoadingBookmarks || _isSavingBookmark;
        string list = BuildWordListText(26);
        string details = BuildSelectedDetailText();
        string selectedWord = _selected != null ? _selected.word : "";
        bool selectedBookmarked = _selected != null && IsBookmarked(_selected.word);

        _panelView?.SetState(_search, _showDifficultOnly, busy, _status, list, details, selectedWord, selectedBookmarked);
    }

    private int GetSelectedIndex()
    {
        if (_selected == null)
            return 0;

        int index = _filtered.IndexOf(_selected);
        return index >= 0 ? index : 0;
    }

    private string BuildWordListText(int maxRows)
    {
        if (_filtered.Count == 0)
            return "No matching words yet.";

        int count = Mathf.Min(Mathf.Max(1, maxRows), _filtered.Count);
        StringBuilder sb = new StringBuilder(2048);

        for (int i = 0; i < count; i++)
        {
            WordGuideEntry entry = _filtered[i];
            if (entry == null) continue;

            bool isSelected = entry == _selected;
            sb.Append(isSelected ? "> " : "  ")
              .Append(IsBookmarked(entry.word) ? "[*] " : "[ ] ")
              .Append(entry.word)
              .Append("  | miss ")
              .Append(Mathf.RoundToInt(entry.DifficultyRatio * 100f))
              .Append("%")
              .AppendLine();
        }

        if (_filtered.Count > count)
        {
            sb.Append("... and ").Append(_filtered.Count - count).Append(" more");
        }

        return sb.ToString();
    }

    private string BuildSelectedDetailText()
    {
        if (_selected == null)
            return "Select a word from the list.";

        StringBuilder sb = new StringBuilder(512);
        sb.AppendLine("Word: " + _selected.word);
        sb.AppendLine("Difficulty: " + Mathf.RoundToInt(_selected.DifficultyRatio * 100f) + "% miss rate");
        sb.AppendLine("Wrong / Total: " + _selected.wrongCount + " / " + _selected.totalCount);
        sb.AppendLine("Bookmarked: " + (IsBookmarked(_selected.word) ? "Yes" : "No"));
        sb.AppendLine("Scenes: " + BuildSceneList(_selected));
        sb.AppendLine();
        sb.AppendLine("Usage context:");
        sb.AppendLine(_selected.example);
        return sb.ToString();
    }

    private static string BuildSceneList(WordGuideEntry entry)
    {
        if (entry == null || entry.scenes.Count == 0) return "-";

        StringBuilder sb = new StringBuilder(96);
        bool first = true;
        foreach (string scene in entry.scenes)
        {
            if (!first) sb.Append(", ");
            sb.Append(scene);
            first = false;
        }
        return sb.ToString();
    }

    private static string Normalize(string input)
    {
        if (string.IsNullOrWhiteSpace(input)) return "";
        char[] arr = input.ToLowerInvariant().ToCharArray();
        for (int i = 0; i < arr.Length; i++)
        {
            char c = arr[i];
            if (!char.IsLetterOrDigit(c) && c != ' ') arr[i] = ' ';
        }
        string collapsed = new string(arr);
        string[] parts = collapsed.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
        return string.Join(" ", parts);
    }

    private bool IsBookmarked(string word)
    {
        string normalized = Normalize(word);
        return !string.IsNullOrEmpty(normalized) && _bookmarkedWords.Contains(normalized);
    }

    private static string GetAnySceneTag(WordGuideEntry entry)
    {
        if (entry == null || entry.scenes.Count == 0)
            return "";

        foreach (string scene in entry.scenes)
            return scene;

        return "";
    }
}
