namespace BlastGame.Gameplay
{
    public class Stone : Obstacle
    {
        private const int StartHealth = 1;

        public Stone() : base(StartHealth)
        {
        }

        public override bool CanFall => false;

        public override void TakeHit(DamageSource source)
        {
            // Popping cubes next to a stone does nothing; only explosions break it.
            if (source.Type == DamageType.Explosion)
                ReduceHealth(1);
        }
    }
}