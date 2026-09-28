namespace BlastGame.Gameplay
{
    /// <summary>
    /// The draw order (sorting order) of everything on the board, from bottom to top, kept in one place
    /// so the layers can be compared and changed without searching through files.
    /// Items themselves use their row number (0 = bottom row), so every layer here is drawn above all items.
    /// </summary>
    public static class BoardSortingOrders
    {
        /// <summary>Items sliding into the tapped cell (a merge or a combo).</summary>
        public const int MergingItems = 1000;

        /// <summary>A rocket's trail (dark shadow, yellow glow, bright core). Below the fragments, so debris flies over it.</summary>
        public const int RocketTrailShadow = 2400;
        public const int RocketTrailGlow = 2401;
        public const int RocketTrailCore = 2402;

        /// <summary>
        /// A blast square's (TNT's) light, bottom to top: shockwave ring, bright starburst, white-hot core.
        /// Below the fragments, so debris flies over the light.
        /// </summary>
        public const int BlastShockwave = 2420;
        public const int BlastFlash = 2430;
        public const int BlastCore = 2435;

        /// <summary>The puff (ring) at the centre of every break, just under its fragments.</summary>
        public const int BreakPuffs = 2450;

        /// <summary>Fragments scattered by broken items.</summary>
        public const int BreakFragments = 2500;

        /// <summary>Tiny stars bursting from the items a blast square damages, above the fragments.</summary>
        public const int BlastStars = 2600;

        /// <summary>Flame puffs and stars a rocket leaves behind.</summary>
        public const int RocketFlames = 2700;
        public const int RocketStars = 2750;

        /// <summary>Flying rocket halves: above the fragments and the trail, so nothing covers a rocket.</summary>
        public const int RocketHalves = 2800;

        /// <summary>Chalices popping off a chalice box.</summary>
        public const int PoppedChalices = 3000;
    }
}