namespace BlastGame.Gameplay
{
    /// <summary>Base class for Vase, Stone and ChaliceBox. Obstacles are the level goals.</summary>
    public abstract class Obstacle : Item
    {
        public int Health { get; private set; }

        private DamageSource _lastSource;

        protected Obstacle(int health)
        {
            Health = health;
        }

        /// <summary>How much of the level goal this obstacle still represents. Most obstacles count as 1 until destroyed.</summary>
        public virtual int GoalAmount => 1;

        /// <summary>
        /// True the first time a given source hits this obstacle, false for every
        /// later hit from the same blast or explosion.
        /// </summary>
        protected bool IsNewSource(DamageSource source)
        {
            if (source == _lastSource)
                return false;

            _lastSource = source;
            return true;
        }

        protected void ReduceHealth(int amount)
        {
            Health -= amount;

            if (Health <= 0)
            {
                Health = 0;
                MarkDestroyed();
            }
        }
    }
}