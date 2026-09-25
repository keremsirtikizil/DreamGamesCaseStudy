using System;
using UnityEngine;

namespace BlastGame.Gameplay
{
    /// <summary>
    /// Every item sprite in one asset, so art can be changed in the Inspector without touching code.
    /// </summary>
    [CreateAssetMenu(fileName = "ItemSpriteCatalog", menuName = "BlastGame/Item Sprite Catalog")]
    public class ItemSpriteCatalog : ScriptableObject
    {
        [Header("Cubes")]
        [SerializeField] private Sprite redCube;
        [SerializeField] private Sprite greenCube;
        [SerializeField] private Sprite blueCube;
        [SerializeField] private Sprite yellowCube;

        [Header("Special items")]
        [SerializeField] private Sprite horizontalRocket;
        [SerializeField] private Sprite verticalRocket;
        [SerializeField] private Sprite tnt;

        [Header("Obstacles")]
        [SerializeField] private Sprite stone;
        [SerializeField] private Sprite vase;
        [SerializeField] private Sprite crackedVase;
        [SerializeField] private Sprite chaliceBoxClosed;
        [SerializeField] private Sprite chaliceBoxOpen;

        public Sprite GetSprite(Item item)
        {
            switch (item)
            {
                case Cube cube: return GetCubeSprite(cube.Color);
                case Rocket rocket: return rocket.Direction == RocketDirection.Horizontal ? horizontalRocket : verticalRocket;
                case Tnt _: return tnt;
                case Stone _: return stone;
                case Vase vaseItem: return vaseItem.IsCracked ? crackedVase : vase;
                case ChaliceBox box: return box.IsDoorOpen ? chaliceBoxOpen : chaliceBoxClosed;
                default: throw new ArgumentException($"No sprite for {item.GetType().Name}");
            }
        }

        private Sprite GetCubeSprite(CubeColor color)
        {
            switch (color)
            {
                case CubeColor.Red: return redCube;
                case CubeColor.Green: return greenCube;
                case CubeColor.Blue: return blueCube;
                case CubeColor.Yellow: return yellowCube;
                default: throw new ArgumentException($"No sprite for cube color {color}");
            }
        }
    }
}