using UnityEngine;

namespace BlastGame.Progress
{
    public class PlayerProgress
    {
        public const int FirstLevel = 1;
        private const string LevelKey = "BlastGame.LastPlayedLevel";

        private readonly int _levelCount;

        public PlayerProgress(int levelCount)
        {
            _levelCount = levelCount;
        }

        public int LevelCount => _levelCount;

        /// <summary>The level the player will play next. LevelCount + 1 means all levels are finished.</summary>
        public int CurrentLevel => Mathf.Clamp(PlayerPrefs.GetInt(LevelKey, FirstLevel), FirstLevel, _levelCount + 1);

        public bool AllLevelsFinished => CurrentLevel > _levelCount;

        public void CompleteCurrentLevel() => SetCurrentLevel(CurrentLevel + 1);

        public void SetCurrentLevel(int level)
        {
            PlayerPrefs.SetInt(LevelKey, Mathf.Clamp(level, FirstLevel, _levelCount + 1));
            PlayerPrefs.Save();
        }
    }
}