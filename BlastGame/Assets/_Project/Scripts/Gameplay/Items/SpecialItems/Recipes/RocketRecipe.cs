using UnityEngine;

namespace BlastGame.Gameplay
{
    /// <summary>Creates a rocket, horizontal or vertical at random (the brief: groups of 4–5 cubes; the size is set on the asset).</summary>
    [CreateAssetMenu(fileName = "RocketRecipe", menuName = "BlastGame/Special Item Recipes/Rocket")]
    public class RocketRecipe : SpecialItemRecipe
    {
        // Horizontal or vertical, half the time each.
        private const int DirectionCount = 2;

        public override SpecialItem Create(System.Random random)
        {
            RocketDirection direction = random.Next(DirectionCount) == 0 ? RocketDirection.Horizontal : RocketDirection.Vertical;
            return new Rocket(direction);
        }
    }
}