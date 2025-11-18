using UnityEditor;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.UI;

public class RebuildEverything : MonoBehaviour
{
    [MenuItem("Homer/Rebuild Everything From Scratch")]
    static void RebuildAll()
    {
        Debug.Log("========== REBUILDING ENTIRE PROJECT ==========");

        // Step 1: Create proper materials first
        CreateMaterials();

        // Step 2: Rebuild prefabs with correct settings
        RebuildPrefabs();

        // Step 3: Clear and rebuild scene
        RebuildScene();

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        Debug.Log("========== REBUILD COMPLETE ==========");
        Debug.Log("✅ Everything rebuilt! Open MainScene and press Play.");
        Debug.Log("⚠️ IMPORTANT: After opening scene, select NavMeshSurface and click BAKE!");
    }

    static void CreateMaterials()
    {
        Debug.Log("Creating materials...");

        if (!AssetDatabase.IsValidFolder("Assets/Materials"))
        {
            AssetDatabase.CreateFolder("Assets", "Materials");
        }

        Shader shader = FindBestShader();
        Debug.Log($"Using shader: {shader.name}");

        // Wall material - Gray
        Material wallMat = new Material(shader);
        wallMat.color = new Color(0.5f, 0.5f, 0.5f);
        AssetDatabase.CreateAsset(wallMat, "Assets/Materials/WallMaterial.mat");

        // Floor material - Tan
        Material floorMat = new Material(shader);
        floorMat.color = new Color(0.8f, 0.7f, 0.5f);
        AssetDatabase.CreateAsset(floorMat, "Assets/Materials/FloorMaterial.mat");

        // Exit material - Green glowing
        Material exitMat = new Material(shader);
        exitMat.color = Color.green;
        if (exitMat.HasProperty("_EmissionColor"))
        {
            exitMat.EnableKeyword("_EMISSION");
            exitMat.SetColor("_EmissionColor", Color.green);
        }
        AssetDatabase.CreateAsset(exitMat, "Assets/Materials/ExitMaterial.mat");

        // Bart material - Red
        Material bartMat = new Material(shader);
        bartMat.color = Color.red;
        AssetDatabase.CreateAsset(bartMat, "Assets/Materials/BartMaterial.mat");

        // Player material - Yellow
        Material playerMat = new Material(shader);
        playerMat.color = new Color(1f, 0.9f, 0.3f);
        AssetDatabase.CreateAsset(playerMat, "Assets/Materials/PlayerMaterial.mat");

        Debug.Log("✅ Materials created");
    }

