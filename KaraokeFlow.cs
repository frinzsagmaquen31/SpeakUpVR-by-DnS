using System;
using UnityEngine;

public class KaraokeFlow : MonoBehaviour
{
    public event Action<string, bool, string> OnDecisionCommitted;

    [Header("References")]
    public YinHmmSpeechEngine hmm;
    public AndroidSpeechBridge speech;
    public KaraokePaper paper;

    [Header("Matching")]
    [Tooltip("Maximum allowed time gap between speech-recognition text and fluency decision.")]
    public float matchWindowSeconds = 2.0f;

    [Tooltip("Ignore any fluency decisions for the first N seconds after scene load (prevents instant red).")]
    public float ignoreFirstSeconds = 1.0f;

    [Header("Fluency Gate")]
    [Tooltip("When true, lyric decisions require a real fluency signal from YinHmmSpeechEngine.")]
    public bool requireFluencyForDecision = false;
    [Tooltip("If fluency is missing, wait this long after speech then assume fluent (prevents permanent gray).")]
    public float fluentFallbackDelaySeconds = 0.75f;
    [Tooltip("Use Android partial recognition for matching. Keep ON for robust Android progression.")]
    public bool usePartialResultsForMatching = true;

    [Header("Recognition Mode")]
    [Tooltip("When ON, progression is driven by recognized words directly (recommended for Android stability).")]
    public bool prioritizeSpeechRecognition = true;
    [Tooltip("Allow small recognition mistakes (e.g., minor misspelling) when matching the expected word.")]
    public bool allowFuzzyWordMatch = true;
    [Tooltip("When true, filler tokens like 'uh/um' are treated as immediate stutter even if the expected word also appears.")]
    public bool fillerFirstPenalty = true;
    [Tooltip("When true, non-matching words only mark red after a final recognition result.")]
    public bool wrongWordRequiresFinalResult = true;
    [Tooltip("Use stricter matching for short expected words (length <= 3) to reduce false positives.")]
    public bool strictShortWordMatching = true;
    [Tooltip("Suppress trailing final callbacks that belong to a just-accepted partial utterance.")]
    public bool suppressTrailingFinalAfterFluent = true;
    [Min(0f)] public float trailingFinalSuppressWindowSeconds = 0.75f;
    [Tooltip("Ignore ultra-short noise tokens before committing a wrong-word red decision.")]
    public bool ignoreLowSignalWrongWord = true;
    [Min(1)] public int minWrongTokenLength = 2;
    [Tooltip("Use multi-event evidence before committing wrong-word red decisions.")]
    public bool wrongCommitRequiresEvidence = true;
    [Min(1)] public int wrongEvidenceFinalCount = 2;
    [Min(0f)] public float wrongEvidenceWindowSeconds = 1.0f;
    [Min(0f)] public float wrongCommitSilenceSeconds = 0.45f;
    [Tooltip("When true, filler mismatch contributes evidence only from final callbacks.")]
    public bool fillerRequiresFinalEvidence = true;
    [Tooltip("Apply short-word homophone equivalence (e.g., to/too/two).")]
    public bool shortWordUseHomophoneMap = true;
    [Min(2)] public int shortWordHomophoneMaxLength = 4;
    [Tooltip("Allow expected-word matching from partial callbacks in STT-priority mode.")]
    public bool acceptMatchFromFinalOrPartial = true;
    [Min(0.05f)] public float minAdvanceIntervalSeconds = 0.25f;
    [Tooltip("Keep AndroidSpeechBridge alive during gameplay. If listener drops, auto-restart it.")]
    public bool keepSpeechBridgeAlive = true;
    [Min(0.1f)] public float speechBridgeHealthCheckSeconds = 1.0f;

    [Header("Runtime Safety")]
    [Tooltip("Disable legacy speech pipeline components at runtime to avoid duplicate mic listeners and lag.")]
    public bool disableLegacyPipelineComponents = true;
    [Tooltip("When STT-priority is ON, forcibly disable YinHmmSpeechEngine and VoiceProcessor so Android STT owns the mic.")]
    public bool forceSttExclusiveMic = true;

