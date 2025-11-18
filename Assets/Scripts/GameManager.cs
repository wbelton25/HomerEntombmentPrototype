using System.Collections;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;

public class GameManager : MonoBehaviour {
    [Header("References")]
    public MazeGenerator mazeGenerator;
    public GameObject chaserPrefab;
    public Transform player;
    public UIManager uiManager;

    [Header("Path Visualization")]
    public bool enablePathVisualizer = true; // Enable/disable path visualizer feature

    [Header("Difficulty Settings")]
    public int level = 1;
    public float baseHeadstartSeconds = 15f; // Changed from 60 to 15 seconds
    public int baseMazeSize = 40;
    public float baseChaserSpeed = 5f; // Increased from 3.5 to 5 for better chase

    [Header("Difficulty Scaling")]
    public float headstartReductionPerLevel = 2f; // Reduced from 10 to 2 since base is lower
    public int mazeSizeIncreasePerLevel = 0; // Keep all levels at 40x41 grid
    public float chaserSpeedIncreasePerLevel = 0.5f; // Increased from 0.3 to 0.5

    [Header("Fog Settings")]
    public bool useFog = true;
    public float baseFogDensity = 0.01f;
    public float fogDensityIncreasePerLevel = 0.005f;

    private GameObject chaserInstance;
    private float currentHeadstart;
    private float headstartTimer;
    private bool isChaseActive;
    private bool isGameOver;
    private PathVisualizer pathVisualizer;
    private GameObject exitInstance;

    void Start() {
        // Load saved level (for level transitions) or default to 1
        if (PlayerPrefs.HasKey("CurrentLevel")) {
            level = PlayerPrefs.GetInt("CurrentLevel");
            Debug.Log($"📖 Loaded Level {level} from PlayerPrefs");
        } else {
            level = 1;
            Debug.Log("🆕 Starting at Level 1");
        }

        // Force correct settings if they're still at old defaults
        if (baseHeadstartSeconds > 20f) {
            Debug.LogWarning($"Headstart was {baseHeadstartSeconds}s - resetting to 15s");
            baseHeadstartSeconds = 15f;
        }
        if (baseChaserSpeed < 4f) {
            Debug.LogWarning($"Bart speed was {baseChaserSpeed} - resetting to 5");
            baseChaserSpeed = 5f;
        }
        if (headstartReductionPerLevel > 5f) {
            Debug.LogWarning($"Headstart reduction was {headstartReductionPerLevel} - resetting to 2");
            headstartReductionPerLevel = 2f;
        }
        if (chaserSpeedIncreasePerLevel < 0.4f) {
            Debug.LogWarning($"Speed increase was {chaserSpeedIncreasePerLevel} - resetting to 0.5");
            chaserSpeedIncreasePerLevel = 0.5f;
        }

        SetupPlayer();
        SetupPathVisualizer();
        StartCoroutine(BeginLevel());
    }

    void SetupPathVisualizer() {
        if (enablePathVisualizer && player != null) {
            // Create a GameObject to hold the PathVisualizer
            GameObject pathVisualizerObj = new GameObject("PathVisualizer");
            pathVisualizer = pathVisualizerObj.AddComponent<PathVisualizer>();
            pathVisualizer.player = player;
            Debug.Log("✅ PathVisualizer created - Press 'L' to toggle path display");
        }
    }

    void Update() {
        // Restart hotkey - press R to restart level
        if (Input.GetKeyDown(KeyCode.R)) {
            Debug.Log("Restart key pressed - restarting level");
            RestartGame();
            return;
        }

        if (!isGameOver && !isChaseActive && headstartTimer > 0) {
            headstartTimer -= Time.deltaTime;
            if (uiManager != null) {
                uiManager.UpdateTimer(headstartTimer);
            }

            if (headstartTimer <= 0) {
                StartChase();
            }
        }
    }

    void SetupPlayer() {
        if (player != null) {
            player.tag = "Player";
            // Ensure player has necessary components
            var controller = player.GetComponent<CharacterController>();
            if (controller == null) {
                controller = player.gameObject.AddComponent<CharacterController>();
            }
        }
    }

