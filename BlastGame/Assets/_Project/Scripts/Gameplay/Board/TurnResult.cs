using System.Collections.Generic;
using UnityEngine;

namespace BlastGame.Gameplay
{
    /// <summary>Everything that changed on the board during one tap, in the order it should be animated.</summary>
    public class TurnResult
    {
        /// <summary>Items taken off the board (a blasted group and destroyed obstacles).</summary>
        public List<Item> Removed { get; } = new List<Item>();

        /// <summary>Items that were hit but are still on the board (e.g. a vase that cracked).</summary>
        public List<Item> Hit { get; } = new List<Item>();

        
        /// <summary>Cubes that slide into MergeCell and turn into CreatedSpecial.</summary>
        public List<Cube> Merged { get; } = new List<Cube>();

        
        /// <summary>The special item created by the merge, or null if none was created.</summary>
        public SpecialItem CreatedSpecial { get; private set; }

        
        /// <summary>The tapped cell, where the merge happens and the special item appears.</summary>
        public Vector2Int MergeCell { get; private set; }

        /// <summary>Items that fell into empty cells.</summary>
        public List<ItemMove> Falls { get; } = new List<ItemMove>();

        /// <summary>New cubes that drop in from above the board.</summary>
        public List<ItemMove> Spawns { get; } = new List<ItemMove>();

        
        public void SetMerge(List<Cube> cubes, SpecialItem createdSpecial, Vector2Int mergeCell)
        {
            Merged.AddRange(cubes);
            CreatedSpecial = createdSpecial;
            MergeCell = mergeCell;
        }
    }
}