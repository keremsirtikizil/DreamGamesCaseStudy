using BlastGame.Core;
using BlastGame.Progress;
using UnityEditor;
using UnityEngine;

namespace BlastGame.EditorTools
{
    /// <summary>
    /// The editor menus for progress: a window to set which level the Level button opens (the brief's "set the last
    /// played level" menu item), and a reset back to the first level.
    /// </summary>
    public class LevelProgressWindow : EditorWindow
    {
        private const string WindowTitle = "Set Last Played Level";

        private static readonly Vector2 MinWindowSize = new Vector2(320f, 100f);

        private int _level;

        [MenuItem("BlastGame/Set Last Played Level...")]
        private static void Open()
        {
            LevelProgressWindow window = GetWindow<LevelProgressWindow>(true, WindowTitle);
            window._level = Services.Progress.CurrentLevel;
            window.minSize = MinWindowSize;
        }

        [MenuItem("BlastGame/Reset Progress")]
        private static void ResetProgress()
        {
            Services.Progress.SetCurrentLevel(PlayerProgress.FirstLevel);
            Debug.Log($"Progress reset to level {PlayerProgress.FirstLevel}.");
        }

        private void OnGUI()
        {
            int levelCount = Services.Levels.LevelCount;

            // One past the last level means every level is finished.
            int finishedLevel = levelCount + 1;

            EditorGUILayout.HelpBox($"{levelCount} levels found. Set {finishedLevel} to show 'Finished'.", MessageType.Info);
            _level = EditorGUILayout.IntSlider("Level", _level, PlayerProgress.FirstLevel, finishedLevel);

            if (GUILayout.Button("Apply"))
            {
                Services.Progress.SetCurrentLevel(_level);
                ShowNotification(new GUIContent($"Last played level set to {_level}"));
            }
        }
    }
}