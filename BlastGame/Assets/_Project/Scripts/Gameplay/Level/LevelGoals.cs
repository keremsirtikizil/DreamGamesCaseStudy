using System;
using System.Collections.Generic;
using UnityEngine;

namespace BlastGame.Gameplay
{
    /// <summary>The level's goals: one per obstacle type on the board. The level is won when all are complete.</summary>
    public class LevelGoals
    {
        private readonly List<Goal> _goals = new List<Goal>();

        public LevelGoals(Board board)
        {
            List<Obstacle> obstacles = FindObstacles(board);

            for (int i = 0; i < obstacles.Count; i++)
            {
                Type obstacleType = obstacles[i].GetType();

                if (IndexOf(obstacleType) < 0)
                    _goals.Add(new Goal(obstacleType));
            }

            Recount(board);
        }

        public IReadOnlyList<Goal> Goals => _goals;

        public bool AllComplete
        {
            get
            {
                for (int i = 0; i < _goals.Count; i++)
                {
                    if (!_goals[i].IsComplete)
                        return false;
                }

                return true;
            }
        }

        /// <summary>
        /// Recounts what's left of each goal from the obstacles still on the board.
        /// Returns the goals this recount completed (not complete before, complete now).
        /// </summary>
        public IReadOnlyList<Goal> Recount(Board board)
        {
            int[] remaining = new int[_goals.Count];
            List<Obstacle> obstacles = FindObstacles(board);

            for (int i = 0; i < obstacles.Count; i++)
            {
                int goalIndex = IndexOf(obstacles[i].GetType());

                if (goalIndex >= 0)
                    remaining[goalIndex] += obstacles[i].GoalAmount;
            }

            List<Goal> completed = new List<Goal>();

            for (int g = 0; g < _goals.Count; g++)
            {
                bool wasComplete = _goals[g].IsComplete;
                _goals[g].SetRemaining(remaining[g]);

                if (!wasComplete && _goals[g].IsComplete)
                    completed.Add(_goals[g]);
            }

            return completed;
        }

        private int IndexOf(Type obstacleType)
        {
            for (int i = 0; i < _goals.Count; i++)
            {
                if (_goals[i].ObstacleType == obstacleType)
                    return i;
            }

            return -1;
        }

        /// <summary>Every obstacle on the board, each once (a 2x2 obstacle is only counted at its origin cell).</summary>
        private static List<Obstacle> FindObstacles(Board board)
        {
            List<Obstacle> obstacles = new List<Obstacle>();

            for (int y = 0; y < board.Height; y++)
            {
                for (int x = 0; x < board.Width; x++)
                {
                    Vector2Int cell = new Vector2Int(x, y);

                    if (board.GetItem(cell) is Obstacle obstacle && obstacle.Position == cell)
                        obstacles.Add(obstacle);
                }
            }

            return obstacles;
        }
    }
}