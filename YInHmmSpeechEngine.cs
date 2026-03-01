using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using UnityEngine;

public class YinHmmSpeechEngine : MonoBehaviour
{
    [Header("Input")]
    public VoiceProcessor voiceProcessor;

    [Header("Recording")]
    public int sampleRate = 16000;
    public int frameLength = 1024;
    public int analysisWindow = 1024;

    [Header("YIN")]
    public float minPitchHz = 75f;
    public float maxPitchHz = 400f;
    public float yinThreshold = 0.15f;
    public float confidenceThreshold = 0.60f;
    public float stableDeltaHz = 8f;

    [Header("HMM")]
    public float stutterRatioThreshold = 0.40f;
    [Tooltip("If a burst has fewer observations than this, treat it as fluent to avoid short-word false stutter.")]
    public int minObservations = 6;

    [Header("Queue Safety")]
    public int maxQueuedFrames = 30;

    [Header("Control")]
    public bool startOnEnable = true;
    [Tooltip("If recording startup fails (common on Android right after permission prompt), retry until mic becomes available.")]
    public bool retryStartWhenMicUnavailable = true;
    [Min(0.1f)] public float startRetryIntervalSeconds = 0.5f;

    [Header("Diagnostics (Read Only)")]
    [SerializeField] private int droppedFrameCount;
    [SerializeField] private int maxObservedQueueDepth;

    // true = fluent, false = stutter
    public event Action<bool> OnFluencyResult;

    public int DroppedFrameCount => droppedFrameCount;
    public int MaxObservedQueueDepth => maxObservedQueueDepth;

    private readonly ConcurrentQueue<short[]> _queue = new ConcurrentQueue<short[]>();
    private readonly ConcurrentQueue<bool> _pendingFluencyResults = new ConcurrentQueue<bool>();
    private readonly AutoResetEvent _signal = new AutoResetEvent(false);
    private int _queuedCount;

    private YinPitchDetector _yin;
    private DiscreteHMM2 _hmm;

    private volatile bool _workerRunning;
    private Task _workerTask;
    private bool _isSubscribed;
    private Coroutine _startRetryCoroutine;

    void OnEnable()
    {
        _yin = new YinPitchDetector(sampleRate, analysisWindow);
        _hmm = CreateDefaultHmm();

        if (startOnEnable) StartEngine();
    }

    void Update()
    {
        while (_pendingFluencyResults.TryDequeue(out bool isFluent))
        {
            OnFluencyResult?.Invoke(isFluent);
        }
    }

    void OnDisable()
    {
        StopEngine();
    }

    void OnDestroy()
    {
        StopEngine();
        _signal.Dispose();
    }

    public void StartEngine()
    {
        if (voiceProcessor == null)
        {
            Debug.LogError("[YinHmmSpeechEngine] Missing VoiceProcessor reference.");
            return;
        }

        if (_workerRunning)
        {
            Debug.Log("[YinHmmSpeechEngine] StartEngine ignored: already running.");
            return;
        }

        droppedFrameCount = 0;
        maxObservedQueueDepth = 0;
        ClearQueues();

        SubscribeIfNeeded();

        if (!TryStartRecording())
        {
            Debug.LogWarning("[YinHmmSpeechEngine] Mic not ready yet. Waiting to retry startup.");
            if (retryStartWhenMicUnavailable)
                BeginStartRetryLoop();
            else
                UnsubscribeIfNeeded();
            return;
        }

        StartWorkerIfNeeded();
    }

    public void StopEngine()
    {
        CancelStartRetryLoop();

        _workerRunning = false;
        _signal.Set();

        if (_workerTask != null)
        {
            try
            {
                if (!_workerTask.Wait(750))
                    Debug.LogWarning("[YinHmmSpeechEngine] Worker did not stop within timeout.");
            }
            catch (AggregateException ex)
            {
                Debug.LogWarning("[YinHmmSpeechEngine] Worker stop exception: " + ex.Flatten().InnerException?.Message);
            }
            finally
            {
                _workerTask = null;
            }
        }

        if (voiceProcessor != null && voiceProcessor.IsRecording)
        {
            try { voiceProcessor.StopRecording(); } catch { }
        }

        UnsubscribeIfNeeded();
        ClearQueues();
    }

    private bool TryStartRecording()
    {
        try
        {
            if (!voiceProcessor.IsRecording)
                voiceProcessor.StartRecording(sampleRate, frameLength, true);
        }
        catch (Exception ex)
        {
            Debug.LogError("[YinHmmSpeechEngine] Failed to start recording: " + ex.Message);
            return false;
        }

        return voiceProcessor.IsRecording;
    }

    private void StartWorkerIfNeeded()
    {
        CancelStartRetryLoop();
        if (_workerRunning) return;

        _workerRunning = true;
        _workerTask = Task.Run(WorkerLoop);
    }

    private void BeginStartRetryLoop()
    {
        if (_startRetryCoroutine != null) return;
        _startRetryCoroutine = StartCoroutine(RetryStartLoop());
    }

    private void CancelStartRetryLoop()
    {
        if (_startRetryCoroutine == null) return;
        StopCoroutine(_startRetryCoroutine);
        _startRetryCoroutine = null;
    }

