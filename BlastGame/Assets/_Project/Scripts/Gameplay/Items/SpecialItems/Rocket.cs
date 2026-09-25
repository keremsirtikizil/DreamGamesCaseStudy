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
    }
}