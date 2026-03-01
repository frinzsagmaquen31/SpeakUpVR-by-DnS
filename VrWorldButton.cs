using TMPro;
using UnityEngine;
using UnityEngine.Events;

[RequireComponent(typeof(BoxCollider))]
[RequireComponent(typeof(MeshRenderer))]
[RequireComponent(typeof(VRInteractable))]
public class VrWorldButton : MonoBehaviour
{
    [Header("Visuals")]
    [SerializeField] private Color normalColor = new Color(0.16f, 0.23f, 0.30f, 1f);
    [SerializeField] private Color hoverColor = new Color(0.24f, 0.36f, 0.46f, 1f);
    [SerializeField] private Color disabledColor = new Color(0.10f, 0.10f, 0.10f, 1f);
    [SerializeField] private Color labelColor = Color.white;
    [SerializeField] private Material baseMaterial;

    [Header("Sizing")]
    [SerializeField] private float labelFontSize = 3.4f;
    [SerializeField] private float labelDepthOffset = 0.051f;

    private BoxCollider _collider;
    private MeshRenderer _meshRenderer;
    private VRInteractable _interactable;
    private TextMeshPro _label;
    private UnityAction _clickAction;
    private bool _boundHover;
    private bool _isHovered;
    private bool _isEnabled = true;
    private MaterialPropertyBlock _propertyBlock;
    private UtilityWorldMaterialSet _materialSet;

    private void Reset()
    {
        EnsureParts();
        EnsureLabel();
        SyncColliderToScale();
        ApplyVisualState();
    }

    private void Awake()
    {
        _materialSet = UtilityWorldMaterialSet.Resolve();
        ApplyMaterialDefaults();
        EnsureParts();
        EnsureLabel();
        BindHoverEvents();
        SyncColliderToScale();
        ApplyVisualState();
    }

    private void OnEnable()
    {
        _materialSet ??= UtilityWorldMaterialSet.Resolve();
        ApplyMaterialDefaults();
        EnsureParts();
        EnsureLabel();
        BindHoverEvents();
        SyncColliderToScale();
        ApplyVisualState();
    }

    private void OnDisable()
    {
        _isHovered = false;
        ApplyVisualState();
    }

    private void OnDestroy()
    {
        UnsetClickAction();
        UnbindHoverEvents();
    }

    public void SetLabel(string text)
    {
        EnsureLabel();
        _label.text = text ?? string.Empty;
    }

    public void SetEnabled(bool enabled)
    {
        _isEnabled = enabled;
        if (_collider != null)
            _collider.enabled = enabled;
        if (_interactable != null)
            _interactable.enabled = enabled;
        ApplyVisualState();
    }

    public void SetOnClick(UnityAction action)
    {
        EnsureParts();

        if (_clickAction != null && _interactable != null)
        {
            _interactable.OnGazeClick.RemoveListener(_clickAction);
            _interactable.UnregisterRuntimeClickListener();
        }

        _clickAction = action;

        if (_clickAction != null && _interactable != null)
        {
            _interactable.OnGazeClick.AddListener(_clickAction);
            _interactable.RegisterRuntimeClickListener();
        }
    }

    private void UnsetClickAction()
    {
        if (_clickAction == null || _interactable == null)
            return;

        _interactable.OnGazeClick.RemoveListener(_clickAction);
        _interactable.UnregisterRuntimeClickListener();
        _clickAction = null;
    }

    private void BindHoverEvents()
    {
        if (_boundHover || _interactable == null)
            return;

        _interactable.OnGazeEnter.AddListener(OnGazeEnter);
        _interactable.OnGazeExit.AddListener(OnGazeExit);
        _boundHover = true;
    }

    private void UnbindHoverEvents()
    {
        if (!_boundHover || _interactable == null)
            return;

        _interactable.OnGazeEnter.RemoveListener(OnGazeEnter);
        _interactable.OnGazeExit.RemoveListener(OnGazeExit);
        _boundHover = false;
    }

    private void OnGazeEnter()
    {
        _isHovered = true;
        ApplyVisualState();
    }

    private void OnGazeExit()
    {
        _isHovered = false;
        ApplyVisualState();
    }

    private void EnsureParts()
    {
        if (_collider == null)
            _collider = GetComponent<BoxCollider>();
        if (_meshRenderer == null)
            _meshRenderer = GetComponent<MeshRenderer>();
        if (_interactable == null)
            _interactable = GetComponent<VRInteractable>();

        ApplyMaterialDefaults();
    }

    private void EnsureLabel()
    {
        if (_label != null)
            return;

        Transform child = transform.Find("Label");
        if (child == null)
        {
            GameObject labelGo = new GameObject("Label", typeof(TextMeshPro));
            labelGo.transform.SetParent(transform, false);
            child = labelGo.transform;
        }

        _label = child.GetComponent<TextMeshPro>();
        if (_label == null)
            _label = child.gameObject.AddComponent<TextMeshPro>();

        _label.text = string.IsNullOrEmpty(_label.text) ? "Button" : _label.text;
        _label.alignment = TextAlignmentOptions.Center;
        _label.fontSize = labelFontSize;
        _label.color = (_materialSet != null) ? _materialSet.TextColor : labelColor;
        _label.enableWordWrapping = false;
        _label.overflowMode = TextOverflowModes.Ellipsis;
        _label.rectTransform.sizeDelta = new Vector2(2.8f, 0.9f);
        _label.transform.localPosition = new Vector3(0f, 0f, -labelDepthOffset);
        _label.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
        _label.transform.localScale = Vector3.one * 0.08f;
    }

    private void SyncColliderToScale()
    {
        if (_collider == null)
            return;

        _collider.center = Vector3.zero;
        _collider.size = Vector3.one;
    }

    private void ApplyVisualState()
    {
        if (_meshRenderer == null)
            return;

        Color color = disabledColor;
        if (_isEnabled)
            color = _isHovered ? hoverColor : normalColor;

        if (_propertyBlock == null)
            _propertyBlock = new MaterialPropertyBlock();

        _meshRenderer.GetPropertyBlock(_propertyBlock);
        _propertyBlock.SetColor("_BaseColor", color);
        _propertyBlock.SetColor("_Color", color);
        _meshRenderer.SetPropertyBlock(_propertyBlock);
    }

    private void ApplyMaterialDefaults()
    {
        if (_meshRenderer == null)
            _meshRenderer = GetComponent<MeshRenderer>();
        if (_meshRenderer == null)
            return;

        _materialSet ??= UtilityWorldMaterialSet.Resolve();
        if (_materialSet != null)
        {
            normalColor = _materialSet.ButtonNormalColor;
            hoverColor = _materialSet.ButtonHoverColor;
            disabledColor = _materialSet.ButtonDisabledColor;
            labelColor = _materialSet.TextColor;
        }

        Material selected = baseMaterial;
        if (selected == null && _materialSet != null)
            selected = _materialSet.GetButtonMaterial();

        if (selected == null)
            return;

        Material shared = _meshRenderer.sharedMaterial;
        if (shared == null || IsLikelyDefaultMaterial(shared))
            _meshRenderer.sharedMaterial = selected;
    }

    private static bool IsLikelyDefaultMaterial(Material material)
    {
        if (material == null)
            return true;

        string name = material.name ?? string.Empty;
        return name.IndexOf("Default-Material", System.StringComparison.OrdinalIgnoreCase) >= 0 ||
               name.IndexOf("Default Material", System.StringComparison.OrdinalIgnoreCase) >= 0;
    }
}
