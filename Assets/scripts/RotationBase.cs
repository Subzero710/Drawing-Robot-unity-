using UnityEngine;

public class RotationBase : MonoBehaviour
{
    public enum Axis { X, Y, Z }

    [Header("Axe de rotation (local)")]
    [SerializeField] private Axis axis = Axis.Y;

    [Header("Angles (degrés)")]
    [SerializeField] private float minAngle = -180f;
    [SerializeField] private float maxAngle = 180f;

    [Header("Commande")]
    [Range(0f, 1f)]
    [SerializeField] private float t = 0.5f;

    [Tooltip("0 = instantané. Sinon vitesse en deg/s.")]
    [SerializeField] private float smoothDegPerSec = 0f;

    private Quaternion initialLocalRotation;

    private void Awake()
    {
        initialLocalRotation = transform.localRotation;
        if (maxAngle < minAngle) maxAngle = minAngle;
        Apply(t); // évite un “snap” au 1er frame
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
        float angle = Mathf.Lerp(minAngle, maxAngle, value01);

        Vector3 axisDir = axis switch
        {
            Axis.X => Vector3.right,
            Axis.Y => Vector3.up,
            Axis.Z => Vector3.forward,
            _ => Vector3.up
        };

        Quaternion target = initialLocalRotation * Quaternion.AngleAxis(angle, axisDir);

        if (smoothDegPerSec > 0f)
            transform.localRotation = Quaternion.RotateTowards(transform.localRotation, target, smoothDegPerSec * Time.deltaTime);
        else
            transform.localRotation = target;
    }
}