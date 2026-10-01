using UnityEngine;

namespace BlastGame.Gameplay
{
    /// <summary>
    /// Describes one kind of special item that a large cube group turns into: how big the group must be, how to create
    /// the item, and the hint shown on the cubes. To add a new special item, write a new subclass and create its asset.
    /// </summary>
    public abstract class SpecialItemRecipe : ScriptableObject
    {
        [Tooltip("A blasted group of at least this many cubes creates this item.")]
        [SerializeField] private int minGroupSize = 4;

        [Header("Hint shown on cubes whose group would create this item")]
        [SerializeField] private Sprite redHint;
        [SerializeField] private Sprite greenHint;
        [SerializeField] private Sprite blueHint;
        [SerializeField] private Sprite yellowHint;

        public int MinGroupSize => minGroupSize;

        /// <summary>Creates a new item of this kind. 'random' is for random choices such as a rocket's direction.</summary>
        public abstract SpecialItem Create(System.Random random);

        /// <summary>The hint sprite for cubes of this colour.</summary>
        public Sprite GetHintSprite(CubeColor color)
        {
            switch (color)
            {
                case CubeColor.Red: return redHint;
                case CubeColor.Green: return greenHint;
                case CubeColor.Blue: return blueHint;
                case CubeColor.Yellow: return yellowHint;
                default: throw new System.ArgumentException($"No hint sprite for cube color {color}");
            }
        }
    }
}