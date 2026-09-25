using System.Collections.Generic;
using UnityEngine;

namespace BlastGame.Gameplay
{
    /// <summary>Applies the game rules for one tap on the board.</summary>
    public class TapResolver
    {
        public const int MinGroupSize = 2;

        private readonly Board _board;
        private readonly ItemFactory _itemFactory;

        public TapResolver(Board board, ItemFactory itemFactory)
        {
            _board = board;
            _itemFactory = itemFactory;
        }

        /// <summary>
        /// Resolves a tap on 'cell'. Returns null if the tap does nothing
        /// (empty cell, an obstacle, or a cube with no same-color neighbour).
        /// </summary>
        public TurnResult Resolve(Vector2Int cell)
        {
            Cube tappedCube = _board.GetItem(cell) as Cube;

            // Special items are handled in the next step; obstacles can't be tapped.
            if (tappedCube == null)
                return null;

            List<Cube> group = GroupFinder.FindCubeGroup(_board, tappedCube);

            if (group.Count < MinGroupSize)
                return null;

            TurnResult result = new TurnResult();

            HitNeighbours(group, result);

            for (int i = 0; i < group.Count; i++)
            {
                _board.Remove(group[i]);
                result.Removed.Add(group[i]);
            }

            result.Falls.AddRange(Gravity.ApplyGravity(_board));
            result.Spawns.AddRange(Gravity.Refill(_board, _itemFactory));

            return result;
        }

        /// <summary>
        /// Every item next to the blasted group takes one hit from the same blast.
        /// Each item decides for itself what that means (TakeHit).
        /// </summary>
        private void HitNeighbours(List<Cube> group, TurnResult result)
        {
            DamageSource blast = new DamageSource(DamageType.Blast);
            HashSet<Item> groupItems = new HashSet<Item>(group);
            List<Item> hitItems = new List<Item>();

            for (int i = 0; i < group.Count; i++)
            {
                for (int d = 0; d < GridDirections.Neighbours.Length; d++)
                {
                    Item neighbour = _board.GetItem(group[i].Position + GridDirections.Neighbours[d]);

                    if (neighbour == null || groupItems.Contains(neighbour))
                        continue;

                    neighbour.TakeHit(blast);

                    if (!hitItems.Contains(neighbour))
                        hitItems.Add(neighbour);
                }
            }

            for (int i = 0; i < hitItems.Count; i++)
            {
                Item item = hitItems[i];

                if (item.IsDestroyed)
                {
                    _board.Remove(item);
                    result.Removed.Add(item);
                }
                else
                {
                    result.Hit.Add(item);
                }
            }
        }
    }
}