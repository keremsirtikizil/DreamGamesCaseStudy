using System.Collections.Generic;
using UnityEngine;

namespace BlastGame.Gameplay
{
    /// <summary>The board's falls (always straight down) and the refill from the top, applied at the end of every turn.</summary>
    public static class Gravity
    {
        /// <summary>
        /// Moves every item that can fall down into the empty cells below it.
        /// Items that can't fall (Stone, ChaliceBox) stay put and block everything above them.
        /// </summary>
        public static List<ItemMove> ApplyGravity(Board board)
        {
            List<ItemMove> moves = new List<ItemMove>();

            for (int x = 0; x < board.Width; x++)
            {
                // Lowest empty cell in this column that the next falling item can drop into (-1 = none).
                int lowestEmptyY = -1;

                for (int y = 0; y < board.Height; y++)
                {
                    Vector2Int cell = new Vector2Int(x, y);
                    Item item = board.GetItem(cell);

                    if (item == null)
                    {
                        if (lowestEmptyY < 0)
                            lowestEmptyY = y;

                        continue;
                    }

                    if (!item.CanFall)
                    {
                        // Nothing above a blocker can fall past it.
                        lowestEmptyY = -1;
                        continue;
                    }

                    if (lowestEmptyY >= 0)
                    {
                        Vector2Int target = new Vector2Int(x, lowestEmptyY);
                        board.Move(item, target);
                        moves.Add(new ItemMove(item, cell, target));
                        lowestEmptyY++;
                    }
                }
            }

            return moves;
        }

        /// <summary>
        /// Fills the empty cells at the top of each column with new random cubes.
        /// Empty cells trapped under a blocker stay empty, because nothing can reach them.
        /// </summary>
        public static List<ItemMove> Refill(Board board, ItemFactory itemFactory)
        {
            List<ItemMove> spawns = new List<ItemMove>();

            for (int x = 0; x < board.Width; x++)
            {
                int emptyCount = 0;

                for (int y = board.Height - 1; y >= 0; y--)
                {
                    if (!board.IsEmpty(new Vector2Int(x, y)))
                        break;

                    emptyCount++;
                }

                for (int i = 0; i < emptyCount; i++)
                {
                    int y = board.Height - emptyCount + i;
                    Vector2Int target = new Vector2Int(x, y);

                    // Start the same number of cells above the board, so the new cubes drop in as a stack.
                    Vector2Int start = new Vector2Int(x, y + emptyCount);

                    Cube cube = itemFactory.CreateRandomCube();
                    board.Place(cube, target);
                    spawns.Add(new ItemMove(cube, start, target));
                }
            }

            return spawns;
        }
    }
}