using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Networking;

public class SupabaseRestClient : MonoBehaviour
{
    public static SupabaseRestClient Instance
    {
        get
        {
            if (_instance == null)
            {
                _instance = FindObjectOfType<SupabaseRestClient>();
                if (_instance == null)
                {
                    GameObject go = new GameObject("SupabaseRestClient");
                    _instance = go.AddComponent<SupabaseRestClient>();
                }
            }
            return _instance;
        }
    }

    public bool IsConfigured => _isInitialized && _config.IsConfigured;
    public int PendingUploadCount => _pendingUploads.Count;

    public long LastHttpStatusCode { get; private set; }
    public string LastErrorMessage { get; private set; } = "";
    public string LastErrorResponseBody { get; private set; } = "";
    public string LastEndpoint { get; private set; } = "";
    public bool LastUploadSucceeded { get; private set; }

    private static SupabaseRestClient _instance;

    private readonly List<PendingUploadEntry> _pendingUploads = new List<PendingUploadEntry>(64);
    private SupabaseRuntimeConfig _config;
    private string _baseUrl;
    private bool _isProcessingQueue;
    private bool _isInitialized;

    [Serializable]
    private class PendingUploadEntry
    {
        public RunResultDto run;
        public WordAttemptDto[] attempts;
        public string uploaded_run_id;
        public int next_attempt_index;
    }

    [Serializable]
    private class PendingUploadStore
    {
        public PendingUploadEntry[] items;
    }

    [Serializable]
    private class RunResultIdItem
    {
        public string id;
    }

    [Serializable]
    private class RunResultIdArrayWrapper
    {
        public RunResultIdItem[] items;
    }

    [Serializable]
    private class RunResultArrayWrapper
    {
        public RunResultDto[] items;
    }

    [Serializable]
    private class WordAttemptArrayWrapper
    {
        public WordAttemptDto[] items;
    }

    [Serializable]
    private class PersonalDictionaryArrayWrapper
    {
        public PersonalDictionaryEntryDto[] items;
    }

    [Serializable]
    private class RunResultInsertPayload
    {
        public string guest_id;
        public string scene_name;
        public string mode_name;
        public int difficulty;
        public int total_words;
        public int correct_commits;
        public int wrong_commits;
        public int attempts;
        public float accuracy_percent;
        public int first_try_words;
        public float first_try_percent;
        public bool pass;
        public float duration_seconds;
        public string passage_source;
        public string passage_file_name;
        public string passage_file_type;
        public int passage_word_count;
    }

    [Serializable]
    private class RunResultInsertPayloadLegacy
    {
        public string guest_id;
        public string scene_name;
        public int difficulty;
        public int total_words;
        public int correct_commits;
        public int wrong_commits;
        public int attempts;
        public float accuracy_percent;
        public int first_try_words;
        public float first_try_percent;
        public bool pass;
        public float duration_seconds;
    }

    [Serializable]
    private class WordAttemptInsertPayload
    {
        public string run_id;
        public string guest_id;
        public string scene_name;
        public int word_index;
        public string expected_word;
        public string outcome;
        public string decision_reason;
    }

    [Serializable]
    private class PersonalDictionaryUpsertPayload
    {
        public string guest_id;
        public string word;
        public string scene_name;
        public string note;
        public int difficulty_score;
        public bool bookmarked;
    }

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
        if (_isInitialized) return;

