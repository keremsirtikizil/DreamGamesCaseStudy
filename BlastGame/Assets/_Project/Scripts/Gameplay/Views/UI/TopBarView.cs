using System.Collections.Generic;
using DG.Tweening;
using TMPro;
using UnityEngine;

namespace BlastGame.Gameplay
{
    /// <summary>The top bar: the level's goals on the left and the moves left on the right.</summary>
    public class TopBarView : MonoBehaviour
    {
        private const float BumpStrength = 0.2f;
        private const float BumpDuration = 0.25f;
        private const int BumpVibrato = 6;
        private const float BumpElasticity = 0.5f;

        // Goals are laid out in rows of up to this many.
        private const int MaxGoalsPerRow = 2;

        [SerializeField] private TMP_Text movesText;
        [SerializeField] private RectTransform goalsContainer;
        [SerializeField] private GoalView goalViewPrefab;
        [SerializeField] private ItemSpriteCatalog spriteCatalog;

        [Tooltip("Size of each goal compared to its cell.")]
        [Range(0.3f, 1.2f)]
        [SerializeField] private float goalScale = 0.62f;

        [Tooltip("Distance between goals compared to the cell size. Below 1 pulls the goals toward the center of the box.")]
        [Range(0.5f, 1f)]
        [SerializeField] private float goalSpacing = 0.9f;

        private readonly List<GoalView> _goalViews = new List<GoalView>();
        private MoveCounter _moves;

        public void Build(MoveCounter moves, LevelGoals goals)
        {
            _moves = moves;

            for (int i = 0; i < goals.Goals.Count; i++)
            {
                Goal goal = goals.Goals[i];
                GoalView view = Instantiate(goalViewPrefab, goalsContainer);
                view.Bind(goal, spriteCatalog.GetGoalIcon(goal.ObstacleType));
                _goalViews.Add(view);
            }

            ArrangeGoals();
            movesText.text = moves.Remaining.ToString();
        }

        /// <summary>Shows the new move count with a small bump.</summary>
        public void RefreshMoves()
        {
            movesText.text = _moves.Remaining.ToString();
            movesText.transform.DOComplete();
            movesText.transform.DOPunchScale(Vector3.one * BumpStrength, BumpDuration, BumpVibrato, BumpElasticity);
        }

        /// <summary>
        /// Counts the goal for this obstacle type down by 'amount' right away (the moment its obstacles break on screen);
        /// its check mark drops in the moment it reaches zero. Obstacles that aren't a goal of this level are ignored.
        /// </summary>
        public void CountDownGoal(System.Type obstacleType, int amount)
        {
            for (int i = 0; i < _goalViews.Count; i++)
            {
                if (_goalViews[i].Counts(obstacleType))
                    _goalViews[i].CountDown(amount);
            }
        }

        /// <summary>
        /// Once the board has settled, each goal view shows its goal's exact count. The live count-down normally shows it
        /// already, so this only corrects a goal that is off (bumping only if it changed).
        /// </summary>
        public void RefreshGoals()
        {
            for (int i = 0; i < _goalViews.Count; i++)
                _goalViews[i].Refresh();
        }

        /// <summary>
        /// Places the goals inside the box: 1 goal big and centered, 2 side by side,
        /// 3 as two on top and one centered below, 4 as a 2x2 grid.
        /// </summary>
        private void ArrangeGoals()
        {
            int count = _goalViews.Count;

            if (count == 0)
                return;

            int columns = Mathf.Min(count, MaxGoalsPerRow);
            int rows = Mathf.CeilToInt(count / (float)columns);

            Vector2 boxSize = goalsContainer.rect.size;
            float cellSize = Mathf.Min(boxSize.x / columns, boxSize.y / rows);
            float goalSize = cellSize * goalScale;
            float step = cellSize * goalSpacing;

            for (int i = 0; i < count; i++)
            {
                int row = i / columns;
                int column = i % columns;

                // The last row may have fewer goals; center them in it.
                int goalsInRow = Mathf.Min(columns, count - row * columns);
                float x = (column - (goalsInRow - 1) * 0.5f) * step;
                float y = ((rows - 1) * 0.5f - row) * step;

                RectTransform goalTransform = (RectTransform)_goalViews[i].transform;
                goalTransform.anchorMin = new Vector2(0.5f, 0.5f);
                goalTransform.anchorMax = new Vector2(0.5f, 0.5f);
                goalTransform.pivot = new Vector2(0.5f, 0.5f);
                goalTransform.sizeDelta = new Vector2(goalSize, goalSize);
                goalTransform.anchoredPosition = new Vector2(x, y);
            }
        }

        private void OnDestroy()
        {
            movesText.transform.DOKill();
        }
    }
}