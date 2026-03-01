using UnityEngine;
using UnityEngine.UI;

public class VRGazeController : MonoBehaviour
{
    [Header("Settings")]
    public float activationTime = 2.0f; 
    public float maxDistance = 10.0f;
    public bool debugLogs = false;
    public LayerMask interactableLayers = 0;
    public bool ignoreSelfColliders = true;
    public bool allowChildInteractables = true;
    
    [Header("Visuals")]
    public Image progressImage; 

    [Header("Debug")]
    public string lastClickedTargetName = "";
    public bool lastClickHadListeners;

    private VRInteractable currentTarget;
    private float timer;
    private float _nextProgressResolveTime;
    private bool _warnedMissingProgress;
    private readonly RaycastHit[] _hitBuffer = new RaycastHit[24];

    void Start()
    {
        if (progressImage != null)
        {
            EnsureProgressImageOnTop(progressImage);
            progressImage.fillAmount = 0;
        }
    }

    // This is the main loop
    void Update()
    {
        if (progressImage == null && Time.unscaledTime >= _nextProgressResolveTime)
        {
            _nextProgressResolveTime = Time.unscaledTime + 0.5f;
            progressImage = VrUiFactory.EnsureReticleProgressImage();
            if (progressImage != null)
            {
                EnsureProgressImageOnTop(progressImage);
                progressImage.fillAmount = 0f;
                _warnedMissingProgress = false;
            }
            else if ((Application.isEditor || Debug.isDebugBuild) && debugLogs && !_warnedMissingProgress)
            {
                _warnedMissingProgress = true;
                Debug.LogWarning("[VRGazeController] progressImage is null. Reticle fill will not be visible.");
            }
        }

        Ray ray = new Ray(transform.position, transform.forward);

        if (debugLogs)
            Debug.DrawRay(transform.position, transform.forward * maxDistance, Color.red);

        RaycastHit hit;
        if (TryGetBestHit(ray, out hit))
        {
            if (debugLogs)
                Debug.Log("Hitting: " + hit.collider.name); 

            VRInteractable interactable = ResolveInteractable(hit.collider);
            bool actionable = IsActionableInteractable(interactable, hit.collider);
            
            if (interactable != null && actionable)
            {
                if (interactable != currentTarget)
                {
                    ChangeTarget(interactable);
                }

                timer += Time.deltaTime;
                if (progressImage != null)
                {
                    progressImage.fillAmount = timer / activationTime;
                }

                if (timer >= activationTime)
                {
                    CompleteClick();
                }
            }
            else
            {
                // We hit something (like a wall or the player), but it wasn't a button
                ClearTarget();
            }
        }
        else
        {
            // We hit nothing
            ClearTarget();
        }
    }

    private bool TryGetBestHit(Ray ray, out RaycastHit bestHit)
    {
        // Use ~0 (all layers) so world-space UI canvas colliders on the UI layer are always reachable.
        // If the inspector has assigned a non-zero mask, honour it; otherwise cast against everything.
        int layerMask = interactableLayers.value != 0 ? interactableLayers.value : ~0;
        int hitCount = Physics.RaycastNonAlloc(ray, _hitBuffer, maxDistance, layerMask, QueryTriggerInteraction.Collide);
        if (hitCount <= 0)
        {
            bestHit = default;
            return false;
        }

        float bestInteractableDistance = float.MaxValue;
        int bestInteractableIndex = -1;
        float bestAnyDistance = float.MaxValue;
        int bestAnyIndex = -1;
        Transform self = transform;

        for (int i = 0; i < hitCount; i++)
        {
            RaycastHit candidate = _hitBuffer[i];
            Collider candidateCollider = candidate.collider;
            if (candidateCollider == null)
                continue;

            if (IsReticleNamed(candidateCollider.transform))
                continue;

            VRInteractable candidateInteractable = ResolveInteractable(candidateCollider);

            if (ignoreSelfColliders && candidateCollider.transform.IsChildOf(self))
            {
                if (!allowChildInteractables || candidateInteractable == null)
                    continue;
            }

            if (candidate.distance < bestAnyDistance)
            {
                bestAnyDistance = candidate.distance;
                bestAnyIndex = i;
            }

                if (IsActionableInteractable(candidateInteractable, candidateCollider) &&
                    candidate.distance < bestInteractableDistance)
                {
                    bestInteractableDistance = candidate.distance;
                    bestInteractableIndex = i;
            }
        }

        int bestIndex = bestInteractableIndex >= 0 ? bestInteractableIndex : bestAnyIndex;
        if (bestIndex < 0)
        {
            bestHit = default;
            return false;
        }

        bestHit = _hitBuffer[bestIndex];
        return true;
    }

