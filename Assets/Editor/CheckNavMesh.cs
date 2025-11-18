using UnityEditor;
using UnityEngine;
using UnityEngine.AI;

public class CheckNavMesh : MonoBehaviour
{
    [MenuItem("Homer/Check NavMesh Status")]
    static void CheckNavMeshStatus()
    {
        Debug.Log("========== NAVMESH STATUS CHECK ==========");

        #if UNITY_AI_NAVIGATION
        var surface = FindFirstObjectByType<Unity.AI.Navigation.NavMeshSurface>();
        if (surface == null) {
            Debug.LogError("❌ NO NavMeshSurface found in scene!");
            Debug.LogError("   You need to add a NavMeshSurface component to an object.");
            return;
        }

        Debug.Log($"✅ NavMeshSurface found on: {surface.gameObject.name}");

        // Check if NavMesh has been built
        var triangulation = NavMesh.CalculateTriangulation();
        int vertexCount = triangulation.vertices.Length;
        int triangleCount = triangulation.indices.Length / 3;

        if (vertexCount == 0) {
            Debug.LogError("❌ NavMesh has NO VERTICES! NavMesh has not been baked!");
            Debug.LogError("   SOLUTION: Select NavMeshSurface in Hierarchy, then click BAKE button in Inspector");
        } else {
            Debug.Log($"✅ NavMesh exists: {vertexCount} vertices, {triangleCount} triangles");
        }

        // Check agent settings
        var agents = FindObjectsByType<NavMeshAgent>(FindObjectsSortMode.None);
        Debug.Log($"Found {agents.Length} NavMeshAgents in scene");

        foreach (var agent in agents) {
            Debug.Log($"  - {agent.gameObject.name}: OnNavMesh={agent.isOnNavMesh}, Enabled={agent.enabled}, Speed={agent.speed}");
        }
        #else
        Debug.LogError("❌ Unity.AI.Navigation package not available!");
        #endif

        Debug.Log("========== CHECK COMPLETE ==========");
    }
}
