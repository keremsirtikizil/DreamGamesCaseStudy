using System;

namespace BlastGame.Gameplay
{
    /// <summary>One level goal: clear every obstacle of one type.</summary>
    public class Goal
    {
        public Goal(Type obstacleType)
        {
            ObstacleType = obstacleType;
        }

        /// <summary>The obstacle class this goal counts (e.g. Vase). The view picks the icon from it.</summary>
        public Type ObstacleType { get; }

        public int Remaining { get; private set; }

        public bool IsComplete => Remaining == 0;

        internal void SetRemaining(int remaining)
        {
            Remaining = remaining;
        }
    }
}