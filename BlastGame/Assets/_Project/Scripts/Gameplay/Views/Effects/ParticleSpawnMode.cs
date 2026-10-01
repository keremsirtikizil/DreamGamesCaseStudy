namespace BlastGame.Gameplay
{
    /// <summary>How a particle set's sprites are thrown when an item breaks.</summary>
    public enum ParticleSpawnMode
    {
        /// <summary>Random pieces from the list, a fixed number per cell (interchangeable chunks).</summary>
        RandomBurst,

        /// <summary>Every sprite exactly once, at its real size (the distinct pieces of one object).</summary>
        EachPieceOnce
    }
}