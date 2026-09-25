using System;
using System.Text;
using BlastGame.Core;
using BlastGame.Gameplay;
using BlastGame.Levels;
using UnityEditor;
using UnityEngine;

namespace BlastGame.EditorTools
{
    /// <summary>Editor tools for checking that levels load into correct boards.</summary>
    public static class BoardDebugMenu
    {
        [MenuItem("BlastGame/Debug/Print Current Level Board")]
        private static void PrintCurrentLevelBoard()
        {
            int levelNumber = Services.Progress.CurrentLevel;

            if (!Services.Levels.TryGetLevel(levelNumber, out LevelData level))
            {
                Debug.LogWarning($"No level {levelNumber} (all levels finished?). Set a level with BlastGame > Set Last Played Level.");
                return;
            }

            Board board = CreateBuilder().Build(level);
            Debug.Log($"Level {level.LevelNumber}: {board.Width}x{board.Height}, {level.MoveCount} moves\n{BoardToText(board)}");
        }

        [MenuItem("BlastGame/Debug/Validate All Levels")]
        private static void ValidateAllLevels()
        {
            BoardBuilder builder = CreateBuilder();
            int levelCount = Services.Levels.LevelCount;
            int failures = 0;

            for (int levelNumber = 1; levelNumber <= levelCount; levelNumber++)
            {
                if (!Services.Levels.TryGetLevel(levelNumber, out LevelData level))
                {
                    Debug.LogError($"Level {levelNumber} is missing");
                    failures++;
                    continue;
                }

                try
                {
                    builder.Build(level);
                }
                catch (Exception exception)
                {
                    Debug.LogError($"Level {levelNumber} failed to build: {exception.Message}");
                    failures++;
                }
            }

            Debug.Log($"Validated {levelCount} levels: {levelCount - failures} OK, {failures} failed");
        }

        private static BoardBuilder CreateBuilder()
        {
            return new BoardBuilder(new ItemFactory(new System.Random()));
        }

        /// <summary>One line per row, top row first, so it reads like the game screen.</summary>
        private static string BoardToText(Board board)
        {
            StringBuilder text = new StringBuilder();

            for (int y = board.Height - 1; y >= 0; y--)
            {
                for (int x = 0; x < board.Width; x++)
                {
                    Item item = board.GetItem(new Vector2Int(x, y));
                    text.Append(GetSymbol(item).PadRight(5));
                }

                text.AppendLine();
            }

            return text.ToString();
        }

        private static string GetSymbol(Item item)
        {
            switch (item)
            {
                case null: return ".";
                case Cube cube: return cube.Color.ToString().Substring(0, 1).ToLower();
                case Rocket rocket: return rocket.Direction == RocketDirection.Horizontal ? "hro" : "vro";
                case Tnt _: return "t";
                case Stone _: return "s";
                case Vase _: return "v";
                case ChaliceBox _: return "cb";
                default: return "?";
            }
        }
    }
}