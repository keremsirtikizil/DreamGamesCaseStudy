using System.Collections.Generic;
using UnityEngine;

namespace BlastGame.Gameplay
{
    /// <summary>Applies explosions to the board: single special items, combos, and the chain reactions they cause.</summary>
    public class ExplosionResolver
    {
        private readonly Board _board;

        public ExplosionResolver(Board board)
        {
            _board = board;
        }

        /// <summary>Explodes one special item, plus every special item its explosion reaches.</summary>
        public void Detonate(SpecialItem special, TurnResult result)
        {
            Queue<SpecialItem> toExplode = new Queue<SpecialItem>();

            _board.Remove(special);
            result.AddRemoved(special);
            toExplode.Enqueue(special);

            ExplodeQueued(toExplode, result);
        }

        /// <summary>
        /// Adjacent special items tapped together: they are removed and replaced by one combined explosion,
        /// centered on the tapped cell. Their own explosions are ignored; special items the combo reaches still go off.
        /// </summary>
        public void DetonateCombo(IReadOnlyList<SpecialItem> group, Explosion comboExplosion, TurnResult result)
        {
            for (int i = 0; i < group.Count; i++)
                _board.Remove(group[i]);

            result.SetCombo(group);

            Queue<SpecialItem> toExplode = new Queue<SpecialItem>();
            Apply(comboExplosion, result.TappedCell, toExplode, result);
            ExplodeQueued(toExplode, result);
        }

        /// <summary>Explodes queued special items one by one; special items they destroy join the queue.</summary>
        private void ExplodeQueued(Queue<SpecialItem> toExplode, TurnResult result)
        {
            while (toExplode.Count > 0)
            {
                SpecialItem exploding = toExplode.Dequeue();
                Apply(exploding.CreateExplosion(_board), exploding.Position, toExplode, result);
            }
        }

        /// <summary>Hits every cell of an explosion that went off at 'origin'. Destroyed special items are queued to explode next.</summary>
        private void Apply(Explosion explosion, Vector2Int origin, Queue<SpecialItem> toExplode, TurnResult result)
        {
            result.AddExplosion(explosion, origin);

            // One damage source per explosion: a vase hit by two different explosions takes two damages.
            DamageSource source = new DamageSource(DamageType.Explosion);

            for (int i = 0; i < explosion.Cells.Count; i++)
            {
                Item item = _board.GetItem(explosion.Cells[i]);

                if (item == null)
                    continue;

                item.TakeHit(source);

                if (!item.IsDestroyed)
                {
                    result.AddHit(item);
                    continue;
                }

                _board.Remove(item);
                result.AddRemoved(item);

                if (item is SpecialItem caughtSpecial)
                    toExplode.Enqueue(caughtSpecial);
            }
        }
    }
}