    IEnumerator BeginLevel() {
        isGameOver = false;
        isChaseActive = false;

        // Calculate difficulty-scaled parameters
        int mazeSize = baseMazeSize + (level - 1) * mazeSizeIncreasePerLevel;
        mazeGenerator.rows = mazeSize;
        mazeGenerator.cols = mazeSize + 1; // Keep odd for mirroring

        currentHeadstart = Mathf.Max(5f, baseHeadstartSeconds - (level - 1) * headstartReductionPerLevel);
        headstartTimer = currentHeadstart;
        Debug.Log($"Level {level}: Headstart timer set to {currentHeadstart} seconds");

        // Set fog based on level
        if (useFog) {
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Exponential;
            RenderSettings.fogDensity = baseFogDensity + (level - 1) * fogDensityIncreasePerLevel;
            RenderSettings.fogColor = new Color(0.5f, 0.5f, 0.6f);
        }

        // Generate maze (exit will be created here)
        mazeGenerator.GenerateMaze();

        // Wait for NavMesh to finish baking (important for level transitions)
        // Increased wait time to ensure NavMesh fully rebuilds between levels
        yield return new WaitForSeconds(2.0f);

        // Verify NavMesh is ready
        var triangulation = NavMesh.CalculateTriangulation();
        Debug.Log($"NavMesh baking complete: {triangulation.vertices.Length} vertices, {triangulation.indices.Length / 3} triangles");

        if (triangulation.vertices.Length == 0) {
            Debug.LogError("❌ NavMesh has NO vertices after waiting! This will cause pathfinding issues!");
            yield return new WaitForSeconds(1.0f); // Wait an additional second
        }

        // Position player at start using NavMesh to ensure proper ground placement (same as Bart)
        if (player != null) {
            Vector3 targetPos = mazeGenerator.GetPlayerStartPosition();
            Debug.Log($"🎯 Target player spawn position: {targetPos}");

            // Use NavMesh.SamplePosition (same method Bart uses) to find NavMesh surface
            // Use larger search radius to ensure we find NavMesh at spawn point
            NavMeshHit navHit;
            if (NavMesh.SamplePosition(targetPos, out navHit, 20f, NavMesh.AllAreas)) {
                // Verify the found position is close to target (within 3 units)
                float distance = Vector3.Distance(targetPos, navHit.position);
                if (distance > 3f) {
                    Debug.LogError($"❌ NavMesh.SamplePosition found position {navHit.position} which is {distance:F1} units from target {targetPos}! Using direct position instead.");
                    player.position = targetPos;
                } else {
                    // Place player on NavMesh surface (same as Bart)
                    player.position = navHit.position;
                    Debug.Log($"✅ Player placed on NavMesh at {player.position} (distance from target: {distance:F2})");
                }
            } else {
                // Fallback to direct position
                player.position = targetPos;
                Debug.LogWarning($"⚠️ No NavMesh found near {targetPos}, using direct position");
            }

            player.rotation = Quaternion.identity;
            Debug.Log($"🏁 Final player position: {player.position}");
        }

        // Update UI
        if (uiManager != null) {
            uiManager.ShowLevelStart(level);
            uiManager.UpdateTimer(currentHeadstart);
        }

        // Update path visualizer with new exit
        if (pathVisualizer != null) {
            GameObject exit = mazeGenerator.GetExitInstance();
            if (exit != null) {
                pathVisualizer.SetExit(exit.transform);
                Debug.Log("✅ PathVisualizer updated with exit position");
            }
        }

        Debug.Log($"Level {level} started! Bart will spawn in {currentHeadstart} seconds");
        yield return null;
    }

    void StartChase() {
        isChaseActive = true;
        Debug.Log("=== START CHASE CALLED ===");

        Vector3 spawnPos = FindValidChaserSpawnPosition();
        if (spawnPos == Vector3.zero) {
            Debug.LogError("❌ Could not find ANY valid spawn position for Bart with path to player!");
            return;
        }

        chaserInstance = Instantiate(chaserPrefab, spawnPos, Quaternion.identity);
        Debug.Log($"Bart instantiated at: {chaserInstance.transform.position}");

        var agent = chaserInstance.GetComponent<NavMeshAgent>();
        if (agent == null) {
            Debug.LogError("❌ Bart prefab is missing NavMeshAgent component!");
            return;
        }

        Debug.Log($"NavMeshAgent found. IsOnNavMesh: {agent.isOnNavMesh}, Enabled: {agent.enabled}");

        var ai = chaserInstance.GetComponent<ChaserAI>();
        if (ai != null) {
            ai.target = player;
            ai.SetDifficulty(level);
            ai.StartChasing();
            Debug.Log($"✅ Bart AI configured. Target: {player.name}, Speed: {agent.speed}");
        } else {
            Debug.LogError("❌ Bart prefab is missing ChaserAI component!");
        }

        if (uiManager != null) {
            uiManager.ShowChaseWarning();
        }

        Debug.Log($"=== Bart is now chasing! Level {level} ===");
    }

