using System;
using BlastGame.Levels;
using UnityEngine;

namespace BlastGame.Gameplay
{
    /// <summary>Builds a Board from a level file.</summary>
    public class BoardBuilder
    {
        private readonly ItemFactory _itemFactory;

        public BoardBuilder(ItemFactory itemFactory)
        {
            _itemFactory = itemFactory;
        }

        public Board Build(LevelData level)
        {
            Board board = new Board(level.GridWidth, level.GridHeight);

            // The level lists cells row by row, starting at the bottom-left.
            for (int y = 0; y < level.GridHeight; y++)
            {
                for (int x = 0; x < level.GridWidth; x++)
                {
                    Vector2Int cell = new Vector2Int(x, y);
                    string code = level.GetCellCode(x, y);
                    Item item = _itemFactory.Create(code);

                    if (item != null)
                    {
                        board.Place(item, cell);
                        continue;
                    }

                    // No item means this is one of the other three chalice box parts:
                    // the box placed at its cbBL cell must already cover this cell.
                    if (!(board.GetItem(cell) is ChaliceBox))
                        throw new InvalidOperationException(
                            $"Level {level.LevelNumber}: '{code}' at ({x}, {y}) is not part of a complete 2x2 chalice box");
                }
            }

            return board;
        }
    }
}