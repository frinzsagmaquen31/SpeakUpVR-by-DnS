using UnityEngine;
using UnityEngine.Events;

public class VRInteractable : MonoBehaviour
{
    [Header("What happens when you look?")]
    public UnityEvent OnGazeEnter;
    public UnityEvent OnGazeExit;
    public UnityEvent OnGazeClick;
    [SerializeField] private int _runtimeClickListenerCount;

    private void Awake()
    {
        EnsureEventsInitialized();
    }

    public void EnsureEventsInitialized()
    {
        if (OnGazeEnter == null) OnGazeEnter = new UnityEvent();
        if (OnGazeExit == null) OnGazeExit = new UnityEvent();
        if (OnGazeClick == null) OnGazeClick = new UnityEvent();
    }

    // These functions are called by the Camera script
    public void GazeEnter() => OnGazeEnter?.Invoke();
    public void GazeExit() => OnGazeExit?.Invoke();
    public void GazeClick() => OnGazeClick?.Invoke();

    public void RegisterRuntimeClickListener()
    {
        _runtimeClickListenerCount = Mathf.Max(0, _runtimeClickListenerCount + 1);
    }

    public void UnregisterRuntimeClickListener()
    {
        _runtimeClickListenerCount = Mathf.Max(0, _runtimeClickListenerCount - 1);
    }

    public bool HasClickListeners()
    {
        EnsureEventsInitialized();
        int persistent = OnGazeClick != null ? OnGazeClick.GetPersistentEventCount() : 0;
        return persistent > 0 || _runtimeClickListenerCount > 0;
    }

    public int GetPersistentClickListenerCount()
    {
        return OnGazeClick != null ? OnGazeClick.GetPersistentEventCount() : 0;
    }
}
