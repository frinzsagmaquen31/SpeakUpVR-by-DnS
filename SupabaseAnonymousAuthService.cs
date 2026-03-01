using System;
using System.Collections;
using UnityEngine;
using UnityEngine.Networking;

public class SupabaseAnonymousAuthService : MonoBehaviour
{
    private const string AccessTokenPrefKey = "SpeakUpVR_SbAnonAccessToken";
    private const string RefreshTokenPrefKey = "SpeakUpVR_SbAnonRefreshToken";
    private const string ExpiresAtPrefKey = "SpeakUpVR_SbAnonExpiresAt";
    private const string UserIdPrefKey = "SpeakUpVR_SbAnonUserId";

    public static SupabaseAnonymousAuthService Instance
    {
        get
        {
            if (_instance == null)
            {
                _instance = FindObjectOfType<SupabaseAnonymousAuthService>();
                if (_instance == null)
                {
                    GameObject go = new GameObject("SupabaseAnonymousAuthService");
                    _instance = go.AddComponent<SupabaseAnonymousAuthService>();
                }
            }
            return _instance;
        }
    }

    public bool IsSessionReady => !string.IsNullOrWhiteSpace(_accessToken) && GetUnixTime() + 60 < _expiresAtUnix;
    public bool IsSessionInitializing => _isInitializing;
    public string AccessToken => _accessToken ?? "";
    public string AuthUserId => _authUserId ?? "";
    public string LastError => _lastError ?? "";

    private static SupabaseAnonymousAuthService _instance;

    private SupabaseRuntimeConfig _config;
    private string _authBaseUrl = "";
    private string _guestId = "";
    private bool _isInitialized;
    private bool _isInitializing;
    private string _accessToken = "";
    private string _refreshToken = "";
    private long _expiresAtUnix;
    private string _authUserId = "";
    private string _lastError = "";

    [Serializable]
    private class AuthUserPayload
    {
        public string id;
    }

    [Serializable]
    private class AuthSessionPayload
    {
        public string access_token;
        public string refresh_token;
        public int expires_in;
        public long expires_at;
        public AuthUserPayload user;
    }

    [Serializable]
    private class AnonymousSignupPayload
    {
        public AnonymousSignupData data;
    }

    [Serializable]
    private class AnonymousSignupData
    {
        public string guest_id;
    }

    [Serializable]
    private class RefreshTokenPayload
    {
        public string refresh_token;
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
    }

    public void InitializeIfNeeded(SupabaseRuntimeConfig config, string guestId)
    {
        _config = config;
        _authBaseUrl = ((_config.projectUrl ?? "").Trim().TrimEnd('/')) + "/auth/v1";
        _guestId = guestId ?? "";
        LoadStoredSession();

        if (_isInitialized)
            return;

        _isInitialized = true;
        EnsureAnonymousSession();
    }

    public void RefreshConfig(SupabaseRuntimeConfig config, string guestId)
    {
        _config = config;
        _authBaseUrl = ((_config.projectUrl ?? "").Trim().TrimEnd('/')) + "/auth/v1";
        _guestId = guestId ?? "";
    }

    public void EnsureAnonymousSession(Action<bool, string> onDone = null)
    {
        if (_isInitializing)
        {
            onDone?.Invoke(IsSessionReady, LastError);
            return;
        }

        StartCoroutine(EnsureAnonymousSessionCoroutine(onDone));
    }

    public void ClearStoredSession()
    {
        _accessToken = "";
        _refreshToken = "";
        _expiresAtUnix = 0;
        _authUserId = "";
        _lastError = "";

        PlayerPrefs.DeleteKey(AccessTokenPrefKey);
        PlayerPrefs.DeleteKey(RefreshTokenPrefKey);
        PlayerPrefs.DeleteKey(ExpiresAtPrefKey);
        PlayerPrefs.DeleteKey(UserIdPrefKey);
        PlayerPrefs.Save();
    }

    private IEnumerator EnsureAnonymousSessionCoroutine(Action<bool, string> onDone)
    {
        _isInitializing = true;

        if (!_config.IsConfigured)
        {
            _lastError = "Supabase config missing.";
            _isInitializing = false;
            onDone?.Invoke(false, _lastError);
            yield break;
        }

        if (IsSessionReady)
        {
            _isInitializing = false;
            onDone?.Invoke(true, "");
            yield break;
        }

        if (!string.IsNullOrWhiteSpace(_refreshToken))
        {
            bool refreshed = false;
            string refreshError = "";
            yield return RefreshWithTokenCoroutine((ok, err) =>
            {
                refreshed = ok;
                refreshError = err ?? "";
            });

            if (refreshed)
            {
                _lastError = "";
                _isInitializing = false;
                onDone?.Invoke(true, "");
                yield break;
            }

            _lastError = refreshError;
        }

        bool signedUp = false;
        string signupError = "";
        yield return SignUpAnonymouslyCoroutine((ok, err) =>
        {
            signedUp = ok;
            signupError = err ?? "";
        });

        _isInitializing = false;
        _lastError = signedUp ? "" : signupError;
        onDone?.Invoke(signedUp, _lastError);
    }

