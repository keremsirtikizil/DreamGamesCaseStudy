namespace BlastGame.Gameplay
{
    public class Vase : Obstacle
    {
        private const int StartHealth = 2;

        public Vase() : base(StartHealth)
        {
        }

        public override bool CanFall => true;
        public bool IsCracked => Health < StartHealth;
        public override void TakeHit(DamageSource source)
        {
            // Blasts and explosions both damage a vase, but only once per source.
            if (IsNewSource(source))
                ReduceHealth(1);
        }
    }
}