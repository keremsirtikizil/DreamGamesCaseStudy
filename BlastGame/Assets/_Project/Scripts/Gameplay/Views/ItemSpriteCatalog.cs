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

        [Header("Goal icons")]
        [SerializeField] private Sprite chalice;

        [Header("Rocket halves (flying apart when a rocket explodes)")]
        [SerializeField] private Sprite rocketHalfLeft;
        [SerializeField] private Sprite rocketHalfRight;
        [SerializeField] private Sprite rocketHalfUp;
        [SerializeField] private Sprite rocketHalfDown;

        // Default scales are tuned to the provided art: the chunk sprites are drawn at about 2x the item resolution,
        // while the chalice box pieces are at the box's own resolution.
        [Header("Break particles (fragments scattered when an item breaks)")]
        [SerializeField] private ParticleSet redCubeParticles = new ParticleSet(0.15f, ParticleSpawnMode.RandomBurst);
        [SerializeField] private ParticleSet greenCubeParticles = new ParticleSet(0.15f, ParticleSpawnMode.RandomBurst);
        [SerializeField] private ParticleSet blueCubeParticles = new ParticleSet(0.15f, ParticleSpawnMode.RandomBurst);
        [SerializeField] private ParticleSet yellowCubeParticles = new ParticleSet(0.15f, ParticleSpawnMode.RandomBurst);
        [SerializeField] private ParticleSet vaseParticles = new ParticleSet(0.2f, ParticleSpawnMode.RandomBurst);
        [SerializeField] private ParticleSet stoneParticles = new ParticleSet(0.28f, ParticleSpawnMode.RandomBurst);
        [SerializeField] private ParticleSet chaliceBoxParticles = new ParticleSet(0.9f, ParticleSpawnMode.EachPieceOnce);
        [SerializeField] private ParticleSet chaliceBoxDoorParticles = new ParticleSet(0.9f, ParticleSpawnMode.EachPieceOnce);
        [SerializeField] private ParticleSet tntParticles = new ParticleSet(0.3f, ParticleSpawnMode.RandomBurst);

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

        /// <summary>The fragments an item breaks into when it's removed from the board.</summary>
        public ParticleSet GetBreakParticles(Item item)
        {
            switch (item)
            {
                case Cube cube: return GetCubeParticles(cube.Color);
                case Vase _: return vaseParticles;
                case Stone _: return stoneParticles;
                case ChaliceBox _: return chaliceBoxParticles;
                case Tnt _: return tntParticles;
                default: return ParticleSet.None; // rockets: their halves already fly away
            }
        }

        /// <summary>The fragments shown when an item is damaged and visibly changes (a vase cracks, a chalice box door opens).</summary>
        public ParticleSet GetHitParticles(Item item)
        {
            switch (item)
            {
                case Vase _: return vaseParticles;
                case ChaliceBox _: return chaliceBoxDoorParticles;
                default: return ParticleSet.None;
            }
        }

        /// <summary>The icon for an obstacle goal. The chalice box goal counts chalices, so it shows a chalice.</summary>
        public Sprite GetGoalIcon(Type obstacleType)
        {
            if (obstacleType == typeof(ChaliceBox))
                return chalice;

            if (obstacleType == typeof(Vase))
                return vase;

            if (obstacleType == typeof(Stone))
                return stone;

            throw new ArgumentException($"No goal icon for {obstacleType.Name}");
        }

        /// <summary>One flying half of a rocket. 'forward' = the right half (horizontal) or the top half (vertical).</summary>
        public Sprite GetRocketHalf(RocketDirection direction, bool forward)
        {
            if (direction == RocketDirection.Horizontal)
                return forward ? rocketHalfRight : rocketHalfLeft;

            return forward ? rocketHalfUp : rocketHalfDown;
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

        private ParticleSet GetCubeParticles(CubeColor color)
        {
            switch (color)
            {
                case CubeColor.Red: return redCubeParticles;
                case CubeColor.Green: return greenCubeParticles;
                case CubeColor.Blue: return blueCubeParticles;
                case CubeColor.Yellow: return yellowCubeParticles;
                default: return ParticleSet.None;
            }
        }
    }
}