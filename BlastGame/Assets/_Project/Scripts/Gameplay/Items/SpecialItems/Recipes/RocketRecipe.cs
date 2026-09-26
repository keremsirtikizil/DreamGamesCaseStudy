using UnityEngine;

namespace BlastGame.Gameplay
{
    [CreateAssetMenu(fileName = "RocketRecipe", menuName= "BlastGame/Special Item Recipes/Rocket")]
    public class RocketRecipe : SpecialItemRecipe
    {
        public override SpecialItem Create(System.Random random)
        {
            // rule here: a group of 4-5 creates a random horizontal or vertical rocket.
            RocketDirection direction = random.Next(2) == 0 ? RocketDirection.Horizontal : RocketDirection.Vertical;
            return new Rocket(direction);
        }
    }
}