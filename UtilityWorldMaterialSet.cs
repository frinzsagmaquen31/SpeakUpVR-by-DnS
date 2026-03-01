using UnityEngine;

[CreateAssetMenu(fileName = "UtilityWorldMaterialSet", menuName = "SpeakUp/Utility World Material Set")]
public class UtilityWorldMaterialSet : ScriptableObject
{
    [Header("Optional explicit materials")]
    [SerializeField] private Material panelMaterial;
    [SerializeField] private Material buttonMaterial;

    [Header("Fallback colors")]
    [SerializeField] private Color panelColor = new Color(0.08f, 0.12f, 0.18f, 1f);
    [SerializeField] private Color buttonNormalColor = new Color(0.16f, 0.23f, 0.30f, 1f);
    [SerializeField] private Color buttonHoverColor = new Color(0.24f, 0.36f, 0.46f, 1f);
    [SerializeField] private Color buttonDisabledColor = new Color(0.10f, 0.10f, 0.10f, 1f);
    [SerializeField] private Color textColor = Color.white;
    [SerializeField] private Color statusTextColor = new Color(1f, 0.84f, 0.55f, 1f);

    private static UtilityWorldMaterialSet _runtime;
    private Material _runtimePanelMaterial;
    private Material _runtimeButtonMaterial;

    public Color ButtonNormalColor => buttonNormalColor;
    public Color ButtonHoverColor => buttonHoverColor;
    public Color ButtonDisabledColor => buttonDisabledColor;
    public Color TextColor => textColor;
    public Color StatusTextColor => statusTextColor;

    public static UtilityWorldMaterialSet Resolve()
    {
        if (_runtime != null)
        {
            _runtime.EnsureFallbackMaterials();
            return _runtime;
        }

        _runtime = Resources.Load<UtilityWorldMaterialSet>("UtilityWorldMaterialSet");
        if (_runtime == null)
        {
            _runtime = CreateInstance<UtilityWorldMaterialSet>();
            _runtime.hideFlags = HideFlags.DontSave;
        }

        _runtime.EnsureFallbackMaterials();
        return _runtime;
    }

    public Material GetPanelMaterial()
    {
        EnsureFallbackMaterials();
        return panelMaterial != null ? panelMaterial : _runtimePanelMaterial;
    }

    public Material GetButtonMaterial()
    {
        EnsureFallbackMaterials();
        return buttonMaterial != null ? buttonMaterial : _runtimeButtonMaterial;
    }

    private void EnsureFallbackMaterials()
    {
        if (_runtimePanelMaterial == null)
            _runtimePanelMaterial = CreateRuntimeMaterial("Utility_Panel_Runtime", panelColor);

        if (_runtimeButtonMaterial == null)
            _runtimeButtonMaterial = CreateRuntimeMaterial("Utility_Button_Runtime", buttonNormalColor);
    }

    private static Material CreateRuntimeMaterial(string materialName, Color color)
    {
        Shader shader = FindSafeWorldShader();
        if (shader == null)
            shader = Shader.Find("Standard");

        Material material = new Material(shader)
        {
            name = materialName,
            hideFlags = HideFlags.DontSave
        };

        if (material.HasProperty("_BaseColor"))
            material.SetColor("_BaseColor", color);
        if (material.HasProperty("_Color"))
            material.SetColor("_Color", color);

        return material;
    }

    private static Shader FindSafeWorldShader()
    {
        // Prefer URP shaders in this project; fallback to built-in if unavailable.
        string[] candidates =
        {
            "Universal Render Pipeline/Lit",
            "Universal Render Pipeline/Simple Lit",
            "Unlit/Color",
            "Standard"
        };

        for (int i = 0; i < candidates.Length; i++)
        {
            Shader shader = Shader.Find(candidates[i]);
            if (shader != null)
                return shader;
        }

        return null;
    }
}

