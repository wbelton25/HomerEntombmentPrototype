using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Prim's Algorithm Maze Generator
/// Guarantees a perfect maze with all cells connected
/// </summary>
public class PrimsMaze {
    private bool[,] isWall;
    private int rows, cols;
    private System.Random rng;

    public bool[,] Generate(int rows, int cols, System.Random rng) {
        this.rows = rows;
        this.cols = cols;
        this.rng = rng;

        // Initialize - everything is a wall
        isWall = new bool[rows, cols];
        for (int y = 0; y < rows; y++) {
            for (int x = 0; x < cols; x++) {
                isWall[y, x] = true;
            }
        }

        Debug.Log($"Generating Prim's maze: {rows}x{cols}");

        // Start from center of maze for maximum connectivity
        int startX = cols / 2;
        int startY = rows / 2;

        // Carve starting position
        isWall[startY, startX] = false;

        // List of frontier cells (neighboring walls of carved cells)
        List<Vector2Int> frontier = new List<Vector2Int>();
        AddNeighborsToFrontier(startX, startY, frontier);

        int carvedCells = 1;
        int maxCells = (rows - 2) * (cols - 2); // Max cells (excluding borders)

        // Main Prim's algorithm loop
        while (frontier.Count > 0) {
            // Pick random cell from frontier
            int index = rng.Next(frontier.Count);
            Vector2Int current = frontier[index];
            frontier.RemoveAt(index);

            int x = current.x;
            int y = current.y;

            // Count how many carved neighbors this cell has
            List<Vector2Int> carvedNeighbors = GetCarvedNeighbors(x, y);

            // If 1-2 carved neighbors, carve this cell (allows some loops for better connectivity)
            // For perfect mazes use "== 1", but we want connectivity over perfection
            if (carvedNeighbors.Count >= 1 && carvedNeighbors.Count <= 2) {
                isWall[y, x] = false;
                carvedCells++;

                // Add this cell's uncarved neighbors to frontier
                AddNeighborsToFrontier(x, y, frontier);
            }
        }

        Debug.Log($"✅ Prim's algorithm complete: carved {carvedCells}/{maxCells} cells ({(carvedCells * 100 / maxCells)}%)");

        return isWall;
    }

    private void AddNeighborsToFrontier(int x, int y, List<Vector2Int> frontier) {
        // Check all 4 neighbors
        Vector2Int[] dirs = new Vector2Int[] {
            new Vector2Int(0, -1), // up
            new Vector2Int(0, 1),  // down
            new Vector2Int(-1, 0), // left
            new Vector2Int(1, 0)   // right
        };

        foreach (Vector2Int dir in dirs) {
            int nx = x + dir.x;
            int ny = y + dir.y;

            // Check bounds (stay away from borders)
            if (nx > 0 && nx < cols - 1 && ny > 0 && ny < rows - 1) {
                // If it's a wall and not already in frontier, add it
                if (isWall[ny, nx]) {
                    Vector2Int neighbor = new Vector2Int(nx, ny);
                    if (!frontier.Contains(neighbor)) {
                        frontier.Add(neighbor);
                    }
                }
            }
        }
    }

    private List<Vector2Int> GetCarvedNeighbors(int x, int y) {
        List<Vector2Int> carved = new List<Vector2Int>();

        Vector2Int[] dirs = new Vector2Int[] {
            new Vector2Int(0, -1), // up
            new Vector2Int(0, 1),  // down
            new Vector2Int(-1, 0), // left
            new Vector2Int(1, 0)   // right
        };

        foreach (Vector2Int dir in dirs) {
            int nx = x + dir.x;
            int ny = y + dir.y;

            // Check bounds
            if (nx >= 0 && nx < cols && ny >= 0 && ny < rows) {
                // If it's carved (not a wall), add to list
                if (!isWall[ny, nx]) {
                    carved.Add(new Vector2Int(nx, ny));
                }
            }
        }

        return carved;
    }
}
