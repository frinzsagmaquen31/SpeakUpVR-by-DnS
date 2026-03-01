using UnityEngine;

[CreateAssetMenu(fileName = "SupabaseClientConfig", menuName = "SpeakUpVR/Supabase Client Config")]
public class SupabaseClientConfig : ScriptableObject
{
    [Header("Supabase")]
    [Tooltip("https://yllvtuaeqwvkxnmytjik.supabase.co")]
    public string projectUrl = "";
    [Tooltip("sb_publishable_xxx (publishable key mode)")]
    [TextArea(2, 4)]
    public string anonKey = "";
    public bool enableNetworkSync = true;
    [Min(1)] public int maxRetryAttempts = 5;
    [Min(0.1f)] public float baseRetryDelaySeconds = 1f;

    public static SupabaseRuntimeConfig ResolveRuntimeConfig()
    {
        SupabaseRuntimeConfig resolved = new SupabaseRuntimeConfig
        {
            projectUrl = "",
            anonKey = "",
            enableNetworkSync = true,
            maxRetryAttempts = 5,
            baseRetryDelaySeconds = 1f
        };

        SupabaseClientConfig asset = Resources.Load<SupabaseClientConfig>("SupabaseClientConfig");
        if (asset != null)
        {
            resolved.projectUrl = (asset.projectUrl ?? "").Trim();
            resolved.anonKey = (asset.anonKey ?? "").Trim();
            resolved.enableNetworkSync = asset.enableNetworkSync;
            resolved.maxRetryAttempts = Mathf.Max(1, asset.maxRetryAttempts);
            resolved.baseRetryDelaySeconds = Mathf.Max(0.1f, asset.baseRetryDelaySeconds);
        }

        return resolved;
    }
}

public struct SupabaseRuntimeConfig
{
    public string projectUrl;
    public string anonKey;
    public bool enableNetworkSync;
    public int maxRetryAttempts;
    public float baseRetryDelaySeconds;

    public bool IsConfigured =>
        enableNetworkSync &&
        !string.IsNullOrWhiteSpace(projectUrl) &&
        !string.IsNullOrWhiteSpace(anonKey);
}
