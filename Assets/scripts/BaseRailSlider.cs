using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class BaseRailSlider : MonoBehaviour
{
    [Header("Course (world space)")]
    [SerializeField] private Transform minPoint;
    [SerializeField] private Transform maxPoint;

    [Header("Commande")]
    [Range(0f, 1f)]
    [SerializeField] private float t = 0f;

    [Tooltip("Si > 0 : lissage (mouvement progressif). Si 0 : téléportation directe.")]
    [SerializeField] private float smoothSpeed = 0f;

    public float T => t;

    private void Reset()
    {
        smoothSpeed = 0f;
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
        if (minPoint == null || maxPoint == null) return;

        Vector3 targetPos = Vector3.Lerp(minPoint.position, maxPoint.position, value01);

        if (smoothSpeed > 0f)
        {
            transform.position = Vector3.MoveTowards(transform.position, targetPos, smoothSpeed * Time.deltaTime);
        }
        else
        {
            transform.position = targetPos;
        }
    }

    private void OnDrawGizmosSelected()
    {
        if (minPoint == null || maxPoint == null) return;
        Gizmos.color = Color.cyan;
        Gizmos.DrawLine(minPoint.position, maxPoint.position);
        Gizmos.DrawSphere(minPoint.position, 0.02f);
        Gizmos.DrawSphere(maxPoint.position, 0.02f);
    }
}

