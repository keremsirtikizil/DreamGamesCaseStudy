using System.Collections.Generic;
using BlastGame.Core;
using BlastGame.Levels;
using UnityEngine;

namespace BlastGame.Gameplay
{
    /// <summary>Runs the LevelScene: builds the level, turns taps into moves, and reacts when the level ends.</summary>
    public class LevelController : MonoBehaviour
    {
        [SerializeField] private BoardView boardView;
        [SerializeField] private BoardInput boardInput;
        [SerializeField] private TopBarView topBar;
        [SerializeField] private CelebrationView celebration;
        [SerializeField] private FailPopupView failPopup;

        [Tooltip("Every special item a large cube group can turn into. Order doesn't matter.")]
        [SerializeField] private List<SpecialItemRecipe> specialItemRecipes = new List<SpecialItemRecipe>();

        private LevelData _level;
        private Board _board;
        private TapResolver _tapResolver;
        private LevelSession _session;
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
            SpecialItemRules specialItemRules = new SpecialItemRules(specialItemRecipes);
            ComboRules comboRules = CreateComboRules();

            BoardBuilder boardBuilder = new BoardBuilder(itemFactory);
            _board = boardBuilder.Build(_level);
            _tapResolver = new TapResolver(_board, itemFactory, specialItemRules, comboRules);
            _session = new LevelSession(_level.MoveCount, _board);

            boardView.Build(_board, specialItemRules);
            topBar.Build(_session.Moves, _session.Goals);
            boardInput.CellTapped += OnCellTapped;
        }

        private void OnDestroy()
        {
            boardInput.CellTapped -= OnCellTapped;
        }

        /// <summary>Every combo in the game. To add a combo, write a ComboRule subclass and add it here.</summary>
        private static ComboRules CreateComboRules()
        {
            return new ComboRules(new ComboRule[]
            {
                new RocketRocketCombo(),
                new TntRocketCombo(),
                new TntTntCombo()
            });
        }

        private void OnCellTapped(Vector2Int cell)
        {
            // Ignore taps while a turn is animating or after the level has ended.
            if (_isAnimating || _session.IsOver)
                return;

            TurnResult result = _tapResolver.Resolve(cell);

            // Taps that do nothing don't cost a move.
            if (result == null)
                return;

            _session.SpendMove();
            topBar.RefreshMoves();

            // The board is already in its final state, so the goals and the outcome are known now. On screen, each goal
            // counts down the moment its obstacles break (its check mark drops in when it reaches zero); the level only
            // ends once the board has settled.
            _session.EndTurn();

            _isAnimating = true;
            boardView.PlayTurn(result, topBar.CountDownGoal, OnTurnAnimated);
        }

        /// <summary>
        /// The board has settled: the goals show their exact counts (normally already shown live), and the level ends
        /// if it has been won or lost.
        /// </summary>
        private void OnTurnAnimated()
        {
            _isAnimating = false;
            topBar.RefreshGoals();

            if (_session.Outcome == LevelOutcome.Won)
                OnLevelWon();
            else if (_session.Outcome == LevelOutcome.Lost)
                OnLevelLost();
        }

        private void OnLevelWon()
        {
            // Save first, so the progress is kept even if the player quits during the celebration.
            Services.Progress.CompleteCurrentLevel();
            celebration.Play(SceneLoader.LoadMain);
        }

        private void OnLevelLost()
        {
            failPopup.Show(_level.LevelNumber, SceneLoader.LoadLevel, SceneLoader.LoadMain);
        }
    }
}