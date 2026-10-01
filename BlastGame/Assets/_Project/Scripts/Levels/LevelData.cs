using System;
using UnityEngine;

namespace BlastGame.Levels
{
    [Serializable]
    public class LevelData
    {
        [SerializeField] private int level_number;
        [SerializeField] private int grid_width;
        [SerializeField] private int grid_height;
        [SerializeField] private int move_count;
        [SerializeField] private string[] grid;
        // ReSharper restore InconsistentNaming

        public const int MinGridSize = 6;
        public const int MaxGridSize = 10;
        
        public int LevelNumber => level_number;
        public int GridWidth => grid_width;
        public int GridHeight => grid_height;
        public int MoveCount => move_count;

        /// <summary>
        /// Item code at (x,y). (0,0) is bottom-left cell; the file lists
        /// Cells row by row from bottom-left to top-right
        /// </summary>
        public string GetCellCode(int x, int y)
        {
            if (x < 0 || x >= grid_width || y < 0 || y >= grid_height)
                throw new ArgumentOutOfRangeException($"Cell ({x}, {y}) is outside {grid_width}x{grid_height} cells");

            return grid[y * grid_width + x];
        }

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
