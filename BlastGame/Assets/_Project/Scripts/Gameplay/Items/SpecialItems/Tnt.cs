namespace BlastGame.Gameplay
{
    public class Tnt : SpecialItem
    {
        /// <summary>2 cells in every direction = a 5x5 area.</summary>
        public const int ExplosionRadius = 2;

        /// <summary>A TNT blows up with a blast.</summary>
        public override bool IsExplosive => true;

        public override Explosion CreateExplosion(Board board)
        {
            Explosion explosion = new Explosion(board);
            explosion.AddSquare(Position, ExplosionRadius);
            return explosion;
        }
    }
}