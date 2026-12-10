using UnityEngine;

/// <summary>
/// Cylinder collider. Unity has no built-in cylinder primitive collider, so this builds a
/// convex mesh and feeds it to a MeshCollider on the same GameObject.
/// Works with Rigidbodies and triggers; set physics materials on the MeshCollider.
/// </summary>
[AddComponentMenu("Physics/Cylinder Collider")]
[RequireComponent(typeof(MeshCollider))]
[DisallowMultipleComponent]
[ExecuteAlways]
public class CylinderCollider : MonoBehaviour
{
    public enum Axis { X, Y, Z }

    // Convex mesh colliders are limited to 255 triangles; 4n - 4 triangles => n <= 63.
    private const int MinSegments = 6;
    private const int MaxSegments = 60;

    [SerializeField] private Vector3 center = Vector3.zero;
    [Tooltip("Local Euler rotation (degrees) applied around the center, after the axis direction.")]
    [SerializeField] private Vector3 rotation = Vector3.zero;
    [SerializeField, Min(0.0001f)] private float radius = 0.5f;
    [SerializeField, Min(0.0001f)] private float height = 2f;
    [SerializeField] private Axis direction = Axis.Y;
    [SerializeField, Range(MinSegments, MaxSegments)] private int segments = 32;
    [SerializeField] private bool isTrigger;

    // Mesh asset saved in the project; Unity prebakes its convex collision data at build time.
    [SerializeField, HideInInspector] private Mesh bakedMesh;

    private MeshCollider meshCollider;
    private Mesh runtimeMesh;

    public Vector3 Center { get => center; set { center = value; Rebuild(); } }
    public Vector3 Rotation { get => rotation; set { rotation = value; Rebuild(); } }
    public float Radius { get => radius; set { radius = Mathf.Max(0.0001f, value); Rebuild(); } }
    public float Height { get => height; set { height = Mathf.Max(0.0001f, value); Rebuild(); } }
    public Axis Direction { get => direction; set { direction = value; Rebuild(); } }
    public int Segments { get => segments; set { segments = Mathf.Clamp(value, MinSegments, MaxSegments); Rebuild(); } }
    public bool IsTrigger { get => isTrigger; set { isTrigger = value; Rebuild(); } }
    public MeshCollider MeshCollider => meshCollider != null ? meshCollider : (meshCollider = GetComponent<MeshCollider>());

    private void OnEnable()
    {
        // Use the prebaked asset as-is; only generate when none exists (e.g. added from code).
        if (MeshCollider != null && MeshCollider.sharedMesh == null) Rebuild();
    }

    private void Reset() => Rebuild();

    private void OnValidate()
    {
        radius = Mathf.Max(0.0001f, radius);
        height = Mathf.Max(0.0001f, height);
        segments = Mathf.Clamp(segments, MinSegments, MaxSegments);
#if UNITY_EDITOR
        // Assigning meshes is not allowed inside OnValidate; defer it.
        UnityEditor.EditorApplication.delayCall += () => { if (this != null) Rebuild(); };
#endif
    }

    private void OnDestroy()
    {
        if (runtimeMesh == null) return;
        if (Application.isPlaying) Destroy(runtimeMesh); else DestroyImmediate(runtimeMesh);
    }

    public void Rebuild()
    {
        var mc = MeshCollider;
        if (mc == null) return;

        Mesh target = null;
#if UNITY_EDITOR
        if (!Application.isPlaying) target = BakeToAsset();
#endif
        if (target == null)
        {
            // Runtime fallback: collision data is cooked on demand, not prebaked.
            if (runtimeMesh == null)
                runtimeMesh = new Mesh { name = "CylinderColliderMesh", hideFlags = HideFlags.HideAndDontSave };
            BuildMesh(runtimeMesh);
            target = runtimeMesh;
        }

        mc.sharedMesh = null; // force the physics shape to refresh
        mc.convex = true;
        mc.isTrigger = isTrigger;
        mc.cookingOptions = MeshColliderCookingOptions.CookForFasterSimulation
                            | MeshColliderCookingOptions.EnableMeshCleaning
                            | MeshColliderCookingOptions.WeldColocatedVertices;
        mc.sharedMesh = target;
    }

#if UNITY_EDITOR
    private const string BakeFolder = "Assets/Scripts/Colliders/Baked";

