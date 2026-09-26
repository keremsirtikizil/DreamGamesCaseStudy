using System.Collections.Generic;
using UnityEngine;

namespace BlastGame.Gameplay
{
    /// <summary>A group of only rockets: one horizontal and one vertical rocket in a + shape.</summary>
    public class RocketRocketCombo : ComboRule
    {
        public override bool Matches(IReadOnlyList<SpecialItem> group)
        {
            return Count<Rocket>(group) == group.Count;
        }

        public override Explosion CreateExplosion(Board board, Vector2Int center)
        {
            Explosion explosion = new Explosion(board);
            explosion.AddRocketLine(new RocketLine(center, RocketDirection.Horizontal));
            explosion.AddRocketLine(new RocketLine(center, RocketDirection.Vertical));
            return explosion;
        }
    }
}