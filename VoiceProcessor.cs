using System;
using System.Collections;
using UnityEngine;

public class VoiceProcessor : MonoBehaviour
{
    [Header("Voice Activity Detection")]
    public bool AutoDetect = true;
    public float SilenceTimer = 0.25f;
    public float MinimumSpeakingThreshold = 0.1f;

    [Header("Defaults (used by StartRecording overloads)")]
    public int DefaultSampleRate = 16000;
    public int DefaultFrameSize = 512;

    public event Action<short[]> OnFrameCaptured;
    public event Action OnRecordingStop;

    public bool IsRecording => _isRecording;

    // ✅ Backward-compatible property (YinGatekeeper expects this)
    public int SampleRate { get; private set; }
    public int FrameSize { get; private set; }

    private bool _isRecording;
    private AudioClip _clip;
    private string _currentDeviceName;
    private float _lastSpeakingTime;

    public string CurrentDeviceName
    {
        get
        {
            // If Unity hasn't populated devices yet, return null -> Unity picks default safely
            if (Microphone.devices == null || Microphone.devices.Length == 0) return null;
            if (string.IsNullOrEmpty(_currentDeviceName)) return null;
            return _currentDeviceName;
        }
    }

    public void UpdateDevices()
    {
        if (Microphone.devices == null || Microphone.devices.Length == 0)
        {
            _currentDeviceName = null;
            return;
        }

        // Use default device (null means "default" for Microphone.Start)
        _currentDeviceName = null;
    }

    // ✅ Backward-compatible overloads (VoskSpeechToText calls these)
    public void StartRecording()
    {
        StartRecording(DefaultSampleRate, DefaultFrameSize, AutoDetect);
    }

    public void StartRecording(bool autoDetect)
    {
        StartRecording(DefaultSampleRate, DefaultFrameSize, autoDetect);
    }

    public void StartRecording(int sampleRate, int frameSize, bool autoDetect)
    {
        if (_isRecording) return;

        UpdateDevices();

        if (Microphone.devices == null || Microphone.devices.Length == 0)
        {
            Debug.LogWarning("[VoiceProcessor] Cannot start recording: No microphone available.");
            return;
        }

        AutoDetect = autoDetect;

        SampleRate = sampleRate;
        FrameSize = frameSize;

        // 10 seconds looping buffer
        _clip = Microphone.Start(CurrentDeviceName, true, 10, SampleRate);
        _isRecording = true;

        StopAllCoroutines();
        StartCoroutine(ReadMicrophone());
    }

    public void StopRecording()
    {
        if (!_isRecording) return;

        Microphone.End(CurrentDeviceName);
        _isRecording = false;

        OnRecordingStop?.Invoke();
    }

    private IEnumerator ReadMicrophone()
    {
        float[] floatBuffer = new float[FrameSize];
        short[] shortBuffer = new short[FrameSize];

        while (_isRecording)
        {
            int position = Microphone.GetPosition(CurrentDeviceName);

            // Not enough samples yet
            if (position < FrameSize)
            {
                yield return null;
                continue;
            }

            _clip.GetData(floatBuffer, position - FrameSize);

            float max = 0f;
            for (int i = 0; i < FrameSize; i++)
            {
                float sample = floatBuffer[i];
                shortBuffer[i] = (short)Mathf.Clamp(sample * 32768f, short.MinValue, short.MaxValue);
                float abs = Mathf.Abs(sample);
                if (abs > max) max = abs;
            }

            if (AutoDetect)
            {
                if (max >= MinimumSpeakingThreshold)
                {
                    _lastSpeakingTime = Time.time;
                    OnFrameCaptured?.Invoke(shortBuffer);
                }
                else if (Time.time - _lastSpeakingTime >= SilenceTimer)
                {
                    // End of burst
                    OnRecordingStop?.Invoke();
                }
            }
            else
            {
                OnFrameCaptured?.Invoke(shortBuffer);
            }

            yield return null;
        }
    }
}