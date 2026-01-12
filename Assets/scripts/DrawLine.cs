// Assets/scripts/DrawLineTool.cs
using UnityEngine;
using UnityEngine.EventSystems;

public class DrawLineTool : MonoBehaviour
{
    [Header("Scene refs")]
    [SerializeField] private Camera cam;
    [SerializeField] private LayerMask groundMask = ~0; // put Plane on a "Ground" layer for best results

    [Header("Line style")]
    [SerializeField] private float lineWidth = 0.03f;
    [SerializeField] private Material lineMaterial;
    [SerializeField] private bool snapYToHitPoint = true;

    private bool isArmed;
    private bool isDrawing;
    private Vector3 p0;
    private LineRenderer current;

    private void Reset()
    {
        cam = Camera.main;
    }

    // Hook this to the "Draw Line" Button (OnClick)
    public void Activate()
    {
        isArmed = true;
        isDrawing = false;
        current = null;
    }

    public void Deactivate()
    {
        isArmed = false;
        isDrawing = false;
        current = null;
    }

    private void Update()
    {
        if (!isArmed) return;

        // Don't draw through UI
        if (EventSystem.current != null && EventSystem.current.IsPointerOverGameObject())
            return;

        if (Input.GetMouseButtonDown(0))
        {
            if (TryGetHitPoint(out var hit))
            {
                p0 = hit;
                current = CreateLine("Line");
                current.positionCount = 2;
                current.SetPosition(0, p0);
                current.SetPosition(1, p0);
                isDrawing = true;
            }
        }

        if (isDrawing && Input.GetMouseButton(0))
        {
            if (current != null && TryGetHitPoint(out var hit))
            {
                current.SetPosition(1, hit);
            }
        }

        if (isDrawing && Input.GetMouseButtonUp(0))
        {
            isDrawing = false;
            current = null;

            // auto-exit mode after one line (comment if you want continuous)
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
        if (snapYToHitPoint)
            point.y = hit.point.y;

        return true;
    }

    private LineRenderer CreateLine(string name)
    {
        var go = new GameObject(name);
        var lr = go.AddComponent<LineRenderer>();

        lr.useWorldSpace = true;
        lr.alignment = LineAlignment.View; // looks nicer from camera
        lr.numCapVertices = 6;
        lr.numCornerVertices = 6;
        lr.widthMultiplier = lineWidth;

        if (lineMaterial != null) lr.material = lineMaterial;
        else lr.material = new Material(Shader.Find("Sprites/Default"));

        return lr;
    }
}