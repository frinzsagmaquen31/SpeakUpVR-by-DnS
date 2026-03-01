using System.Collections.Generic;
using System.Text;
using TMPro;
using UnityEngine;

public class KaraokePaper : MonoBehaviour
{
    [Header("UI")]
    public TMP_Text paperText;

    [Header("Script")]
    [TextArea(4, 10)]
    public string script = "Hey diddle diddle the cat and the fiddle";

    public string GetCurrentWord()
    {
        if (_index >= _words.Count) return "";
        return _words[_index];
    }

    [Header("Display")]
    public bool underlineCurrent = true;
    // Contract: red state is latched on the current word until MarkFluent() is called.
    public bool keepRedUntilCorrect = true;
    public bool applyGlobalTextScale = true;
    [Min(0.5f)] public float defaultTextScale = 1f;
    public bool useSentencePages = true;
    [Min(1)] public int sentencesPerPage = 1;
    public bool useWordBatches = true;
    [Min(1)] public int wordsPerBatch = 8;

    private List<string> _words = new List<string>();
    private List<int> _sentenceStartIndices = new List<int>();
    private List<int> _sentenceEndExclusiveIndices = new List<int>();
    private int _index = 0;
    private bool _currentWrong = false;
    private int _windowStartIndex = 0;
    private int _windowEndExclusive = 0;
    private bool _capturedBaseFontSize;
    private float _baseFontSize = 36f;

    public int CurrentIndex => _index;
    public int TotalWordCount => _words.Count;
    public bool IsComplete => _words.Count > 0 && _index >= _words.Count;

    void Start()
    {
        ParseScript();
        RecalculateWindowForCurrentIndex();
        Render();
    }

    public void ResetScript(string newScript)
    {
        script = newScript;
        ParseScript();
        RecalculateWindowForCurrentIndex();
        Render();
    }

    public void MarkFluent()
    {
        if (_index >= _words.Count) return;
        // Advance exactly one token and clear any latched red state.
        _currentWrong = false;
        _index = Mathf.Min(_index + 1, _words.Count);
        RecalculateWindowForCurrentIndex();
        Render();
    }

    public void MarkStutter()
    {
        if (_index >= _words.Count) return;
        // Keep index unchanged so user retries the same expected word.
        _currentWrong = true;
        Render();
    }

    private void ParseScript()
    {
        _words.Clear();
        _sentenceStartIndices.Clear();
        _sentenceEndExclusiveIndices.Clear();
        _index = 0;
        _currentWrong = false;
        _windowStartIndex = 0;
        _windowEndExclusive = 0;

        if (string.IsNullOrWhiteSpace(script)) return;

        string[] parts = script.Split((char[])null, System.StringSplitOptions.RemoveEmptyEntries);
        foreach (var p in parts) _words.Add(p.Trim());

        BuildSentenceRanges();
        RecalculateWindowForCurrentIndex();
    }

    private void BuildSentenceRanges()
    {
        _sentenceStartIndices.Clear();
        _sentenceEndExclusiveIndices.Clear();

        if (_words.Count == 0) return;

        int sentenceStart = 0;
        for (int i = 0; i < _words.Count; i++)
        {
            if (!EndsSentence(_words[i])) continue;

            _sentenceStartIndices.Add(sentenceStart);
            _sentenceEndExclusiveIndices.Add(i + 1);
            sentenceStart = i + 1;
        }

        if (sentenceStart < _words.Count)
        {
            _sentenceStartIndices.Add(sentenceStart);
            _sentenceEndExclusiveIndices.Add(_words.Count);
        }
    }

    private static bool EndsSentence(string token)
    {
        if (string.IsNullOrEmpty(token)) return false;

        for (int i = token.Length - 1; i >= 0; i--)
        {
            char c = token[i];
            if (char.IsWhiteSpace(c)) continue;
            return c == '.' || c == '!' || c == '?';
        }

        return false;
    }

    private int GetClampedSentencePageSize()
    {
        return Mathf.Max(1, sentencesPerPage);
    }

    private int GetClampedBatchSize()
    {
        return Mathf.Max(1, wordsPerBatch);
    }

    private void RecalculateWindowForCurrentIndex()
    {
        if (_words.Count == 0)
        {
            _windowStartIndex = 0;
            _windowEndExclusive = 0;
            return;
        }

        if (useSentencePages && _sentenceStartIndices.Count > 0 && _sentenceEndExclusiveIndices.Count == _sentenceStartIndices.Count)
        {
            int sentencePageSize = GetClampedSentencePageSize();
            int currentSentenceIndex = FindSentenceIndexForWord(_index);

            int pageStartSentenceIndex = (currentSentenceIndex / sentencePageSize) * sentencePageSize;
            int pageEndSentenceIndexExclusive = Mathf.Min(pageStartSentenceIndex + sentencePageSize, _sentenceStartIndices.Count);

            _windowStartIndex = _sentenceStartIndices[pageStartSentenceIndex];
            _windowEndExclusive = _sentenceEndExclusiveIndices[pageEndSentenceIndexExclusive - 1];
            return;
        }

        if (!useWordBatches)
        {
            _windowStartIndex = 0;
            _windowEndExclusive = _words.Count;
            return;
        }

        int batchSize = GetClampedBatchSize();
        if (_index >= _words.Count)
        {
            _windowStartIndex = Mathf.Max(0, _words.Count - batchSize);
        }
        else
        {
            _windowStartIndex = (_index / batchSize) * batchSize;
        }

        _windowEndExclusive = Mathf.Min(_windowStartIndex + batchSize, _words.Count);
    }

    private int FindSentenceIndexForWord(int wordIndex)
    {
        if (_sentenceStartIndices.Count == 0) return 0;

        if (wordIndex >= _words.Count)
        {
            return _sentenceStartIndices.Count - 1;
        }

        for (int i = 0; i < _sentenceStartIndices.Count; i++)
        {
            if (wordIndex >= _sentenceStartIndices[i] && wordIndex < _sentenceEndExclusiveIndices[i])
            {
                return i;
            }
        }

        return _sentenceStartIndices.Count - 1;
    }

    private void Render()
    {
        if (paperText == null) return;
        ApplyTextScaleSetting();

        var sb = new StringBuilder(1024);

        RecalculateWindowForCurrentIndex();

        for (int i = _windowStartIndex; i < _windowEndExclusive; i++)
        {
            string w = _words[i];

            if (i < _index)
            {
                sb.Append("<color=green>").Append(w).Append("</color>");
            }
            else if (i == _index)
            {
                if (_currentWrong)
                    sb.Append("<color=red>");
                else
                    sb.Append("<color=#808080>");

                if (underlineCurrent) sb.Append("<u>").Append(w).Append("</u>");
                else sb.Append(w);

                sb.Append("</color>");
            }
            else
            {
                sb.Append("<color=#808080>").Append(w).Append("</color>");
            }

            sb.Append(' ');
        }

        paperText.text = sb.ToString();
    }

    private void ApplyTextScaleSetting()
    {
        if (!applyGlobalTextScale || paperText == null)
            return;

        if (!_capturedBaseFontSize)
        {
            _capturedBaseFontSize = true;
            _baseFontSize = Mathf.Max(1f, paperText.fontSize);
        }

        float scale = SpeakUpUserSettings.GetKaraokeTextScale(defaultTextScale);
        paperText.fontSize = Mathf.Max(1f, _baseFontSize * scale);
    }
}
