using DG.Tweening;
using UnityEngine;
using UnityEngine.UI;

namespace BlastGame.Gameplay
{
    /// <summary>The win celebration: a star with bursting sparkles and "Perfect!", then "Tap To Continue".</summary>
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

        // The sparkles' distance and sizes are set in pixels.
        private const float SparkleSizeUnit = 1f;

        [SerializeField] private Button continueButton;
        [SerializeField] private RectTransform star;
        [SerializeField] private RectTransform perfectText;
        [SerializeField] private CanvasGroup tapToContinue;

        [Header("Sparkles (burst out from the star; distance and sizes in pixels)")]
        [SerializeField] private RectTransform particleContainer;

        [SerializeField] private UISparkleBurst sparkles =
            new UISparkleBurst(new Color(1f, 0.9f, 0.4f, 1f), 28, 480f, new Vector2(30f, 75f), new Vector2(0.6f, 1.1f));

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

        /// <summary>Sparkles fly outward from the star in a ring, spinning and fading out.</summary>
        private void BurstSparkles()
        {
            sparkles.Play(particleContainer, Vector2.zero, SparkleSizeUnit);
        }

        private void OnContinueClicked()
        {
            continueButton.interactable = false;
            _onContinue?.Invoke();
        }
    }
}