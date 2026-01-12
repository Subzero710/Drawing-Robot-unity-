// Assets/scripts/DrawCircleTool.cs
using UnityEngine;
using UnityEngine.EventSystems;

public class DrawCircleTool : MonoBehaviour
{
    [Header("Scene refs")]
    [SerializeField] private Camera cam;
    [SerializeField] private LayerMask groundMask = ~0;

    [Header("Circle style")]
    [SerializeField] private int segments = 64;
    [SerializeField] private float lineWidth = 0.03f;
    [SerializeField] private Material lineMaterial;

    private bool isArmed;
    private bool hasCenter;
    private Vector3 center;
    private LineRenderer current;

    private void Reset()
    {
        cam = Camera.main;
    }

    // Hook this to the "Draw Circle" Button (OnClick)
    public void Activate()
    {
        isArmed = true;
        hasCenter = false;
        current = null;
    }

    public void Deactivate()
    {
        isArmed = false;
        hasCenter = false;
        current = null;
    }

    private void Update()
    {
        if (!isArmed) return;

        if (EventSystem.current != null && EventSystem.current.IsPointerOverGameObject())
            return;

        // First click sets center
        if (!hasCenter && Input.GetMouseButtonDown(0))
        {
            if (TryGetHitPoint(out var hit))
            {
                center = hit;
                hasCenter = true;

                current = CreateCircle("Circle");
                current.positionCount = segments + 1; // close loop
                UpdateCircle(current, center, 0.001f);
            }
        }

        // Drag sets radius
        if (hasCenter && Input.GetMouseButton(0))
        {
            if (current != null && TryGetHitPoint(out var hit))
            {
                float radius = Vector3.Distance(new Vector3(hit.x, center.y, hit.z), center);
                UpdateCircle(current, center, radius);
            }
        }

        // Release finishes
        if (hasCenter && Input.GetMouseButtonUp(0))
        {
            hasCenter = false;
            current = null;

            // auto-exit mode after one circle (comment if you want continuous)
            isArmed = false;
        }
    }

    private bool TryGetHitPoint(out Vector3 point)
    {
        point = default;
        if (cam == null) return false;

        Ray ray = cam.ScreenPointToRay(Input.mousePosition);
        if (!Physics.Raycast(ray, out var hit, 1000f, groundMask, QueryTriggerInteraction.Ignore))
            return false;

        point = hit.point;
        return true;
    }

    private LineRenderer CreateCircle(string name)
    {
        var go = new GameObject(name);
        var lr = go.AddComponent<LineRenderer>();

        lr.useWorldSpace = true;
        lr.alignment = LineAlignment.View;
        lr.numCapVertices = 6;
        lr.numCornerVertices = 6;
        lr.widthMultiplier = lineWidth;

        if (lineMaterial != null) lr.material = lineMaterial;
        else lr.material = new Material(Shader.Find("Sprites/Default"));

        return lr;
    }

    private void UpdateCircle(LineRenderer lr, Vector3 c, float r)
    {
        float step = 2f * Mathf.PI / segments;

        for (int i = 0; i <= segments; i++)
        {
            float a = i * step;
            float x = c.x + Mathf.Cos(a) * r;
            float z = c.z + Mathf.Sin(a) * r;
            lr.SetPosition(i, new Vector3(x, c.y + 0.01f, z)); // slight lift to avoid z-fighting
        }
    }
}
