using UnityEngine;

[RequireComponent(typeof(MeshFilter))]
public class ArmPrismatic : MonoBehaviour
{
    public enum Axis { X, Y, Z }

    [Header("Axe d'extension (local)")]
    [SerializeField] private Axis axis = Axis.Z;

    [Header("Longueur (en unités Unity, visible en jeu)")]
    [SerializeField] private float minLength = 4f;
    [SerializeField] private float maxLength = 12f;

    [Header("Commande")]
    [Range(0f, 1f)]
    [SerializeField] private float t = 0.5f;

    [Header("Comportement")]
    [Tooltip("Si true: la base du bras reste fixe, l'extrémité s'éloigne.")]
    [SerializeField] private bool keepBaseFixed = true;

    [Tooltip("Objet à déplacer pour rester au bout du bras (RotationArmPivot, end-effector, etc.).")]
    [SerializeField] private Transform tipPivot;

    private MeshFilter mf;
    private Mesh runtimeMesh;
    private Vector3[] baseVerts;

    private float baseMin;
    private float baseMax;
    private float baseLengthMesh;

    private Vector3 tipInitialLocalPos;
    private Transform tipParent;

    private BoxCollider box;
    private Vector3 boxInitialCenter;
    private Vector3 boxInitialSize;

    private void Awake()
    {
        mf = GetComponent<MeshFilter>();

        runtimeMesh = Instantiate(mf.sharedMesh);
        runtimeMesh.name = mf.sharedMesh.name + "_Runtime";
        mf.sharedMesh = runtimeMesh;

        baseVerts = runtimeMesh.vertices;

        int ax = AxisIndex(axis);

        baseMin = float.PositiveInfinity;
        baseMax = float.NegativeInfinity;
        for (int i = 0; i < baseVerts.Length; i++)
        {
            float v = baseVerts[i][ax];
            if (v < baseMin) baseMin = v;
            if (v > baseMax) baseMax = v;
        }

        baseLengthMesh = Mathf.Max(1e-5f, baseMax - baseMin);

        minLength = Mathf.Max(1e-4f, minLength);
        maxLength = Mathf.Max(minLength, maxLength);

        if (tipPivot != null)
        {
            tipParent = tipPivot.parent;
            tipInitialLocalPos = tipPivot.localPosition;
        }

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
        if (!Application.isPlaying) return;
        t = Mathf.Clamp01(value01);
        Apply(t);
    }

    private void Apply(float value01)
    {
        value01 = Mathf.Clamp01(value01);

        Vector3 axisDirLocal = AxisDir(axis);

        // facteur d'échelle réel (monde) le long de l'axe local du bras
        float axisScaleWorld = transform.TransformVector(axisDirLocal).magnitude;
        axisScaleWorld = Mathf.Max(1e-5f, axisScaleWorld);

        float desiredWorld = Mathf.Lerp(minLength, maxLength, value01);
        float desiredMesh = desiredWorld / axisScaleWorld;

        float newMin, newMax;
        if (keepBaseFixed)
        {
            newMin = baseMin;
            newMax = baseMin + desiredMesh;
        }
        else
        {
            float center = (baseMin + baseMax) * 0.5f;
            newMin = center - desiredMesh * 0.5f;
            newMax = center + desiredMesh * 0.5f;
        }

        float invBaseLen = 1f / baseLengthMesh;
        int ax = AxisIndex(axis);

        var vtx = runtimeMesh.vertices;
        if (vtx == null || vtx.Length != baseVerts.Length)
            vtx = new Vector3[baseVerts.Length];

        for (int i = 0; i < baseVerts.Length; i++)
        {
            Vector3 p = baseVerts[i];
            float u = (p[ax] - baseMin) * invBaseLen;
            p[ax] = Mathf.Lerp(newMin, newMax, u);
            vtx[i] = p;
        }

        runtimeMesh.vertices = vtx;
        runtimeMesh.RecalculateBounds();
        runtimeMesh.RecalculateNormals();

        // Déplacer le pivot de bout en DISTANCE MONDE (donc OK même si ce n'est pas un enfant du mesh)
        if (tipPivot != null)
        {
            float baseWorldLength = baseLengthMesh * axisScaleWorld;
            float deltaWorld = desiredWorld - baseWorldLength;
            float shiftWorld = keepBaseFixed ? deltaWorld : (deltaWorld * 0.5f);

            Vector3 axisDirWorld = transform.TransformDirection(axisDirLocal).normalized;
            Vector3 worldDelta = axisDirWorld * shiftWorld;

            if (tipParent != null)
            {
                Vector3 localDelta = tipParent.InverseTransformVector(worldDelta);
                tipPivot.localPosition = tipInitialLocalPos + localDelta;
            }
            else
            {
                tipPivot.position = tipPivot.position + worldDelta;
            }
        }

        // Ajuster BoxCollider (optionnel)
        if (box != null)
        {
            float ratio = desiredMesh / baseLengthMesh;

            Vector3 size = boxInitialSize;
            size[ax] = boxInitialSize[ax] * ratio;

            Vector3 center = boxInitialCenter;
            if (keepBaseFixed)
                center[ax] = boxInitialCenter[ax] + ((desiredMesh - baseLengthMesh) * 0.5f);

            box.size = size;
            box.center = center;
        }
    }

    private static int AxisIndex(Axis a) => a == Axis.X ? 0 : (a == Axis.Y ? 1 : 2);
    private static Vector3 AxisDir(Axis a) => a == Axis.X ? Vector3.right : (a == Axis.Y ? Vector3.up : Vector3.forward);
}