    static void RebuildPrefabs()
    {
        Debug.Log("Rebuilding prefabs...");

        var wallMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/WallMaterial.mat");
        var floorMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/FloorMaterial.mat");
        var exitMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/ExitMaterial.mat");
        var bartMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/BartMaterial.mat");
        var playerMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/PlayerMaterial.mat");

        // WALL PREFAB - THIN walls for corridors (Doom-like)
        // Wall width matches cellSize (4) so walls connect, but thin (0.5) for corridors
        GameObject wall = GameObject.CreatePrimitive(PrimitiveType.Cube);
        wall.name = "Wall";
        wall.transform.localScale = new Vector3(4f, 3f, 0.5f); // Width=4 to match cellSize, thin (0.5) for corridors
        wall.GetComponent<Renderer>().sharedMaterial = wallMat;
        wall.layer = LayerMask.NameToLayer("Default");
        PrefabUtility.SaveAsPrefabAsset(wall, "Assets/Prefabs/Wall.prefab");
        DestroyImmediate(wall);

        // FLOOR PREFAB - Large flat plane
        GameObject floor = GameObject.CreatePrimitive(PrimitiveType.Cube);
        floor.name = "Floor";
        floor.transform.localScale = new Vector3(10f, 0.1f, 10f);
        floor.GetComponent<Renderer>().sharedMaterial = floorMat;
        PrefabUtility.SaveAsPrefabAsset(floor, "Assets/Prefabs/Floor.prefab");
        DestroyImmediate(floor);

        // EXIT PREFAB
        GameObject exit = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        exit.name = "MazeExit";
        exit.transform.localScale = new Vector3(2f, 0.5f, 2f);
        exit.GetComponent<Renderer>().sharedMaterial = exitMat;
        exit.GetComponent<Collider>().isTrigger = true;
        exit.AddComponent<MazeExit>();

        var exitLight = new GameObject("ExitLight");
        exitLight.transform.SetParent(exit.transform);
        exitLight.transform.localPosition = Vector3.up * 2f;
        var light = exitLight.AddComponent<Light>();
        light.type = LightType.Point;
        light.color = Color.green;
        light.range = 15f;
        light.intensity = 3f;

        PrefabUtility.SaveAsPrefabAsset(exit, "Assets/Prefabs/MazeExit.prefab");
        DestroyImmediate(exit);

        // PLAYER PREFAB - Properly configured
        GameObject player = new GameObject("Player");

        // Add capsule visual
        GameObject playerVisual = GameObject.CreatePrimitive(PrimitiveType.Capsule);
        playerVisual.name = "PlayerVisual";
        playerVisual.transform.SetParent(player.transform);
        playerVisual.transform.localPosition = Vector3.zero;
        playerVisual.GetComponent<Renderer>().sharedMaterial = playerMat;
        DestroyImmediate(playerVisual.GetComponent<Collider>()); // Remove duplicate collider

        // Character Controller - CRITICAL SETTINGS
        var controller = player.AddComponent<CharacterController>();
        controller.radius = 0.5f;
        controller.height = 2f;
        controller.center = new Vector3(0, 1f, 0); // Center at 1 unit height

        // Add movement script
        player.AddComponent<PlayerMovement>();

        // Camera setup
        GameObject cam = new GameObject("PlayerCamera");
        cam.transform.SetParent(player.transform);
        cam.transform.localPosition = new Vector3(0, 1.6f, 0); // Eye level
        cam.AddComponent<Camera>();
        cam.AddComponent<AudioListener>();
        var camCtrl = cam.AddComponent<CameraController>();
        camCtrl.player = player.transform;

        // Third person offset
        GameObject tpOffset = new GameObject("ThirdPersonOffset");
        tpOffset.transform.SetParent(player.transform);
        tpOffset.transform.localPosition = new Vector3(0, 3f, -5f);
        camCtrl.thirdPersonOffset = tpOffset.transform;

        player.tag = "Player";
        PrefabUtility.SaveAsPrefabAsset(player, "Assets/Prefabs/Player.prefab");
        DestroyImmediate(player);

        // BART PREFAB
        GameObject bart = GameObject.CreatePrimitive(PrimitiveType.Capsule);
        bart.name = "Bart";
        bart.GetComponent<Renderer>().sharedMaterial = bartMat;
        bart.AddComponent<NavMeshAgent>();
        bart.AddComponent<ChaserAI>();
        var bartRb = bart.AddComponent<Rigidbody>();
        bartRb.isKinematic = true; // NavMesh controls movement
        PrefabUtility.SaveAsPrefabAsset(bart, "Assets/Prefabs/Bart.prefab");
        DestroyImmediate(bart);

        Debug.Log("✅ Prefabs rebuilt");
    }

