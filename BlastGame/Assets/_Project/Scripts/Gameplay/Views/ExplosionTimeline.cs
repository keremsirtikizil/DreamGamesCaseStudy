using System.Collections.Generic;
using UnityEngine;

namespace BlastGame.Gameplay
{
    /// <summary>
    /// Works out when each cell is reached by a turn's explosions, so items are damaged the moment it happens:
    /// a rocket reaches a cell as soon as its nose touches it, a square blast (TNT) spreads ring by ring from its centre,
    /// and a special item caught by an explosion goes off the moment it is reached.
    /// Any special item or combo built from rocket lines and squares is timed correctly without changing this class.
    /// </summary>
    public class ExplosionTimeline
    {
        private const float HalfCell = 0.5f;

        // A rocket half's nose is half its length ahead of its centre, and a cell's near edge is half a cell before
        // that cell's centre. So the nose touches a cell this many cells before the rocket's centre gets there.
        private const float RocketNoseLead = RocketEffectPlayer.HalfSizeInCells * 0.5f + HalfCell;

        private readonly Dictionary<Vector2Int, float> _reachTimes = new Dictionary<Vector2Int, float>();
        private readonly Dictionary<Explosion, float> _startTimes = new Dictionary<Explosion, float>();
        private readonly float _firstStartTime;
        private readonly float _secondsPerCell;

        /// <param name="explosions">The turn's explosions, in the order they went off.</param>
        /// <param name="firstStartTime">When the first explosion goes off (a combo waits for its items to slide together).</param>
        /// <param name="secondsPerCell">How long rockets and blasts take to travel one cell.</param>
        public ExplosionTimeline(IReadOnlyList<ExplosionRecord> explosions, float firstStartTime, float secondsPerCell)
        {
            _firstStartTime = firstStartTime;
            _secondsPerCell = secondsPerCell;

            // In this order, each chained explosion's cell has already been reached by an earlier one when we get to it.
            for (int i = 0; i < explosions.Count; i++)
                AddExplosion(explosions[i]);
        }

        /// <summary>When an explosion of this turn goes off (and fires its rockets).</summary>
        public float GetStartTime(Explosion explosion)
        {
            return _startTimes[explosion];
        }

        /// <summary>
        /// When an item whose bottom-left cell is 'cell' and which covers 'size' cells is first reached.
        /// Items no explosion reached (e.g. everything in a normal cube blast) react right away.
        /// </summary>
        public float GetReachTime(Vector2Int cell, Vector2Int size)
        {
            float earliest = float.MaxValue;

            for (int y = cell.y; y < cell.y + size.y; y++)
            {
                for (int x = cell.x; x < cell.x + size.x; x++)
                {
                    if (_reachTimes.TryGetValue(new Vector2Int(x, y), out float time))
                        earliest = Mathf.Min(earliest, time);
                }
            }

            return earliest < float.MaxValue ? earliest : _firstStartTime;
        }

        private void AddExplosion(ExplosionRecord record)
        {
            // The first explosion starts the turn; a chained one goes off when its special item was reached.
            float startTime = _reachTimes.TryGetValue(record.Origin, out float reached) ? reached : _firstStartTime;
            _startTimes[record.Explosion] = startTime;

            IReadOnlyList<Vector2Int> cells = record.Explosion.Cells;

            for (int i = 0; i < cells.Count; i++)
            {
                Vector2Int cell = cells[i];
                float time = startTime + GetCellsToTravel(cell, record) * _secondsPerCell;

                // Several explosions can reach the same cell; the earliest one counts.
                if (!_reachTimes.TryGetValue(cell, out float existing) || time < existing)
                    _reachTimes[cell] = time;
            }
        }

        /// <summary>How far (in cells) this explosion travels before it touches 'cell'.</summary>
        private static float GetCellsToTravel(Vector2Int cell, ExplosionRecord record)
        {
            IReadOnlyList<RocketLine> lines = record.Explosion.RocketLines;
            float fewest = float.MaxValue;

            for (int i = 0; i < lines.Count; i++)
            {
                if (!IsOnLine(cell, lines[i]))
                    continue;

                float travel = Mathf.Max(0f, DistanceAlongLine(cell, lines[i]) - RocketNoseLead);
                fewest = Mathf.Min(fewest, travel);
            }

            if (fewest < float.MaxValue)
                return fewest;

            // Not on a rocket's path, so part of a square blast. Squares are centred on their explosion's origin
            // (a TNT's cell, or the tapped cell for TNT + TNT) and spread outward one ring at a time.
            return SquareRingDistance(cell, record.Origin);
        }

        private static bool IsOnLine(Vector2Int cell, RocketLine line)
        {
            return line.Direction == RocketDirection.Horizontal ? cell.y == line.Start.y : cell.x == line.Start.x;
        }

        private static int DistanceAlongLine(Vector2Int cell, RocketLine line)
        {
            return line.Direction == RocketDirection.Horizontal
                ? Mathf.Abs(cell.x - line.Start.x)
                : Mathf.Abs(cell.y - line.Start.y);
        }

        /// <summary>Which square ring around 'center' the cell is on: 0 = the centre, 1 = the 3x3 ring, 2 = the 5x5 ring...</summary>
        private static int SquareRingDistance(Vector2Int cell, Vector2Int center)
        {
            return Mathf.Max(Mathf.Abs(cell.x - center.x), Mathf.Abs(cell.y - center.y));
        }
    }
}