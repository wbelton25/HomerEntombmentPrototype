using System;
using UnityEngine;
#if UNITY_AI_NAVIGATION
using Unity.AI.Navigation;
#endif

public class MazeGenerator : MonoBehaviour {
    [Header("Maze Settings")]
    public int rows = 40;
    public int cols = 41;
    public float cellSize = 3f; // Grid spacing - walls are 2x2x2 cubes centered at intersections
    public bool useRandomSeed = true;
    public int seed;

    [Header("Prefabs")]
    public GameObject wallPrefab;
    public GameObject floorPrefab;
    public GameObject exitPrefab;

    [Header("NavMesh")]
    public bool autoRebuildNavMesh = true;

    public enum MazeAlgorithm { AtariEntombed, PrimsAlgorithm, RecursiveBacktracking }

    [Header("Maze Algorithm")]
    public MazeAlgorithm algorithm = MazeAlgorithm.PrimsAlgorithm;

    [Header("Maze Behavior")]
    public bool invertMaze = true; // TRUE = more corridors (swap walls/corridors) - ONLY for Atari
    public bool ensureConnectivity = true; // TRUE = carve path from start to exit if disconnected

    private bool[,] isWall;
    private System.Random rng;
    private GameObject mazeParent;
    private Vector3 exitPosition;
    private GameObject exitInstance;
    private Vector3 chaserSpawnPosition;
    private int exitGridX, exitGridY; // Grid coordinates of exit

    private readonly int[] MAGIC = new int[32] {
        1,1,1,2,0,0,2,2,1,1,1,1,2,0,0,0,
        1,1,1,2,0,0,0,0,2,0,1,2,2,0,0,0
    };

    void Awake() {
        if (useRandomSeed) seed = Environment.TickCount;
        rng = new System.Random(seed);
    }

    public void GenerateMaze() {
        // Clear old maze if exists - use DestroyImmediate to ensure it's gone before generating new maze
        if (mazeParent != null) {
            Debug.Log("Destroying old maze before generating new one");
            DestroyImmediate(mazeParent);
        }

        // Create new RNG with new seed for each level to ensure different maze patterns
        if (useRandomSeed) {
            seed = System.Environment.TickCount;
            rng = new System.Random(seed);
            Debug.Log($"New random seed for this level: {seed}");
        }

        Debug.Log($"Generating maze using {algorithm} algorithm ({rows}x{cols})");

        // Generate maze based on selected algorithm
        switch (algorithm) {
            case MazeAlgorithm.PrimsAlgorithm:
                PrimsMaze primsGen = new PrimsMaze();
                isWall = primsGen.Generate(rows, cols, rng);
                break;

            case MazeAlgorithm.RecursiveBacktracking:
                RecursiveBacktrackMaze recursiveGen = new RecursiveBacktrackMaze();
                isWall = recursiveGen.Generate(rows, cols, rng);
                break;

            case MazeAlgorithm.AtariEntombed:
            default:
                // Original Atari Entombed algorithm with mirroring
                isWall = new bool[rows, cols];
                for (int y=0;y<rows;y++)
                    for (int x=0;x<cols;x++)
                        isWall[y,x]=(x==0||x==cols-1||y==0||y==rows-1);

                int half=(cols-2)/2; int lastRow=0;
                for (int y=1;y<rows-1;y++){
                    int newRow=GenerateRow(lastRow,half);
                    for (int i=0;i<half;i++){
                        bool bit=((newRow>>(half-1-i))&1)==1;
                        // If invertMaze is true, swap walls and corridors for more open space
                        if (invertMaze) bit = !bit;
                        isWall[y,1+i]=bit; isWall[y,cols-2-i]=bit;
                    }
                    lastRow=newRow;
                }
                break;
        }

        // Homer spawns in top-left corner at fixed position (3,3)
        // This ensures he's far from exit (which is in bottom-right)
        int playerStartX = 3;
        int playerStartY = 3;

        // Ensure start position is clear with extra space - MUST happen AFTER maze generation
        // This creates a guaranteed 3x3 open area for Homer to spawn
        for (int dy = -1; dy <= 1; dy++) {
            for (int dx = -1; dx <= 1; dx++) {
                int x = playerStartX + dx;
                int y = playerStartY + dy;
                if (x >= 1 && x < cols - 1 && y >= 1 && y < rows - 1) {
                    isWall[y, x] = false;
                }
            }
        }
        Debug.Log($"✅ Player start 3x3 area FORCED to corridors at grid ({playerStartX}, {playerStartY})");

        // Place exit FIRST so we know where it is
        PlaceExitInGrid();

        // THEN ensure connectivity from start to exit
        // Prim's and Recursive Backtracking guarantee connectivity, so only check Atari
        if (algorithm == MazeAlgorithm.AtariEntombed && ensureConnectivity) {
            Debug.Log($"=== CONNECTIVITY CHECK (Atari): Start ({playerStartX},{playerStartY}) → Exit ({exitGridX},{exitGridY}) ===");
            EnsurePathExists();

            // Double-check after ensuring path
            if (!IsReachable(playerStartX, playerStartY, exitGridX, exitGridY)) {
                Debug.LogError("❌ CRITICAL: Path STILL not reachable after EnsurePathExists! Forcing direct path.");
                CarveDiagonalPath(playerStartX, playerStartY, exitGridX, exitGridY);

                // Triple-check
                if (!IsReachable(playerStartX, playerStartY, exitGridX, exitGridY)) {
                    Debug.LogError("❌❌❌ MEGA CRITICAL: Even diagonal carve failed! This should be impossible!");
                } else {
                    Debug.Log("✅ Path verified after diagonal carve");
                }
            } else {
                Debug.Log("✅✅ PATH CONFIRMED: Homer can reach exit!");
            }
        } else if (algorithm != MazeAlgorithm.AtariEntombed) {
            Debug.Log($"✅ {algorithm} guarantees perfect maze connectivity - skipping verification");
        }

        BuildVisuals();
        PlaceChaserSpawn();

        if (autoRebuildNavMesh) RebuildNavMesh();
    }

