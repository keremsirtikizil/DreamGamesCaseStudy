using UnityEngine;
namespace BlastGame.Gameplay
{

    public abstract class Item
    {
        public Vector2Int Position { get; private set; }
        public bool IsDestroyed { get; private set; }
        
        /// <summary>How many cells the item covers. Most items are 1x1.</summary>
        public virtual Vector2Int Size => Vector2Int.one;
        
        /// <summary>Can this item fall into an empty cell below it?</summary>
        public abstract bool CanFall { get; }
        
        /// <summary>Does tapping this item do something?</summary>
        public virtual bool CanBeTapped => false;
        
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