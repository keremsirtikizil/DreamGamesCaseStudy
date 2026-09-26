namespace BlastGame.Gameplay
{
    /// <summary>The moves the player has left in this level.</summary>
    public class MoveCounter
    {
        public MoveCounter(int moves)
        {
            Remaining = moves;
        }

        public int Remaining { get; private set; }

        public bool HasMovesLeft => Remaining > 0;

        /// <summary>Spends one move. Called after every valid tap.</summary>
        public void Spend()
        {
            if (Remaining > 0)
                Remaining--;
        }
    }
}