        _config = SupabaseClientConfig.ResolveRuntimeConfig();
        _baseUrl = (_config.projectUrl ?? "").Trim().TrimEnd('/');
        SupabaseAnonymousAuthService.Instance.InitializeIfNeeded(_config, GuestIdentityService.EnsureGuestId());
        _isInitialized = true;
        LoadPendingQueue();
    }

    public void RefreshConfig()
    {
        _config = SupabaseClientConfig.ResolveRuntimeConfig();
        _baseUrl = (_config.projectUrl ?? "").Trim().TrimEnd('/');
        SupabaseAnonymousAuthService.Instance.RefreshConfig(_config, GuestIdentityService.EnsureGuestId());
        SupabaseAnonymousAuthService.Instance.EnsureAnonymousSession();
    }

    public void QueueRunUpload(RunResultDto run, List<WordAttemptDto> attempts)
    {
        InitializeIfNeeded();
        if (run == null) return;

        PendingUploadEntry entry = new PendingUploadEntry
        {
            run = run,
            attempts = attempts != null ? attempts.ToArray() : Array.Empty<WordAttemptDto>(),
            uploaded_run_id = "",
            next_attempt_index = 0
        };

        _pendingUploads.Add(entry);
        SavePendingQueue();
        RetryPendingUploads();
    }

    public void RetryPendingUploads()
    {
        InitializeIfNeeded();
        if (_isProcessingQueue) return;
        if (_pendingUploads.Count <= 0) return;
        StartCoroutine(ProcessUploadQueueCoroutine());
    }

    public void TestConnection(Action<bool, string> onDone)
    {
        InitializeIfNeeded();
        StartCoroutine(TestConnectionCoroutine(onDone));
    }

    public void FetchRecentRuns(string sceneFilter, int limit, Action<List<RunResultDto>, string> onDone)
    {
        InitializeIfNeeded();
        StartCoroutine(FetchRecentRunsCoroutine(sceneFilter, limit, onDone));
    }

    public void FetchRecentWordAttempts(int limit, Action<List<WordAttemptDto>, string> onDone)
    {
        InitializeIfNeeded();
        StartCoroutine(FetchRecentWordAttemptsCoroutine(limit, onDone));
    }

    public void FetchPersonalDictionary(int limit, Action<List<PersonalDictionaryEntryDto>, string> onDone)
    {
        InitializeIfNeeded();
        StartCoroutine(FetchPersonalDictionaryCoroutine(limit, onDone));
    }

    public void UpsertPersonalDictionary(PersonalDictionaryEntryDto entry, Action<bool, string> onDone)
    {
        InitializeIfNeeded();
        StartCoroutine(UpsertPersonalDictionaryCoroutine(entry, onDone));
    }

    public void DeletePersonalDictionaryWord(string word, Action<bool, string> onDone)
    {
        InitializeIfNeeded();
        StartCoroutine(DeletePersonalDictionaryWordCoroutine(word, onDone));
    }

    public void DeleteCloudHistoryForGuest(Action<bool, string> onDone)
    {
        InitializeIfNeeded();
        StartCoroutine(DeleteCloudHistoryForGuestCoroutine(onDone));
    }

    private IEnumerator ProcessUploadQueueCoroutine()
    {
        _isProcessingQueue = true;

        while (_pendingUploads.Count > 0)
        {
            PendingUploadEntry entry = _pendingUploads[0];
            bool succeeded = false;
            yield return UploadEntryWithRetryCoroutine(entry, ok => succeeded = ok);

            if (succeeded)
            {
                _pendingUploads.RemoveAt(0);
                SavePendingQueue();
                continue;
            }

            // Stop to avoid tight retry loops; user can retry from Settings.
            break;
        }

        _isProcessingQueue = false;
    }

    private IEnumerator UploadEntryWithRetryCoroutine(PendingUploadEntry entry, Action<bool> onDone)
    {
        if (!_config.IsConfigured)
        {
            RecordCustomFailure("(config)", 0, "Supabase not configured", "");
            onDone?.Invoke(false);
            yield break;
        }

        int maxAttempts = Mathf.Max(1, _config.maxRetryAttempts);
        float baseDelay = Mathf.Max(0.1f, _config.baseRetryDelaySeconds);

        for (int attempt = 0; attempt < maxAttempts; attempt++)
        {
            bool ok = false;
            yield return UploadEntryOnceCoroutine(entry, result => ok = result);

            if (ok)
            {
                onDone?.Invoke(true);
                yield break;
            }

            if (attempt < maxAttempts - 1)
            {
                float delay = baseDelay * Mathf.Pow(2f, attempt);
                yield return new WaitForSeconds(delay);
            }
        }

        onDone?.Invoke(false);
    }

    private IEnumerator UploadEntryOnceCoroutine(PendingUploadEntry entry, Action<bool> onDone)
    {
        if (entry == null || entry.run == null)
        {
            onDone?.Invoke(true);
            yield break;
        }

        string runId = entry.uploaded_run_id;
        if (string.IsNullOrEmpty(runId))
        {
            string runBody = JsonUtility.ToJson(ToRunResultInsertPayload(entry.run));
            string runUrl = _baseUrl + "/rest/v1/run_results?select=id";
            using (UnityWebRequest req = CreateJsonRequest(runUrl, UnityWebRequest.kHttpVerbPOST, runBody))
            {
                req.SetRequestHeader("Prefer", "return=representation");
                yield return req.SendWebRequest();
                bool insertOk = ProcessRequestResult(req, runUrl, "insert run_results");
                if (!insertOk && LooksLikeRunMetadataSchemaMismatch(SafeResponseBody(req)))
                {
                    string legacyBody = JsonUtility.ToJson(ToRunResultInsertPayloadLegacy(entry.run));
                    using (UnityWebRequest legacyReq = CreateJsonRequest(runUrl, UnityWebRequest.kHttpVerbPOST, legacyBody))
                    {
                        legacyReq.SetRequestHeader("Prefer", "return=representation");
                        yield return legacyReq.SendWebRequest();
                        if (!ProcessRequestResult(legacyReq, runUrl, "insert run_results (legacy payload fallback)"))
                        {
                            onDone?.Invoke(false);
                            yield break;
                        }

                        runId = ExtractInsertedRunId(legacyReq.downloadHandler.text);
                    }
                }
                else if (!insertOk)
                {
                    onDone?.Invoke(false);
                    yield break;
                }
                else
                {
                    runId = ExtractInsertedRunId(req.downloadHandler.text);
                }

                if (string.IsNullOrEmpty(runId))
                {
                    RecordCustomFailure(runUrl, 0, "Insert run_results returned no id", "");
                    onDone?.Invoke(false);
                    yield break;
                }

                entry.uploaded_run_id = runId;
                SavePendingQueue();
            }
        }

        if (entry.attempts == null || entry.attempts.Length == 0)
        {
            onDone?.Invoke(true);
            yield break;
        }

        int startIndex = Mathf.Clamp(entry.next_attempt_index, 0, entry.attempts.Length);
        for (int i = startIndex; i < entry.attempts.Length; i++)
        {
            WordAttemptDto attemptDto = entry.attempts[i];
            if (attemptDto == null) continue;

            attemptDto.run_id = runId;
            attemptDto.guest_id = entry.run.guest_id;
            attemptDto.scene_name = entry.run.scene_name;

            string body = JsonUtility.ToJson(ToWordAttemptInsertPayload(attemptDto));
            string url = _baseUrl + "/rest/v1/word_attempts";
            using (UnityWebRequest req = CreateJsonRequest(url, UnityWebRequest.kHttpVerbPOST, body))
            {
                yield return req.SendWebRequest();
                if (!ProcessRequestResult(req, url, "insert word_attempts"))
                {
                    onDone?.Invoke(false);
                    yield break;
                }
            }

            entry.next_attempt_index = i + 1;
            SavePendingQueue();
        }

        onDone?.Invoke(true);
    }

    private IEnumerator TestConnectionCoroutine(Action<bool, string> onDone)
    {
        if (!_config.IsConfigured)
        {
            RecordCustomFailure("(config)", 0, "Supabase not configured", "");
            onDone?.Invoke(false, LastErrorMessage);
            yield break;
        }

        string url = _baseUrl + "/rest/v1/run_results?select=id&limit=1";
        using (UnityWebRequest req = CreateJsonRequest(url, UnityWebRequest.kHttpVerbGET, null))
        {
            yield return req.SendWebRequest();
            bool ok = ProcessRequestResult(req, url, "test connection");
            onDone?.Invoke(ok, ok ? "Connected" : LastErrorMessage);
        }
    }

    private IEnumerator FetchRecentRunsCoroutine(string sceneFilter, int limit, Action<List<RunResultDto>, string> onDone)
    {
        if (!_config.IsConfigured)
        {
            RecordCustomFailure("(config)", 0, "Supabase not configured", "");
            onDone?.Invoke(new List<RunResultDto>(), LastErrorMessage);
            yield break;
        }

        int clampedLimit = Mathf.Clamp(limit, 1, 200);
        string guestId = GuestIdentityService.EnsureGuestId();
        string url = _baseUrl + "/rest/v1/run_results?select=id,guest_id,scene_name,mode_name,difficulty,total_words,correct_commits,wrong_commits,attempts,accuracy_percent,first_try_words,first_try_percent,pass,duration_seconds,passage_source,passage_file_name,passage_file_type,passage_word_count,completed_at&guest_id=eq." +
                     UnityWebRequest.EscapeURL(guestId) + "&order=completed_at.desc&limit=" + clampedLimit;
        if (!string.IsNullOrWhiteSpace(sceneFilter) && !sceneFilter.Equals("all", StringComparison.OrdinalIgnoreCase))
        {
            url += "&scene_name=eq." + UnityWebRequest.EscapeURL(sceneFilter.Trim());
        }

        using (UnityWebRequest req = CreateJsonRequest(url, UnityWebRequest.kHttpVerbGET, null))
        {
            yield return req.SendWebRequest();
            if (!ProcessRequestResult(req, url, "fetch run_results"))
            {
                onDone?.Invoke(new List<RunResultDto>(), LastErrorMessage);
                yield break;
            }

            RunResultDto[] parsed = ParseRunResultArray(req.downloadHandler.text);
            onDone?.Invoke(new List<RunResultDto>(parsed), "");
        }
    }

    private IEnumerator FetchRecentWordAttemptsCoroutine(int limit, Action<List<WordAttemptDto>, string> onDone)
    {
        if (!_config.IsConfigured)
        {
            RecordCustomFailure("(config)", 0, "Supabase not configured", "");
            onDone?.Invoke(new List<WordAttemptDto>(), LastErrorMessage);
            yield break;
        }

        int clampedLimit = Mathf.Clamp(limit, 1, 1000);
        string guestId = GuestIdentityService.EnsureGuestId();
        string url = _baseUrl + "/rest/v1/word_attempts?select=expected_word,outcome,scene_name,word_index,decision_reason,created_at&guest_id=eq." +
                     UnityWebRequest.EscapeURL(guestId) + "&order=created_at.desc&limit=" + clampedLimit;

        using (UnityWebRequest req = CreateJsonRequest(url, UnityWebRequest.kHttpVerbGET, null))
        {
            yield return req.SendWebRequest();
            if (!ProcessRequestResult(req, url, "fetch word_attempts"))
            {
                onDone?.Invoke(new List<WordAttemptDto>(), LastErrorMessage);
                yield break;
            }

            WordAttemptDto[] parsed = ParseWordAttemptArray(req.downloadHandler.text);
            onDone?.Invoke(new List<WordAttemptDto>(parsed), "");
        }
    }

    private IEnumerator FetchPersonalDictionaryCoroutine(int limit, Action<List<PersonalDictionaryEntryDto>, string> onDone)
    {
        if (!_config.IsConfigured)
        {
            RecordCustomFailure("(config)", 0, "Supabase not configured", "");
            onDone?.Invoke(new List<PersonalDictionaryEntryDto>(), LastErrorMessage);
            yield break;
        }

        int clampedLimit = Mathf.Clamp(limit, 1, 1000);
        string guestId = GuestIdentityService.EnsureGuestId();
        string url = _baseUrl + "/rest/v1/personal_dictionary?select=id,guest_id,word,scene_name,note,difficulty_score,bookmarked,created_at,updated_at&guest_id=eq." +
                     UnityWebRequest.EscapeURL(guestId) + "&order=updated_at.desc&limit=" + clampedLimit;

        using (UnityWebRequest req = CreateJsonRequest(url, UnityWebRequest.kHttpVerbGET, null))
        {
            yield return req.SendWebRequest();
            if (!ProcessRequestResult(req, url, "fetch personal_dictionary"))
            {
                onDone?.Invoke(new List<PersonalDictionaryEntryDto>(), LastErrorMessage);
                yield break;
            }

            PersonalDictionaryEntryDto[] parsed = ParsePersonalDictionaryArray(req.downloadHandler.text);
            onDone?.Invoke(new List<PersonalDictionaryEntryDto>(parsed), "");
        }
    }

    private IEnumerator UpsertPersonalDictionaryCoroutine(PersonalDictionaryEntryDto entry, Action<bool, string> onDone)
    {
        if (!_config.IsConfigured)
        {
            RecordCustomFailure("(config)", 0, "Supabase not configured", "");
            onDone?.Invoke(false, LastErrorMessage);
            yield break;
        }

        if (entry == null || string.IsNullOrWhiteSpace(entry.word))
        {
            onDone?.Invoke(false, "Word is required.");
            yield break;
        }

        PersonalDictionaryUpsertPayload payload = ToPersonalDictionaryUpsertPayload(entry);
        payload.guest_id = GuestIdentityService.EnsureGuestId();
        string body = JsonUtility.ToJson(payload);
        string url = _baseUrl + "/rest/v1/personal_dictionary?on_conflict=guest_id,word";

        using (UnityWebRequest req = CreateJsonRequest(url, UnityWebRequest.kHttpVerbPOST, body))
        {
            req.SetRequestHeader("Prefer", "resolution=merge-duplicates,return=representation");
            yield return req.SendWebRequest();
            if (!ProcessRequestResult(req, url, "upsert personal_dictionary"))
            {
                onDone?.Invoke(false, LastErrorMessage);
                yield break;
            }
        }

        onDone?.Invoke(true, "");
    }

    private IEnumerator DeletePersonalDictionaryWordCoroutine(string word, Action<bool, string> onDone)
    {
        if (!_config.IsConfigured)
        {
            RecordCustomFailure("(config)", 0, "Supabase not configured", "");
            onDone?.Invoke(false, LastErrorMessage);
            yield break;
        }

        if (string.IsNullOrWhiteSpace(word))
        {
            onDone?.Invoke(false, "Word is required.");
            yield break;
        }

        string guestId = GuestIdentityService.EnsureGuestId();
        string url = _baseUrl + "/rest/v1/personal_dictionary?guest_id=eq." + UnityWebRequest.EscapeURL(guestId) +
                     "&word=eq." + UnityWebRequest.EscapeURL(word.Trim().ToLowerInvariant());

        using (UnityWebRequest req = CreateJsonRequest(url, UnityWebRequest.kHttpVerbDELETE, null))
        {
            req.SetRequestHeader("Prefer", "return=minimal");
            yield return req.SendWebRequest();
            if (!ProcessRequestResult(req, url, "delete personal_dictionary"))
            {
                onDone?.Invoke(false, LastErrorMessage);
                yield break;
            }
        }

        onDone?.Invoke(true, "");
    }

    private IEnumerator DeleteCloudHistoryForGuestCoroutine(Action<bool, string> onDone)
    {
        if (!_config.IsConfigured)
        {
            RecordCustomFailure("(config)", 0, "Supabase not configured", "");
            onDone?.Invoke(false, LastErrorMessage);
            yield break;
        }

        string guestId = GuestIdentityService.EnsureGuestId();
        string url = _baseUrl + "/rest/v1/run_results?guest_id=eq." + UnityWebRequest.EscapeURL(guestId);
        using (UnityWebRequest req = CreateJsonRequest(url, "DELETE", null))
        {
            req.SetRequestHeader("Prefer", "return=minimal");
            yield return req.SendWebRequest();
            if (!ProcessRequestResult(req, url, "delete run_results"))
            {
                onDone?.Invoke(false, LastErrorMessage);
                yield break;
            }
        }

        onDone?.Invoke(true, "");
    }

    private UnityWebRequest CreateJsonRequest(string url, string method, string jsonBody)
    {
        UnityWebRequest req = new UnityWebRequest(url, method);
        req.downloadHandler = new DownloadHandlerBuffer();
        if (!string.IsNullOrEmpty(jsonBody))
            req.uploadHandler = new UploadHandlerRaw(System.Text.Encoding.UTF8.GetBytes(jsonBody));

        req.timeout = 20;
        req.SetRequestHeader("Content-Type", "application/json");

        string key = (_config.anonKey ?? "").Trim();
        req.SetRequestHeader("apikey", key);
        string authToken = SupabaseAnonymousAuthService.Instance.AccessToken;
        if (!string.IsNullOrWhiteSpace(authToken))
            req.SetRequestHeader("Authorization", "Bearer " + authToken.Trim());
        else if (ShouldSendBearerHeader(key))
            req.SetRequestHeader("Authorization", "Bearer " + key);

        req.SetRequestHeader("x-guest-id", GuestIdentityService.EnsureGuestId());
        return req;
    }

    private bool ProcessRequestResult(UnityWebRequest req, string endpoint, string operation)
    {
        bool success = IsSuccess(req);

        LastEndpoint = endpoint ?? "";
        LastHttpStatusCode = req != null ? req.responseCode : 0;
        LastUploadSucceeded = success;

        if (success)
        {
            LastErrorMessage = "";
            LastErrorResponseBody = "";
            return true;
        }

        LastErrorMessage = BuildFailureSummary(req);
        LastErrorResponseBody = SafeResponseBody(req);

        string bodySnippet = Truncate(LastErrorResponseBody, 220);
        Debug.LogWarning("[SupabaseRestClient] " + operation + " failed. status=" + LastHttpStatusCode + " endpoint=" + LastEndpoint + " error=" + LastErrorMessage + (string.IsNullOrEmpty(bodySnippet) ? "" : " body=" + bodySnippet));
        return false;
    }

    private void RecordCustomFailure(string endpoint, long statusCode, string message, string responseBody)
    {
        LastEndpoint = endpoint ?? "";
        LastHttpStatusCode = statusCode;
        LastUploadSucceeded = false;
        LastErrorMessage = message ?? "Unknown Supabase error";
        LastErrorResponseBody = responseBody ?? "";

        string bodySnippet = Truncate(LastErrorResponseBody, 220);
        Debug.LogWarning("[SupabaseRestClient] " + LastErrorMessage + " status=" + LastHttpStatusCode + " endpoint=" + LastEndpoint + (string.IsNullOrEmpty(bodySnippet) ? "" : " body=" + bodySnippet));
    }

    private static bool ShouldSendBearerHeader(string key)
    {
        if (IsPublishableKey(key))
            return false;

        return IsJwtLikeKey(key);
    }

    private static bool IsPublishableKey(string key)
    {
        return !string.IsNullOrWhiteSpace(key) && key.TrimStart().StartsWith("sb_publishable_", StringComparison.Ordinal);
    }

    private static bool IsJwtLikeKey(string key)
    {
        return !string.IsNullOrWhiteSpace(key) && key.TrimStart().StartsWith("eyJ", StringComparison.Ordinal);
    }

    private static string BuildFailureSummary(UnityWebRequest req)
    {
        if (req == null)
            return "No response";

        long code = req.responseCode;
        string error = req.error ?? "";
        if (code > 0)
        {
            if (string.IsNullOrWhiteSpace(error))
                return "HTTP " + code;
            return "HTTP " + code + " - " + error;
        }

        return string.IsNullOrWhiteSpace(error) ? "Network error" : error;
    }

    private static string SafeResponseBody(UnityWebRequest req)
    {
        if (req == null || req.downloadHandler == null)
            return "";

        string body = req.downloadHandler.text;
        return string.IsNullOrWhiteSpace(body) ? "" : body.Trim();
    }

    private static string Truncate(string input, int maxLength)
    {
        if (string.IsNullOrEmpty(input) || input.Length <= maxLength)
            return input ?? "";
        return input.Substring(0, maxLength) + "...";
    }

    private static bool IsSuccess(UnityWebRequest request)
    {
#if UNITY_2020_2_OR_NEWER
        return request.result == UnityWebRequest.Result.Success;
#else
        return !request.isNetworkError && !request.isHttpError;
#endif
    }

    private static string ExtractInsertedRunId(string json)
    {
        RunResultIdArrayWrapper wrapper = ParseArrayWrapper<RunResultIdArrayWrapper>(json);
        if (wrapper == null || wrapper.items == null || wrapper.items.Length == 0)
            return "";
        return wrapper.items[0] != null ? wrapper.items[0].id : "";
    }

    private static RunResultDto[] ParseRunResultArray(string json)
    {
        RunResultArrayWrapper wrapper = ParseArrayWrapper<RunResultArrayWrapper>(json);
        return wrapper != null && wrapper.items != null ? wrapper.items : Array.Empty<RunResultDto>();
    }

    private static WordAttemptDto[] ParseWordAttemptArray(string json)
    {
        WordAttemptArrayWrapper wrapper = ParseArrayWrapper<WordAttemptArrayWrapper>(json);
        return wrapper != null && wrapper.items != null ? wrapper.items : Array.Empty<WordAttemptDto>();
    }

    private static PersonalDictionaryEntryDto[] ParsePersonalDictionaryArray(string json)
    {
        PersonalDictionaryArrayWrapper wrapper = ParseArrayWrapper<PersonalDictionaryArrayWrapper>(json);
        return wrapper != null && wrapper.items != null ? wrapper.items : Array.Empty<PersonalDictionaryEntryDto>();
    }

    private static TWrapper ParseArrayWrapper<TWrapper>(string json) where TWrapper : class
    {
        string payload = string.IsNullOrWhiteSpace(json) ? "[]" : json;
        string wrapped = "{\"items\":" + payload + "}";
        return JsonUtility.FromJson<TWrapper>(wrapped);
    }

    private static RunResultInsertPayload ToRunResultInsertPayload(RunResultDto dto)
    {
        if (dto == null) return null;
        string cloudSceneName = BuildCloudSceneName(dto.scene_name, dto.difficulty, dto.mode_name);
        return new RunResultInsertPayload
        {
            guest_id = dto.guest_id,
            scene_name = cloudSceneName,
            mode_name = dto.mode_name,
            difficulty = dto.difficulty,
            total_words = dto.total_words,
            correct_commits = dto.correct_commits,
            wrong_commits = dto.wrong_commits,
            attempts = dto.attempts,
            accuracy_percent = dto.accuracy_percent,
            first_try_words = dto.first_try_words,
            first_try_percent = dto.first_try_percent,
            pass = dto.pass,
            duration_seconds = dto.duration_seconds,
            passage_source = dto.passage_source,
            passage_file_name = dto.passage_file_name,
            passage_file_type = dto.passage_file_type,
            passage_word_count = dto.passage_word_count
        };
    }

    private static RunResultInsertPayloadLegacy ToRunResultInsertPayloadLegacy(RunResultDto dto)
    {
        if (dto == null) return null;
        string cloudSceneName = BuildCloudSceneName(dto.scene_name, dto.difficulty, dto.mode_name);
        return new RunResultInsertPayloadLegacy
        {
            guest_id = dto.guest_id,
            scene_name = cloudSceneName,
            difficulty = dto.difficulty,
            total_words = dto.total_words,
            correct_commits = dto.correct_commits,
            wrong_commits = dto.wrong_commits,
            attempts = dto.attempts,
            accuracy_percent = dto.accuracy_percent,
            first_try_words = dto.first_try_words,
            first_try_percent = dto.first_try_percent,
            pass = dto.pass,
            duration_seconds = dto.duration_seconds
        };
    }

    private static string BuildCloudSceneName(string rawSceneName, int difficulty, string modeName)
    {
        if (!string.IsNullOrWhiteSpace(modeName) &&
            modeName.IndexOf("Mode-", StringComparison.OrdinalIgnoreCase) >= 0)
        {
            return modeName.Trim();
        }

        string difficultyPrefix = difficulty <= 0 ? "EasyMode" : difficulty == 1 ? "MediumMode" : "HardMode";
        string sceneToken = SceneToken(rawSceneName);
        return difficultyPrefix + "-" + sceneToken;
    }

    private static string SceneToken(string rawSceneName)
    {
        if (string.IsNullOrWhiteSpace(rawSceneName))
            return "Auditorium";

        if (string.Equals(rawSceneName, GameFlowConfig.AuditoriumScene, StringComparison.OrdinalIgnoreCase))
            return "Auditorium";
        if (string.Equals(rawSceneName, GameFlowConfig.ClassroomScene, StringComparison.OrdinalIgnoreCase))
            return "Classroom";
        if (string.Equals(rawSceneName, GameFlowConfig.ConferenceRoomScene, StringComparison.OrdinalIgnoreCase))
            return "ConferenceRoom";
        if (string.Equals(rawSceneName, GameFlowConfig.ClassroomPracticeScene, StringComparison.OrdinalIgnoreCase))
            return "ClassroomPractice";

        return rawSceneName.Replace(" ", string.Empty).Trim();
    }

    private static bool LooksLikeRunMetadataSchemaMismatch(string responseBody)
    {
        if (string.IsNullOrWhiteSpace(responseBody))
            return false;

        string lower = responseBody.ToLowerInvariant();
        if (!lower.Contains("column") || !lower.Contains("does not exist"))
            return false;

        return lower.Contains("mode_name") ||
               lower.Contains("passage_source") ||
               lower.Contains("passage_file_name") ||
               lower.Contains("passage_file_type") ||
               lower.Contains("passage_word_count");
    }

    private static WordAttemptInsertPayload ToWordAttemptInsertPayload(WordAttemptDto dto)
    {
        if (dto == null) return null;
        return new WordAttemptInsertPayload
        {
            run_id = dto.run_id,
            guest_id = dto.guest_id,
            scene_name = dto.scene_name,
            word_index = dto.word_index,
            expected_word = dto.expected_word,
            outcome = dto.outcome,
            decision_reason = dto.decision_reason
        };
    }

    private static PersonalDictionaryUpsertPayload ToPersonalDictionaryUpsertPayload(PersonalDictionaryEntryDto dto)
    {
        if (dto == null) return null;
        return new PersonalDictionaryUpsertPayload
        {
            guest_id = dto.guest_id,
            word = string.IsNullOrWhiteSpace(dto.word) ? "" : dto.word.Trim().ToLowerInvariant(),
            scene_name = dto.scene_name,
            note = dto.note,
            difficulty_score = dto.difficulty_score,
            bookmarked = dto.bookmarked
        };
    }

    private void SavePendingQueue()
    {
        PendingUploadStore store = new PendingUploadStore
        {
            items = _pendingUploads.ToArray()
        };
        string json = JsonUtility.ToJson(store);
        PlayerPrefs.SetString(GameFlowConfig.PendingUploadQueuePrefKey, json);
        PlayerPrefs.Save();
    }

    private void LoadPendingQueue()
    {
        _pendingUploads.Clear();

        string json = PlayerPrefs.GetString(GameFlowConfig.PendingUploadQueuePrefKey, "");
        if (string.IsNullOrWhiteSpace(json))
            return;

        PendingUploadStore store = JsonUtility.FromJson<PendingUploadStore>(json);
        if (store?.items == null) return;

        for (int i = 0; i < store.items.Length; i++)
        {
            PendingUploadEntry item = store.items[i];
            if (item == null || item.run == null) continue;
            if (item.attempts == null) item.attempts = Array.Empty<WordAttemptDto>();
            _pendingUploads.Add(item);
        }
    }
}