    // Identical cylinders share one mesh asset, named after their parameters.
    private Mesh BakeToAsset()
    {
        string F(float f) => f.ToString("0.####", System.Globalization.CultureInfo.InvariantCulture);
        string name = $"Cylinder_r{F(radius)}_h{F(height)}_n{segments}_{direction}_c{F(center.x)}_{F(center.y)}_{F(center.z)}_rot{F(rotation.x)}_{F(rotation.y)}_{F(rotation.z)}";
        string path = $"{BakeFolder}/{name}.asset";

        var asset = UnityEditor.AssetDatabase.LoadAssetAtPath<Mesh>(path);
        if (asset == null)
        {
            if (!UnityEditor.AssetDatabase.IsValidFolder(BakeFolder))
            {
                System.IO.Directory.CreateDirectory(BakeFolder);
                UnityEditor.AssetDatabase.Refresh();
            }
            asset = new Mesh { name = name };
            BuildMesh(asset);
            UnityEditor.AssetDatabase.CreateAsset(asset, path);
            UnityEditor.AssetDatabase.SaveAssets();
        }

        if (bakedMesh != asset)
        {
            bakedMesh = asset;
            UnityEditor.EditorUtility.SetDirty(this);
        }
        return asset;
    }

    // Make sure Unity bakes collision data for mesh colliders when building the player.
    [UnityEditor.InitializeOnLoadMethod]
    private static void EnablePrebakedCollisionMeshes()
    {
        if (!UnityEditor.PlayerSettings.bakeCollisionMeshes)
            UnityEditor.PlayerSettings.bakeCollisionMeshes = true;
    }
#endif

    private void BuildMesh(Mesh m)
    {
        int n = Mathf.Clamp(segments, MinSegments, MaxSegments);
        float half = height * 0.5f;

        var verts = new Vector3[n * 2];
        for (int i = 0; i < n; i++)
        {
            float a = i * Mathf.PI * 2f / n;
            float u = Mathf.Cos(a) * radius;
            float v = Mathf.Sin(a) * radius;
            verts[i] = ToAxis(u, -half, v) + center;
            verts[n + i] = ToAxis(u, half, v) + center;
        }

        var tris = new int[(n * 2 + (n - 2) * 2) * 3];
        int t = 0;
        for (int i = 0; i < n; i++)
        {
            int next = (i + 1) % n;
            tris[t++] = i; tris[t++] = n + i; tris[t++] = next;
            tris[t++] = next; tris[t++] = n + i; tris[t++] = n + next;
        }
        for (int i = 1; i < n - 1; i++)
        {
            tris[t++] = 0; tris[t++] = i + 1; tris[t++] = i;
            tris[t++] = n; tris[t++] = n + i; tris[t++] = n + i + 1;
        }

        m.Clear();
        m.vertices = verts;
        m.triangles = tris;
        m.RecalculateBounds();
        m.RecalculateNormals();
    }

    // (u, along-axis, v) -> position relative to the center, oriented by direction then rotation.
    private Vector3 ToAxis(float u, float along, float v)
    {
        Vector3 p;
        switch (direction)
        {
            case Axis.X: p = new Vector3(along, u, v); break;
            case Axis.Z: p = new Vector3(u, v, along); break;
            default: p = new Vector3(u, along, v); break;
        }
        return Quaternion.Euler(rotation) * p;
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.green;
        Gizmos.matrix = transform.localToWorldMatrix;
        int n = Mathf.Clamp(segments, MinSegments, MaxSegments);
        float half = height * 0.5f;
        int step = Mathf.Max(1, n / 8);
        Vector3 pb = default, pt = default;
        for (int i = 0; i <= n; i++)
        {
            float a = i * Mathf.PI * 2f / n;
            float u = Mathf.Cos(a) * radius, v = Mathf.Sin(a) * radius;
            Vector3 b = ToAxis(u, -half, v) + center;
            Vector3 tp = ToAxis(u, half, v) + center;
            if (i > 0)
            {
                Gizmos.DrawLine(pb, b);
                Gizmos.DrawLine(pt, tp);
            }
            if (i % step == 0) Gizmos.DrawLine(b, tp);
            pb = b; pt = tp;
        }
    }
}
