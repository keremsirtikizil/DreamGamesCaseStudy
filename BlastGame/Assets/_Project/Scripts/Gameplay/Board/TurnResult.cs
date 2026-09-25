using System.Collections.Generic;

namespace BlastGame.Gameplay
{
    /// <summary>Everything that changed on the board during one tap, in the order it should be animated.</summary>
    public class TurnResult
    {
        /// <summary>Items taken off the board (the blasted group and destroyed obstacles).</summary>
        public List<Item> Removed { get; } = new List<Item>();

        /// <summary>Items that were hit but are still on the board (e.g. a vase that cracked).</summary>
        public List<Item> Hit { get; } = new List<Item>();

        /// <summary>Items that fell into empty cells.</summary>
        public List<ItemMove> Falls { get; } = new List<ItemMove>();

        /// <summary>New cubes that drop in from above the board.</summary>
        public List<ItemMove> Spawns { get; } = new List<ItemMove>();
    }
}