using System.Collections.Generic;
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

        [Tooltip("Every special item a large cube group can turn into. Order doesn't matter.")]
        [SerializeField] private List<SpecialItemRecipe> specialItemRecipes = new List<SpecialItemRecipe>();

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
            SpecialItemRules specialItemRules = new SpecialItemRules(specialItemRecipes);
            ComboRules comboRules = CreateComboRules();

            BoardBuilder boardBuilder = new BoardBuilder(itemFactory);
            _board = boardBuilder.Build(_level);
            _tapResolver = new TapResolver(_board, itemFactory, specialItemRules, comboRules);

            boardView.Build(_board, specialItemRules);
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