    [Header("Debug")]
    public bool debugLogs = true;

    [Header("Diagnostics (Read Only)")]
    [SerializeField] private int speechEventCount;
    [SerializeField] private int fluencyEventCount;
    [SerializeField] private int decisionCount;
    [SerializeField] private int fallbackDecisionCount;
    [SerializeField] private string lastDecisionReason = "";
    [SerializeField] private int pendingWrongEvidenceCount;
    [SerializeField] private int suppressedTrailingFinalCount;
    [SerializeField] private int ignoredLowSignalCount;
    [SerializeField] private int acceptedHomophoneCount;
    public int SpeechEventCount => speechEventCount;
    public int DecisionCount => decisionCount;
    public string LastDecisionReason => lastDecisionReason;

    private string _latestSpeechText = "";
    private string[] _latestSpeechTokens = Array.Empty<string>();
    private float _latestSpeechTime = -999f;
    private bool _latestSpeechIsFinal;
    private bool _hasPendingFluency;
    private bool _pendingFluent;
    private float _pendingFluencyTime = -999f;
    private float _lastAdvanceTime = -999f;
    private string _lastAcceptedSpeechText = "";
    private float _lastAcceptedAtTime = -999f;
    private bool _lastAcceptedWasPartial;
    private int _pendingWrongEvidenceCount;
    private float _firstWrongEvidenceTime = -999f;
    private float _lastSpeechEventTime = -999f;
    private string _pendingWrongExpectedWord = "";

    private float _ignoreUntil;
    private float _nextSpeechBridgeHealthCheckAt;

    void Update()
    {
        EnsureSpeechBridgeAlive();

        if (prioritizeSpeechRecognition)
        {
            TryCommitPendingWrongBySilence();
            return;
        }
        // Needed for fallback mode when no fluency event arrives.
        TryResolveDecision();
    }

    void Start()
    {
#if UNITY_ANDROID && !UNITY_EDITOR
        // Existing scene serialization may keep old values from previous attempts.
        // Force STT-first mode on Android for deterministic word progression.
        if (!prioritizeSpeechRecognition)
        {
            prioritizeSpeechRecognition = true;
            if (debugLogs) Debug.Log("[KaraokeFlow] Forced STT-priority ON for Android runtime.");
        }
        if (requireFluencyForDecision)
        {
            requireFluencyForDecision = false;
            if (debugLogs) Debug.Log("[KaraokeFlow] Forced requireFluencyForDecision OFF for Android runtime.");
        }
#endif

        if (hmm == null) hmm = FindObjectOfType<YinHmmSpeechEngine>();
        if (speech == null) speech = FindObjectOfType<AndroidSpeechBridge>();
        if (paper == null) paper = FindObjectOfType<KaraokePaper>();

        if (!prioritizeSpeechRecognition && hmm == null) Debug.LogError("[KaraokeFlow] Missing YinHmmSpeechEngine.");
        if (speech == null) Debug.LogError("[KaraokeFlow] Missing AndroidSpeechBridge.");
        if (paper == null) Debug.LogError("[KaraokeFlow] Missing KaraokePaper.");
        if (!prioritizeSpeechRecognition && hmm != null && hmm.voiceProcessor == null) Debug.LogError("[KaraokeFlow] YinHmmSpeechEngine.voiceProcessor is not assigned.");
        if (paper != null && paper.paperText == null) Debug.LogError("[KaraokeFlow] KaraokePaper.paperText is not assigned.");

        if (disableLegacyPipelineComponents)
            DisableLegacyPipelineComponents();
        if (prioritizeSpeechRecognition && forceSttExclusiveMic)
            EnforceSttExclusiveMicOwnership();

        _ignoreUntil = Time.time + ignoreFirstSeconds;

        // Existing scene serialization can keep this false from older builds.
        // Force-enable on Android to avoid "stuck gray" when finals are sparse.
#if UNITY_ANDROID && !UNITY_EDITOR
        if (!usePartialResultsForMatching)
        {
            usePartialResultsForMatching = true;
            if (debugLogs) Debug.Log("[KaraokeFlow] Forced partial matching ON for Android runtime.");
        }
#endif

        if (!prioritizeSpeechRecognition && hmm != null)
            hmm.OnFluencyResult += OnFluencyResult;

        if (speech != null)
        {
            if (!speech.enabled)
                speech.enabled = true;

            if (usePartialResultsForMatching)
                speech.OnPartialRecognized += OnPartialSpeechText;
            speech.OnWordRecognized += OnFinalSpeechText;

            // Start recognizer immediately
            speech.StartListening();
        }
    }

