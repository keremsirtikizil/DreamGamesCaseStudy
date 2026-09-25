using BlastGame.Core;
using BlastGame.Levels;
using UnityEngine;

namespace BlastGame.Gameplay
{
    /// <summary>Starts the LevelScene: loads the current level, builds the board and shows it.</summary>
    public class LevelController : MonoBehaviour
    {
        [SerializeField] private BoardView boardView;

        private LevelData _level;
        private Board _board;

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

            boardView.Build(_board);
        }
    }
}