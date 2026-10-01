using UnityEngine;

namespace BlastGame.Gameplay
{
    /// <summary>Directions on the grid.</summary>
    public static class GridDirections
    {
        /// <summary>The four direct neighbours of a cell: up, down, left, right (no diagonals).</summary>
        public static readonly Vector2Int[] Neighbours =
        {
            Vector2Int.up,
            Vector2Int.down,
            Vector2Int.left,
            Vector2Int.right
        };
    }
}