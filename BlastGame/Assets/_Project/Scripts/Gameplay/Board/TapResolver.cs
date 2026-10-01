using System.Collections.Generic;
using UnityEngine;

namespace BlastGame.Gameplay
{
    /// <summary>Applies the game rules for one tap on the board.</summary>
    public class TapResolver
    {
        public const int MinGroupSize = 2;
        private const int MinComboSize = 2;

        private readonly Board _board;
        private readonly ItemFactory _itemFactory;
        private readonly SpecialItemRules _specialItemRules;
        private readonly ComboRules _comboRules;
        private readonly ExplosionResolver _explosionResolver;

        public TapResolver(Board board, ItemFactory itemFactory, SpecialItemRules specialItemRules, ComboRules comboRules)
        {
            _board = board;
            _itemFactory = itemFactory;
            _specialItemRules = specialItemRules;
            _comboRules = comboRules;
            _explosionResolver = new ExplosionResolver(board);
        }

        /// <summary>
        /// Resolves a tap on 'cell'. Returns null if the tap does nothing
        /// (empty cell, an obstacle, or a cube with no same-color neighbour).
        /// </summary>
        public TurnResult Resolve(Vector2Int cell)
        {
            Item tappedItem = _board.GetItem(cell);
            TurnResult result = new TurnResult(cell);

            if (tappedItem is Cube tappedCube)
            {
                if (!TryBlastGroup(tappedCube, result))
                    return null;
            }
            else if (tappedItem is SpecialItem tappedSpecial)
            {
                DetonateSpecial(tappedSpecial, result);
            }
            else
            {
                // Empty cell or an obstacle: nothing happens.
                return null;
            }

            result.AddFalls(Gravity.ApplyGravity(_board));
            result.AddSpawns(Gravity.Refill(_board, _itemFactory));

            return result;
        }

        /// <summary>Blasts the tapped cube's group. Returns false if the group is too small.</summary>
        private bool TryBlastGroup(Cube tappedCube, TurnResult result)
        {
            List<Cube> group = GroupFinder.FindCubeGroup(_board, tappedCube);

            if (group.Count < MinGroupSize)
                return false;

            HitNeighbours(group, result);

            for (int i = 0; i < group.Count; i++)
                _board.Remove(group[i]);

            // A big enough group merges into a special item at the tapped cell; smaller groups just pop.
            SpecialItemRecipe recipe = _specialItemRules.GetRecipe(group.Count);

            if (recipe == null)
            {
                for (int i = 0; i < group.Count; i++)
                    result.AddRemoved(group[i]);
            }
            else
            {
                SpecialItem special = _itemFactory.CreateSpecialItem(recipe);
                _board.Place(special, result.TappedCell);
                result.SetMerge(group, special);
            }

            return true;
        }

        /// <summary>A tapped special item explodes, together with any special items touching it (a combo).</summary>
        private void DetonateSpecial(SpecialItem tappedSpecial, TurnResult result)
        {
            List<SpecialItem> group = GroupFinder.FindSpecialGroup(_board, tappedSpecial);
            ComboRule combo = group.Count >= MinComboSize ? _comboRules.FindRule(group) : null;

            if (combo == null)
            {
                _explosionResolver.Detonate(tappedSpecial, result);
                return;
            }

            _explosionResolver.DetonateCombo(group, combo.CreateExplosion(_board, result.TappedCell), result);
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
                    result.AddRemoved(item);
                }
                else
                {
                    result.AddHit(item);
                }
            }
        }
    }
}