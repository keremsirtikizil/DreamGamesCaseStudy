using BlastGame.Levels;
using BlastGame.Progress;

namespace BlastGame.Core
{
    /// <summary>
    /// The shared services the scenes and editor tools need: the level files and the player's progress. Each one is
    /// created the first time it is used. This small static access point stands in for a dependency-injection library,
    /// which the brief rules out.
    /// </summary>
    public static class Services
    {
        private static LevelRepository _levels;
        private static PlayerProgress _progress;

        /// <summary>Every level, loaded from Resources/Levels.</summary>
        public static LevelRepository Levels => _levels ??= new LevelRepository();

        /// <summary>The player's progress: which level comes next.</summary>
        public static PlayerProgress Progress => _progress ??= new PlayerProgress(Levels.LevelCount);
    }
}