using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

[DisallowMultipleComponent]
public class AudienceCrowdSpawner : MonoBehaviour
{
    [Header("General")]
    [Min(0)] public int maxAudienceCount = 120;
    [Min(0)] public int fallbackRows = 5;
    [Min(0)] public int fallbackColumns = 8;
    [Min(0.1f)] public float fallbackSpacingX = 0.85f;
    [Min(0.1f)] public float fallbackSpacingZ = 0.95f;
    public bool debugLogs;

    private Material _boyMaterial;
    private Material _girlMaterial;

    private void Start()
    {
        string sceneName = SceneManager.GetActiveScene().name;
        if (!GameFlowConfig.IsSpeechLevelScene(sceneName))
            return;

        SpawnAudience(sceneName);
    }

    private void SpawnAudience(string sceneName)
    {
        if (GameObject.Find("SpeakUp_AudienceRoot") != null)
            return;

        GameObject root = new GameObject("SpeakUp_AudienceRoot");
        int ignoreLayer = LayerMask.NameToLayer("Ignore Raycast");
        if (ignoreLayer >= 0)
            root.layer = ignoreLayer;

        List<SeatInfo> seats = FindChairSeats();
        int spawned = 0;
        int limit = maxAudienceCount > 0 ? maxAudienceCount : int.MaxValue;

        for (int i = 0; i < seats.Count && spawned < limit; i++)
        {
            SeatInfo seat = seats[i];
            if (!seat.isValid)
                continue;

            GameObject actor = CreateAudienceActor(spawned % 2 == 0, seat.scaleHint);
            actor.transform.SetParent(root.transform, true);
            actor.transform.position = seat.position;
            actor.transform.rotation = seat.rotation;
            spawned++;
        }

        if (spawned == 0)
        {
            spawned = SpawnFallbackAudience(root.transform, sceneName, limit);
        }

        if (debugLogs)
            Debug.Log("[AudienceCrowdSpawner] Spawned audience count=" + spawned + " scene=" + sceneName);
    }

    private int SpawnFallbackAudience(Transform parent, string sceneName, int limit)
    {
        Camera cam = Camera.main;
        if (cam == null)
            cam = FindObjectOfType<Camera>();
        if (cam == null)
            return 0;

        Vector3 anchor = cam.transform.position + cam.transform.forward * 7.5f + Vector3.down * 1.2f;
        Vector3 right = cam.transform.right;
        Vector3 forward = Vector3.ProjectOnPlane(cam.transform.forward, Vector3.up).normalized;
        if (forward.sqrMagnitude < 0.001f)
            forward = Vector3.forward;

        int created = 0;
        float width = (fallbackColumns - 1) * fallbackSpacingX;
        for (int r = 0; r < fallbackRows && created < limit; r++)
        {
            for (int c = 0; c < fallbackColumns && created < limit; c++)
            {
                float x = c * fallbackSpacingX - width * 0.5f;
                float z = r * fallbackSpacingZ;
                Vector3 pos = anchor + right * x + forward * z;

                GameObject actor = CreateAudienceActor(created % 2 == 0, 1f);
                actor.transform.SetParent(parent, true);
                actor.transform.position = pos;
                actor.transform.rotation = Quaternion.LookRotation(-forward, Vector3.up);
                created++;
            }
        }

        return created;
    }

    private List<SeatInfo> FindChairSeats()
    {
        List<SeatInfo> seats = new List<SeatInfo>(256);
        Renderer[] renderers = FindObjectsOfType<Renderer>(true);
        HashSet<int> seen = new HashSet<int>();

        for (int i = 0; i < renderers.Length; i++)
        {
            Renderer r = renderers[i];
            if (r == null || !r.enabled)
                continue;

            string n = (r.gameObject.name ?? string.Empty).ToLowerInvariant();
            if (!(n.Contains("chair") || n.Contains("seat")))
                continue;

            Bounds b = r.bounds;
            float maxDim = Mathf.Max(b.size.x, Mathf.Max(b.size.y, b.size.z));
            if (maxDim > 4.0f)
                continue;
            if (b.size.x < 0.05f || b.size.z < 0.05f)
                continue;

            int id = r.transform.GetInstanceID();
            if (seen.Contains(id))
                continue;
            seen.Add(id);

            Vector3 seatPos = new Vector3(
                b.center.x,
                b.min.y + b.size.y * 0.72f,
                b.center.z);

            Quaternion rot = Quaternion.Euler(0f, r.transform.eulerAngles.y + 180f, 0f);
            float scaleHint = Mathf.Clamp((b.size.x + b.size.z) * 0.5f / 0.55f, 0.8f, 1.2f);
            seats.Add(new SeatInfo
            {
                isValid = true,
                position = seatPos,
                rotation = rot,
                scaleHint = scaleHint
            });
        }

        return seats;
    }