    int GenerateRow(int lastRow,int halfWidth){
        int lastTwo=1; int newRow=0;
        for(int i=0;i<halfWidth;i++){
            int threeAbove=(lastRow>>(halfWidth-1-i))&0b111;
            int index=((lastTwo<<3)|threeAbove)&0x1F;
            int val=MAGIC[index];
            int bit=(val==2)?rng.Next(2):val;
            newRow=(newRow<<1)|bit;
            lastTwo=((lastTwo<<1)|bit)&0b11;
        }
        return newRow;
    }

    void BuildVisuals(){
        mazeParent = new GameObject("Maze");

        // Build floor at ground level (y=0)
        // Floor prefab has Y scale of 0.1, so we need thickness of at least 1 for proper collision
        if(floorPrefab){
            var floor=Instantiate(floorPrefab,mazeParent.transform);
            floor.transform.localScale=new Vector3(cols*cellSize, 1, rows*cellSize);
            floor.transform.position=new Vector3((cols/2f)*cellSize, 0f, (rows/2f)*cellSize);
            floor.name = "Floor";

            Debug.Log($"Floor created: position={floor.transform.position}, scale={floor.transform.localScale}");

            // Add NavMeshModifier to floor
            #if UNITY_AI_NAVIGATION
            var modifier = floor.GetComponent<NavMeshModifier>();
            if (modifier == null) {
                modifier = floor.AddComponent<NavMeshModifier>();
                modifier.overrideArea = true;
                modifier.area = 0; // Walkable
            }
            #endif
        }

        // Build walls - positioned so their BOTTOM sits on the floor at y=0
        // Wall prefab is scaled {x:2, y:3, z:2}, so with Y scale of 3 and center at origin,
        // walls extend from y=-1.5 to y=+1.5. We need to offset Y by +1.5 so bottom is at y=0.
        float wallYOffset = 1.5f; // Half of wall height (3/2 = 1.5)

        for(int y=0;y<rows;y++) {
            for(int x=0;x<cols;x++) {
                if(isWall[y,x]) {
                    var wall = Instantiate(wallPrefab,new Vector3(x*cellSize, wallYOffset, y*cellSize),Quaternion.identity,mazeParent.transform);
                    wall.name = $"Wall_{x}_{y}";

                    // Walls just need colliders - NavMesh will automatically avoid them
                    // DO NOT add NavMeshObstacle with carving - it creates holes!
                }
            }
        }

        // Place exit visual
        if (exitPrefab != null) {
            exitInstance = Instantiate(exitPrefab, exitPosition, Quaternion.identity, mazeParent.transform);
            exitInstance.name = "MazeExit";
        }
    }

    void PlaceExitInGrid() {
        // FORCE exit to bottom-right corner to ensure it's far from player spawn at (3,3)
        // For a 40x41 grid, this places exit around (37, 36) which is ~100+ units from player
        exitGridX = cols - 4;
        exitGridY = rows - 4;

        Debug.Log($"🚪 Forcing exit to bottom-right corner at grid ({exitGridX}, {exitGridY})");
        for (int dy = -1; dy <= 1; dy++) {
            for (int dx = -1; dx <= 1; dx++) {
                int ex = exitGridX + dx;
                int ey = exitGridY + dy;
                if (ex >= 1 && ex < cols - 1 && ey >= 1 && ey < rows - 1) {
                    isWall[ey, ex] = false;
                }
            }
        }
        float offset = cellSize / 2f;
        exitPosition = new Vector3(exitGridX * cellSize + offset, 0.5f, exitGridY * cellSize + offset);
        Debug.Log($"✅ Exit placed at grid ({exitGridX}, {exitGridY}), world pos: {exitPosition} (forced 3x3 corridor area)");
    }