    static void RebuildScene()
    {
        Debug.Log("Rebuilding scene...");

        // Clear existing scene - get root objects only
        var rootObjects = UnityEditor.SceneManagement.EditorSceneManager.GetActiveScene().GetRootGameObjects();
        foreach (var obj in rootObjects)
        {
            DestroyImmediate(obj);
        }

        Debug.Log("✅ Scene cleared");

        // MazeGenerator - Proper grid-based maze
        var mazeGO = new GameObject("MazeGenerator");
        var maze = mazeGO.AddComponent<MazeGenerator>();
        maze.rows = 30; // Good size for navigation
        maze.cols = 31; // Odd for mirroring
        maze.cellSize = 2f; // Cells are 2×2×2 units (walls fill exactly)
        maze.invertMaze = true; // Swap walls/corridors for more open paths
        maze.wallPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Wall.prefab");
        maze.floorPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Floor.prefab");
        maze.exitPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/MazeExit.prefab");

        // Player
        var playerPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Player.prefab");
        var player = PrefabUtility.InstantiatePrefab(playerPrefab) as GameObject;
        player.transform.position = new Vector3(9f, 2f, 9f); // Start above floor
        player.tag = "Player";

        // GameManager
        var gmGO = new GameObject("GameManager");
        var gm = gmGO.AddComponent<GameManager>();
        gm.mazeGenerator = maze;
        gm.player = player.transform;
        gm.chaserPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Bart.prefab");

        // UI Canvas
        var canvasGO = new GameObject("Canvas");
        var canvas = canvasGO.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvasGO.AddComponent<CanvasScaler>();
        canvasGO.AddComponent<GraphicRaycaster>();
        var uiManager = canvasGO.AddComponent<UIManager>();
        gm.uiManager = uiManager;

        // Create basic UI text
        CreateBasicUI(canvasGO.transform, uiManager);

        // Lighting
        var lightGO = new GameObject("Directional Light");
        var dirLight = lightGO.AddComponent<Light>();
        dirLight.type = LightType.Directional;
        dirLight.intensity = 1f;
        dirLight.transform.rotation = Quaternion.Euler(50f, -30f, 0f);

        // NavMesh Surface
#if UNITY_AI_NAVIGATION
        var navGO = new GameObject("NavMeshSurface");
        var navSurface = navGO.AddComponent<Unity.AI.Navigation.NavMeshSurface>();
        navSurface.collectObjects = Unity.AI.Navigation.CollectObjects.All;
#endif

        // Save scene
        UnityEditor.SceneManagement.EditorSceneManager.SaveScene(
            UnityEditor.SceneManagement.EditorSceneManager.GetActiveScene(),
            "Assets/Scenes/MainScene.unity");

        Debug.Log("✅ Scene rebuilt");
    }

    static void CreateBasicUI(Transform parent, UIManager ui)
    {
        var font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

        // Timer text
        var timerGO = new GameObject("TimerText");
        timerGO.transform.SetParent(parent, false);
        var timerRect = timerGO.AddComponent<RectTransform>();
        timerRect.anchorMin = new Vector2(0, 1);
        timerRect.anchorMax = new Vector2(0, 1);
        timerRect.anchoredPosition = new Vector2(20, -20);
        timerRect.sizeDelta = new Vector2(300, 50);
        var timerText = timerGO.AddComponent<Text>();
        timerText.font = font;
        timerText.fontSize = 24;
        timerText.color = Color.white;
        timerText.text = "Time: 60";
        ui.timerText = timerText;

        // Level text
        var levelGO = new GameObject("LevelText");
        levelGO.transform.SetParent(parent, false);
        var levelRect = levelGO.AddComponent<RectTransform>();
        levelRect.anchorMin = new Vector2(1, 1);
        levelRect.anchorMax = new Vector2(1, 1);
        levelRect.anchoredPosition = new Vector2(-20, -20);
        levelRect.sizeDelta = new Vector2(200, 50);
        var levelText = levelGO.AddComponent<Text>();
        levelText.font = font;
        levelText.fontSize = 24;
        levelText.color = Color.white;
        levelText.text = "Level 1";
        levelText.alignment = TextAnchor.UpperRight;
        ui.levelText = levelText;

        Debug.Log("✅ Basic UI created");
    }

    static Shader FindBestShader()
    {
        // Try different shaders in order of preference
        string[] shaderNames = new string[]
        {
            "Universal Render Pipeline/Lit",
            "Standard",
            "Diffuse",
            "Mobile/Diffuse"
        };

        foreach (string shaderName in shaderNames)
        {
            Shader shader = Shader.Find(shaderName);
            if (shader != null && !shader.name.Contains("Hidden"))
            {
                return shader;
            }
        }

        // Absolute fallback
        return Shader.Find("Diffuse");
    }
}
