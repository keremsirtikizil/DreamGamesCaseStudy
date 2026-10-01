namespace BlastGame.Gameplay
{
    /// <summary>
    /// One blast or one explosion. Every cell it hits gets the same source, so an item can tell a new hit from another
    /// cell of the same one (e.g. a vase takes at most one damage from a single blast).
    /// Sealed: a source only carries what kind of hit it is.
    /// </summary>
    public sealed class DamageSource
    {
        public DamageSource(DamageType type)
        {
            Type = type;
        }

        public DamageType Type { get; }
    }
}