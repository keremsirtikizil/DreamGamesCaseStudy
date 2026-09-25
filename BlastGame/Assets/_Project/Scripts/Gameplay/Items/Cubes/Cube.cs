namespace BlastGame.Gameplay
{
    public enum CubeColor
    {
        Red,
        Green,
        Blue,
        Yellow
    }

    public class Cube : Item
    {
        public CubeColor Color { get; }

        public Cube(CubeColor color)
        {
            Color = color;
        }

        public override bool CanFall => true;
        public override bool CanBeTapped => true;

        public override void TakeHit(DamageSource source)
        {
            // A blast next to a cube does nothing to it; only explosions destroy cubes.
            // (Cubes inside the tapped group are removed by the board, not through TakeHit.)
            if (source.Type == DamageType.Explosion)
                MarkDestroyed();
        }
    }
}