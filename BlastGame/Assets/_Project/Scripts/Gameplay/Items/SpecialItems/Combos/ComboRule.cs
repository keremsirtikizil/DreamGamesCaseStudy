using System.Collections.Generic;
using UnityEngine;

namespace BlastGame.Gameplay
{
    /// <summary>
    /// One kind of combo: which groups of adjacent special items it applies to, and what it does.
    /// To add a new combo, write a new subclass and register it. No existing code changes.
    /// </summary>
    public abstract class ComboRule
    {
        public abstract bool Matches(IReadOnlyList<SpecialItem> group);

        /// <summary>The single combined explosion, centered on the tapped cell.</summary>
        public abstract Explosion CreateExplosion(Board board, Vector2Int center);

        /// <summary>How many items of type T are in the group.</summary>
        protected static int Count<T>(IReadOnlyList<SpecialItem> group) where T : SpecialItem
        {
            int count = 0;

            for (int i = 0; i < group.Count; i++)
            {
                if (group[i] is T)
                    count++;
            }

            return count;
        }
    }
}