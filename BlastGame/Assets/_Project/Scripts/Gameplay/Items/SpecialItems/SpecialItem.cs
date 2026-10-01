namespace BlastGame.Gameplay
{
    /// <summary>
    /// Base class for Rocket and TNT. A special item explodes when it is tapped or when another explosion reaches it,
    /// and each kind says what its explosion does (CreateExplosion).
    /// </summary>
    public abstract class SpecialItem : Item
    {
        public override bool CanFall => true;

        /// <summary>True for items that blow up with a blast (TNT); false for items that only fire rockets.</summary>
        public virtual bool IsExplosive => false;

        public override void TakeHit(DamageSource source)
        {
            // Another special item's explosion sets this one off (chain reaction).
            // Popping cubes next to it does nothing.
            if (source.Type == DamageType.Explosion)
                MarkDestroyed();
        }

        /// <summary>Every special item must say what its explosion does.</summary>
        public abstract Explosion CreateExplosion(Board board);
    }
}