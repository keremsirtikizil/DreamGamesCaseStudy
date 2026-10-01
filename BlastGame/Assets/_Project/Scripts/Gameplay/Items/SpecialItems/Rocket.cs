namespace BlastGame.Gameplay
{
    public enum RocketDirection
    {
        Horizontal,
        Vertical
    }

    public class Rocket : SpecialItem
    {
        public RocketDirection Direction { get; }

        public Rocket(RocketDirection direction)
        {
            Direction = direction;
        }

        /// <summary>Two halves fly to both edges, so the rocket hits its whole row or column.</summary>
        public override Explosion CreateExplosion(Board board)
        {
            Explosion explosion = new Explosion(board);
            explosion.AddRocketLine(new RocketLine(Position, Direction));
            return explosion;
        }
    }
}