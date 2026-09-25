using BlastGame.Levels;
using BlastGame.Progress;

namespace BlastGame.Core
{
    public static class Services
    {
        private static LevelRepository _levels;
        private static PlayerProgress _progress;

        public static LevelRepository Levels => _levels ??= new LevelRepository();
        public static PlayerProgress Progress => _progress ??= new PlayerProgress(Levels.LevelCount);
    }
}