    private System.Collections.IEnumerator RetryStartLoop()
    {
        WaitForSeconds wait = new WaitForSeconds(startRetryIntervalSeconds);

        while (!_workerRunning && enabled && gameObject.activeInHierarchy)
        {
            if (voiceProcessor != null && TryStartRecording())
            {
                Debug.Log("[YinHmmSpeechEngine] Mic became available. Starting worker.");
                StartWorkerIfNeeded();
                _startRetryCoroutine = null;
                yield break;
            }

            yield return wait;
        }

        _startRetryCoroutine = null;
    }

    private void SubscribeIfNeeded()
    {
        if (_isSubscribed || voiceProcessor == null) return;

        voiceProcessor.OnFrameCaptured += OnFrame;
        voiceProcessor.OnRecordingStop += OnStopBurst;
        _isSubscribed = true;
    }

    private void UnsubscribeIfNeeded()
    {
        if (!_isSubscribed || voiceProcessor == null) return;

        voiceProcessor.OnFrameCaptured -= OnFrame;
        voiceProcessor.OnRecordingStop -= OnStopBurst;
        _isSubscribed = false;
    }

    private void OnFrame(short[] frame)
    {
        if (!_workerRunning || frame == null || frame.Length == 0)
            return;

        if (Interlocked.CompareExchange(ref _queuedCount, 0, 0) >= maxQueuedFrames)
        {
            Interlocked.Increment(ref droppedFrameCount);
            return;
        }

        short[] frameCopy = new short[frame.Length];
        Array.Copy(frame, frameCopy, frame.Length);

        _queue.Enqueue(frameCopy);
        int currentDepth = Interlocked.Increment(ref _queuedCount);
        if (currentDepth > maxObservedQueueDepth)
            maxObservedQueueDepth = currentDepth;

        _signal.Set();
    }

    private void OnStopBurst()
    {
        if (!_workerRunning)
            return;

        if (Interlocked.CompareExchange(ref _queuedCount, 0, 0) >= maxQueuedFrames)
        {
            Interlocked.Increment(ref droppedFrameCount);
            return;
        }

        _queue.Enqueue(null); // burst end marker
        int currentDepth = Interlocked.Increment(ref _queuedCount);
        if (currentDepth > maxObservedQueueDepth)
            maxObservedQueueDepth = currentDepth;

        _signal.Set();
    }

    private void WorkerLoop()
    {
        var obs = new List<int>(128);
        float[] window = new float[analysisWindow];
        float prevPitch = 0f;

        while (_workerRunning || Interlocked.CompareExchange(ref _queuedCount, 0, 0) > 0)
        {
            _signal.WaitOne(50);

            while (_queue.TryDequeue(out short[] frame))
            {
                Interlocked.Decrement(ref _queuedCount);

                // Burst end
                if (frame == null)
                {
                    // Short words can produce only a few observations.
                    bool isFluent = true;

                    if (obs.Count >= minObservations)
                    {
                        int[] path = _hmm.Viterbi(obs.ToArray(), out float _);
                        int stutterFrames = 0;
                        for (int i = 0; i < path.Length; i++)
                        {
                            if (path[i] == DiscreteHMM2.Stutter)
                                stutterFrames++;
                        }

                        float ratio = (float)stutterFrames / path.Length;
                        isFluent = ratio < stutterRatioThreshold;
                    }

                    _pendingFluencyResults.Enqueue(isFluent);
                    obs.Clear();
                    prevPitch = 0f;
                    continue;
                }

                int len = Math.Min(frame.Length, window.Length);
                for (int i = 0; i < len; i++)
                    window[i] = frame[i] / 32768f;
                for (int i = len; i < window.Length; i++)
                    window[i] = 0f;

                if (_yin.TryGetPitch(window, minPitchHz, maxPitchHz, yinThreshold, out float pitchHz, out float conf))
                {
                    float delta = (prevPitch > 0f) ? Math.Abs(pitchHz - prevPitch) : 0f;
                    prevPitch = pitchHz;

                    // Observation symbols:
                    // 0 = stable pitch, 1 = variable pitch, 2 = unreliable
                    int symbol;
                    if (conf < confidenceThreshold) symbol = 2;
                    else if (delta <= stableDeltaHz) symbol = 0;
                    else symbol = 1;

                    obs.Add(symbol);
                }
                else
                {
                    obs.Add(2);
                }
            }
        }
    }

    private void ClearQueues()
    {
        while (_queue.TryDequeue(out _)) { }
        while (_pendingFluencyResults.TryDequeue(out _)) { }
        Interlocked.Exchange(ref _queuedCount, 0);
    }

    private static DiscreteHMM2 CreateDefaultHmm()
    {
        var hmm = new DiscreteHMM2(3);

        // Initial state distribution
        hmm.Pi[0] = 0.80f; // Fluent
        hmm.Pi[1] = 0.20f; // Stutter

        // Transitions
        hmm.A[0, 0] = 0.85f; hmm.A[0, 1] = 0.15f;
        hmm.A[1, 0] = 0.20f; hmm.A[1, 1] = 0.80f;

        // Emissions for obs = {stable, variable, unreliable}
        hmm.B[0, 0] = 0.35f;
        hmm.B[0, 1] = 0.55f;
        hmm.B[0, 2] = 0.10f;

        hmm.B[1, 0] = 0.65f;
        hmm.B[1, 1] = 0.15f;
        hmm.B[1, 2] = 0.20f;

        return hmm;
    }
}
