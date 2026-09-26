using System.Collections.Generic;
using UnityEngine;

namespace BlastGame.Gameplay
{
    /// <summary>
    /// Picks which special item (if any) a blasted cube group creates.
    /// Used both when a group is tapped and for the hints on the board.
    /// </summary>
    public class SpecialItemRules
    {
        private readonly List<SpecialItemRecipe> _recipes = new List<SpecialItemRecipe>();

        public SpecialItemRules(IReadOnlyList<SpecialItemRecipe> recipes)
        {
            for (int i = 0; i < recipes.Count; i++)
            {
                SpecialItemRecipe recipe = recipes[i];

                if (recipe == null)
                {
                    Debug.LogError("The special item recipe list has an empty slot.");
                    continue;
                }

                if (recipe.MinGroupSize < TapResolver.MinGroupSize)
                {
                    Debug.LogError($"{recipe.name}: Min Group Size must be at least {TapResolver.MinGroupSize}.");
                    continue;
                }

                _recipes.Add(recipe);
            }

            // Biggest first, so a group of 7 matches TNT (6) before Rocket (4).
            _recipes.Sort((a, b) => b.MinGroupSize.CompareTo(a.MinGroupSize));
        }

        /// <summary>The recipe for a group of this size, or null if the group is too small to create anything.</summary>
        public SpecialItemRecipe GetRecipe(int groupSize)
        {
            for (int i = 0; i < _recipes.Count; i++)
            {
                if (groupSize >= _recipes[i].MinGroupSize)
                    return _recipes[i];
            }

            return null;
        }
    }
}