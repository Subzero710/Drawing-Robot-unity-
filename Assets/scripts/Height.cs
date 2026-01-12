using UnityEngine;

[RequireComponent(typeof(MeshFilter))]
public class Height : MonoBehaviour
{
    public enum Axis { X, Y, Z }

    [Header("Axe d'extension (local)")]
    [SerializeField] private Axis axis = Axis.Y;

    [Header("Longueur")]
    [SerializeField] private float minLength = 0.5f;
    [SerializeField] private float maxLength = 3.0f;

    [Header("Commande")]
    [Range(0f, 1f)]
    [SerializeField] private float t = 0.5f;

    [Header("Comportement")]
    [Tooltip("Bas fixe = le bas du tronc ne bouge pas, le haut monte/descend.")]
    [SerializeField] private bool keepBottomFixed = true;

    [Header("Pivot du haut à déplacer (ex: RotationBase)")]
    [SerializeField] private Transform topPivot;

    private MeshFilter mf;
    private Mesh runtimeMesh;
    private Vector3[] baseVerts;

    private float baseMin;
    private float baseMax;
    private float baseLength;

    private Vector3 topPivotInitialLocalPos;

    private BoxCollider box;
    private Vector3 boxInitialCenter;
    private Vector3 boxInitialSize;

    private void Awake()
    {
        mf = GetComponent<MeshFilter>();

        // Important: cloner le mesh pour ne pas modifier l'asset partagé (Cube Unity etc.)
        runtimeMesh = Instantiate(mf.sharedMesh);
        runtimeMesh.name = mf.sharedMesh.name + "_Runtime";
        mf.sharedMesh = runtimeMesh;

        baseVerts = runtimeMesh.vertices;

        // Mesurer min/max sur l'axe dans le mesh local
        baseMin = float.PositiveInfinity;
        baseMax = float.NegativeInfinity;

        int ax = AxisIndex(axis);
        for (int i = 0; i < baseVerts.Length; i++)
        {
            float v = baseVerts[i][ax];
            if (v < baseMin) baseMin = v;
            if (v > baseMax) baseMax = v;
        }

        baseLength = Mathf.Max(1e-5f, baseMax - baseMin);

        minLength = Mathf.Max(1e-4f, minLength);
        maxLength = Mathf.Max(minLength, maxLength);

        if (topPivot != null)
            topPivotInitialLocalPos = topPivot.localPosition;

        box = GetComponent<BoxCollider>();
        if (box != null)
        {
            boxInitialCenter = box.center;
            boxInitialSize = box.size;
        }

        Apply(t);
    }

    private void Update()
    {
        Apply(t);
    }

    public void SetNormalized(float value01)
    {
        t = Mathf.Clamp01(value01);
        Apply(t);
    }

    private void Apply(float value01)
    {
        float desiredLength = Mathf.Lerp(minLength, maxLength, value01);

        // Déformation des vertices
        Vector3[] vtx = new Vector3[baseVerts.Length];
        int ax = AxisIndex(axis);

        float newMin, newMax;
        if (keepBottomFixed)
        {
            newMin = baseMin;
            newMax = baseMin + desiredLength;
        }
        else
        {
            float center = (baseMin + baseMax) * 0.5f;
            newMin = center - desiredLength * 0.5f;
            newMax = center + desiredLength * 0.5f;
        }

        float invBaseLen = 1f / baseLength;

        for (int i = 0; i < baseVerts.Length; i++)
        {
            Vector3 p = baseVerts[i];
            float u = (p[ax] - baseMin) * invBaseLen; // 0..1
            p[ax] = Mathf.Lerp(newMin, newMax, u);
            vtx[i] = p;
        }

        runtimeMesh.vertices = vtx;
        runtimeMesh.RecalculateBounds();
        runtimeMesh.RecalculateNormals();

        // Déplacer le pivot du haut pour rester au sommet (sans scale)
        if (topPivot != null)
        {
            float delta = desiredLength - baseLength;
            float shift = keepBottomFixed ? delta : delta * 0.5f;
            Vector3 axisDir = AxisDir(axis);

            topPivot.localPosition = topPivotInitialLocalPos + axisDir * shift;
        }

        // Ajuster BoxCollider si présent (optionnel mais pratique)
        if (box != null)
        {
            float delta = desiredLength - baseLength;

            Vector3 size = boxInitialSize;
            size[ax] = boxInitialSize[ax] * (desiredLength / baseLength);

            Vector3 center = boxInitialCenter;
            if (keepBottomFixed)
                center[ax] = boxInitialCenter[ax] + (delta * 0.5f);

            box.size = size;
            box.center = center;
        }
    }

    private static int AxisIndex(Axis a) => a == Axis.X ? 0 : (a == Axis.Y ? 1 : 2);

    private static Vector3 AxisDir(Axis a) => a == Axis.X ? Vector3.right : (a == Axis.Y ? Vector3.up : Vector3.forward);
}