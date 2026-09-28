using System.Collections.Generic;
using UnityEngine;

namespace BlastGame.Gameplay
{
    /// <summary>
    /// Works out when a falling item may start to fall: a moment after the last cell below it, in its column, was emptied
    /// (by a pop, or by items sliding away into a merge or combo), and never before a falling item below it may start.
    /// Falls then follow the pops closely, column by column, and falling items never overlap.
    /// </summary>
    public class FallTimeline
    {
        private readonly Dictionary<Vector2Int, float> _emptiedTimes = new Dictionary<Vector2Int, float>();
        private readonly Dictionary<Vector2Int, float> _holdTimes = new Dictionary<Vector2Int, float>();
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
                    SetLatest(_emptiedTimes, new Vector2Int(x, y), time);
            }
        }

        /// <summary>
        /// Nothing at or above 'cell' in its column may start falling before 'time', because the item at 'cell' has to
        /// finish something first (crack from a hit, or appear as a new special item). This keeps falling items in order.
        /// </summary>
        public void HoldFrom(Vector2Int cell, float time)
        {
            SetLatest(_holdTimes, cell, time);
        }

        /// <summary>
        /// When an item starting at 'from' may begin to fall: shortly after every emptied cell below it in its column,
        /// and not before any hold at or below it.
        /// </summary>
        public float GetStartTime(Vector2Int from)
        {
            float gapsOpen = 0f;

            for (int y = 0; y < from.y; y++)
            {
                if (_emptiedTimes.TryGetValue(new Vector2Int(from.x, y), out float emptied))
                    gapsOpen = Mathf.Max(gapsOpen, emptied);
            }

            float held = 0f;

            for (int y = 0; y <= from.y; y++)
            {
                if (_holdTimes.TryGetValue(new Vector2Int(from.x, y), out float hold))
                    held = Mathf.Max(held, hold);
            }

            return Mathf.Max(gapsOpen + _delayAfterEmptied, held);
        }

        /// <summary>Stores 'time' for 'cell' unless a later time is already stored.</summary>
        private static void SetLatest(Dictionary<Vector2Int, float> times, Vector2Int cell, float time)
        {
            if (!times.TryGetValue(cell, out float existing) || time > existing)
                times[cell] = time;
        }
    }
}