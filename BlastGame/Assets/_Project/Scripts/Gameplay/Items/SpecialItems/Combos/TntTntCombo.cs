using System.Collections.Generic;
using UnityEngine;

namespace BlastGame.Gameplay
{
    /// <summary>2 or more TNTs: a 7x7 explosion.</summary>
    public class TntTntCombo : ComboRule
    {
        /// <summary>3 cells in every direction = 7x7.</summary>
        private const int Radius = 3;

        public override bool Matches(IReadOnlyList<SpecialItem> group)
        {
            return Count<Tnt>(group) >= 2;
        }

        public override Explosion CreateExplosion(Board board, Vector2Int center)
        {
            Explosion explosion = new Explosion(board);
            explosion.AddSquare(center, Radius);
            return explosion;
        }
    }
}