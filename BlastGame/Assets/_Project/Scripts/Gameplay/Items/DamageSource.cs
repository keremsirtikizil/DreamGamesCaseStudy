namespace BlastGame.Gameplay
{
    public enum DamageType
    {
        Blast, // cubes popped next to the item
        Explosion // tnt exploded inside the damage range
    }

    public sealed class DamageSource //no inheritance
    {
        public DamageType Type { get; }

        public DamageSource(DamageType type)
        {
            Type = type;
        }
    }
}
