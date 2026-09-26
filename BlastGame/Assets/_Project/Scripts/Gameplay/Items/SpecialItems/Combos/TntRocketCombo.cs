using System.Collections.Generic;
using UnityEngine;

namespace BlastGame.Gameplay
{
    /// <summary>1 TNT with 1 or more rockets: 3 horizontal and 3 vertical rockets in a wide + shape.</summary>
    public class TntRocketCombo : ComboRule
    {
        /// <summary>Extra rocket lines on each side of the center: 1 gives 3 rows and 3 columns.</summary>
        private const int SideLines = 1;

        public override bool Matches(IReadOnlyList<SpecialItem> group)
        {
            return Count<Tnt>(group) == 1 && Count<Rocket>(group) >= 1;
        }

        public override Explosion CreateExplosion(Board board, Vector2Int center)
        {
            Explosion explosion = new Explosion(board);

            for (int offset = -SideLines; offset <= SideLines; offset++)
            {
                explosion.AddRocketLine(new RocketLine(center + new Vector2Int(0, offset), RocketDirection.Horizontal));
                explosion.AddRocketLine(new RocketLine(center + new Vector2Int(offset, 0), RocketDirection.Vertical));
            }

            return explosion;
        }
    }
}