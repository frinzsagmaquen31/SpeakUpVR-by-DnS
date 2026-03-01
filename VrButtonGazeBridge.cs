using UnityEngine;
using UnityEngine.UI;

[RequireComponent(typeof(Button))]
public class VrButtonGazeBridge : MonoBehaviour
{
    [Min(0.5f)] public float colliderDepth = 10f;

    private Button _button;
    private RectTransform _rectTransform;
    private BoxCollider _boxCollider;
    private VRInteractable _interactable;
    private Image _image;
    private bool _listenersBound;

    private void Awake()
    {
        _button = GetComponent<Button>();
        _rectTransform = GetComponent<RectTransform>();
        _image = GetComponent<Image>();

        _boxCollider = GetComponent<BoxCollider>();
        if (_boxCollider == null)
            _boxCollider = gameObject.AddComponent<BoxCollider>();
        _boxCollider.isTrigger = false;

        _interactable = GetComponent<VRInteractable>();
        if (_interactable == null)
            _interactable = gameObject.AddComponent<VRInteractable>();

        BindListeners();

        SyncColliderToRect();
    }

    private void OnEnable()
    {
        BindListeners();
        SyncColliderToRect();
        OnGazeExit();
    }

    private void OnDisable()
    {
        UnbindListeners();
    }

    private void OnDestroy()
    {
        UnbindListeners();
    }

    private void LateUpdate()
    {
        SyncColliderToRect();
    }

    private void InvokeButtonClick()
    {
        if (_button == null || !_button.interactable)
            return;

        _button.onClick.Invoke();
    }

    private void OnGazeEnter()
    {
        if (_image == null || _button == null)
            return;

        ColorBlock colors = _button.colors;
        _image.color = _button.interactable ? colors.highlightedColor : colors.disabledColor;
    }

    private void OnGazeExit()
    {
        if (_image == null || _button == null)
            return;

        ColorBlock colors = _button.colors;
        _image.color = _button.interactable ? colors.normalColor : colors.disabledColor;
    }

    private void SyncColliderToRect()
    {
        if (_rectTransform == null || _boxCollider == null)
            return;

        Rect rect = _rectTransform.rect;

        // Layout may not have run yet (width/height == 0).
        // Use conservative fallback dimensions so gaze is still hittable.
        if (rect.width < 1f && rect.height < 1f)
        {
            float fallbackWidth = 40f;
            float fallbackHeight = 24f;

            LayoutElement layoutElement = GetComponent<LayoutElement>();
            if (layoutElement != null)
            {
                fallbackWidth = Mathf.Max(fallbackWidth, layoutElement.minWidth, layoutElement.preferredWidth);
                fallbackHeight = Mathf.Max(fallbackHeight, layoutElement.minHeight, layoutElement.preferredHeight);
            }

            _boxCollider.center = Vector3.zero;
            _boxCollider.size = new Vector3(fallbackWidth, fallbackHeight, Mathf.Max(1f, colliderDepth));
            return;
        }

        float width = Mathf.Max(1f, rect.width);
        float height = Mathf.Max(1f, rect.height);

        _boxCollider.center = new Vector3(rect.center.x, rect.center.y, 0f);
        _boxCollider.size = new Vector3(width, height, Mathf.Max(1f, colliderDepth));
    }

    private void BindListeners()
    {
        if (_listenersBound || _interactable == null)
            return;

        _interactable.EnsureEventsInitialized();
        _interactable.OnGazeClick.AddListener(InvokeButtonClick);
        _interactable.OnGazeEnter.AddListener(OnGazeEnter);
        _interactable.OnGazeExit.AddListener(OnGazeExit);
        _interactable.RegisterRuntimeClickListener();
        _listenersBound = true;
    }

    private void UnbindListeners()
    {
        if (!_listenersBound || _interactable == null)
            return;

        _interactable.OnGazeClick.RemoveListener(InvokeButtonClick);
        _interactable.OnGazeEnter.RemoveListener(OnGazeEnter);
        _interactable.OnGazeExit.RemoveListener(OnGazeExit);
        _interactable.UnregisterRuntimeClickListener();
        _listenersBound = false;
    }
}
