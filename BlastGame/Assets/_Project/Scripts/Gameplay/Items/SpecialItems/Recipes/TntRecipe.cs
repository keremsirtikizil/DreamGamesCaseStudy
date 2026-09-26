using UnityEngine;

namespace BlastGame.Gameplay
{
    [CreateAssetMenu(fileName = "TntRecipe", menuName = "BlastGame/Special Item Recipes/TNT")]
    public class TntRecipe : SpecialItemRecipe
    {
        public override SpecialItem Create(System.Random random)
        {
            return new Tnt();
        }
    }
}