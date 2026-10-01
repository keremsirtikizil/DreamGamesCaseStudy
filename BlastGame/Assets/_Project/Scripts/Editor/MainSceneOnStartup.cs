using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;

namespace BlastGame.EditorTools
{
    /// <summary>
    /// Opens the game's first scene (MainScene, the first scene in Build Settings) when the project is opened with no scene
    /// loaded, e.g. a fresh clone, where Unity would otherwise show an empty Untitled scene. It runs once per editor session,
    /// at startup, and never replaces a scene that is saved or has changes.
    /// </summary>
    [InitializeOnLoad]
    public static class MainSceneOnStartup
    {
        // Remembered for the whole editor session (across script reloads), so this only happens when Unity starts.
        private const string CheckedKey = "BlastGame.MainSceneOnStartup.Checked";

        static MainSceneOnStartup()
        {
            if (SessionState.GetBool(CheckedKey, false))
                return;

            SessionState.SetBool(CheckedKey, true);

            // Wait until the editor has finished starting up and restored whatever scene was open last time.
            EditorApplication.delayCall += OpenFirstSceneIfNothingIsOpen;
        }

        private static void OpenFirstSceneIfNothingIsOpen()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
                return;

            // A scene with a path was opened from the project: leave it. An Untitled scene with changes: leave it too.
            Scene activeScene = SceneManager.GetActiveScene();

            if (!string.IsNullOrEmpty(activeScene.path) || activeScene.isDirty)
                return;

            EditorBuildSettingsScene[] buildScenes = EditorBuildSettings.scenes;

            if (buildScenes.Length == 0)
                return;

            EditorSceneManager.OpenScene(buildScenes[0].path);
        }
    }
}