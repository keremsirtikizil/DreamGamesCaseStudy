using BlastGame.Core;
using BlastGame.Progress;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace BlastGame.UI
{
    /// <summary>
    /// MainScene's Level button: shows the next level ("Level N") and opens it, or shows "Finished" (and can't be
    /// pressed) once every level is done.
    /// </summary>
    [RequireComponent(typeof(Button))]
    public class LevelButton : MonoBehaviour
    {
        [SerializeField] private TMP_Text label;

        [Tooltip("Shown once every level is finished.")]
        [SerializeField] private string finishedText = "Finished";

        private Button _button;

        private void Awake()
        {
            _button = GetComponent<Button>();
            _button.onClick.AddListener(OnClicked);
        }

        private void Start()
        {
            Refresh();
        }

        private void OnDestroy()
        {
            _button.onClick.RemoveListener(OnClicked);
        }

        /// <summary>Shows the next level, or the finished text once all levels are done.</summary>
        private void Refresh()
        {
            PlayerProgress progress = Services.Progress;

            if (progress.AllLevelsFinished)
                label.text = finishedText;
            else
                label.text = $"Level {progress.CurrentLevel}";

            _button.interactable = !progress.AllLevelsFinished;
        }

        private void OnClicked()
        {
            if (Services.Progress.AllLevelsFinished)
                return;

            SceneLoader.LoadLevel();
        }
    }
}