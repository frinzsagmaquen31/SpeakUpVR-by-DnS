using UnityEngine;

public static class SpeakUpUserSettings
{
    public const string SpeechLanguagePrefKey = "SpeakUpVR_SpeechLanguage";
    public const string TtsRatePrefKey = "SpeakUpVR_TtsRate";
    public const string KaraokeTextScalePrefKey = "SpeakUpVR_TextScale";
    public const string ShowHudPrefKey = "SpeakUpVR_ShowHud";
    public const string SupabaseUrlPrefKey = "SpeakUpVR_SupabaseUrl";
    public const string SupabaseAnonKeyPrefKey = "SpeakUpVR_SupabaseAnonKey";

    public static string GetSpeechLanguage(string fallback = "en-US")
    {
        string value = PlayerPrefs.GetString(SpeechLanguagePrefKey, fallback);
        return string.IsNullOrWhiteSpace(value) ? fallback : value.Trim();
    }

    public static void SetSpeechLanguage(string languageTag)
    {
        if (string.IsNullOrWhiteSpace(languageTag)) return;
        PlayerPrefs.SetString(SpeechLanguagePrefKey, languageTag.Trim());
        PlayerPrefs.Save();
    }

    public static float GetTtsRate(float fallback = 1f)
    {
        float value = PlayerPrefs.GetFloat(TtsRatePrefKey, fallback);
        return Mathf.Clamp(value, 0.5f, 1.5f);
    }

    public static void SetTtsRate(float value)
    {
        PlayerPrefs.SetFloat(TtsRatePrefKey, Mathf.Clamp(value, 0.5f, 1.5f));
        PlayerPrefs.Save();
    }

    public static float GetKaraokeTextScale(float fallback = 1f)
    {
        float value = PlayerPrefs.GetFloat(KaraokeTextScalePrefKey, fallback);
        return Mathf.Clamp(value, 0.6f, 1.8f);
    }

    public static void SetKaraokeTextScale(float value)
    {
        PlayerPrefs.SetFloat(KaraokeTextScalePrefKey, Mathf.Clamp(value, 0.6f, 1.8f));
        PlayerPrefs.Save();
    }

    public static bool GetShowHud(bool fallback = true)
    {
        int raw = PlayerPrefs.GetInt(ShowHudPrefKey, fallback ? 1 : 0);
        return raw != 0;
    }

    public static void SetShowHud(bool value)
    {
        PlayerPrefs.SetInt(ShowHudPrefKey, value ? 1 : 0);
        PlayerPrefs.Save();
    }

    public static string GetSupabaseUrl()
    {
        return PlayerPrefs.GetString(SupabaseUrlPrefKey, "").Trim();
    }

    public static string GetSupabaseAnonKey()
    {
        return PlayerPrefs.GetString(SupabaseAnonKeyPrefKey, "").Trim();
    }

    public static void SetSupabaseConfig(string url, string anonKey)
    {
        if (!string.IsNullOrWhiteSpace(url))
            PlayerPrefs.SetString(SupabaseUrlPrefKey, url.Trim());
        if (!string.IsNullOrWhiteSpace(anonKey))
            PlayerPrefs.SetString(SupabaseAnonKeyPrefKey, anonKey.Trim());
        PlayerPrefs.Save();
    }

    public static void ClearSupabaseOverrides()
    {
        PlayerPrefs.DeleteKey(SupabaseUrlPrefKey);
        PlayerPrefs.DeleteKey(SupabaseAnonKeyPrefKey);
        PlayerPrefs.Save();
    }

    public static void ResetAllGameplaySettings()
    {
        PlayerPrefs.DeleteKey(SpeechLanguagePrefKey);
        PlayerPrefs.DeleteKey(TtsRatePrefKey);
        PlayerPrefs.DeleteKey(KaraokeTextScalePrefKey);
        PlayerPrefs.DeleteKey(ShowHudPrefKey);
        PlayerPrefs.DeleteKey(SupabaseUrlPrefKey);
        PlayerPrefs.DeleteKey(SupabaseAnonKeyPrefKey);
        PlayerPrefs.Save();
    }
}
