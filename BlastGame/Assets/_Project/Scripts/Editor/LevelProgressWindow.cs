using BlastGame.Core;
using UnityEditor;
using UnityEngine;

namespace BlastGame.EditorTools
{
    public class LevelProgressWindow : EditorWindow
    {
        private int _level;

        [MenuItem("BlastGame/Set Last Played Level...")]
        private static void Open()
        {
            LevelProgressWindow window = GetWindow<LevelProgressWindow>(true, "Set Last Played Level");
            window._level = Services.Progress.CurrentLevel;
            window.minSize = new Vector2(320, 100);
        }

        [MenuItem("BlastGame/Reset Progress")]
        private static void ResetProgress()
        {
            Services.Progress.SetCurrentLevel(1);
            Debug.Log("Progress reset to level 1.");
        }

        private void OnGUI()
        {
            int levelCount = Services.Levels.LevelCount;

            EditorGUILayout.HelpBox($"{levelCount} levels found. Set {levelCount + 1} to show 'Finished'.", MessageType.Info);
            _level = EditorGUILayout.IntSlider("Level", _level, 1, levelCount + 1);

            if (GUILayout.Button("Apply"))
            {
                Services.Progress.SetCurrentLevel(_level);
                ShowNotification(new GUIContent($"Last played level set to {_level}"));
            }
        }
    }
}