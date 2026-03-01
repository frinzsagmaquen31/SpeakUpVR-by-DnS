using System;

public interface ISpeechToTextBackend
{
    event Action OnListeningStarted;
    event Action<string> OnPartialResult;
    event Action<string> OnFinalResult;
    event Action<string> OnError;
    event Action OnListeningStopped;

    bool IsAvailable { get; }
    bool IsListening { get; }

    void Initialize();
    void StartListening();
    void StopListening();
    void Shutdown();
}
