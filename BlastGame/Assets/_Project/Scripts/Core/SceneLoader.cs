using UnityEngine.SceneManagement;

namespace BlastGame.Core
{
    /// <summary>Switches between the game's two scenes; the scene names live only here.</summary>
    public static class SceneLoader
    {
        public const string MainScene = "MainScene";
        public const string LevelScene = "LevelScene";

        /// <summary>Back to the main scene (after a win, or the fail popup's Close).</summary>
        public static void LoadMain() => SceneManager.LoadScene(MainScene);

        /// <summary>Opens the level scene, which plays the player's current level (also used to try a level again).</summary>
        public static void LoadLevel() => SceneManager.LoadScene(LevelScene);
    }
}