using System.Collections.Generic;
using UnityEngine;

namespace BlastGame.Gameplay
{
    /// <summary>
    /// Works out when each cell is reached by a turn's explosions, so items are damaged the moment it happens:
    /// a rocket reaches a cell as soon as its nose touches it, a blast square (TNT) spreads ring by ring from its centre,
    /// and a special item caught by an explosion goes off the moment it is reached.
    /// It also remembers which cells a rocket got to first, so the view can show the right effect.
    /// Any special item or combo built from rocket lines and blast squares is timed correctly without changing this class.
    /// </summary>
    public class ExplosionTimeline
    {
        private const float HalfCell = 0.5f;

        // A rocket half's nose is half its length ahead of its centre, and a cell's near edge is half a cell before
        // that cell's centre. So the nose touches a cell this many cells before the rocket's centre gets there.
        private const float RocketNoseLead = RocketEffectPlayer.HalfSizeInCells * 0.5f + HalfCell;

        private readonly Dictionary<Vector2Int, float> _reachTimes = new Dictionary<Vector2Int, float>();
        private readonly HashSet<Vector2Int> _reachedByRocket = new HashSet<Vector2Int>();
        private readonly Dictionary<Explosion, float> _startTimes = new Dictionary<Explosion, float>();
        private readonly float _firstStartTime;
        private readonly float _rocketSecondsPerCell;
        private readonly float _blastSecondsPerRing;

        /// <param name="explosions">The turn's explosions, in the order they went off.</param>
        /// <param name="firstStartTime">When the first explosion goes off (a combo waits for its items to slide together).</param>
        /// <param name="rocketSecondsPerCell">How long a rocket takes to fly one cell.</param>
        /// <param name="blastSecondsPerRing">How long a blast square takes to spread one ring further out.</param>
        public ExplosionTimeline(IReadOnlyList<ExplosionRecord> explosions, float firstStartTime,
            float rocketSecondsPerCell, float blastSecondsPerRing)
        {
            _firstStartTime = firstStartTime;
            _rocketSecondsPerCell = rocketSecondsPerCell;
            _blastSecondsPerRing = blastSecondsPerRing;

            // In this order, each chained explosion's cell has already been reached by an earlier one when we get to it.
            for (int i = 0; i < explosions.Count; i++)
                AddExplosion(explosions[i]);
        }

        /// <summary>When an explosion of this turn goes off.</summary>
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
            return TryGetFirstReachedCell(cell, size, out Vector2Int firstCell) ? _reachTimes[firstCell] : _firstStartTime;
        }

        /// <summary>
        /// Whether a rocket was the first to reach this item. False for items a blast square reached first,
        /// and for items no explosion reached (e.g. in a normal cube blast).
        /// </summary>
        public bool IsFirstReachedByRocket(Vector2Int cell, Vector2Int size)
        {
            return TryGetFirstReachedCell(cell, size, out Vector2Int firstCell) && _reachedByRocket.Contains(firstCell);
        }

        /// <summary>The item's cell that an explosion reached first; false if none of its cells was reached.</summary>
        private bool TryGetFirstReachedCell(Vector2Int cell, Vector2Int size, out Vector2Int firstCell)
        {
            firstCell = cell;
            float earliest = float.MaxValue;

            for (int y = cell.y; y < cell.y + size.y; y++)
            {
                for (int x = cell.x; x < cell.x + size.x; x++)
                {
                    Vector2Int covered = new Vector2Int(x, y);

                    if (_reachTimes.TryGetValue(covered, out float time) && time < earliest)
                    {
                        earliest = time;
                        firstCell = covered;
                    }
                }
            }

            return earliest < float.MaxValue;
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
                float time = startTime + GetTravelTime(cell, record.Explosion, out bool byRocket);

                // Several explosions can reach the same cell; the earliest one counts.
                if (_reachTimes.TryGetValue(cell, out float existing) && time >= existing)
                    continue;

                _reachTimes[cell] = time;

                if (byRocket)
                    _reachedByRocket.Add(cell);
                else
                    _reachedByRocket.Remove(cell);
            }
        }

        /// <summary>
        /// How long after going off the explosion touches 'cell': the quickest of its parts that covers it.
        /// 'byRocket' tells whether that quickest part was a rocket rather than a blast square.
        /// </summary>
        private float GetTravelTime(Vector2Int cell, Explosion explosion, out bool byRocket)
        {
            float quickest = float.MaxValue;
            byRocket = false;

            for (int i = 0; i < explosion.RocketLines.Count; i++)
            {
                RocketLine line = explosion.RocketLines[i];

                if (!IsOnLine(cell, line))
                    continue;

                float cellsToTravel = Mathf.Max(0f, DistanceAlongLine(cell, line) - RocketNoseLead);
                float time = cellsToTravel * _rocketSecondsPerCell;

                if (time < quickest)
                {
                    quickest = time;
                    byRocket = true;
                }
            }

            for (int i = 0; i < explosion.BlastSquares.Count; i++)
            {
                BlastSquare square = explosion.BlastSquares[i];
                int ring = SquareRingDistance(cell, square.Center);

                if (ring > square.Radius)
                    continue;

                float time = ring * _blastSecondsPerRing;

                if (time < quickest)
                {
                    quickest = time;
                    byRocket = false;
                }
            }

            // Every cell of an explosion comes from one of its parts; this only guards against a new kind of part.
            return quickest < float.MaxValue ? quickest : 0f;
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