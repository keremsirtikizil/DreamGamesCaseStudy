namespace BlastGame.Gameplay
{
    /// <summary>A rocket: it splits into two halves that fly to both ends of its row or column.</summary>
    public class Rocket : SpecialItem
    {
        public Rocket(RocketDirection direction)
        {
            Direction = direction;
        }

        public RocketDirection Direction { get; }

        /// <summary>Two halves fly to both edges, so the rocket hits its whole row or column.</summary>
        public override Explosion CreateExplosion(Board board)
        {
            Explosion explosion = new Explosion(board);
            explosion.AddRocketLine(new RocketLine(Position, Direction));
            return explosion;
        }
    }
}