    private static VRInteractable ResolveInteractable(Collider collider)
    {
        if (collider == null)
            return null;

        VRInteractable interactable = collider.GetComponent<VRInteractable>();
        if (interactable != null)
            return interactable;

        return collider.GetComponentInParent<VRInteractable>();
    }

    private static bool IsActionableInteractable(VRInteractable interactable, Collider sourceCollider)
    {
        if (interactable == null)
            return false;
        if (!interactable.isActiveAndEnabled || !interactable.gameObject.activeInHierarchy)
            return false;

        Transform t = sourceCollider != null ? sourceCollider.transform : interactable.transform;
        if (t == null)
            return false;

        Button button = t.GetComponent<Button>();
        if (button == null)
            button = t.GetComponentInParent<Button>();

        if (button != null)
            return button.isActiveAndEnabled && button.interactable;

        if (interactable.HasClickListeners())
            return true;

        VrHoldToLoadScene hold = t.GetComponent<VrHoldToLoadScene>();
        if (hold == null)
            hold = t.GetComponentInParent<VrHoldToLoadScene>();

        return hold != null && hold.isActiveAndEnabled;
    }

    private static void EnsureProgressImageOnTop(Image image)
    {
        if (image == null)
            return;

        image.enabled = true;
        image.transform.SetAsLastSibling();

        Canvas parentCanvas = image.GetComponentInParent<Canvas>(true);
        if (parentCanvas != null)
        {
            parentCanvas.overrideSorting = true;
            parentCanvas.sortingOrder = Mathf.Max(parentCanvas.sortingOrder, 3000);
            if (parentCanvas.worldCamera == null)
                parentCanvas.worldCamera = Camera.main;
        }
    }

    private static bool IsReticleNamed(Transform target)
    {
        if (target == null)
            return false;

        Transform cursor = target;
        while (cursor != null)
        {
            string n = cursor.name ?? string.Empty;
            if (n.IndexOf("reticle", System.StringComparison.OrdinalIgnoreCase) >= 0)
                return true;

            cursor = cursor.parent;
        }

        return false;
    }

    void ChangeTarget(VRInteractable newTarget)
    {
        if (currentTarget != null) currentTarget.GazeExit();
        
        currentTarget = newTarget;
        currentTarget.GazeEnter();
        timer = 0;
    }

    void ClearTarget()
    {
        if (currentTarget != null)
        {
            currentTarget.GazeExit();
            currentTarget = null;
        }
        timer = 0;
        if (progressImage != null) progressImage.fillAmount = 0;
    }

    void CompleteClick()
    {
        if (currentTarget != null)
        {
            lastClickedTargetName = currentTarget.gameObject.name;
            bool hadListeners = currentTarget.HasClickListeners();
            lastClickHadListeners = hadListeners;
            if ((Application.isEditor || Debug.isDebugBuild) && debugLogs)
            {
                Debug.Log("[VRGazeController] Click target=" + lastClickedTargetName + " listeners=" + hadListeners);
            }
            currentTarget.GazeClick();

            if (!hadListeners)
                TryFallbackButtonInvoke(currentTarget.transform);
            
            timer = 0;
            if (progressImage != null) progressImage.fillAmount = 0;
        }
    }

    private static bool TryFallbackButtonInvoke(Transform target)
    {
        if (target == null)
            return false;

        Button button = target.GetComponent<Button>();
        if (button == null)
            button = target.GetComponentInParent<Button>();
        if (button == null)
            button = target.GetComponentInChildren<Button>(true);

        if (button == null || !button.interactable || !button.isActiveAndEnabled)
            return false;

        button.onClick.Invoke();
        return true;
    }
}