    void OnDestroy()
    {
        if (hmm != null) hmm.OnFluencyResult -= OnFluencyResult;
        if (speech != null)
        {
            speech.OnPartialRecognized -= OnPartialSpeechText;
            speech.OnWordRecognized -= OnFinalSpeechText;
            speech.StopListening();
        }
    }

    private void OnFinalSpeechText(string text)
    {
        OnSpeechText(text, true);

        if (prioritizeSpeechRecognition)
        {
            TryResolveFromSpeechOnly();
            return;
        }

        // Treat final recognition as implicitly "fluent" so we don't wait on YIN.
        _hasPendingFluency = true;
        _pendingFluent = true;
        _pendingFluencyTime = _latestSpeechTime;
        TryResolveDecision();
    }

    private void OnPartialSpeechText(string text)
    {
        OnSpeechText(text, false);

        if (prioritizeSpeechRecognition)
        {
            TryResolveFromSpeechOnly();
            return;
        }

        // Fast-path: if partial already contains the expected word, decide now.
        // This avoids waiting forever when final callbacks are delayed.
        if (requireFluencyForDecision || paper == null) return;
        string expected = Normalize(paper.GetCurrentWord());
        if (string.IsNullOrEmpty(expected)) return;
        if (!ContainsToken(_latestSpeechTokens, expected)) return;

        _hasPendingFluency = true;
        _pendingFluent = true;
        _pendingFluencyTime = _latestSpeechTime;
        fallbackDecisionCount++;
        TryResolveDecision();
    }

    private void OnSpeechText(string text, bool isFinal)
    {
        if (string.IsNullOrWhiteSpace(text)) return;

        string normalized = Normalize(text);
        if (!isFinal && normalized == _latestSpeechText)
            return;

        _latestSpeechText = normalized;
        _latestSpeechTokens = Tokenize(_latestSpeechText);
        _latestSpeechTime = Time.time;
        _lastSpeechEventTime = _latestSpeechTime;
        _latestSpeechIsFinal = isFinal;
        speechEventCount++;

        if (debugLogs)
            Debug.Log("[KaraokeFlow] Speech(" + (isFinal ? "final" : "partial") + ")=\"" + _latestSpeechText + "\"");

        if (!prioritizeSpeechRecognition)
            TryResolveDecision();
    }

    private void OnFluencyResult(bool isFluent)
    {
        if (prioritizeSpeechRecognition) return;

        _hasPendingFluency = true;
        _pendingFluent = isFluent;
        _pendingFluencyTime = Time.time;
        fluencyEventCount++;

        TryResolveDecision();
    }

