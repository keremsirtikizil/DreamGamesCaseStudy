using UnityEngine;

namespace BlastGame.Gameplay
{
    /// <summary>A rocket flying along the whole row (horizontal) or column (vertical) through 'Start'.</summary>
    public readonly struct RocketLine
    {
        public Vector2Int Start { get; }
        public RocketDirection Direction { get; }

        public RocketLine(Vector2Int start, RocketDirection direction)
        {
            Start = start;
            Direction = direction;
        }
    }
}