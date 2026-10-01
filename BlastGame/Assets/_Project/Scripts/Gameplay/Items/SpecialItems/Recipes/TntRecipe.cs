using UnityEngine;

namespace BlastGame.Gameplay
{
    /// <summary>Creates a TNT (the brief: groups of 6 or more cubes; the size is set on the asset).</summary>
    [CreateAssetMenu(fileName = "TntRecipe", menuName = "BlastGame/Special Item Recipes/TNT")]
    public class TntRecipe : SpecialItemRecipe
    {
        public override SpecialItem Create(System.Random random)
        {
            return new Tnt();
        }
    }
}