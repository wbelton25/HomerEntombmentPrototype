using UnityEditor;
using UnityEngine;

public class CheckWallThickness : MonoBehaviour
{
    [MenuItem("Homer/Check Wall Thickness")]
    static void CheckWalls()
    {
        Debug.Log("========== CHECKING WALL PREFAB ==========");

        var wallPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Wall.prefab");
        if (wallPrefab != null)
        {
            Vector3 scale = wallPrefab.transform.localScale;
            Debug.Log($"Wall prefab scale: {scale}");

            if (scale.z <= 0.6f)
            {
                Debug.Log("✅ Wall is THIN (good for corridors!)");
            }
            else
            {
                Debug.LogWarning($"❌ Wall is THICK ({scale.z} units) - will create solid blocks!");
                Debug.LogWarning("   Run 'Homer → Fix Maze Structure' or 'Homer → Rebuild Everything' to fix.");
            }
        }
        else
        {
            Debug.LogError("❌ Wall prefab not found at Assets/Prefabs/Wall.prefab");
        }

        // Check MazeGenerator settings
        var mazeGen = FindFirstObjectByType<MazeGenerator>();
        if (mazeGen != null)
        {
            Debug.Log($"MazeGenerator settings:");
            Debug.Log($"  - cellSize: {mazeGen.cellSize}");
            Debug.Log($"  - rows: {mazeGen.rows}");
            Debug.Log($"  - cols: {mazeGen.cols}");

            if (mazeGen.cellSize >= 4f)
            {
                Debug.Log("✅ cellSize is good for corridors");
            }
            else
            {
                Debug.LogWarning($"⚠️ cellSize ({mazeGen.cellSize}) might be too small for thin walls");
                Debug.LogWarning("   Recommended: cellSize = 4 or higher");
            }
        }

        Debug.Log("========== CHECK COMPLETE ==========");
    }
}