    private void TryResolveFromSpeechOnly()
    {
        if (!prioritizeSpeechRecognition || paper == null) return;
        if (Time.time < _ignoreUntil) return;
        if (_latestSpeechTokens == null || _latestSpeechTokens.Length == 0) return;

        string expected = Normalize(paper.GetCurrentWord());
        if (string.IsNullOrEmpty(expected))
        {
            ClearPendingWrongEvidence();
            return;
        }

        if (ShouldSuppressTrailingFinal(_latestSpeechText))
        {
            suppressedTrailingFinalCount++;
            if (debugLogs)
                Debug.Log("[KaraokeFlow] Suppressed trailing final phrase=\"" + _latestSpeechText + "\"");
            lastDecisionReason = "suppressed-trailing-final";
            ClearSpeechCache();
            ClearFluencyCache();
            return;
        }

        bool canMatchFromThisEvent = _latestSpeechIsFinal || acceptMatchFromFinalOrPartial;
        bool wordMatches = canMatchFromThisEvent && ContainsTokenMatch(_latestSpeechTokens, expected, _latestSpeechIsFinal);

        if (wordMatches)
        {
            if (Time.time - _lastAdvanceTime < minAdvanceIntervalSeconds) return;
            paper.MarkFluent();
            RememberAcceptedSpeech(_latestSpeechText, _latestSpeechIsFinal);
            ClearPendingWrongEvidence();
            decisionCount++;
            lastDecisionReason = "stt-direct-accepted";
            EmitDecision(lastDecisionReason, true, expected);
            _lastAdvanceTime = Time.time;
            if (debugLogs)
                Debug.Log("[KaraokeFlow] STT direct accept expected=\"" + expected + "\" phrase=\"" + _latestSpeechText + "\"");
            ClearSpeechCache();
            ClearFluencyCache();
            return;
        }

        if (IsLowSignalWrongWord(_latestSpeechTokens, expected))
        {
            ignoredLowSignalCount++;
            lastDecisionReason = "ignored-low-signal";
            if (debugLogs)
                Debug.Log("[KaraokeFlow] Ignored low-signal wrong-word phrase=\"" + _latestSpeechText + "\"");
            ClearSpeechCache();
            ClearFluencyCache();
            return;
        }

        bool fromFiller = fillerFirstPenalty && ContainsFillerToken(_latestSpeechTokens);
        bool committed = RegisterWrongEvidence(expected, _latestSpeechIsFinal, fromFiller);
        if (committed) return;

        ClearSpeechCache();
        ClearFluencyCache();
    }

    private bool RegisterWrongEvidence(string expected, bool isFinal, bool fromFiller)
    {
        if (string.IsNullOrEmpty(expected)) return false;
        EnsureWrongEvidenceExpected(expected);

        if (!wrongCommitRequiresEvidence)
        {
            CommitWrongDecision("wrong-word");
            return true;
        }

        bool canCountEvidence = isFinal || !wrongWordRequiresFinalResult;
        if (fromFiller && fillerRequiresFinalEvidence && !isFinal)
            canCountEvidence = false;

        if (!canCountEvidence)
        {
            lastDecisionReason = fromFiller ? "filler-evidence-pending" : "wrong-evidence-pending";
            if (debugLogs)
                Debug.Log("[KaraokeFlow] Pending mismatch evidence (" + (fromFiller ? "filler" : "word") + ", partial).");
            return false;
        }

        float now = Time.time;
        if (_pendingWrongEvidenceCount <= 0 || now - _firstWrongEvidenceTime > wrongEvidenceWindowSeconds)
        {
            _pendingWrongEvidenceCount = 0;
            _firstWrongEvidenceTime = now;
        }

        _pendingWrongEvidenceCount++;
        pendingWrongEvidenceCount = _pendingWrongEvidenceCount;
        _pendingWrongExpectedWord = expected;
        _lastSpeechEventTime = now;

        if (_pendingWrongEvidenceCount >= Mathf.Max(1, wrongEvidenceFinalCount))
        {
            CommitWrongDecision("wrong-word-evidence");
            return true;
        }

        lastDecisionReason = fromFiller ? "filler-evidence-pending" : "wrong-evidence-pending";
        if (debugLogs)
            Debug.Log("[KaraokeFlow] Pending mismatch evidence count=" + _pendingWrongEvidenceCount + " expected=\"" + expected + "\"");
        return false;
    }

    private void TryCommitPendingWrongBySilence()
    {
        if (!wrongCommitRequiresEvidence) return;
        if (_pendingWrongEvidenceCount <= 0) return;
        if (paper == null) return;
        if (Time.time < _ignoreUntil) return;

        string expected = Normalize(paper.GetCurrentWord());
        if (string.IsNullOrEmpty(expected) || expected != _pendingWrongExpectedWord)
        {
            ClearPendingWrongEvidence();
            return;
        }

        float evidenceAge = Time.time - _firstWrongEvidenceTime;
        if (evidenceAge > wrongEvidenceWindowSeconds)
        {
            ClearPendingWrongEvidence();
            return;
        }

        float silenceAge = Time.time - _lastSpeechEventTime;
        if (silenceAge < wrongCommitSilenceSeconds)
            return;

        CommitWrongDecision("wrong-word-silence");
    }

