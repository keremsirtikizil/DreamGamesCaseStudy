using System.Collections.Generic;

namespace BlastGame.Gameplay
{
    public enum LevelOutcome
    {
        Playing,
        Won,
        Lost
    }

    /// <summary>The level being played: moves left, goals left, and whether it has been won or lost.</summary>
    public class LevelSession
    {
        private readonly Board _board;

        public LevelSession(int moveCount, Board board)
        {
            _board = board;
            Moves = new MoveCounter(moveCount);
            Goals = new LevelGoals(board);
        }

        public MoveCounter Moves { get; }
        public LevelGoals Goals { get; }
        public LevelOutcome Outcome { get; private set; } = LevelOutcome.Playing;

        public bool IsOver => Outcome != LevelOutcome.Playing;

        /// <summary>Called after every valid tap.</summary>
        public void SpendMove()
        {
            Moves.Spend();
        }

        /// <summary>
        /// Called right after a turn is resolved (the board is already in its final state): recounts the goals and
        /// decides whether the level is over. Winning is checked first, so clearing the last obstacle with the last move
        /// still wins. Returns the goals this turn completed.
        /// </summary>
        public IReadOnlyList<Goal> EndTurn()
        {
            IReadOnlyList<Goal> completedGoals = Goals.Recount(_board);

            if (Goals.AllComplete)
                Outcome = LevelOutcome.Won;
            else if (!Moves.HasMovesLeft)
                Outcome = LevelOutcome.Lost;

            return completedGoals;
        }
    }
}