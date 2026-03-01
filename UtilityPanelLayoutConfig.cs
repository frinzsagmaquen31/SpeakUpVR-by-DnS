using UnityEngine;
#if UNITY_EDITOR
using UnityEditor;
#endif

[CreateAssetMenu(fileName = "UtilityPanelLayoutConfig", menuName = "SpeakUpVR/Utility Panel Layout Config")]
public class UtilityPanelLayoutConfig : ScriptableObject
{
    [System.Serializable]
    public struct PanelPose
    {
        public Vector2 size;
        public float distance;
        public float verticalOffset;
        public float horizontalOffset;
        public float scale;
    }

    [Header("Result Panel")]
    public PanelPose resultPanel = new PanelPose
    {
        size = new Vector2(680f, 440f),
        distance = 1.20f,
        verticalOffset = 0f,
        horizontalOffset = 0f,
        scale = 0.0021f
    };

    [Header("Statistics Panel")]
    public PanelPose statisticsPanel = new PanelPose
    {
        size = new Vector2(1180f, 860f),
        distance = 1.45f,
        verticalOffset = -1.05f,
        horizontalOffset = 0f,
        scale = 0.0026f
    };

    [Header("Dictionary Panel")]
    public PanelPose dictionaryPanel = new PanelPose
    {
        size = new Vector2(1180f, 860f),
        distance = 1.45f,
        verticalOffset = -1.05f,
        horizontalOffset = 0f,
        scale = 0.0026f
    };

    [Header("Settings Panel")]
    public PanelPose settingsPanel = new PanelPose
    {
        size = new Vector2(1180f, 860f),
        distance = 1.45f,
        verticalOffset = -1.05f,
        horizontalOffset = 0f,
        scale = 0.0026f
    };

    private static UtilityPanelLayoutConfig _runtime;

    public static UtilityPanelLayoutConfig Resolve()
    {
        if (_runtime != null)
            return _runtime;

        _runtime = Resources.Load<UtilityPanelLayoutConfig>("UtilityPanelLayoutConfig");
        if (_runtime == null)
        {
            _runtime = CreateInstance<UtilityPanelLayoutConfig>();
            _runtime.hideFlags = HideFlags.DontSave;
        }

        return _runtime;
    }

#if UNITY_EDITOR
    [InitializeOnLoadMethod]
    private static void EnsureAssetExistsInEditor()
    {
        const string assetPath = "Assets/Resources/UtilityPanelLayoutConfig.asset";
        UtilityPanelLayoutConfig existing = AssetDatabase.LoadAssetAtPath<UtilityPanelLayoutConfig>(assetPath);
        if (existing != null)
            return;

        UtilityPanelLayoutConfig created = CreateInstance<UtilityPanelLayoutConfig>();
        AssetDatabase.CreateAsset(created, assetPath);
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log("[UtilityPanelLayoutConfig] Created default config asset at " + assetPath);
    }
#endif
}
