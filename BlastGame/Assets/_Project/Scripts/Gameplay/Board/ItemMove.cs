using UnityEngine;

namespace BlastGame.Gameplay
{
    /// <summary>One item moving from one cell to another (a fall, or a new cube dropping in).</summary>
    public readonly struct ItemMove
    {
        public Item Item { get; }
        public Vector2Int From { get; }
        public Vector2Int To { get; }

        /// <summary>How many cells the item drops.</summary>
        public int Distance => From.y - To.y;

        public ItemMove(Item item, Vector2Int from, Vector2Int to)
        {
            Item = item;
            From = from;
            To = to;
        }
    }
}