    private GameObject CreateAudienceActor(bool isBoy, float scaleHint)
    {
        GameObject root = new GameObject(isBoy ? "AudienceBoy" : "AudienceGirl");
        int ignoreLayer = LayerMask.NameToLayer("Ignore Raycast");
        if (ignoreLayer >= 0)
            root.layer = ignoreLayer;

        float s = Mathf.Clamp(scaleHint, 0.8f, 1.2f);

        GameObject body = CreatePrimitivePart(PrimitiveType.Capsule, root.transform, new Vector3(0f, 0.52f * s, 0f), new Vector3(0.22f, 0.38f, 0.18f) * s, isBoy);
        GameObject head = CreatePrimitivePart(PrimitiveType.Sphere, root.transform, new Vector3(0f, 0.82f * s, 0.02f * s), new Vector3(0.16f, 0.16f, 0.16f) * s, isBoy);
        GameObject legL = CreatePrimitivePart(PrimitiveType.Cube, root.transform, new Vector3(-0.06f * s, 0.27f * s, 0.12f * s), new Vector3(0.08f, 0.20f, 0.25f) * s, isBoy);
        GameObject legR = CreatePrimitivePart(PrimitiveType.Cube, root.transform, new Vector3(0.06f * s, 0.27f * s, 0.12f * s), new Vector3(0.08f, 0.20f, 0.25f) * s, isBoy);

        legL.transform.localRotation = Quaternion.Euler(12f, 0f, 0f);
        legR.transform.localRotation = Quaternion.Euler(12f, 0f, 0f);

        Color skin = new Color(0.95f, 0.80f, 0.67f, 1f);
        SetPartColor(head, skin);
        SetPartColor(body, isBoy ? new Color(0.20f, 0.45f, 0.86f, 1f) : new Color(0.90f, 0.33f, 0.63f, 1f));
        SetPartColor(legL, new Color(0.12f, 0.12f, 0.16f, 1f));
        SetPartColor(legR, new Color(0.12f, 0.12f, 0.16f, 1f));

        return root;
    }

    private GameObject CreatePrimitivePart(PrimitiveType type, Transform parent, Vector3 localPosition, Vector3 localScale, bool isBoy)
    {
        GameObject go = GameObject.CreatePrimitive(type);
        go.transform.SetParent(parent, false);
        go.transform.localPosition = localPosition;
        go.transform.localScale = localScale;

        int ignoreLayer = LayerMask.NameToLayer("Ignore Raycast");
        if (ignoreLayer >= 0)
            go.layer = ignoreLayer;

        Collider col = go.GetComponent<Collider>();
        if (col != null)
            Destroy(col);

        Renderer renderer = go.GetComponent<Renderer>();
        if (renderer != null)
            renderer.material = GetBaseMaterial(isBoy);

        return go;
    }

    private Material GetBaseMaterial(bool isBoy)
    {
        if (isBoy)
        {
            if (_boyMaterial == null)
                _boyMaterial = BuildMaterial();
            return _boyMaterial;
        }

        if (_girlMaterial == null)
            _girlMaterial = BuildMaterial();
        return _girlMaterial;
    }

    private static Material BuildMaterial()
    {
        Shader shader = Shader.Find("Universal Render Pipeline/Lit");
        if (shader == null) shader = Shader.Find("Standard");
        if (shader == null) shader = Shader.Find("Unlit/Color");
        if (shader == null) shader = Shader.Find("Sprites/Default");
        if (shader == null)
            return null;
        return new Material(shader);
    }

    private static void SetPartColor(GameObject go, Color color)
    {
        if (go == null) return;
        Renderer r = go.GetComponent<Renderer>();
        if (r == null || r.material == null) return;

        if (r.material.HasProperty("_BaseColor"))
            r.material.SetColor("_BaseColor", color);
        else if (r.material.HasProperty("_Color"))
            r.material.SetColor("_Color", color);
    }

    private struct SeatInfo
    {
        public bool isValid;
        public Vector3 position;
        public Quaternion rotation;
        public float scaleHint;
    }
}
