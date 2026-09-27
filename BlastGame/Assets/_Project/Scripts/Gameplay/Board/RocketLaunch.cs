using UnityEngine;

namespace BlastGame.Gameplay
{
    /// <summary>
    /// A rocket that flew this turn, and the cell of the explosion that fired it.
    /// Rockets fired by the same explosion (e.g. the 3 lanes of a TNT + Rocket combo) share an origin and launch together.
    /// </summary>
    public readonly struct RocketLaunch
    {
        public RocketLine Line { get; }
        public Vector2Int Origin { get; }

        public RocketLaunch(RocketLine line, Vector2Int origin)
        {
            Line = line;
            Origin = origin;
        }
    }
}