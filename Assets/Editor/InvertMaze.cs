using UnityEditor;
using UnityEngine;

public class InvertMaze : MonoBehaviour
{
    [MenuItem("Homer/Toggle Maze Inversion")]
    static void ToggleInversion()
    {
        var mazeGen = FindFirstObjectByType<MazeGenerator>();
        if (mazeGen == null)
        {
            Debug.LogError("No MazeGenerator found in scene!");
            return;
        }

        // Check if there's an InvertMazeLogic component
        var inverter = mazeGen.GetComponent<InvertMazeLogic>();
        if (inverter == null)
        {
            inverter = mazeGen.gameObject.AddComponent<InvertMazeLogic>();
            inverter.invertMaze = true;
            Debug.Log("✅ Maze inversion ENABLED - walls become corridors, corridors become walls");
        }
        else
        {
            inverter.invertMaze = !inverter.invertMaze;
            Debug.Log($"✅ Maze inversion {(inverter.invertMaze ? "ENABLED" : "DISABLED")}");
        }

        EditorUtility.SetDirty(mazeGen);
        Debug.Log("⚠️ Stop play mode and press Play again to see changes");
    }
}

// This component modifies maze generation to invert walls/corridors
public class InvertMazeLogic : MonoBehaviour
{
    public bool invertMaze = false;
}