    void PlaceChaserSpawn() {
        float offset = cellSize / 2f;

        // Collect ALL valid corridor positions (away from player start at 3,3)
        System.Collections.Generic.List<Vector2Int> validSpawns = new System.Collections.Generic.List<Vector2Int>();

        int minDistFromPlayer = 15; // Must be at least 15 cells away from Homer

        for (int y = 1; y < rows - 1; y++) {
            for (int x = 1; x < cols - 1; x++) {
                if (!isWall[y, x]) {
                    // Check distance from player start (3, 3)
                    int dx = x - 3;
                    int dy = y - 3;
                    int distSq = dx * dx + dy * dy;

                    if (distSq >= minDistFromPlayer * minDistFromPlayer) {
                        validSpawns.Add(new Vector2Int(x, y));
                    }
                }
            }
        }

        if (validSpawns.Count > 0) {
            // Randomly pick one of the valid spawns
            int randomIndex = rng.Next(validSpawns.Count);
            Vector2Int chosen = validSpawns[randomIndex];
            chaserSpawnPosition = new Vector3(chosen.x * cellSize + offset, 0f, chosen.y * cellSize + offset);
            Debug.Log($"✅ Random Bart spawn in CORRIDOR at grid ({chosen.x}, {chosen.y}), world pos: {chaserSpawnPosition} (chose from {validSpawns.Count} valid positions)");
            return;
        }

        Debug.LogWarning($"⚠️ No valid spawns found far from player, searching closer...");

        // Fallback - find ANY corridor away from start
        for (int y = 10; y < rows - 1; y++) {
            for (int x = 10; x < cols - 1; x++) {
                if (!isWall[y, x]) {
                    chaserSpawnPosition = new Vector3(x * cellSize + offset, 0f, y * cellSize + offset);
                    Debug.LogWarning($"⚠️ Using fallback Bart spawn in CORRIDOR at grid ({x}, {y}), world pos: {chaserSpawnPosition}");
                    return;
                }
            }
        }

        // Last resort - force position (5, 5) to be a corridor
        isWall[5, 5] = false;
        chaserSpawnPosition = new Vector3(5 * cellSize + offset, 0f, 5 * cellSize + offset);
        Debug.LogError($"❌ FORCED Bart spawn corridor at grid (5, 5), world pos: {chaserSpawnPosition}");
    }

    void RebuildNavMesh() {
        #if UNITY_AI_NAVIGATION
        var surface = FindFirstObjectByType<NavMeshSurface>();
        if (surface != null) {
            Debug.Log("🔧 Starting NavMesh rebuild...");
            surface.RemoveData(); // Clear old NavMesh data first
            surface.BuildNavMesh(); // Build new NavMesh
            Debug.Log("✅ NavMesh rebuild initiated (baking asynchronously)");
        } else {
            Debug.LogWarning("No NavMeshSurface found in scene. Please add one for AI pathfinding.");
        }
        #else
        Debug.LogWarning("Unity AI Navigation package not installed. NavMesh auto-build unavailable.");
        #endif
    }

    void EnsurePathExists() {
        // Use flood-fill to test if exit is reachable from start
        // If not, carve passages until it is

        int startX = 3;
        int startY = 3;

        Debug.Log($"Testing connectivity from start ({startX}, {startY}) to exit ({exitGridX}, {exitGridY})");

        int attempts = 0;
        // Scale max attempts with maze size - larger mazes need more carving attempts
        int maxAttempts = Mathf.Max(100, rows + cols);

        while (attempts < maxAttempts) {
            // Test if we can reach exit from start
            if (IsReachable(startX, startY, exitGridX, exitGridY)) {
                Debug.Log($"✅ Path verified! Exit is reachable from start (removed {attempts} walls)");
                return;
            }

            // Not reachable - find and remove a blocking wall
            if (!CarveTowardsUnreachableArea(startX, startY, exitGridX, exitGridY)) {
                Debug.LogWarning("Could not find wall to remove - forcing diagonal path");
                // Fallback: carve straight diagonal path
                CarveDiagonalPath(startX, startY, exitGridX, exitGridY);
                return;
            }

            attempts++;
        }

        Debug.LogWarning($"Reached max attempts ({maxAttempts}), forcing path");
        CarveDiagonalPath(startX, startY, exitGridX, exitGridY);
    }

