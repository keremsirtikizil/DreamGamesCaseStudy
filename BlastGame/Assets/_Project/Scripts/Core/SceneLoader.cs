using UnityEngine.SceneManagement;

namespace BlastGame.Core
{
    public static class SceneLoader
    {
        public const string MainScene = "MainScene";
        public const string LevelScene = "LevelScene";

        public static void LoadMain() => SceneManager.LoadScene(MainScene);
        public static void LoadLevel() => SceneManager.LoadScene(LevelScene);
    }
}