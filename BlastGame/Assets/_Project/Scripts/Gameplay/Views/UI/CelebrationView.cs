using DG.Tweening;
using UnityEngine;
using UnityEngine.UI;

namespace BlastGame.Gameplay
{
    /// <summary>
    /// The win celebration: a star pops in with a burst of small stars, "Perfect!" appears, then "Tap To Continue".
    /// Until the tap, small stars keep twinkling all around the big star.
    /// </summary>
    [RequireComponent(typeof(CanvasGroup))]
    public class CelebrationView : MonoBehaviour
    {
        private const float FadeInDuration = 0.25f;
        private const float StarPopDuration = 0.5f;
        private const float TextPopDuration = 0.35f;
        private const float TapTextFadeDuration = 0.3f;
        private const float TapTextPulseDuration = 0.7f;
        private const float TapTextMinAlpha = 0.35f;
        private const float StarPulseScale = 1.06f;
        private const float StarPulseDuration = 0.8f;

        // The star spins one full turn clockwise as it pops in.
        private const float StarSpinDegrees = -360f;

        // The small stars' distances and sizes are set in pixels.
        private const float SparkleSizeUnit = 1f;

        // How often a new handful of twinkles pops up around the big star, in seconds.
        private const float TwinkleInterval = 0.08f;

        [SerializeField] private Button continueButton;
        [SerializeField] private RectTransform star;
        [SerializeField] private RectTransform perfectText;
        [SerializeField] private CanvasGroup tapToContinue;

        [Header("Small stars around the big star (distances and sizes in pixels)")]
        [SerializeField] private RectTransform particleContainer;

        [Tooltip("Stars bursting out when the big star lands.")]
        [SerializeField] private UISparkleBurst sparkles = new UISparkleBurst(
            new Color(1f, 0.92f, 0.55f, 1f), 24, 380f, new Vector2(60f, 160f), new Vector2(20f, 55f), new Vector2(0.7f, 1.2f), 0.15f);

        [Tooltip("Stars that keep popping up around the big star until the tap: every moment a few appear, drift out a little and fade.")]
        [SerializeField] private UISparkleBurst twinkles = new UISparkleBurst(
            new Color(1f, 0.92f, 0.55f, 1f), 3, 50f, new Vector2(150f, 340f), new Vector2(14f, 44f), new Vector2(0.5f, 0.9f), 0.35f);

        private CanvasGroup _canvasGroup;
        private System.Action _onContinue;

        private void Awake()
        {
            _canvasGroup = GetComponent<CanvasGroup>();
            continueButton.onClick.AddListener(OnContinueClicked);
        }

        private void OnDestroy()
        {
            continueButton.onClick.RemoveListener(OnContinueClicked);
            _canvasGroup.DOKill();
            star.DOKill();
            perfectText.DOKill();
            tapToContinue.DOKill();
        }

        /// <summary>Shows the celebration; 'onContinue' runs when the player taps after it has finished.</summary>
        public void Play(System.Action onContinue)
        {
            _onContinue = onContinue;
            gameObject.SetActive(true); // the first activation also runs Awake

            continueButton.interactable = false;
            _canvasGroup.alpha = 0f;
            star.localScale = Vector3.zero;
            perfectText.localScale = Vector3.zero;
            tapToContinue.alpha = 0f;

            // Linked to this object: DOKill can't reach tweens nested in a sequence, so the link stops them if the scene closes.
            Sequence sequence = DOTween.Sequence().SetLink(gameObject);
            sequence.Append(_canvasGroup.DOFade(1f, FadeInDuration));
            sequence.Append(star.DOScale(1f, StarPopDuration).SetEase(Ease.OutBack));
            sequence.Join(star.DORotate(new Vector3(0f, 0f, StarSpinDegrees), StarPopDuration, RotateMode.FastBeyond360).SetEase(Ease.OutCubic));
            sequence.AppendCallback(BurstSparkles);
            sequence.AppendCallback(StartTwinkling);
            sequence.Append(perfectText.DOScale(1f, TextPopDuration).SetEase(Ease.OutBack));
            sequence.Append(tapToContinue.DOFade(1f, TapTextFadeDuration));
            sequence.OnComplete(StartIdleAnimation);
        }

        /// <summary>After the intro: the star breathes, "Tap To Continue" pulses, and tapping is allowed.</summary>
        private void StartIdleAnimation()
        {
            continueButton.interactable = true;
            star.DOScale(StarPulseScale, StarPulseDuration).SetEase(Ease.InOutSine).SetLoops(-1, LoopType.Yoyo);
            tapToContinue.DOFade(TapTextMinAlpha, TapTextPulseDuration).SetLoops(-1, LoopType.Yoyo);
        }

        /// <summary>Small stars burst out from the big star, spinning and fading out.</summary>
        private void BurstSparkles()
        {
            sparkles.Play(particleContainer, GetStarCenter(), SparkleSizeUnit);
        }

        /// <summary>From now until the scene closes, a few small stars pop up around the big star every moment and fade.</summary>
        private void StartTwinkling()
        {
            // Linked to this object, so the endless loop stops when the scene closes.
            DOTween.Sequence()
                .AppendCallback(PlayTwinkles)
                .AppendInterval(TwinkleInterval)
                .SetLoops(-1)
                .SetLink(gameObject);
        }

        private void PlayTwinkles()
        {
            twinkles.Play(particleContainer, GetStarCenter(), SparkleSizeUnit);
        }

        /// <summary>The big star's centre in the sparkle container's space (the two don't share a centre).</summary>
        private Vector2 GetStarCenter()
        {
            return particleContainer.InverseTransformPoint(star.position);
        }

        private void OnContinueClicked()
        {
            continueButton.interactable = false;
            _onContinue?.Invoke();
        }
    }
}