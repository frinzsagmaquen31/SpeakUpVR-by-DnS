using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

public class RunSessionState
{
    private readonly string _guestId;
    private readonly string _sceneName;
    private readonly string _modeName;
    private readonly int _difficulty;
    private readonly int _totalWords;
    private readonly float _startedAtTime;
    private readonly string _passageSource;
    private readonly string _passageFileName;
    private readonly string _passageFileType;
    private readonly int _passageWordCount;
    private readonly bool[] _wordResolved;
    private readonly HashSet<int> _hadWrongBeforeCorrect = new HashSet<int>();
    private readonly List<WordAttemptDto> _attempts = new List<WordAttemptDto>(256);

    private int _correctCommits;
    private int _wrongCommits;
    private int _firstTryWords;

    public RunSessionState(
        string guestId,
        string sceneName,
        string modeName,
        int difficulty,
        int totalWords,
        float startedAtTime,
        string passageSource,
        string passageFileName,
        string passageFileType,
        int passageWordCount)
    {
        _guestId = guestId ?? "";
        _sceneName = sceneName ?? "";
        _modeName = modeName ?? "";
        _difficulty = difficulty;
        _totalWords = Mathf.Max(0, totalWords);
        _startedAtTime = startedAtTime;
        _passageSource = passageSource ?? "";
        _passageFileName = passageFileName ?? "";
        _passageFileType = passageFileType ?? "";
        _passageWordCount = Mathf.Max(0, passageWordCount);
        _wordResolved = new bool[Mathf.Max(1, _totalWords)];
    }

    public void RegisterDecision(int wordIndex, string expectedWord, string reason, bool advancedWord)
    {
        int clampedIndex = ClampWordIndex(wordIndex);
        string expected = string.IsNullOrWhiteSpace(expectedWord) ? "" : expectedWord.Trim().ToLowerInvariant();
        string decisionReason = reason ?? "";

        if (advancedWord)
        {
            if (!_wordResolved[clampedIndex])
            {
                _correctCommits++;
                _wordResolved[clampedIndex] = true;
                if (!_hadWrongBeforeCorrect.Contains(clampedIndex))
                    _firstTryWords++;
            }

            _attempts.Add(new WordAttemptDto
            {
                guest_id = _guestId,
                scene_name = _sceneName,
                word_index = clampedIndex,
                expected_word = expected,
                outcome = "correct",
                decision_reason = decisionReason
            });
            return;
        }

        _wrongCommits++;
        if (!_wordResolved[clampedIndex])
            _hadWrongBeforeCorrect.Add(clampedIndex);

        _attempts.Add(new WordAttemptDto
        {
            guest_id = _guestId,
            scene_name = _sceneName,
            word_index = clampedIndex,
            expected_word = expected,
            outcome = "wrong",
            decision_reason = decisionReason
        });
    }

    public RunResultDto BuildResult(float passThresholdPercent)
    {
        float duration = Mathf.Max(0f, Time.time - _startedAtTime);
        int attempts = Mathf.Max(0, _correctCommits + _wrongCommits);
        float accuracy = attempts > 0 ? (100f * _correctCommits / attempts) : 0f;
        float firstTryPercent = _totalWords > 0 ? (100f * _firstTryWords / _totalWords) : 0f;

        return new RunResultDto
        {
            guest_id = _guestId,
            scene_name = _sceneName,
            mode_name = _modeName,
            difficulty = _difficulty,
            total_words = _totalWords,
            correct_commits = _correctCommits,
            wrong_commits = _wrongCommits,
            attempts = attempts,
            accuracy_percent = accuracy,
            first_try_words = _firstTryWords,
            first_try_percent = firstTryPercent,
            pass = accuracy >= passThresholdPercent,
            duration_seconds = duration,
            passage_source = _passageSource,
            passage_file_name = _passageFileName,
            passage_file_type = _passageFileType,
            passage_word_count = _passageWordCount,
            completed_at = DateTime.UtcNow.ToString("o", CultureInfo.InvariantCulture)
        };
    }

    public List<WordAttemptDto> BuildWordAttempts()
    {
        return new List<WordAttemptDto>(_attempts);
    }

    private int ClampWordIndex(int wordIndex)
    {
        if (_totalWords <= 0) return 0;
        if (wordIndex < 0) return 0;
        if (wordIndex >= _totalWords) return _totalWords - 1;
        return wordIndex;
    }
}