    private IEnumerator RefreshWithTokenCoroutine(Action<bool, string> onDone)
    {
        string url = _authBaseUrl + "/token?grant_type=refresh_token";
        string body = JsonUtility.ToJson(new RefreshTokenPayload { refresh_token = _refreshToken });
        using (UnityWebRequest req = CreateAuthJsonRequest(url, UnityWebRequest.kHttpVerbPOST, body))
        {
            yield return req.SendWebRequest();
            if (!IsSuccess(req))
            {
                onDone?.Invoke(false, BuildError(req));
                yield break;
            }

            AuthSessionPayload payload = ParsePayload(req.downloadHandler.text);
            if (!ApplySession(payload))
            {
                onDone?.Invoke(false, "Refresh token response missing session tokens.");
                yield break;
            }
        }

        onDone?.Invoke(true, "");
    }

    private IEnumerator SignUpAnonymouslyCoroutine(Action<bool, string> onDone)
    {
        string url = _authBaseUrl + "/signup";
        AnonymousSignupPayload payload = new AnonymousSignupPayload
        {
            data = new AnonymousSignupData { guest_id = _guestId }
        };

        string body = JsonUtility.ToJson(payload);
        using (UnityWebRequest req = CreateAuthJsonRequest(url, UnityWebRequest.kHttpVerbPOST, body))
        {
            yield return req.SendWebRequest();
            if (!IsSuccess(req))
            {
                onDone?.Invoke(false, BuildError(req));
                yield break;
            }

            AuthSessionPayload parsed = ParsePayload(req.downloadHandler.text);
            if (!ApplySession(parsed))
            {
                onDone?.Invoke(false, "Anonymous signup response missing session tokens.");
                yield break;
            }
        }

        onDone?.Invoke(true, "");
    }

    private UnityWebRequest CreateAuthJsonRequest(string url, string method, string body)
    {
        UnityWebRequest req = new UnityWebRequest(url, method);
        req.downloadHandler = new DownloadHandlerBuffer();
        if (!string.IsNullOrEmpty(body))
            req.uploadHandler = new UploadHandlerRaw(System.Text.Encoding.UTF8.GetBytes(body));

        req.timeout = 20;
        req.SetRequestHeader("Content-Type", "application/json");
        req.SetRequestHeader("apikey", (_config.anonKey ?? "").Trim());

        return req;
    }

    private bool ApplySession(AuthSessionPayload payload)
    {
        if (payload == null)
            return false;
        if (string.IsNullOrWhiteSpace(payload.access_token))
            return false;

        _accessToken = payload.access_token.Trim();
        _refreshToken = (payload.refresh_token ?? "").Trim();
        _authUserId = payload.user != null ? (payload.user.id ?? "").Trim() : "";

        if (payload.expires_at > 0)
            _expiresAtUnix = payload.expires_at;
        else if (payload.expires_in > 0)
            _expiresAtUnix = GetUnixTime() + payload.expires_in;
        else
            _expiresAtUnix = GetUnixTime() + 3600;

        SaveStoredSession();
        return true;
    }

    private void SaveStoredSession()
    {
        PlayerPrefs.SetString(AccessTokenPrefKey, _accessToken ?? "");
        PlayerPrefs.SetString(RefreshTokenPrefKey, _refreshToken ?? "");
        PlayerPrefs.SetString(UserIdPrefKey, _authUserId ?? "");
        PlayerPrefs.SetString(ExpiresAtPrefKey, _expiresAtUnix.ToString());
        PlayerPrefs.Save();
    }

    private void LoadStoredSession()
    {
        _accessToken = PlayerPrefs.GetString(AccessTokenPrefKey, "");
        _refreshToken = PlayerPrefs.GetString(RefreshTokenPrefKey, "");
        _authUserId = PlayerPrefs.GetString(UserIdPrefKey, "");

        string rawExpires = PlayerPrefs.GetString(ExpiresAtPrefKey, "0");
        long parsed = 0;
        long.TryParse(rawExpires, out parsed);
        _expiresAtUnix = parsed;
    }

    private static long GetUnixTime()
    {
        return DateTimeOffset.UtcNow.ToUnixTimeSeconds();
    }

    private static string BuildError(UnityWebRequest req)
    {
        long code = req != null ? req.responseCode : 0;
        string message = req != null ? (req.error ?? "Request failed") : "Request failed";
        string body = req != null && req.downloadHandler != null ? req.downloadHandler.text : "";
        if (string.IsNullOrWhiteSpace(body))
            return "HTTP " + code + " - " + message;

        string snippet = body.Length > 220 ? body.Substring(0, 220) + "..." : body;
        return "HTTP " + code + " - " + message + " - " + snippet;
    }

    private static AuthSessionPayload ParsePayload(string json)
    {
        if (string.IsNullOrWhiteSpace(json))
            return null;

        return JsonUtility.FromJson<AuthSessionPayload>(json);
    }

    private static bool IsSuccess(UnityWebRequest request)
    {
#if UNITY_2020_2_OR_NEWER
        return request.result == UnityWebRequest.Result.Success;
#else
        return !request.isNetworkError && !request.isHttpError;
#endif
    }
}

