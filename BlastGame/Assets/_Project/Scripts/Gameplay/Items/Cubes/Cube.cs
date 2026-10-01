namespace BlastGame.Gameplay
{
    /// <summary>A coloured cube. Tapping a group of 2 or more touching cubes of the same colour blasts them.</summary>
    public class Cube : Item
    {
        public Cube(CubeColor color)
        {
            Color = color;
        }

        public CubeColor Color { get; }

        public override bool CanFall => true;

        public override void TakeHit(DamageSource source)
        {
            // A blast next to a cube does nothing to it; only explosions destroy cubes.
            // (Cubes inside the tapped group are removed by the board, not through TakeHit.)
            if (source.Type == DamageType.Explosion)
                MarkDestroyed();
        }
    }
}