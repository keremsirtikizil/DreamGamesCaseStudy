using System;
using System.Collections.Generic;
using UnityEngine;

namespace BlastGame.Levels
{
    /// <summary>
    /// Loads every level file from Resources/Levels once, and finds levels by number. A file that can't be read or
    /// doesn't make sense is skipped, with an error in the Console.
    /// </summary>
    public class LevelRepository
    {
        private const string LevelsResourcePath = "Levels";

        private readonly Dictionary<int, LevelData> _levels = new Dictionary<int, LevelData>();

        public LevelRepository()
        {
            LoadAll();
        }

        public int LevelCount => _levels.Count;

        /// <summary>The level with this number, if there is one.</summary>
        public bool TryGetLevel(int levelNumber, out LevelData level)
        {
            return _levels.TryGetValue(levelNumber, out level);
        }

        private void LoadAll()
        {
            TextAsset[] files = Resources.LoadAll<TextAsset>(LevelsResourcePath);

            for (int i = 0; i < files.Length; i++)
            {
                TextAsset file = files[i];

                if (!TryRead(file, out LevelData level))
                    continue;

                if (!level.Validate(out string error))
                {
                    Debug.LogError($"Skipping invalid level file '{file.name}': {error}");
                    continue;
                }

                if (!_levels.TryAdd(level.LevelNumber, level))
                    Debug.LogError($"Duplicate level_number {level.LevelNumber} in '{file.name}'");
            }
        }

        /// <summary>Reads one level file; false (with an error in the Console) if it isn't valid JSON or is empty.</summary>
        private static bool TryRead(TextAsset file, out LevelData level)
        {
            try
            {
                level = JsonUtility.FromJson<LevelData>(file.text);
            }
            catch (ArgumentException exception)
            {
                Debug.LogError($"Skipping level file '{file.name}': could not parse JSON ({exception.Message})");
                level = null;
                return false;
            }

            if (level == null)
            {
                Debug.LogError($"Skipping level file '{file.name}': it is empty");
                return false;
            }

            return true;
        }
    }
}