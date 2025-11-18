using UnityEditor;
using UnityEngine;

public class FixMazeStructure : MonoBehaviour
{
    [MenuItem("Homer/Fix Maze Structure (Doom-like)")]
    static void FixMaze()
    {
        Debug.Log("========== FIXING MAZE STRUCTURE ==========");

        // The issue: walls are 3×3×3 cubes at cellSize=3 spacing
        // This creates a SOLID BLOCK with no corridors!

        // Solution: Make walls THIN (like Doom walls) and keep spacing

        // Rebuild Wall prefab - FULL CUBES that fill the grid
        // cellSize = 2 means each cell is 2×2×2 units
        // Walls are 2×2×2 cubes placed at 2-unit intervals = NO GAPS
        GameObject wall = GameObject.CreatePrimitive(PrimitiveType.Cube);
        wall.name = "Wall";
        wall.transform.localScale = new Vector3(2f, 2f, 2f); // Match cellSize exactly

        var wallMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/WallMaterial.mat");
        if (wallMat) wall.GetComponent<Renderer>().sharedMaterial = wallMat;

        PrefabUtility.SaveAsPrefabAsset(wall, "Assets/Prefabs/Wall.prefab");
        DestroyImmediate(wall);

        Debug.Log("✅ Wall prefab rebuilt as 2×2×2 cube");

        // Update MazeGenerator settings
        var mazeGen = FindFirstObjectByType<MazeGenerator>();
        if (mazeGen)
        {
            mazeGen.cellSize = 2f; // Walls AND corridors are 2 units each
            mazeGen.rows = 30; // Bigger maze since cells are smaller
            mazeGen.cols = 31;
            EditorUtility.SetDirty(mazeGen);
            Debug.Log("✅ MazeGenerator updated: cellSize=2, 30×31 maze for good corridors");
        }

        AssetDatabase.SaveAssets();

        Debug.Log("========== FIX COMPLETE ==========");
        Debug.Log("⚠️ IMPORTANT: Stop play mode if running, then press Play again!");
        Debug.Log("   The maze should now have proper corridors like Doom.");
    }
}