    bool IsReachable(int startX, int startY, int targetX, int targetY) {
        // Flood-fill to see if target is reachable from start
        bool[,] visited = new bool[rows, cols];
        System.Collections.Generic.Queue<Vector2Int> queue = new System.Collections.Generic.Queue<Vector2Int>();

        queue.Enqueue(new Vector2Int(startX, startY));
        visited[startY, startX] = true;

        while (queue.Count > 0) {
            Vector2Int current = queue.Dequeue();

            // Found the target!
            if (current.x == targetX && current.y == targetY) {
                return true;
            }

            // Check 4 neighbors (up, down, left, right)
            int[] dx = { 0, 0, -1, 1 };
            int[] dy = { -1, 1, 0, 0 };

            for (int i = 0; i < 4; i++) {
                int nx = current.x + dx[i];
                int ny = current.y + dy[i];

                // Check bounds
                if (nx >= 0 && nx < cols && ny >= 0 && ny < rows) {
                    // Not a wall and not visited
                    if (!isWall[ny, nx] && !visited[ny, nx]) {
                        visited[ny, nx] = true;
                        queue.Enqueue(new Vector2Int(nx, ny));
                    }
                }
            }
        }

        return false; // Target not reachable
    }

    bool CarveTowardsUnreachableArea(int startX, int startY, int exitX, int exitY) {
        // Find the edge of the reachable area closest to exit and remove a wall there
        bool[,] visited = new bool[rows, cols];
        System.Collections.Generic.Queue<Vector2Int> queue = new System.Collections.Generic.Queue<Vector2Int>();

        queue.Enqueue(new Vector2Int(startX, startY));
        visited[startY, startX] = true;

        Vector2Int bestWall = new Vector2Int(-1, -1);
        float bestDistance = float.MaxValue;

        while (queue.Count > 0) {
            Vector2Int current = queue.Dequeue();

            // Check 4 neighbors
            int[] dx = { 0, 0, -1, 1 };
            int[] dy = { -1, 1, 0, 0 };

            for (int i = 0; i < 4; i++) {
                int nx = current.x + dx[i];
                int ny = current.y + dy[i];

                if (nx >= 1 && nx < cols - 1 && ny >= 1 && ny < rows - 1) {
                    if (isWall[ny, nx] && !visited[ny, nx]) {
                        // This is a wall at the edge of reachable area
                        float distToExit = Vector2.Distance(new Vector2(nx, ny), new Vector2(exitX, exitY));
                        if (distToExit < bestDistance) {
                            bestDistance = distToExit;
                            bestWall = new Vector2Int(nx, ny);
                        }
                        visited[ny, nx] = true;
                    } else if (!isWall[ny, nx] && !visited[ny, nx]) {
                        visited[ny, nx] = true;
                        queue.Enqueue(new Vector2Int(nx, ny));
                    }
                }
            }
        }

        // Remove the best wall found
        if (bestWall.x >= 0) {
            isWall[bestWall.y, bestWall.x] = false;
            return true;
        }

        return false;
    }

    void CarveDiagonalPath(int startX, int startY, int endX, int endY) {
        // Fallback: carve direct path
        int x = startX;
        int y = startY;

        while (x != endX || y != endY) {
            if (x > 0 && x < cols - 1 && y > 0 && y < rows - 1) {
                isWall[y, x] = false;
            }

            if (x < endX) x++;
            else if (x > endX) x--;

            if (y < endY) y++;
            else if (y > endY) y--;
        }
    }

    public Vector3 GetExitPosition() => exitPosition;

    public GameObject GetExitInstance() => exitInstance;

    public Vector3 GetPlayerStartPosition() {
        // Homer spawns in top-left corner at fixed position (3,3) - far from exit
        int playerStartX = 3;
        int playerStartY = 3;

        // Homer MUST spawn in CENTER of corridor cell, not at grid intersection where walls are
        // Walls are placed at grid intersections (grid * cellSize)
        // Characters spawn at cell centers (grid * cellSize + cellSize/2)
        // CharacterController base is at y=0 (ground level), center at y=1
        float offset = cellSize / 2f;
        Vector3 pos = new Vector3(playerStartX * cellSize + offset, 0f, playerStartY * cellSize + offset);

        // Verify grid position is actually a corridor
        if (isWall != null && playerStartY < rows && playerStartX < cols) {
            bool isWallCell = isWall[playerStartY, playerStartX];
            if (isWallCell) {
                Debug.LogError($"❌ CRITICAL: Homer spawn at grid ({playerStartX}, {playerStartY}) IS A WALL! World pos: {pos}");
                // Force it to be a corridor RIGHT NOW
                isWall[playerStartY, playerStartX] = false;
                Debug.LogError($"FORCED isWall[{playerStartY},{playerStartX}] = false");
            } else {
                Debug.Log($"✅ Homer spawn VERIFIED as CORRIDOR at grid ({playerStartX}, {playerStartY}), world pos: {pos}");
            }
        }

        return pos;
    }

    public Vector3 GetChaserSpawnPosition() => chaserSpawnPosition;
}