    Vector3 FindValidChaserSpawnPosition() {
        Debug.Log($"Finding spawn position for Bart. Player is currently at: {player.position}");

        // Check NavMesh status first
        var triangulation = NavMesh.CalculateTriangulation();
        Debug.Log($"NavMesh status: {triangulation.vertices.Length} vertices, {triangulation.indices.Length / 3} triangles");

        if (triangulation.vertices.Length == 0) {
            Debug.LogError("❌ NavMesh has NO vertices! Cannot spawn Bart!");
            return Vector3.zero;
        }

        float offset = mazeGenerator.cellSize / 2f; // Spawn at cell CENTERS, not grid intersections

        // Try multiple spawn candidates and verify each has a path to player
        // IMPORTANT: Use cell centers (grid * cellSize + offset) not grid intersections (grid * cellSize)
        Vector3[] spawnCandidates = new Vector3[] {
            mazeGenerator.GetChaserSpawnPosition(), // Primary spawn from MazeGenerator
            new Vector3(5 * mazeGenerator.cellSize + offset, 0f, 5 * mazeGenerator.cellSize + offset),
            new Vector3(10 * mazeGenerator.cellSize + offset, 0f, 10 * mazeGenerator.cellSize + offset),
            new Vector3(5 * mazeGenerator.cellSize + offset, 0f, 10 * mazeGenerator.cellSize + offset),
            new Vector3(15 * mazeGenerator.cellSize + offset, 0f, 5 * mazeGenerator.cellSize + offset),
            new Vector3(8 * mazeGenerator.cellSize + offset, 0f, 15 * mazeGenerator.cellSize + offset),
        };

        int candidateNum = 0;
        foreach (Vector3 candidate in spawnCandidates) {
            candidateNum++;
            // Find nearest NavMesh position
            NavMeshHit hit;
            if (NavMesh.SamplePosition(candidate, out hit, 20f, NavMesh.AllAreas)) {
                Vector3 navMeshPos = hit.position;

                // Test if this position has a complete path to the player
                NavMeshPath path = new NavMeshPath();
                if (NavMesh.CalculatePath(navMeshPos, player.position, NavMesh.AllAreas, path)) {
                    if (path.status == NavMeshPathStatus.PathComplete) {
                        float dist = Vector3.Distance(navMeshPos, player.position);
                        Debug.Log($"✅ Found valid Bart spawn (candidate #{candidateNum}) with complete path to player at: {navMeshPos}, distance to player: {dist:F1}");
                        return navMeshPos;
                    } else {
                        Debug.LogWarning($"⚠️ Spawn candidate #{candidateNum} at {navMeshPos} has path status: {path.status}");
                    }
                } else {
                    Debug.LogWarning($"⚠️ Could not calculate path from candidate #{candidateNum} at {navMeshPos}");
                }
            } else {
                Debug.LogWarning($"⚠️ Candidate #{candidateNum} at {candidate} not near NavMesh (no position within 20 units)");
            }
        }

        // Last resort: spawn very close to player (behind them)
        Debug.LogWarning("All spawn candidates failed, trying emergency spawn behind player...");
        Vector3 behindPlayer = player.position - player.forward * 10f;
        NavMeshHit lastHit;
        if (NavMesh.SamplePosition(behindPlayer, out lastHit, 20f, NavMesh.AllAreas)) {
            Debug.LogWarning($"⚠️ Using emergency spawn behind player at: {lastHit.position}");
            return lastHit.position;
        }

        Debug.LogError("❌ Even emergency spawn failed! NavMesh may not be properly baked.");
        return Vector3.zero; // Failed to find any valid position
    }

    public void PlayerCaught() {
        if (isGameOver) return;

        isGameOver = true;
        Debug.Log("Game Over! Bart caught Homer!");

        if (uiManager != null) {
            uiManager.ShowGameOver(false, level);
        }

        Time.timeScale = 0f; // Pause game
    }

    public void PlayerReachedExit() {
        if (isGameOver) return;

        isGameOver = true;
        Debug.Log($"Level {level} Complete! Homer escaped!");

        if (uiManager != null) {
            uiManager.ShowGameOver(true, level);
        }

        // Clean up chaser
        if (chaserInstance != null) {
            Destroy(chaserInstance);
        }

        StartCoroutine(NextLevel());
    }

    IEnumerator NextLevel() {
        yield return new WaitForSeconds(3f);

        // Increment level and reload scene (just like Level 1 start)
        level++;
        Time.timeScale = 1f;

        // Store next level number before reloading scene
        PlayerPrefs.SetInt("CurrentLevel", level);
        PlayerPrefs.Save();

        Debug.Log($"🔄 Reloading scene for Level {level}");
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }

    public void RestartGame() {
        Time.timeScale = 1f;
        // Clear saved level and restart from Level 1
        PlayerPrefs.DeleteKey("CurrentLevel");
        PlayerPrefs.Save();
        Debug.Log("🔄 Restarting game from Level 1");
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }

    public void QuitGame() {
        #if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
        #else
        Application.Quit();
        #endif
    }
}
