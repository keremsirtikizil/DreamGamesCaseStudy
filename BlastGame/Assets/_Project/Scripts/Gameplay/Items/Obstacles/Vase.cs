namespace BlastGame.Gameplay
{
    /// <summary>
    /// A vase: blasts next to it and explosions both damage it, at most once each; the first hit cracks it, the second
    /// breaks it. It falls.
    /// </summary>
    public class Vase : Obstacle
    {
        private const int StartHealth = 2;

        public Vase() : base(StartHealth)
        {
        }

        public override bool CanFall => true;

        /// <summary>Whether it has taken its first hit, so it shows cracked.</summary>
        public bool IsCracked => Health < StartHealth;

        public override void TakeHit(DamageSource source)
        {
            // Blasts and explosions both damage a vase, but only once per source.
            if (IsNewSource(source))
                ReduceHealth(1);
        }
    }
}