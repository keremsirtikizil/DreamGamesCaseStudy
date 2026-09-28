using System.Collections.Generic;
using UnityEngine;

namespace BlastGame.Gameplay
{
    /// <summary>
    /// What an explosion does: the cells it hits (each once), and the parts it is made of
    /// (rocket lines and blast squares), so the view can animate each part.
    /// Special items and combos build one from rocket lines and squares.
    /// </summary>
    public class Explosion
    {
        private readonly Board _board;
        private readonly List<Vector2Int> _cells = new List<Vector2Int>();
        private readonly List<RocketLine> _rocketLines = new List<RocketLine>();
        private readonly List<BlastSquare> _blastSquares = new List<BlastSquare>();

        public Explosion(Board board)
        {
            _board = board;
        }

        public IReadOnlyList<Vector2Int> Cells => _cells;
        public IReadOnlyList<RocketLine> RocketLines => _rocketLines;
        public IReadOnlyList<BlastSquare> BlastSquares => _blastSquares;

        /// <summary>A rocket flying along a whole row or column: hits every board cell on it.</summary>
        public void AddRocketLine(RocketLine line)
        {
            _rocketLines.Add(line);

            bool horizontal = line.Direction == RocketDirection.Horizontal;
            int length = horizontal ? _board.Width : _board.Height;

            for (int i = 0; i < length; i++)
            {
                Vector2Int cell = horizontal ? new Vector2Int(i, line.Start.y) : new Vector2Int(line.Start.x, i);
                AddCell(cell);
            }
        }

        /// <summary>Every cell within 'radius' of 'center': radius 2 = 5x5, radius 3 = 7x7.</summary>
        public void AddSquare(Vector2Int center, int radius)
        {
            _blastSquares.Add(new BlastSquare(center, radius));

            for (int dy = -radius; dy <= radius; dy++)
            {
                for (int dx = -radius; dx <= radius; dx++)
                    AddCell(new Vector2Int(center.x + dx, center.y + dy));
            }
        }

        private void AddCell(Vector2Int cell)
        {
            // Skip cells outside the board, and cells another part of this explosion already hits
            // (e.g. where the two rockets of a + shape cross), so each cell is hit only once.
            if (!_board.IsInside(cell) || _cells.Contains(cell))
                return;

            _cells.Add(cell);
        }
    }
}