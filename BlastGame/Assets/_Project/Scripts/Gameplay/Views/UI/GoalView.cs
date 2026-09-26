using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace BlastGame.Gameplay
{
    /// <summary>One goal in the top bar: an icon and how many are left, replaced by a check mark when done.</summary>
    public class GoalView : MonoBehaviour
    {
        private const float BumpStrength = 0.2f;
        private const float BumpDuration = 0.3f;
        private const int BumpVibrato = 6;
        private const float BumpElasticity = 0.5f;

        [SerializeField] private Image icon;
        [SerializeField] private TMP_Text countText;
        [SerializeField] private Image checkMark;

        private Goal _goal;
        private int _shownRemaining;

        public void Bind(Goal goal, Sprite iconSprite)
        {
            _goal = goal;
            icon.sprite = iconSprite;
            icon.preserveAspect = true;
            _shownRemaining = goal.Remaining;
            UpdateDisplay();
        }

        /// <summary>Shows the goal's current count, with a small bump if it changed.</summary>
        public void Refresh()
        {
            if (_goal.Remaining == _shownRemaining)
                return;

            _shownRemaining = _goal.Remaining;
            UpdateDisplay();

            transform.DOComplete();
            transform.DOPunchScale(Vector3.one * BumpStrength, BumpDuration, BumpVibrato, BumpElasticity);
        }

        private void OnDestroy()
        {
            transform.DOKill();
        }

        private void UpdateDisplay()
        {
            bool isComplete = _shownRemaining <= 0;
            countText.text = _shownRemaining.ToString();
            countText.gameObject.SetActive(!isComplete);
            checkMark.gameObject.SetActive(isComplete);
        }
    }
}