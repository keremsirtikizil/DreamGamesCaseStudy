using UnityEngine;

namespace BlastGame.Gameplay
{
    /// <summary>One explosion that went off during a turn, and the cell it went off at.</summary>
    public readonly struct ExplosionRecord
    {
        /// <summary>The cells it hit and the rockets it fired.</summary>
        public Explosion Explosion { get; }

        /// <summary>The exploding special item's cell, or the tapped cell for a combo.</summary>
        public Vector2Int Origin { get; }

        public ExplosionRecord(Explosion explosion, Vector2Int origin)
        {
            Explosion = explosion;
            Origin = origin;
        }
    }
}