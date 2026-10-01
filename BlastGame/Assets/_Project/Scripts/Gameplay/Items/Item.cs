using UnityEngine;

namespace BlastGame.Gameplay
{
    /// <summary>
    /// Anything that sits on the board: a cube, an obstacle or a special item. Each kind decides for itself whether it
    /// falls and what a hit does to it (TakeHit); the board only places, moves and removes items.
    /// </summary>
    public abstract class Item
    {
        /// <summary>The item's bottom-left cell (its only cell for a 1x1 item).</summary>
        public Vector2Int Position { get; private set; }

        /// <summary>True once a hit has destroyed the item; the board then takes it off.</summary>
        public bool IsDestroyed { get; private set; }

        /// <summary>How many cells the item covers. Most items are 1x1.</summary>
        public virtual Vector2Int Size => Vector2Int.one;

        /// <summary>Whether the item falls into an empty cell below it.</summary>
        public abstract bool CanFall { get; }

        /// <summary>The item is hit by a blast next to it or by an explosion; each kind of item decides what that does.</summary>
        public abstract void TakeHit(DamageSource source);

        internal void SetPosition(Vector2Int position)
        {
            Position = position;
        }

        protected void MarkDestroyed()
        {
            IsDestroyed = true;
        }
    }
}