    private void EnsureWrongEvidenceExpected(string expected)
    {
        if (string.IsNullOrEmpty(_pendingWrongExpectedWord))
        {
            _pendingWrongExpectedWord = expected;
            return;
        }

        if (_pendingWrongExpectedWord != expected)
        {
            ClearPendingWrongEvidence();
            _pendingWrongExpectedWord = expected;
        }
    }

    private void ClearPendingWrongEvidence()
    {
        _pendingWrongEvidenceCount = 0;
        pendingWrongEvidenceCount = 0;
        _firstWrongEvidenceTime = -999f;
        _pendingWrongExpectedWord = "";
    }

    private void CommitWrongDecision(string reason)
    {
        if (paper == null) return;
        string expected = Normalize(paper.GetCurrentWord());

        paper.MarkStutter();
        decisionCount++;
        lastDecisionReason = reason;
        EmitDecision(lastDecisionReason, false, expected);
        if (debugLogs)
            Debug.Log("[KaraokeFlow] STT wrong commit reason=\"" + reason + "\" phrase=\"" + _latestSpeechText + "\"");

        ClearPendingWrongEvidence();
        ClearSpeechCache();
        ClearFluencyCache();
    }

    private void TryResolveDecision()
    {
        if (paper == null) return;
        if (string.IsNullOrEmpty(_latestSpeechText) && !_hasPendingFluency) return;

        // Prevent "instant red" right after scene load
        if (Time.time < _ignoreUntil)
        {
            if (debugLogs)
                Debug.Log("[KaraokeFlow] Ignored decision during startup grace period.");
            return;
        }

        bool usedFallbackFluency = false;

        if (!_hasPendingFluency)
        {
            if (string.IsNullOrEmpty(_latestSpeechText))
                return;

            if (requireFluencyForDecision)
                return;

            if (!_latestSpeechIsFinal)
            {
                float speechAge = Time.time - _latestSpeechTime;
                if (speechAge < fluentFallbackDelaySeconds)
                    return;
            }

            _hasPendingFluency = true;
            _pendingFluent = true;
            _pendingFluencyTime = Time.time;
            usedFallbackFluency = true;
            fallbackDecisionCount++;

            if (debugLogs)
                Debug.Log("[KaraokeFlow] Using fluent fallback (no YinHmm result in time).");
        }

        if (string.IsNullOrEmpty(_latestSpeechText))
            return;

        float gap = Mathf.Abs(_pendingFluencyTime - _latestSpeechTime);
        if (gap > matchWindowSeconds)
        {
            if (debugLogs)
                Debug.Log("[KaraokeFlow] Waiting for closer event pair. gap=" + gap.ToString("0.00") + "s");

            // Keep the newest signal and drop the stale one.
            if (_pendingFluencyTime < _latestSpeechTime)
                ClearFluencyCache();
            else
                ClearSpeechCache();

            lastDecisionReason = "stale-pair-gap";
            return;
        }

        string expected = Normalize(paper.GetCurrentWord());
        if (string.IsNullOrEmpty(expected))
        {
            if (debugLogs)
                Debug.Log("[KaraokeFlow] No expected word (song is likely complete).");
            lastDecisionReason = "no-expected-word";
            ClearSpeechCache();
            ClearFluencyCache();
            return;
        }

        if (_latestSpeechTokens.Length == 0)
        {
            if (debugLogs)
                Debug.Log("[KaraokeFlow] Reject: recognized text had no tokens.");
            lastDecisionReason = "no-speech-tokens";
            ClearSpeechCache();
            ClearFluencyCache();
            return;
        }

        // Android recognizers often return phrases; accept expected token anywhere.
        string heard = _latestSpeechTokens[0];
        bool wordMatches = ContainsToken(_latestSpeechTokens, expected);

        if (debugLogs)
        {
            Debug.Log(
                "[KaraokeFlow] Decision expected=\"" + expected +
                "\" heard=\"" + heard +
                "\" fluent=" + _pendingFluent +
                " fallback=" + usedFallbackFluency +
                " phrase=\"" + _latestSpeechText + "\"");
        }

        if (!wordMatches)
        {
            paper.MarkStutter(); // wrong word -> red
            decisionCount++;
            if (debugLogs)
                Debug.Log("[KaraokeFlow] Reject: expected word not matched in strict order.");
            lastDecisionReason = "wrong-word";
            EmitDecision(lastDecisionReason, false, expected);
            ClearSpeechCache();  // force a new recognition for retry
            ClearFluencyCache();
            return;
        }

        if (_pendingFluent) paper.MarkFluent();
        else paper.MarkStutter(); // stutter -> red
        decisionCount++;
        lastDecisionReason = _pendingFluent ? "accepted-fluent" : "accepted-stutter";
        EmitDecision(lastDecisionReason, _pendingFluent, expected);

        if (debugLogs)
            Debug.Log("[KaraokeFlow] " + (_pendingFluent ? "Accepted fluent word." : "Accepted word but marked stutter."));

        ClearSpeechCache(); // consume this recognition so it won't affect next word
        ClearFluencyCache();
    }

