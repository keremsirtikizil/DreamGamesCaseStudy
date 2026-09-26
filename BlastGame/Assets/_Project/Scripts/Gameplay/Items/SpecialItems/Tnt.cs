namespace BlastGame.Gameplay
{
    public class Tnt : SpecialItem
    {
        /// <summary>2 cells in every direction = a 5x5 area.</summary>
        public const int ExplosionRadius = 2;

        public override Explosion CreateExplosion(Board board)
        {
            Explosion explosion = new Explosion(board);
            explosion.AddSquare(Position, ExplosionRadius);
            return explosion;
        }
    }
}