using UnityEngine;

namespace BlastGame.Progress
{
    /// <summary>
    /// The player's progress: the level the Level button opens next. It is saved with PlayerPrefs, so it survives
    /// restarting the game (and Unity).
    /// </summary>
    public class PlayerProgress
    {
        public const int FirstLevel = 1;
        private const string LevelKey = "BlastGame.LastPlayedLevel";

        private readonly int _levelCount;

        public PlayerProgress(int levelCount)
        {
            _levelCount = levelCount;
        }

        /// <summary>The level the player will play next. One past the last level means all levels are finished.</summary>
        public int CurrentLevel => Mathf.Clamp(PlayerPrefs.GetInt(LevelKey, FirstLevel), FirstLevel, _levelCount + 1);

        public bool AllLevelsFinished => CurrentLevel > _levelCount;

        /// <summary>Moves on to the next level (called when a level is won).</summary>
        public void CompleteCurrentLevel() => SetCurrentLevel(CurrentLevel + 1);

        /// <summary>Saves 'level' as the one to play next, kept between the first level and one past the last.</summary>
        public void SetCurrentLevel(int level)
        {
            PlayerPrefs.SetInt(LevelKey, Mathf.Clamp(level, FirstLevel, _levelCount + 1));
            PlayerPrefs.Save();
        }
    }
}