    private void ClearSpeechCache()
    {
        _latestSpeechText = "";
        _latestSpeechTokens = Array.Empty<string>();
        _latestSpeechTime = -999f;
        _latestSpeechIsFinal = false;
    }

    private void ClearFluencyCache()
    {
        _hasPendingFluency = false;
        _pendingFluent = false;
        _pendingFluencyTime = -999f;
    }

    private static string Normalize(string s)
    {
        s = s.ToLower().Trim();

        char[] arr = s.ToCharArray();
        for (int i = 0; i < arr.Length; i++)
        {
            char c = arr[i];
            if (!char.IsLetterOrDigit(c) && c != ' ') arr[i] = ' ';
        }

        return CollapseWhitespace(new string(arr));
    }

    private static string[] Tokenize(string normalizedText)
    {
        if (string.IsNullOrEmpty(normalizedText))
            return Array.Empty<string>();

        return normalizedText.Split(new char[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
    }

    private static string CollapseWhitespace(string input)
    {
        if (string.IsNullOrEmpty(input)) return "";

        string[] parts = input.Split(new char[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
        return string.Join(" ", parts);
    }

    private void RememberAcceptedSpeech(string normalizedSpeech, bool isFinal)
    {
        _lastAcceptedSpeechText = normalizedSpeech ?? "";
        _lastAcceptedAtTime = Time.time;
        _lastAcceptedWasPartial = !isFinal;
    }

    private bool ShouldSuppressTrailingFinal(string currentSpeech)
    {
        if (!suppressTrailingFinalAfterFluent) return false;
        if (!_latestSpeechIsFinal) return false;
        if (!_lastAcceptedWasPartial) return false;
        if (Time.time - _lastAcceptedAtTime > trailingFinalSuppressWindowSeconds) return false;
        if (string.IsNullOrEmpty(_lastAcceptedSpeechText) || string.IsNullOrEmpty(currentSpeech)) return false;

        return IsSameUtteranceCandidate(_lastAcceptedSpeechText, currentSpeech);
    }

    private static bool IsSameUtteranceCandidate(string acceptedSpeech, string currentSpeech)
    {
        if (acceptedSpeech == currentSpeech) return true;

        if (currentSpeech.StartsWith(acceptedSpeech + " ", StringComparison.Ordinal))
            return true;

        if (acceptedSpeech.StartsWith(currentSpeech + " ", StringComparison.Ordinal))
            return true;

        if (!acceptedSpeech.Contains(" ") && !currentSpeech.Contains(" "))
        {
            if (currentSpeech.StartsWith(acceptedSpeech, StringComparison.Ordinal))
                return true;
            if (acceptedSpeech.StartsWith(currentSpeech, StringComparison.Ordinal))
                return true;
        }

        return false;
    }

    private bool IsLowSignalWrongWord(string[] tokens, string expected)
    {
        if (!ignoreLowSignalWrongWord) return false;
        if (tokens == null || tokens.Length == 0) return true;

        int minLen = Mathf.Max(1, minWrongTokenLength);
        bool hasStrongToken = false;

        for (int i = 0; i < tokens.Length; i++)
        {
            string token = tokens[i];
            if (string.IsNullOrEmpty(token)) continue;
            if (token == expected) return false;
            if (token.Length >= minLen) hasStrongToken = true;
        }

        return !hasStrongToken;
    }

    private bool ContainsTokenMatch(string[] tokens, string expected, bool isFinal)
    {
        if (tokens == null || tokens.Length == 0 || string.IsNullOrEmpty(expected))
            return false;

        for (int i = 0; i < tokens.Length; i++)
        {
            if (IsTokenMatch(tokens[i], expected, isFinal)) return true;
        }
        return false;
    }

    private bool IsTokenMatch(string token, string expected, bool isFinal)
    {
        if (string.IsNullOrEmpty(token) || string.IsNullOrEmpty(expected))
            return false;
        if (token == expected)
            return true;

        if (expected.Length <= shortWordHomophoneMaxLength)
        {
            if (AreShortWordEquivalent(token, expected))
            {
                if (token != expected) acceptedHomophoneCount++;
                return true;
            }

            if (strictShortWordMatching)
            {
                if (!isFinal && token.Length >= 2 && expected.StartsWith(token, StringComparison.Ordinal))
                    return true;

                if (!allowFuzzyWordMatch)
                    return false;

                return LevenshteinDistance(token, expected) <= 1;
            }
        }

        if (!allowFuzzyWordMatch)
            return false;

        if (expected.Length >= 4 && (token.StartsWith(expected) || expected.StartsWith(token)))
            return true;

        int maxDistance = expected.Length <= 4 ? 1 : 2;
        return LevenshteinDistance(token, expected) <= maxDistance;
    }

    private bool AreShortWordEquivalent(string token, string expected)
    {
        if (!shortWordUseHomophoneMap) return false;
        if (string.IsNullOrEmpty(token) || string.IsNullOrEmpty(expected)) return false;
        if (expected.Length > shortWordHomophoneMaxLength) return false;

        return CanonicalizeToken(token) == CanonicalizeToken(expected);
    }

    private static string CanonicalizeToken(string token)
    {
        switch (token)
        {
            case "to":
            case "too":
            case "two":
                return "to";
            case "for":
            case "four":
                return "for";
            case "your":
            case "youre":
                return "your";
            case "our":
            case "are":
            case "hour":
                return "our";
            case "we":
            case "wee":
                return "we";
            default:
                return token;
        }
    }

    private static int LevenshteinDistance(string a, string b)
    {
        int[,] d = new int[a.Length + 1, b.Length + 1];
        for (int i = 0; i <= a.Length; i++) d[i, 0] = i;
        for (int j = 0; j <= b.Length; j++) d[0, j] = j;

        for (int i = 1; i <= a.Length; i++)
        {
            for (int j = 1; j <= b.Length; j++)
            {
                int cost = a[i - 1] == b[j - 1] ? 0 : 1;
                d[i, j] = Math.Min(
                    Math.Min(d[i - 1, j] + 1, d[i, j - 1] + 1),
                    d[i - 1, j - 1] + cost);
            }
        }
        return d[a.Length, b.Length];
    }

    private static bool ContainsFillerToken(string[] tokens)
    {
        if (tokens == null || tokens.Length == 0) return false;
        for (int i = 0; i < tokens.Length; i++)
        {
            string t = tokens[i];
            if (t == "uh" || t == "um" || t == "ah" || t == "er" || t == "hmm" || t == "mmm")
                return true;
        }
        return false;
    }

    private static bool ContainsToken(string[] tokens, string expected)
    {
        if (tokens == null || tokens.Length == 0 || string.IsNullOrEmpty(expected))
            return false;

        for (int i = 0; i < tokens.Length; i++)
        {
            if (tokens[i] == expected) return true;
        }
        return false;
    }

    private void EmitDecision(string reason, bool advancedWord, string expectedWord)
    {
        try
        {
            OnDecisionCommitted?.Invoke(reason ?? "", advancedWord, expectedWord ?? "");
        }
        catch (Exception ex)
        {
            Debug.LogWarning("[KaraokeFlow] Decision event handler threw exception: " + ex.Message);
        }
    }

    private void DisableLegacyPipelineComponents()
    {
        int disabled = 0;
        disabled += DisableAll<SpeechModule>();
        disabled += DisableAll<SpeechToFusionBrain>();
        disabled += DisableAll<FusionBrain>();
        disabled += DisableAll<YinGatekeeper>();
        disabled += DisableAllByTypeName("VoskBackend");
        disabled += DisableAllByTypeName("VoskBridge");

        if (debugLogs && disabled > 0)
            Debug.Log("[KaraokeFlow] Disabled legacy components at runtime: " + disabled);
    }

    private void EnforceSttExclusiveMicOwnership()
    {
        string disabledComponents = "";

        if (hmm != null)
        {
            try { hmm.StopEngine(); } catch (Exception ex) { if (debugLogs) Debug.LogWarning("[KaraokeFlow] StopEngine failed: " + ex.Message); }

            if (hmm.enabled)
            {
                hmm.enabled = false;
                AppendDisabledComponent(ref disabledComponents, "YinHmmSpeechEngine");
            }

            VoiceProcessor vp = hmm.voiceProcessor;
            if (vp != null)
            {
                if (vp.IsRecording)
                {
                    try { vp.StopRecording(); } catch (Exception ex) { if (debugLogs) Debug.LogWarning("[KaraokeFlow] VoiceProcessor.StopRecording failed: " + ex.Message); }
                }

                if (vp.enabled)
                {
                    vp.enabled = false;
                    AppendDisabledComponent(ref disabledComponents, "VoiceProcessor");
                }
            }
        }

        if (debugLogs)
        {
            string result = string.IsNullOrEmpty(disabledComponents) ? "none" : disabledComponents;
            Debug.Log("[KaraokeFlow] STT-exclusive mic guard active. Disabled: " + result);
        }
    }

    private static void AppendDisabledComponent(ref string current, string componentName)
    {
        if (string.IsNullOrEmpty(componentName)) return;
        if (string.IsNullOrEmpty(current))
        {
            current = componentName;
            return;
        }

        current += ", " + componentName;
    }

    public bool IsSttExclusiveMicMode => prioritizeSpeechRecognition && forceSttExclusiveMic;

    private int DisableAll<T>() where T : Behaviour
    {
        int disabled = 0;
        T[] components = FindObjectsOfType<T>(true);
        for (int i = 0; i < components.Length; i++)
        {
            if (components[i] != null && components[i].enabled)
            {
                components[i].enabled = false;
                disabled++;
            }
        }
        return disabled;
    }

    private int DisableAllByTypeName(string typeName)
    {
        int disabled = 0;
        MonoBehaviour[] components = FindObjectsOfType<MonoBehaviour>(true);
        for (int i = 0; i < components.Length; i++)
        {
            MonoBehaviour c = components[i];
            if (c == null || !c.enabled) continue;
            Type t = c.GetType();
            if (t != null && t.Name == typeName)
            {
                c.enabled = false;
                disabled++;
            }
        }
        return disabled;
    }

    private void EnsureSpeechBridgeAlive()
    {
        if (!keepSpeechBridgeAlive) return;
        if (!prioritizeSpeechRecognition) return;
        if (speech == null) return;
        if (!isActiveAndEnabled) return;
        if (Time.time < _ignoreUntil) return;
        if (Time.time < _nextSpeechBridgeHealthCheckAt) return;

        _nextSpeechBridgeHealthCheckAt = Time.time + Mathf.Max(0.1f, speechBridgeHealthCheckSeconds);

        if (!speech.enabled)
        {
            speech.enabled = true;
            if (debugLogs) Debug.Log("[KaraokeFlow] Re-enabled AndroidSpeechBridge component.");
        }

        if (!speech.IsListening)
        {
            if (debugLogs) Debug.LogWarning("[KaraokeFlow] AndroidSpeechBridge not listening. Restarting listener.");
            speech.StartListening();
        }
    }
}
