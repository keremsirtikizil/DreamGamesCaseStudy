using System;
using UnityEngine;

namespace BlastGame.Levels
{
    /// <summary>One level file (Resources/Levels/level_NN.json), read with JsonUtility: its size, moves and cell codes.</summary>
    [Serializable]
    public class LevelData
    {
        public const int MinGridSize = 6;
        public const int MaxGridSize = 10;

        // The field names must match the keys in the level files exactly, so they keep the files' snake_case.
        // ReSharper disable InconsistentNaming
        [SerializeField] private int level_number;
        [SerializeField] private int grid_width;
        [SerializeField] private int grid_height;
        [SerializeField] private int move_count;
        [SerializeField] private string[] grid;
        // ReSharper restore InconsistentNaming

        public int LevelNumber => level_number;
        public int GridWidth => grid_width;
        public int GridHeight => grid_height;
        public int MoveCount => move_count;

        /// <summary>
        /// The item code at (x, y), with (0, 0) the bottom-left cell. The file lists the cells row by row,
        /// from the bottom-left to the top-right.
        /// </summary>
        public string GetCellCode(int x, int y)
        {
            if (x < 0 || x >= grid_width || y < 0 || y >= grid_height)
                throw new ArgumentOutOfRangeException($"Cell ({x}, {y}) is outside {grid_width}x{grid_height} cells");

            return grid[y * grid_width + x];
        }

        /// <summary>
        /// Whether the file makes sense: a grid of MinGridSize to MaxGridSize cells on each side, exactly one code per
        /// cell, and at least one move. If not, 'error' says what is wrong.
        /// </summary>
        public bool Validate(out string error)
        {
            error = null;

            if (grid_width < MinGridSize || grid_width > MaxGridSize || grid_height < MinGridSize || grid_height > MaxGridSize)
                error = $"grid size {grid_width}x{grid_height} is outside {MinGridSize}-{MaxGridSize}";
            else if (grid == null || grid.Length != grid_width * grid_height)
                error = $"grid has {grid?.Length ?? 0} cells, expected {grid_width * grid_height}";
            else if (move_count <= 0)
                error = $"move_count must be positive, was {move_count}";

            return error == null;
        }
    }
}