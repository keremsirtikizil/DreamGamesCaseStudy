using BlastGame.Core;
using BlastGame.Levels;
using UnityEngine;

namespace BlastGame.Gameplay
{
    /// <summary>Runs the LevelScene: builds the board, then turns taps into moves and animations.</summary>
    public class LevelController : MonoBehaviour
    {
        [SerializeField] private BoardView boardView;
        [SerializeField] private BoardInput boardInput;

        private LevelData _level;
        private Board _board;
        private TapResolver _tapResolver;
        private bool _isAnimating;

        private void Start()
        {
            int levelNumber = Services.Progress.CurrentLevel;

            if (!Services.Levels.TryGetLevel(levelNumber, out _level))
            {
                Debug.LogError($"Level {levelNumber} not found, returning to the main scene.");
                SceneLoader.LoadMain();
                return;
            }

            ItemFactory itemFactory = new ItemFactory(new System.Random());
            BoardBuilder boardBuilder = new BoardBuilder(itemFactory);
            _board = boardBuilder.Build(_level);
            _tapResolver = new TapResolver(_board, itemFactory);

            boardView.Build(_board);
            boardInput.CellTapped += OnCellTapped;
        }

        private void OnDestroy()
        {
            boardInput.CellTapped -= OnCellTapped;
        }

        private void OnCellTapped(Vector2Int cell)
        {
            // Ignore taps until the previous turn has finished animating.
            if (_isAnimating)
                return;

            TurnResult result = _tapResolver.Resolve(cell);

            if (result == null)
                return;

            _isAnimating = true;
            boardView.PlayTurn(result, OnTurnAnimated);
        }

        private void OnTurnAnimated()
        {
            _isAnimating = false;
        }
    }
}