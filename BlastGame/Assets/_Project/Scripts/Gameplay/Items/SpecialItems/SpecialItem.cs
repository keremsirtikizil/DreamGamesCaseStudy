namespace BlastGame.Gameplay
{
    /// <summary>Base class for Rocket and TNT.</summary>
    public abstract class SpecialItem : Item
    {
        public override bool CanFall => true;
        public override bool CanBeTapped => true;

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