using System.Collections.Generic;
using UnityEngine;

namespace BlastGame.Levels
{
    public class LevelRepository
    {
        private const string LevelsResourcePath = "Levels";

        private readonly Dictionary<int, LevelData> _levels = new();

        public int LevelCount => _levels.Count;

        public LevelRepository()
        {
            LoadAll();
        }

        public bool TryGetLevel(int levelNumber, out LevelData level) =>
            _levels.TryGetValue(levelNumber, out level);

        private void LoadAll()
        {
            TextAsset[] files = Resources.LoadAll<TextAsset>(LevelsResourcePath);

            for (int i = 0; i < files.Length; i++)
            {
                TextAsset file = files[i];
                LevelData level = JsonUtility.FromJson<LevelData>(file.text);

                if (level == null)
                {
                    Debug.LogError($"Skipping level file '{file.name}': could not parse JSON");
                    continue;
                }
                if(!level.Validate(out string error))
                {
                    Debug.LogError($"Skipping invalid level file '{file.name}': {error}");
                    continue;
                }
                if (!_levels.TryAdd(level.LevelNumber, level))
                    Debug.LogError($"Duplicate level_number {level.LevelNumber} in '{file.name}'");
            }
        }
    }
}
