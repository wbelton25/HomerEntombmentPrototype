using UnityEngine;
using UnityEngine.AI;

/// <summary>
/// Visualizes the NavMesh path from player to exit using a LineRenderer
/// Toggle with 'L' key
/// </summary>
public class PathVisualizer : MonoBehaviour {
    [Header("References")]
    public Transform player;
    public Transform exit;

    [Header("Line Settings")]
    public Color lineColor = Color.yellow;
    public float lineWidth = 0.2f;
    public float lineHeightOffset = 0.1f; // Slightly above ground to avoid z-fighting

    private LineRenderer lineRenderer;
    private bool isVisible = false;
    private NavMeshPath path;

    void Start() {
        // Create LineRenderer component
        lineRenderer = gameObject.AddComponent<LineRenderer>();

        // Configure line appearance
        lineRenderer.material = new Material(Shader.Find("Sprites/Default"));
        lineRenderer.startColor = lineColor;
        lineRenderer.endColor = lineColor;
        lineRenderer.startWidth = lineWidth;
        lineRenderer.endWidth = lineWidth;
        lineRenderer.positionCount = 0;
        lineRenderer.enabled = false;

        // Create path object
        path = new NavMeshPath();

        Debug.Log("PathVisualizer initialized - Press 'L' to toggle path visualization");
    }

    void Update() {
        // Toggle visibility with L key
        if (Input.GetKeyDown(KeyCode.L)) {
            isVisible = !isVisible;
            lineRenderer.enabled = isVisible;
            Debug.Log($"Path visualization: {(isVisible ? "ON" : "OFF")}");
        }

        // Update path if visible
        if (isVisible && player != null && exit != null) {
            UpdatePath();
        }
    }

    void UpdatePath() {
        // Calculate path from player to exit
        if (NavMesh.CalculatePath(player.position, exit.position, NavMesh.AllAreas, path)) {
            if (path.status == NavMeshPathStatus.PathComplete) {
                // Draw the path
                DrawPath(path);
            } else {
                // Path incomplete - show what we have
                DrawPath(path);
                Debug.LogWarning($"Path status: {path.status}");
            }
        } else {
            // No path found
            lineRenderer.positionCount = 0;
        }
    }

    void DrawPath(NavMeshPath navPath) {
        if (navPath.corners.Length < 2) {
            lineRenderer.positionCount = 0;
            return;
        }

        // Set number of points
        lineRenderer.positionCount = navPath.corners.Length;

        // Set each corner position (slightly elevated to avoid z-fighting with floor)
        for (int i = 0; i < navPath.corners.Length; i++) {
            Vector3 corner = navPath.corners[i];
            corner.y += lineHeightOffset; // Lift slightly above ground
            lineRenderer.SetPosition(i, corner);
        }
    }

    // Public method to update exit position when it changes between levels
    public void SetExit(Transform newExit) {
        exit = newExit;
    }

    // Public method to enable/disable from code
    public void SetVisible(bool visible) {
        isVisible = visible;
        if (lineRenderer != null) {
            lineRenderer.enabled = visible;
        }
    }
}
