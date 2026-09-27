using System.Collections.Generic;
using UnityEngine;

namespace BlastGame.Gameplay
{
    /// <summary>Everything that changed on the board during one tap, for the view to animate.</summary>
    public class TurnResult
    {
        private readonly List<Item> _removed = new List<Item>();
        private readonly List<Item> _hit = new List<Item>();
        private readonly List<SpecialItem> _comboMembers = new List<SpecialItem>();
        private readonly List<RocketLaunch> _rocketLaunches = new List<RocketLaunch>();
        private readonly List<Cube> _merged = new List<Cube>();
        private readonly List<ItemMove> _falls = new List<ItemMove>();
        private readonly List<ItemMove> _spawns = new List<ItemMove>();

        public TurnResult(Vector2Int tappedCell)
        {
            TappedCell = tappedCell;
        }

        /// <summary>The cell the player tapped: explosions spread from here, and merges and combos gather here.</summary>
        public Vector2Int TappedCell { get; }

        /// <summary>Items taken off the board (blasted cubes, destroyed obstacles, exploded special items).</summary>
        public IReadOnlyList<Item> Removed => _removed;

        /// <summary>Items that were hit and are still on the board at the end of the turn (e.g. a cracked vase).</summary>
        public IReadOnlyList<Item> Hit => _hit;

        /// <summary>Special items that slid into the tapped cell and exploded together as a combo.</summary>
        public IReadOnlyList<SpecialItem> ComboMembers => _comboMembers;

        /// <summary>Every rocket that flew this turn (single rockets, chain reactions and combos), with the explosion it came from.</summary>
        public IReadOnlyList<RocketLaunch> RocketLaunches => _rocketLaunches;

        /// <summary>Cubes that slid into the tapped cell and turned into CreatedSpecial.</summary>
        public IReadOnlyList<Cube> Merged => _merged;

        /// <summary>The special item created by a merge, or null if none was created.</summary>
        public SpecialItem CreatedSpecial { get; private set; }

        public IReadOnlyList<ItemMove> Falls => _falls;
        public IReadOnlyList<ItemMove> Spawns => _spawns;

        public bool HasExplosion { get; private set; }
        public bool IsCombo => _comboMembers.Count > 0;

        public void AddRemoved(Item item)
        {
            _removed.Add(item);

            // An item destroyed later in the turn is no longer just "hit".
            _hit.Remove(item);
        }

        public void AddHit(Item item)
        {
            // The same item can be hit by several cells of one explosion; record it once.
            if (!_hit.Contains(item))
                _hit.Add(item);
        }

        /// <summary>Records an explosion that went off at 'origin' (a special item's cell, or the tapped cell for a combo).</summary>
        public void AddExplosion(Explosion explosion, Vector2Int origin)
        {
            HasExplosion = true;

            for (int i = 0; i < explosion.RocketLines.Count; i++)
                _rocketLaunches.Add(new RocketLaunch(explosion.RocketLines[i], origin));
        }

        public void SetCombo(IReadOnlyList<SpecialItem> members)
        {
            _comboMembers.AddRange(members);
        }

        public void SetMerge(IReadOnlyList<Cube> cubes, SpecialItem createdSpecial)
        {
            _merged.AddRange(cubes);
            CreatedSpecial = createdSpecial;
        }

        public void AddFalls(IReadOnlyList<ItemMove> falls)
        {
            _falls.AddRange(falls);
        }

        public void AddSpawns(IReadOnlyList<ItemMove> spawns)
        {
            _spawns.AddRange(spawns);
        }
    }
}