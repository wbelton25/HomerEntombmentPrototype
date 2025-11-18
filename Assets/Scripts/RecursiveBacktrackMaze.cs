using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Recursive Backtracking Maze Generator
/// Creates a dense perfect maze with proper wall connectivity
/// </summary>
public class RecursiveBacktrackMaze {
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

        Debug.Log($"Generating recursive backtrack maze: {rows}x{cols}");

        // Start from a random interior position
        int startX = 1 + rng.Next(cols - 2);
        int startY = 1 + rng.Next(rows - 2);

        // Use stack-based iterative implementation
        Stack<Vector2Int> stack = new Stack<Vector2Int>();
        bool[,] visited = new bool[rows, cols];

        stack.Push(new Vector2Int(startX, startY));
        visited[startY, startX] = true;
        isWall[startY, startX] = false;

        int carvedCells = 1;

        while (stack.Count > 0) {
            Vector2Int current = stack.Peek();
            int x = current.x;
            int y = current.y;

            // Get unvisited neighbors (2 cells away in each direction)
            List<Vector2Int> unvisitedNeighbors = new List<Vector2Int>();

            // Check all 4 directions - go 2 cells at a time to leave walls between
            int[][] directions = new int[][] {
                new int[] { 0, -2 },  // up
                new int[] { 0, 2 },   // down
                new int[] { -2, 0 },  // left
                new int[] { 2, 0 }    // right
            };

            foreach (int[] dir in directions) {
                int nx = x + dir[0];
                int ny = y + dir[1];

                // Check bounds (stay inside, away from edges)
                if (nx >= 1 && nx < cols - 1 && ny >= 1 && ny < rows - 1) {
                    if (!visited[ny, nx]) {
                        unvisitedNeighbors.Add(new Vector2Int(nx, ny));
                    }
                }
            }

            if (unvisitedNeighbors.Count > 0) {
                // Pick random unvisited neighbor
                Vector2Int next = unvisitedNeighbors[rng.Next(unvisitedNeighbors.Count)];

                // Mark neighbor as visited
                visited[next.y, next.x] = true;

                // Carve the neighbor cell
                isWall[next.y, next.x] = false;
                carvedCells++;

                // Carve the wall between current and neighbor
                int wallX = (x + next.x) / 2;
                int wallY = (y + next.y) / 2;
                isWall[wallY, wallX] = false;
                carvedCells++;

                // Push neighbor onto stack
                stack.Push(next);
            } else {
                // Backtrack
                stack.Pop();
            }
        }

        Debug.Log($"✅ Recursive backtrack complete: carved {carvedCells} cells");

        return isWall;
    }
}
