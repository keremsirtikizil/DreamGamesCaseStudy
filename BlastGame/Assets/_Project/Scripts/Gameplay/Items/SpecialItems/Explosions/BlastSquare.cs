using UnityEngine;

namespace BlastGame.Gameplay
{
    /// <summary>A square blast (e.g. a TNT): every cell within 'Radius' of 'Center'. Radius 2 = 5x5, radius 3 = 7x7.</summary>
    public readonly struct BlastSquare
    {
        public Vector2Int Center { get; }
        public int Radius { get; }

        /// <summary>How many cells wide (and tall) the square is.</summary>
        public int SideLength => Radius * 2 + 1;

        public BlastSquare(Vector2Int center, int radius)
        {
            Center = center;
            Radius = radius;
        }
    }
}