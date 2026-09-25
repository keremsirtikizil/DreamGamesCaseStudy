using BlastGame.Core;
using BlastGame.Progress;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace BlastGame.UI
{
    [RequireComponent(typeof(Button))]
    public class LevelButton : MonoBehaviour
    {
        [SerializeField] private TMP_Text label;
        [SerializeField] private string finishedText = "Finished";

        private Button _button;

        private void Awake()
        {
            _button = GetComponent<Button>();
            _button.onClick.AddListener(OnClicked);
        }

        private void OnDestroy()
        {
            _button.onClick.RemoveListener(OnClicked);
        }

        private void Start()
        {
            Refresh();
        }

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