using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public static class VrUiFactory
{
    private static Font _defaultFont;
    private static int _interactionLayer = int.MinValue;
    private static readonly Color ButtonBaseColor = new Color(0.09f, 0.38f, 0.51f, 0.95f);
    private static readonly Color ButtonHoverColor = new Color(0.14f, 0.50f, 0.66f, 1f);
    private static readonly Color ButtonPressedColor = new Color(0.07f, 0.30f, 0.41f, 1f);
    private static readonly Color ButtonDisabledColor = new Color(0.11f, 0.14f, 0.17f, 0.6f);
    private static readonly Color ButtonBorderColor = new Color(0.76f, 0.91f, 1f, 0.26f);
    private static readonly Color PanelBorderColor = new Color(0.72f, 0.88f, 1f, 0.20f);

    public static int GetInteractionLayer()
    {
        if (_interactionLayer != int.MinValue)
            return _interactionLayer;

        int uiLayer = LayerMask.NameToLayer("UI");
        _interactionLayer = uiLayer >= 0 ? uiLayer : 0;
        return _interactionLayer;
    }

    private static void ApplyInteractionLayer(GameObject gameObject)
    {
        if (gameObject == null) return;
        gameObject.layer = GetInteractionLayer();
    }

    public static Font GetDefaultFont()
    {
        if (_defaultFont == null)
            _defaultFont = Resources.GetBuiltinResource<Font>("Arial.ttf");
        return _defaultFont;
    }

    public static Canvas CreateHeadLockedCanvas(string name, Vector2 size, float distance = 2.0f, float verticalOffset = 0f, float horizontalOffset = 0f, float scale = 0.0022f)
    {
        EnsureEventSystem();

        GameObject root = new GameObject(name, typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster), typeof(VrHeadLockedCanvasAnchor));
        ApplyInteractionLayer(root);
        Canvas canvas = root.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.WorldSpace;

        Camera cameraRef = Camera.main;
        if (cameraRef == null)
            cameraRef = Object.FindObjectOfType<Camera>();
        canvas.worldCamera = cameraRef;
        canvas.sortingOrder = 500;

        CanvasScaler scaler = root.GetComponent<CanvasScaler>();
        scaler.dynamicPixelsPerUnit = 20f;
        scaler.referencePixelsPerUnit = 100f;

        RectTransform rect = root.GetComponent<RectTransform>();
        rect.sizeDelta = size;
        root.transform.localScale = Vector3.one * scale;

        VrHeadLockedCanvasAnchor anchor = root.GetComponent<VrHeadLockedCanvasAnchor>();
        anchor.distance = distance;
        anchor.verticalOffset = verticalOffset;
        anchor.horizontalOffset = horizontalOffset;
        anchor.AttachToMainCamera();

        return canvas;
    }

    // Utility-scenes should prefer scene/world-mounted canvases over head-locked overlays.
    public static Canvas CreateUtilitySceneCanvas(string name, Vector2 size, float distance = 1.55f, float verticalOffset = -0.08f, float horizontalOffset = 0f, float scale = 0.0022f)
    {
        EnsureEventSystem();

        GameObject named = GameObject.Find(name);
        if (named != null)
        {
            Canvas namedCanvas = named.GetComponent<Canvas>();
            if (namedCanvas != null)
            {
                EnsureCanvasCamera(namedCanvas);
                PlaceUtilityCanvasInFrontOfCamera(namedCanvas.transform, distance, verticalOffset, horizontalOffset);
                return namedCanvas;
            }
        }

        GameObject root = new GameObject(name, typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        ApplyInteractionLayer(root);

        Canvas canvas = root.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.WorldSpace;
        canvas.sortingOrder = 450;
        EnsureCanvasCamera(canvas);

        CanvasScaler scaler = root.GetComponent<CanvasScaler>();
        scaler.dynamicPixelsPerUnit = 20f;
        scaler.referencePixelsPerUnit = 100f;

        RectTransform rect = root.GetComponent<RectTransform>();
        rect.sizeDelta = size;
        root.transform.localScale = Vector3.one * scale;

        PlaceUtilityCanvasInFrontOfCamera(root.transform, distance, verticalOffset, horizontalOffset);

        return canvas;
    }

    private static void PlaceUtilityCanvasInFrontOfCamera(Transform canvasTransform, float distance, float verticalOffset, float horizontalOffset)
    {
        if (canvasTransform == null)
            return;

        Camera cameraRef = Camera.main;
        if (cameraRef == null)
            cameraRef = Object.FindObjectOfType<Camera>();
        if (cameraRef == null)
            return;

        Transform cameraTransform = cameraRef.transform;

        canvasTransform.SetParent(null, true);
        canvasTransform.position =
            cameraTransform.position +
            cameraTransform.forward * distance +
            cameraTransform.right * horizontalOffset +
            cameraTransform.up * verticalOffset;
        canvasTransform.rotation = cameraTransform.rotation;
    }

    public static VRGazeController EnsureSceneGazeController()
    {
        Camera cameraRef = Camera.main;
        if (cameraRef == null)
            cameraRef = Object.FindObjectOfType<Camera>();
        if (cameraRef == null)
            return null;

        VRGazeController gaze = cameraRef.GetComponent<VRGazeController>();
        if (gaze == null)
            gaze = cameraRef.gameObject.AddComponent<VRGazeController>();

        gaze.allowChildInteractables = true;
        gaze.ignoreSelfColliders = true;
        gaze.activationTime = 1.5f;

        // Cast against all layers so world-space UI buttons (on the UI layer) are always hittable.
        gaze.interactableLayers = ~0;

        EnsureReticleObjectsActive();

        Image progressImage = gaze.progressImage;
        if (progressImage == null || progressImage.gameObject == null || !progressImage.gameObject.activeInHierarchy)
            progressImage = EnsureReticleProgressImage();
        else
            ConfigureProgressImage(progressImage);

        gaze.progressImage = progressImage;

        if ((Application.isEditor || Debug.isDebugBuild) && progressImage != null)
        {
            string path = BuildHierarchyPath(progressImage.transform);
            Debug.Log("[VrUiFactory] progressImage assigned: " + path + " | color=" + progressImage.color);
        }
        else if (Application.isEditor || Debug.isDebugBuild)
        {
            Debug.LogWarning("[VrUiFactory] EnsureReticleProgressImage returned null - gaze fill ring will be invisible.");
        }

        return gaze;
    }

    private static string BuildHierarchyPath(Transform t)
    {
        if (t == null) return "(null)";
        System.Text.StringBuilder sb = new System.Text.StringBuilder(t.name);
        Transform cursor = t.parent;
        while (cursor != null)
        {
            sb.Insert(0, cursor.name + "/");
            cursor = cursor.parent;
        }
        return sb.ToString();
    }

    public static Image EnsureReticleProgressImage(bool createIfMissing = false)
    {
        Image image = FindReticleProgressImage();
        if (image != null)
        {
            EnsureParentChainActive(image.transform);
            ConfigureProgressImage(image);
            return image;
        }

        if (!createIfMissing)
            return null;

        GameObject reticleRoot = FindReticleRootObject();
        if (reticleRoot != null)
        {
            Image createdOnReticle = CreateReticleProgressUnderRoot(reticleRoot.transform);
            if (createdOnReticle != null)
                return createdOnReticle;
        }

        Canvas hostCanvas = FindReticleCanvas();
        if (hostCanvas == null)
            hostCanvas = CreateFallbackReticleCanvas();

        if (hostCanvas == null)
            return null;

        GameObject progressGo = new GameObject("Reticle Progress", typeof(RectTransform), typeof(Image));
        ApplyInteractionLayer(progressGo);
        progressGo.transform.SetParent(hostCanvas.transform, false);

        RectTransform rect = progressGo.GetComponent<RectTransform>();
        rect.anchorMin = new Vector2(0.5f, 0.5f);
        rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = Vector2.zero;
        rect.sizeDelta = new Vector2(28f, 28f);

        Image created = progressGo.GetComponent<Image>();
        ConfigureProgressImage(created);

        return created;
    }

    private static Image CreateReticleProgressUnderRoot(Transform reticleRoot)
    {
        if (reticleRoot == null)
            return null;

        Canvas hostCanvas = reticleRoot.GetComponentInChildren<Canvas>(true);
        if (hostCanvas == null)
        {
            GameObject canvasGo = new GameObject("ReticleCanvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            ApplyInteractionLayer(canvasGo);
            canvasGo.transform.SetParent(reticleRoot, false);

            hostCanvas = canvasGo.GetComponent<Canvas>();
            hostCanvas.renderMode = RenderMode.WorldSpace;
            EnsureCanvasCamera(hostCanvas);

            RectTransform canvasRect = canvasGo.GetComponent<RectTransform>();
            canvasRect.sizeDelta = new Vector2(300f, 300f);
            canvasGo.transform.localPosition = new Vector3(0f, 0f, 0.02f);
            canvasGo.transform.localRotation = Quaternion.identity;
            canvasGo.transform.localScale = Vector3.one * 0.0012f;
        }

        GameObject progressGo = new GameObject("Reticle Progress", typeof(RectTransform), typeof(Image));
        ApplyInteractionLayer(progressGo);
        progressGo.transform.SetParent(hostCanvas.transform, false);

        RectTransform rect = progressGo.GetComponent<RectTransform>();
        rect.anchorMin = new Vector2(0.5f, 0.5f);
        rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = Vector2.zero;
        rect.sizeDelta = new Vector2(38f, 38f);

        Image image = progressGo.GetComponent<Image>();
        ConfigureProgressImage(image);
        EnsureParentChainActive(progressGo.transform);
        return image;
    }

    private static void ConfigureProgressImage(Image image)
    {
        if (image == null)
            return;

        image.enabled = true;
        image.type = Image.Type.Filled;
        image.fillMethod = Image.FillMethod.Radial360;
        image.fillOrigin = 2;
        image.fillClockwise = false;
        image.fillAmount = 0f;
        image.transform.SetAsLastSibling();

        Canvas parentCanvas = image.GetComponentInParent<Canvas>(true);
        if (parentCanvas != null && IsReticleCanvas(parentCanvas.transform))
        {
            parentCanvas.overrideSorting = true;
            parentCanvas.sortingOrder = Mathf.Max(parentCanvas.sortingOrder, 2000);
            if (parentCanvas.worldCamera == null)
                EnsureCanvasCamera(parentCanvas);
        }

        Color c = image.color;
        if (c.a < 0.85f)
            c.a = 0.95f;
        if (c.r <= 0.05f && c.g <= 0.05f && c.b <= 0.05f)
            c = new Color(1f, 1f, 1f, c.a);
        image.color = c;
    }

    private static bool IsReticleCanvas(Transform t)
    {
        Transform cursor = t;
        while (cursor != null)
        {
            string n = cursor.name ?? string.Empty;
            if (n.IndexOf("reticle", System.StringComparison.OrdinalIgnoreCase) >= 0)
                return true;
            cursor = cursor.parent;
        }

        return false;
    }

    private static Canvas FindReticleCanvas()
    {
        GameObject reticleRoot = FindReticleRootObject();
        if (reticleRoot != null)
        {
            Canvas fromReticle = reticleRoot.GetComponentInChildren<Canvas>(true);
            if (fromReticle != null)
                return fromReticle;
        }

        Canvas[] canvases = Object.FindObjectsOfType<Canvas>(true);
        for (int i = 0; i < canvases.Length; i++)
        {
            Canvas canvas = canvases[i];
            if (canvas == null)
                continue;

            string name = canvas.gameObject.name ?? string.Empty;
            if (name.IndexOf("reticle", System.StringComparison.OrdinalIgnoreCase) >= 0)
                return canvas;
        }

        return null;
    }

    private static Canvas CreateFallbackReticleCanvas()
    {
        GameObject existing = GameObject.Find("SpeakUpRuntimeReticleCanvas");
        if (existing != null)
        {
            Canvas existingCanvas = existing.GetComponent<Canvas>();
            if (existingCanvas != null)
                return existingCanvas;
        }

        GameObject go = new GameObject("SpeakUpRuntimeReticleCanvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        ApplyInteractionLayer(go);

        Canvas canvas = go.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.WorldSpace;
        canvas.sortingOrder = 2000;
        EnsureCanvasCamera(canvas);

        CanvasScaler scaler = go.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ConstantPixelSize;

        Camera cameraRef = Camera.main;
        if (cameraRef == null)
            cameraRef = Object.FindObjectOfType<Camera>();

        if (cameraRef != null)
        {
            Transform cameraTransform = cameraRef.transform;
            go.transform.SetParent(cameraTransform, false);
            go.transform.localPosition = new Vector3(0f, 0f, 1.0f);
            go.transform.localRotation = Quaternion.identity;
            go.transform.localScale = Vector3.one * 0.0012f;
        }

        RectTransform rect = go.GetComponent<RectTransform>();
        rect.sizeDelta = new Vector2(240f, 240f);

        return canvas;
    }

    private static Image FindReticleProgressImage()
    {
        GameObject exactCanvasPath = GameObject.Find("Player/Main Camera/Reticle/Canvas/Reticle Progress");
        if (exactCanvasPath != null)
        {
            Image image = exactCanvasPath.GetComponent<Image>();
            if (image != null) return image;
        }

        GameObject exactPath = GameObject.Find("Player/Main Camera/Reticle/Reticle Progress");
        if (exactPath != null)
        {
            Image image = exactPath.GetComponent<Image>();
            if (image != null) return image;
        }

        GameObject altCanvasPath = GameObject.Find("Main Camera/Reticle/Canvas/Reticle Progress");
        if (altCanvasPath != null)
        {
            Image image = altCanvasPath.GetComponent<Image>();
            if (image != null) return image;
        }

        GameObject exact = GameObject.Find("Reticle Progress");
        if (exact != null)
        {
            Image image = exact.GetComponent<Image>();
            if (image != null) return image;
        }

        GameObject reticleRoot = FindReticleRootObject();
        if (reticleRoot != null)
        {
            Image[] reticleImages = reticleRoot.GetComponentsInChildren<Image>(true);
            Image best = null;
            for (int i = 0; i < reticleImages.Length; i++)
            {
                Image candidate = reticleImages[i];
                if (candidate == null)
                    continue;

                string name = candidate.gameObject.name ?? string.Empty;
                if (name.IndexOf("progress", System.StringComparison.OrdinalIgnoreCase) >= 0)
                    return candidate;

                if (best == null && candidate.type == Image.Type.Filled)
                    best = candidate;
            }

            if (best != null)
                return best;

            if (reticleImages.Length > 0)
                return reticleImages[0];
        }

        Image[] images = Object.FindObjectsOfType<Image>(true);
        for (int i = 0; i < images.Length; i++)
        {
            Image image = images[i];
            if (image == null) continue;

            string name = image.gameObject.name;
            if (name.IndexOf("reticle", System.StringComparison.OrdinalIgnoreCase) >= 0 &&
                name.IndexOf("progress", System.StringComparison.OrdinalIgnoreCase) >= 0)
            {
                return image;
            }
        }

        return null;
    }

    private static void EnsureReticleObjectsActive()
    {
        GameObject reticle = FindReticleRootObject();
        if (reticle != null)
            EnsureParentChainActive(reticle.transform);

        GameObject reticleProgress = GameObject.Find("Player/Main Camera/Reticle/Canvas/Reticle Progress");
        if (reticleProgress == null)
            reticleProgress = GameObject.Find("Main Camera/Reticle/Canvas/Reticle Progress");
        if (reticleProgress == null)
            reticleProgress = GameObject.Find("Player/Main Camera/Reticle/Reticle Progress");
        if (reticleProgress == null)
            reticleProgress = GameObject.Find("Reticle Progress");
        if (reticleProgress != null)
            EnsureParentChainActive(reticleProgress.transform);
    }

    private static GameObject FindReticleRootObject()
    {
        GameObject byPath = GameObject.Find("Player/Main Camera/Reticle");
        if (byPath != null)
            return byPath;

        GameObject altPath = GameObject.Find("Main Camera/Reticle");
        if (altPath != null)
            return altPath;

        return GameObject.Find("Reticle");
    }

    private static void EnsureParentChainActive(Transform target)
    {
        Transform cursor = target;
        while (cursor != null)
        {
            if (!cursor.gameObject.activeSelf)
                cursor.gameObject.SetActive(true);
            cursor = cursor.parent;
        }
    }

    public static void DisableLegacyUtilityStartButton()
    {
        GameObject legacyStart = GameObject.Find("StartButton");
        if (legacyStart != null)
            legacyStart.SetActive(false);
    }

    public static void DisableRuntimeUtilityPanels()
    {
        // Only disable legacy world-mesh panels, NOT the Vr* runtime canvases
        string[] panelNames =
        {
            "StatisticsCanvas",
            "DictionaryCanvas",
            "SettingsCanvas",
            "StatisticsPanelRoot",
            "DictionaryPanelRoot",
            "SettingsPanelRoot"
        };

        for (int i = 0; i < panelNames.Length; i++)
        {
            GameObject panel = GameObject.Find(panelNames[i]);
            if (panel != null)
                panel.SetActive(false);
        }
    }

    public static void DisableLegacyUtilityMenuCanvas()
    {
        LevelLoader[] loaders = Object.FindObjectsOfType<LevelLoader>(true);
        for (int i = 0; i < loaders.Length; i++)
        {
            LevelLoader loader = loaders[i];
            if (loader == null) continue;

            GameObject go = loader.gameObject;
            if (go == null) continue;
            if (go.name.StartsWith("Vr", System.StringComparison.Ordinal))
                continue;

            go.SetActive(false);
        }
    }

    public static void DisableLegacyUtilityInteractablesOutsideVrCanvases()
    {
        VRInteractable[] interactables = Object.FindObjectsOfType<VRInteractable>(true);
        for (int i = 0; i < interactables.Length; i++)
        {
            VRInteractable interactable = interactables[i];
            if (interactable == null)
                continue;

            if (interactable.GetComponent<VrButtonGazeBridge>() != null)
                continue;

            if (IsUnderVrCanvas(interactable.transform))
                continue;

            Collider collider = interactable.GetComponent<Collider>();
            if (collider != null)
                collider.enabled = false;

            Button button = interactable.GetComponent<Button>();
            if (button != null)
                button.interactable = false;

            interactable.enabled = false;
        }
    }

    private static void EnsureCanvasCamera(Canvas canvas)
    {
        if (canvas == null || canvas.worldCamera != null)
            return;

        Camera cameraRef = Camera.main;
        if (cameraRef == null)
            cameraRef = Object.FindObjectOfType<Camera>();

        canvas.worldCamera = cameraRef;
    }

    private static bool IsUnderVrCanvas(Transform transform)
    {
        Transform cursor = transform;
        while (cursor != null)
        {
            Canvas canvas = cursor.GetComponent<Canvas>();
            if (canvas != null && canvas.gameObject.name.StartsWith("Vr", System.StringComparison.Ordinal))
                return true;

            cursor = cursor.parent;
        }

        return false;
    }

    public static RectTransform CreatePanel(Transform parent, string name, Color background)
    {
        GameObject panel = new GameObject(name, typeof(RectTransform), typeof(Image));
        ApplyInteractionLayer(panel);
        panel.transform.SetParent(parent, false);

        RectTransform rect = panel.GetComponent<RectTransform>();
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;

        Image image = panel.GetComponent<Image>();
        image.color = background;

        if (background.a > 0.03f)
        {
            Outline outline = panel.GetComponent<Outline>();
            if (outline == null) outline = panel.AddComponent<Outline>();
            outline.effectColor = PanelBorderColor;
            outline.effectDistance = new Vector2(1.2f, -1.2f);
            outline.useGraphicAlpha = true;
        }

        return rect;
    }

    public static RectTransform CreateVerticalLayout(Transform parent, string name, RectOffset padding, float spacing)
    {
        GameObject go = new GameObject(name, typeof(RectTransform), typeof(VerticalLayoutGroup), typeof(ContentSizeFitter));
        ApplyInteractionLayer(go);
        go.transform.SetParent(parent, false);

        RectTransform rect = go.GetComponent<RectTransform>();
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;

        VerticalLayoutGroup layout = go.GetComponent<VerticalLayoutGroup>();
        layout.padding = padding;
        layout.spacing = spacing;
        layout.childAlignment = TextAnchor.UpperLeft;
        layout.childControlHeight = true;
        layout.childControlWidth = true;
        layout.childForceExpandHeight = false;
        layout.childForceExpandWidth = true;

        ContentSizeFitter fitter = go.GetComponent<ContentSizeFitter>();
        fitter.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;
        fitter.verticalFit = ContentSizeFitter.FitMode.Unconstrained;

        return rect;
    }

    public static RectTransform CreateRow(Transform parent, string name, float minHeight, float spacing = 8f)
    {
        GameObject go = new GameObject(name, typeof(RectTransform), typeof(HorizontalLayoutGroup), typeof(LayoutElement));
        ApplyInteractionLayer(go);
        go.transform.SetParent(parent, false);

        HorizontalLayoutGroup layout = go.GetComponent<HorizontalLayoutGroup>();
        layout.spacing = spacing;
        layout.childAlignment = TextAnchor.MiddleLeft;
        layout.childControlHeight = true;
        layout.childControlWidth = false;
        layout.childForceExpandHeight = false;
        layout.childForceExpandWidth = false;

        LayoutElement element = go.GetComponent<LayoutElement>();
        element.minHeight = minHeight;

        return go.GetComponent<RectTransform>();
    }

    public static Text CreateText(Transform parent, string name, string value, int fontSize, TextAnchor anchor, Color color, FontStyle style = FontStyle.Normal, float minHeight = 0f)
    {
        GameObject go = new GameObject(name, typeof(RectTransform), typeof(Text), typeof(LayoutElement));
        ApplyInteractionLayer(go);
        go.transform.SetParent(parent, false);

        Text text = go.GetComponent<Text>();
        text.font = GetDefaultFont();
        text.text = value;
        text.fontSize = fontSize;
        text.color = color;
        text.alignment = anchor;
        text.fontStyle = style;
        text.horizontalOverflow = HorizontalWrapMode.Wrap;
        text.verticalOverflow = VerticalWrapMode.Overflow;

        LayoutElement element = go.GetComponent<LayoutElement>();
        if (minHeight > 0f)
            element.minHeight = minHeight;

        return text;
    }

    public static Button CreateButton(Transform parent, string name, string label, UnityAction onClick, float minWidth = 0f, float minHeight = 54f)
    {
        GameObject buttonGo = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button), typeof(LayoutElement));
        ApplyInteractionLayer(buttonGo);
        buttonGo.transform.SetParent(parent, false);
        RectTransform buttonRect = buttonGo.GetComponent<RectTransform>();
        buttonRect.sizeDelta = new Vector2(minWidth > 0f ? minWidth : 160f, Mathf.Max(40f, minHeight));

        Image image = buttonGo.GetComponent<Image>();
        image.color = ButtonBaseColor;

        Outline buttonOutline = buttonGo.GetComponent<Outline>();
        if (buttonOutline == null) buttonOutline = buttonGo.AddComponent<Outline>();
        buttonOutline.effectColor = ButtonBorderColor;
        buttonOutline.effectDistance = new Vector2(1.0f, -1.0f);
        buttonOutline.useGraphicAlpha = true;

        Button button = buttonGo.GetComponent<Button>();
        ColorBlock colors = button.colors;
        colors.normalColor = image.color;
        colors.highlightedColor = ButtonHoverColor;
        colors.pressedColor = ButtonPressedColor;
        colors.selectedColor = colors.highlightedColor;
        colors.disabledColor = ButtonDisabledColor;
        button.colors = colors;
        if (onClick != null)
            button.onClick.AddListener(onClick);

        LayoutElement element = buttonGo.GetComponent<LayoutElement>();
        element.minHeight = minHeight;
        if (minWidth > 0f)
            element.minWidth = minWidth;

        // Use one gaze bridge path for runtime buttons to avoid duplicate listeners/colliders.
        if (buttonGo.GetComponent<VrButtonGazeBridge>() == null)
            buttonGo.AddComponent<VrButtonGazeBridge>();

        GameObject textGo = new GameObject("Label", typeof(RectTransform), typeof(Text));
        ApplyInteractionLayer(textGo);
        textGo.transform.SetParent(buttonGo.transform, false);
        RectTransform textRect = textGo.GetComponent<RectTransform>();
        textRect.anchorMin = Vector2.zero;
        textRect.anchorMax = Vector2.one;
        textRect.offsetMin = Vector2.zero;
        textRect.offsetMax = Vector2.zero;

        Text text = textGo.GetComponent<Text>();
        text.font = GetDefaultFont();
        text.text = label;
        text.fontSize = 22;
        text.alignment = TextAnchor.MiddleCenter;
        text.color = new Color(0.97f, 0.99f, 1f, 1f);
        text.fontStyle = FontStyle.Bold;

        return button;
    }

    public static InputField CreateInputField(Transform parent, string name, string placeholder, float minHeight = 52f)
    {
        GameObject fieldGo = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(InputField), typeof(LayoutElement));
        ApplyInteractionLayer(fieldGo);
        fieldGo.transform.SetParent(parent, false);

        Image image = fieldGo.GetComponent<Image>();
        image.color = new Color(0.08f, 0.13f, 0.18f, 0.92f);

        Outline fieldOutline = fieldGo.GetComponent<Outline>();
        if (fieldOutline == null) fieldOutline = fieldGo.AddComponent<Outline>();
        fieldOutline.effectColor = new Color(0.72f, 0.88f, 1f, 0.24f);
        fieldOutline.effectDistance = new Vector2(1f, -1f);
        fieldOutline.useGraphicAlpha = true;

        LayoutElement element = fieldGo.GetComponent<LayoutElement>();
        element.minHeight = minHeight;

        InputField input = fieldGo.GetComponent<InputField>();
        input.lineType = InputField.LineType.SingleLine;

        RectTransform rootRect = fieldGo.GetComponent<RectTransform>();

        GameObject placeholderGo = new GameObject("Placeholder", typeof(RectTransform), typeof(Text));
        ApplyInteractionLayer(placeholderGo);
        placeholderGo.transform.SetParent(fieldGo.transform, false);
        RectTransform placeholderRect = placeholderGo.GetComponent<RectTransform>();
        placeholderRect.anchorMin = Vector2.zero;
        placeholderRect.anchorMax = Vector2.one;
        placeholderRect.offsetMin = new Vector2(12f, 6f);
        placeholderRect.offsetMax = new Vector2(-12f, -6f);

        Text placeholderText = placeholderGo.GetComponent<Text>();
        placeholderText.font = GetDefaultFont();
        placeholderText.text = placeholder;
        placeholderText.fontSize = 22;
        placeholderText.alignment = TextAnchor.MiddleLeft;
        placeholderText.color = new Color(0.78f, 0.86f, 0.92f, 0.62f);
        placeholderText.fontStyle = FontStyle.Italic;

        GameObject textGo = new GameObject("Text", typeof(RectTransform), typeof(Text));
        ApplyInteractionLayer(textGo);
        textGo.transform.SetParent(fieldGo.transform, false);
        RectTransform textRect = textGo.GetComponent<RectTransform>();
        textRect.anchorMin = Vector2.zero;
        textRect.anchorMax = Vector2.one;
        textRect.offsetMin = new Vector2(12f, 6f);
        textRect.offsetMax = new Vector2(-12f, -6f);

        Text inputText = textGo.GetComponent<Text>();
        inputText.font = GetDefaultFont();
        inputText.text = "";
        inputText.fontSize = 22;
        inputText.alignment = TextAnchor.MiddleLeft;
        inputText.color = new Color(0.95f, 0.98f, 1f, 1f);

        input.textComponent = inputText;
        input.placeholder = placeholderText;

        rootRect.sizeDelta = new Vector2(rootRect.sizeDelta.x, minHeight);

        return input;
    }

    public static void SetButtonLabel(Button button, string label)
    {
        if (button == null) return;
        Text text = button.GetComponentInChildren<Text>(true);
        if (text != null)
            text.text = label;
    }

    public static void SetButtonHighlighted(Button button, bool highlighted)
    {
        if (button == null) return;

        Color normal = highlighted
            ? new Color(0.20f, 0.60f, 0.76f, 0.98f)
            : ButtonBaseColor;

        Image image = button.GetComponent<Image>();
        if (image != null)
            image.color = normal;

        ColorBlock colors = button.colors;
        colors.normalColor = normal;
        colors.selectedColor = normal;
        button.colors = colors;
    }

    public static void EnsureEventSystem()
    {
        EventSystem current = EventSystem.current;
        if (current != null)
            return;

        GameObject eventSystemGo = new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));
        Object.DontDestroyOnLoad(eventSystemGo);
    }
}
