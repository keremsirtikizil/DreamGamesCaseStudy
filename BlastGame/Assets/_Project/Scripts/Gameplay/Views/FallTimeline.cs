using System.Collections.Generic;
using UnityEngine;

namespace BlastGame.Gameplay
{
    /// <summary>
    /// Works out when a falling item may start to fall: a moment after the last cell below it, in its column, was emptied
    /// (by a pop, or by items sliding away into a merge or combo). Falls then follow the pops closely,
    /// column by column, instead of waiting for the whole turn's last pop.
    /// </summary>
    public class FallTimeline
    {
        private readonly Dictionary<Vector2Int, float> _emptiedTimes = new Dictionary<Vector2Int, float>();
        private readonly float _delayAfterEmptied;

        /// <param name="delayAfterEmptied">How long after the gaps below it open an item starts to fall.</param>
        public FallTimeline(float delayAfterEmptied)
        {
            _delayAfterEmptied = delayAfterEmptied;
        }

        /// <summary>Records that an item whose bottom-left cell is 'cell' and which covers 'size' cells left the board at 'time'.</summary>
        public void MarkEmptied(Vector2Int cell, Vector2Int size, float time)
        {
            for (int y = cell.y; y < cell.y + size.y; y++)
            {
                for (int x = cell.x; x < cell.x + size.x; x++)
                {
                    Vector2Int emptied = new Vector2Int(x, y);

                    // If a cell is recorded twice, the later time counts.
                    if (!_emptiedTimes.TryGetValue(emptied, out float existing) || time > existing)
                        _emptiedTimes[emptied] = time;
                }
            }
        }

        /// <summary>When an item starting at 'from' may begin to fall: shortly after every emptied cell below it in its column.</summary>
        public float GetStartTime(Vector2Int from)
        {
            float latest = 0f;

            for (int y = 0; y < from.y; y++)
            {
                if (_emptiedTimes.TryGetValue(new Vector2Int(from.x, y), out float time))
                    latest = Mathf.Max(latest, time);
            }

            return latest + _delayAfterEmptied;
        }
    }
}