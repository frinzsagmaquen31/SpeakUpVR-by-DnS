using UnityEngine;
using UnityEngine.SceneManagement;

public class SettingsController : MonoBehaviour
{
    private readonly string[] _languageOptions = { "en-US", "en-GB", "en-AU" };

    private int _languageIndex;
    private float _ttsRate;
    private float _textScale;
    private bool _showHud;
    private bool _confirmResetLocal;
    private string _status = "";

    private string _micDevice;
    private AudioClip _micClip;
    private bool _micTesting;
    private float _micLevel;

    private VrSettingsPanelPresenter _panelView;

    public string CurrentLanguageLabel => _languageOptions[Mathf.Clamp(_languageIndex, 0, _languageOptions.Length - 1)];
    public float CurrentTtsRate => _ttsRate;
    public float CurrentTextScale => _textScale;
    public bool CurrentShowHud => _showHud;
    public bool IsMicTesting => _micTesting;
    public float MicLevel => _micLevel;
    public string StatusMessage => _status;
    public bool ConfirmResetLocal => _confirmResetLocal;

    private void Start()
    {
        UtilitySceneSanitizer.Apply(SceneManager.GetActiveScene().name);
        VrUiFactory.EnsureSceneGazeController();
        VrUiFactory.DisableLegacyUtilityStartButton();

        _panelView = VrSettingsPanelPresenter.EnsureInScene();
        if (_panelView != null)
            _panelView.Bind(this);
        else
            Debug.LogError("[SettingsController] Missing VrSettingsPanelPresenter.");

        string language = SpeakUpUserSettings.GetSpeechLanguage("en-US");
        _languageIndex = FindLanguageIndex(language);
        _ttsRate = SpeakUpUserSettings.GetTtsRate(1f);
        _textScale = SpeakUpUserSettings.GetKaraokeTextScale(1f);
        _showHud = SpeakUpUserSettings.GetShowHud(true);

        TestCloudConnection();
    }

    private void Update()
    {
        if (_micTesting && _micClip != null && !string.IsNullOrEmpty(_micDevice))
        {
            int position = Microphone.GetPosition(_micDevice);
            if (position >= 128)
            {
                float[] samples = new float[128];
                _micClip.GetData(samples, position - 128);
                float sum = 0f;
                for (int i = 0; i < samples.Length; i++)
                    sum += samples[i] * samples[i];
                _micLevel = Mathf.Sqrt(sum / samples.Length);
            }
        }

        _panelView?.RefreshView();
    }

    private void OnDestroy()
    {
        StopMicTest();
        if (_panelView != null)
            _panelView.Bind(null);
    }

    public void CycleLanguage(int delta)
    {
        if (_languageOptions.Length <= 0) return;

        int count = _languageOptions.Length;
        _languageIndex = (_languageIndex + delta) % count;
        if (_languageIndex < 0)
            _languageIndex += count;

        ClearDangerConfirmations();
        _panelView?.RefreshView();
    }

    public void AdjustTtsRate(float delta)
    {
        _ttsRate = Mathf.Clamp(_ttsRate + delta, 0.5f, 1.5f);
        ClearDangerConfirmations();
        _panelView?.RefreshView();
    }

    public void PreviewTts()
    {
        AndroidTtsBridge.Instance.Speak("practice pronunciation", CurrentLanguageLabel, _ttsRate);
        SetStatus("TTS preview played.");
    }

    public void SaveSpeechSettings()
    {
        SpeakUpUserSettings.SetSpeechLanguage(CurrentLanguageLabel);
        SpeakUpUserSettings.SetTtsRate(_ttsRate);
        SetStatus("Speech settings saved.");
    }

    public void AdjustTextScale(float delta)
    {
        _textScale = Mathf.Clamp(_textScale + delta, 0.6f, 1.8f);
        ClearDangerConfirmations();
        _panelView?.RefreshView();
    }

    public void ToggleHud()
    {
        _showHud = !_showHud;
        ClearDangerConfirmations();
        _panelView?.RefreshView();
    }

    public void SaveVisualSettings()
    {
        SpeakUpUserSettings.SetKaraokeTextScale(_textScale);
        SpeakUpUserSettings.SetShowHud(_showHud);
        SetStatus("Visual settings saved.");
    }

    public void ToggleMicTest()
    {
        if (_micTesting)
            StopMicTest();
        else
            StartMicTest();

        ClearDangerConfirmations();
        _panelView?.RefreshView();
    }

    // Backward-compatible no-op endpoints if old UI events still reference cloud actions.
    public void TestCloudConnection()
    {
        SetStatus("Checking online services...");
        SupabaseRestClient.Instance.TestConnection((ok, err) =>
        {
            SetStatus(ok ? "Online services are available." : "Online services unavailable.");
        });
    }

    public void RetryFailedSync()
    {
        SetStatus("Cloud sync is disabled for local tracker.");
    }

    public void OnResetLocalPressed()
    {
        if (!_confirmResetLocal)
        {
            _confirmResetLocal = true;
            SetStatus("Tap again to confirm local reset.");
            return;
        }

        ResetLocalData();
        _confirmResetLocal = false;
        SetStatus("Local progress/settings reset.");
    }

    public void OnDeleteCloudPressed()
    {
        SetStatus("Cloud delete is disabled for local tracker.");
    }

    public void GoBackToMenu()
    {
        StopMicTest();
        SceneManager.LoadScene(GameFlowConfig.MainMenuScene);
    }

    private void StartMicTest()
    {
        if (Microphone.devices == null || Microphone.devices.Length == 0)
        {
            SetStatus("No microphone found.");
            return;
        }

        _micDevice = Microphone.devices[0];
        _micClip = Microphone.Start(_micDevice, true, 1, 16000);
        _micTesting = true;
        _micLevel = 0f;
        SetStatus("Mic test started.");
    }

    private void StopMicTest()
    {
        if (!_micTesting) return;

        if (!string.IsNullOrEmpty(_micDevice))
            Microphone.End(_micDevice);

        _micTesting = false;
        _micDevice = null;
        _micClip = null;
        _micLevel = 0f;
    }

    private void ResetLocalData()
    {
        PlayerPrefs.DeleteKey(GameFlowConfig.DifficultyPrefKey);
        PlayerPrefs.DeleteKey(GameFlowConfig.NextLevelPrefKey);
        PlayerPrefs.DeleteKey(GameFlowConfig.PendingUploadQueuePrefKey);
        SpeakUpUserSettings.ResetAllGameplaySettings();
        LocalRunStore.Instance.ResetAllLocalProgress();

        _languageIndex = FindLanguageIndex(SpeakUpUserSettings.GetSpeechLanguage("en-US"));
        _ttsRate = SpeakUpUserSettings.GetTtsRate(1f);
        _textScale = SpeakUpUserSettings.GetKaraokeTextScale(1f);
        _showHud = SpeakUpUserSettings.GetShowHud(true);
    }

    private void SetStatus(string message)
    {
        _status = message ?? "";
        _panelView?.RefreshView();
    }

    private void ClearDangerConfirmations()
    {
        _confirmResetLocal = false;
    }

    private int FindLanguageIndex(string language)
    {
        if (string.IsNullOrWhiteSpace(language))
            return 0;

        for (int i = 0; i < _languageOptions.Length; i++)
        {
            if (_languageOptions[i] == language)
                return i;
        }

        return 0;
    }
}
