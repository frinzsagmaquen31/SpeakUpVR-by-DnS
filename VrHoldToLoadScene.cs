using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

[RequireComponent(typeof(VRInteractable))]
public class VrHoldToLoadScene : MonoBehaviour
{
    [Header("Target")]
    public string targetSceneName = "";
    [Min(0.1f)] public float holdSeconds = 2.5f;

    [Header("Progress (Optional)")]
    public bool showProgress = false;
    public Text progressText;
    public Image progressImage;

    [Header("Collider")]
    [Min(0.5f)] public float colliderDepth = 6f;

    private VRInteractable _interactable;
    private RectTransform _rectTransform;
    private BoxCollider _collider;
    private bool _isGazing;
    private bool _hasTriggered;
    private float _timer;

    private void Awake()
    {
        _interactable = GetComponent<VRInteractable>();
        if (_interactable == null)
            _interactable = gameObject.AddComponent<VRInteractable>();

        _interactable.OnGazeEnter.AddListener(OnGazeEnter);
        _interactable.OnGazeExit.AddListener(OnGazeExit);

        _rectTransform = GetComponent<RectTransform>();
        _collider = GetComponent<BoxCollider>();
        if (_collider == null)
            _collider = gameObject.AddComponent<BoxCollider>();

        SyncColliderToRect();
        ResetProgress();
    }

    private void OnDestroy()
    {
        if (_interactable != null)
        {
            _interactable.OnGazeEnter.RemoveListener(OnGazeEnter);
            _interactable.OnGazeExit.RemoveListener(OnGazeExit);
        }
    }

    private void Update()
    {
        if (_hasTriggered) return;
        if (_isGazing)
        {
            _timer += Time.unscaledDeltaTime;
            UpdateProgress();
            if (_timer >= holdSeconds)
            {
                Trigger();
            }
        }
    }

    private void LateUpdate()
    {
        SyncColliderToRect();
    }

    private void OnGazeEnter()
    {
        _isGazing = true;
    }

    private void OnGazeExit()
    {
        _isGazing = false;
        _timer = 0f;
        UpdateProgress();
    }

    private void Trigger()
    {
        _hasTriggered = true;
        string target = string.IsNullOrWhiteSpace(targetSceneName)
            ? GameFlowConfig.MainMenuScene
            : targetSceneName;

        if (Application.CanStreamedLevelBeLoaded(target))
        {
            SceneManager.LoadScene(target);
        }
        else
        {
            Debug.LogError("[VrHoldToLoadScene] Cannot load scene \"" + target + "\". Add it to Build Settings.");
        }
    }

    private void UpdateProgress()
    {
        if (!showProgress)
            return;

        float t = holdSeconds <= 0f ? 1f : Mathf.Clamp01(_timer / holdSeconds);
        if (progressImage != null)
            progressImage.fillAmount = t;
        if (progressText != null)
            progressText.text = "Hold to Main Menu " + Mathf.RoundToInt(t * 100f) + "%";
    }

    private void ResetProgress()
    {
        if (progressImage != null)
            progressImage.fillAmount = 0f;
        if (progressText != null && showProgress)
            progressText.text = "Hold to Main Menu";
    }

    private void SyncColliderToRect()
    {
        if (_rectTransform == null || _collider == null)
            return;

        Rect rect = _rectTransform.rect;
        float width = Mathf.Max(1f, rect.width);
        float height = Mathf.Max(1f, rect.height);

        _collider.center = new Vector3(rect.center.x, rect.center.y, 0f);
        _collider.size = new Vector3(width, height, colliderDepth);
    }
}
