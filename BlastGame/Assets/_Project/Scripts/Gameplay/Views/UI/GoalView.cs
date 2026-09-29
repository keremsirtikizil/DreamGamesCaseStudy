using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace BlastGame.Gameplay
{
    /// <summary>
    /// One goal in the top bar: an icon and how many are left. When the goal is done, the count gives way to a check mark
    /// that drops onto the icon as if falling toward the screen; the moment it lands, its rim shines white and tiny
    /// bright stars pop out around it.
    /// </summary>
    public class GoalView : MonoBehaviour
    {
        private const float BumpStrength = 0.2f;
        private const float BumpDuration = 0.3f;
        private const int BumpVibrato = 6;
        private const float BumpElasticity = 0.5f;

        // The rim shine brightens during this part of its time, then fades for the rest.
        private const float ShineRisePortion = 0.2f;

        [SerializeField] private Image icon;
        [SerializeField] private TMP_Text countText;
        [SerializeField] private Image checkMark;

        [Header("Check mark drop (when the goal is done)")]
        [Tooltip("How big the check mark starts, compared to its normal size. It drops toward the screen from there, straight to its normal size.")]
        [SerializeField] private float checkStartScale = 1.5f;

        [Tooltip("How long the drop takes, in seconds.")]
        [SerializeField] private float checkDropDuration = 0.2f;

        [Header("Landing: white rim shine and tiny stars")]
        [Tooltip("A white copy of the check mark's shape behind it (a masked white image under a Canvas Group). Optional.")]
        [SerializeField] private CanvasGroup checkShine;

        [Tooltip("How far the white rim spreads around the check mark, compared to its size.")]
        [SerializeField] private float checkShineScale = 1.25f;

        [Tooltip("How long the rim shines, in seconds.")]
        [SerializeField] private float checkShineDuration = 0.25f;

        [Tooltip("Tiny bright stars that pop out around the check mark as it lands. Distance and sizes are in check mark widths.")]
        [SerializeField] private UISparkleBurst checkStars =
            new UISparkleBurst(Color.white, 6, 0.7f, new Vector2(0.12f, 0.22f), new Vector2(0.18f, 0.3f));

        private Goal _goal;
        private int _shownRemaining;

        private bool IsShownComplete => _shownRemaining <= 0;

        public void Bind(Goal goal, Sprite iconSprite)
        {
            _goal = goal;
            icon.sprite = iconSprite;
            icon.preserveAspect = true;
            _shownRemaining = goal.Remaining;

            if (checkShine != null)
                checkShine.alpha = 0f;

            UpdateDisplay();
        }

        /// <summary>Whether this view shows this goal.</summary>
        public bool Shows(Goal goal)
        {
            return _goal == goal;
        }

        /// <summary>The goal has just been finished on screen (its last obstacle broke): the check mark drops in right away.</summary>
        public void ShowCompleted()
        {
            ShowRemaining(0);
        }

        /// <summary>
        /// Shows the goal's current count once the board has settled, with a small bump if it changed.
        /// A goal that already shows its check mark is left as it is.
        /// </summary>
        public void Refresh()
        {
            ShowRemaining(_goal.Remaining);
        }

        private void OnDestroy()
        {
            transform.DOKill();
        }

        /// <summary>Shows a new count: the check mark drops in the moment the goal is first done, any other change bumps.</summary>
        private void ShowRemaining(int remaining)
        {
            if (remaining == _shownRemaining)
                return;

            bool wasComplete = IsShownComplete;
            _shownRemaining = remaining;
            UpdateDisplay();

            if (!wasComplete && IsShownComplete)
                PlayCheckMarkDrop();
            else
                Bump();
        }

        private void UpdateDisplay()
        {
            countText.text = _shownRemaining.ToString();
            countText.gameObject.SetActive(!IsShownComplete);
            checkMark.gameObject.SetActive(IsShownComplete);
        }

        private void Bump()
        {
            transform.DOComplete();
            transform.DOPunchScale(Vector3.one * BumpStrength, BumpDuration, BumpVibrato, BumpElasticity);
        }

        /// <summary>
        /// The check mark starts big and see-through, as if closer to the viewer, and drops straight onto the icon at its
        /// normal size, fading in and speeding up like a falling object. The moment it lands, its rim shines and stars pop out.
        /// </summary>
        private void PlayCheckMarkDrop()
        {
            Transform check = checkMark.transform;
            Color color = checkMark.color;

            check.DOKill();
            check.localScale = Vector3.one * checkStartScale;
            checkMark.color = new Color(color.r, color.g, color.b, 0f);

            Sequence drop = DOTween.Sequence().SetLink(checkMark.gameObject);
            drop.Append(check.DOScale(1f, checkDropDuration).SetEase(Ease.InQuad));
            drop.Join(checkMark.DOFade(1f, checkDropDuration));
            drop.AppendCallback(OnCheckMarkLanded);
        }

        /// <summary>At the moment of landing: the white rim shines while tiny stars spread out from the check mark.</summary>
        private void OnCheckMarkLanded()
        {
            PlayCheckShine();

            RectTransform checkTransform = checkMark.rectTransform;
            checkStars.Play((RectTransform)transform, checkTransform.localPosition, checkTransform.rect.width);
        }

        /// <summary>
        /// The white copy of the check mark's shape behind it flashes and grows a little, so a white rim shines
        /// around the check mark for a moment and fades.
        /// </summary>
        private void PlayCheckShine()
        {
            if (checkShine == null)
                return;

            Transform shine = checkShine.transform;
            shine.DOKill();
            checkShine.DOKill();
            shine.localScale = Vector3.one;
            checkShine.alpha = 0f;

            float riseDuration = checkShineDuration * ShineRisePortion;

            Sequence sequence = DOTween.Sequence().SetLink(checkShine.gameObject);
            sequence.Append(checkShine.DOFade(1f, riseDuration));
            sequence.Append(checkShine.DOFade(0f, checkShineDuration - riseDuration).SetEase(Ease.InQuad));
            sequence.Insert(0f, shine.DOScale(checkShineScale, checkShineDuration).SetEase(Ease.OutQuad));
        }
    }
}