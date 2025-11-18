using UnityEditor;
using UnityEngine;

public class DiagnoseMaze : MonoBehaviour
{
    [MenuItem("Homer/Diagnose Scene Setup")]
    static void DiagnoseScene()
    {
        Debug.Log("========== SCENE DIAGNOSTICS ==========");

        // Check Player
        var player = GameObject.Find("Player");
        if (player)
        {
            Debug.Log($"✅ Player found at position: {player.transform.position}");

            var controller = player.GetComponent<CharacterController>();
            if (controller)
            {
                Debug.Log($"✅ CharacterController found - Radius: {controller.radius}, Height: {controller.height}");
            }
            else
            {
                Debug.LogError("❌ CharacterController MISSING on Player!");
            }

            var movement = player.GetComponent<PlayerMovement>();
            if (movement)
            {
                Debug.Log($"✅ PlayerMovement script found");
            }
            else
            {
                Debug.LogError("❌ PlayerMovement script MISSING!");
            }
        }
        else
        {
            Debug.LogError("❌ Player GameObject NOT FOUND!");
        }

        // Check Maze
        var maze = GameObject.Find("Maze");
        if (maze)
        {
            var walls = maze.GetComponentsInChildren<Collider>();
            Debug.Log($"✅ Maze found with {walls.Length} colliders");

            var floor = GameObject.Find("Floor");
            if (floor)
            {
                var floorCollider = floor.GetComponent<Collider>();
                if (floorCollider)
                {
                    Debug.Log($"✅ Floor has collider: {floorCollider.GetType().Name}");
                    Debug.Log($"   Floor bounds: {floorCollider.bounds}");
                }
                else
                {
                    Debug.LogError("❌ Floor has NO COLLIDER!");
                }
            }
            else
            {
                Debug.LogError("❌ Floor GameObject NOT FOUND!");
            }
        }
        else
        {
            Debug.LogWarning("⚠️ Maze not generated yet. Press Play to generate.");
        }

        // Check Camera
        var camera = Camera.main;
        if (camera)
        {
            Debug.Log($"✅ Main Camera found at: {camera.transform.position}");
        }
        else
        {
            Debug.LogError("❌ No Main Camera found!");
        }

        // Check GameManager
        var gm = FindFirstObjectByType<GameManager>();
        if (gm)
        {
            Debug.Log($"✅ GameManager found");
            if (gm.mazeGenerator)
            {
                Debug.Log($"   Maze size: {gm.mazeGenerator.rows}x{gm.mazeGenerator.cols}");
            }
        }
        else
        {
            Debug.LogError("❌ GameManager NOT FOUND!");
        }

        Debug.Log("========== END DIAGNOSTICS ==========");
    }
}
