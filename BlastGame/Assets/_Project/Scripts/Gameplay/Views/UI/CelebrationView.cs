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

        // Sparkles: how far each may drift from its even place around the circle (radians),
        // the shortest flight as a share of particleDistance, and the most they spin (degrees).
        private const float SparkleAngleJitter = 0.2f;
        private const float SparkleMinDistanceShare = 0.6f;
        private const float SparkleMaxSpin = 360f;

        [SerializeField] private Button continueButton;
        [SerializeField] private RectTransform star;
        [SerializeField] private RectTransform perfectText;
        [SerializeField] private CanvasGroup tapToContinue;

        [Header("Sparkles")]
        [SerializeField] private RectTransform particleContainer;
        [SerializeField] private Sprite particleSprite;
        [SerializeField] private Color particleColor = new Color(1f, 0.9f, 0.4f);
        [SerializeField] private int particleCount = 28;
        [SerializeField] private float particleDistance = 480f;
        [SerializeField] private Vector2 particleSizeRange = new Vector2(30f, 75f);
        [SerializeField] private Vector2 particleDurationRange = new Vector2(0.6f, 1.1f);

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
            for (int i = 0; i < particleCount; i++)
            {
                GameObject sparkle = new GameObject("Sparkle", typeof(RectTransform), typeof(Image));
                RectTransform sparkleTransform = (RectTransform)sparkle.transform;
                sparkleTransform.SetParent(particleContainer, false);

                Image image = sparkle.GetComponent<Image>();
                image.sprite = particleSprite;
                image.color = particleColor;
                image.raycastTarget = false;

                float size = Random.Range(particleSizeRange.x, particleSizeRange.y);
                sparkleTransform.sizeDelta = new Vector2(size, size);

                // Spread evenly around a circle, with a little randomness so it looks natural.
                float angle = i * Mathf.PI * 2f / particleCount + Random.Range(-SparkleAngleJitter, SparkleAngleJitter);
                Vector2 direction = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
                Vector2 target = direction * particleDistance * Random.Range(SparkleMinDistanceShare, 1f);
                float duration = Random.Range(particleDurationRange.x, particleDurationRange.y);

                // Linked to the sparkle: if the scene closes mid-flight (a quick "Tap To Continue"), its tweens stop with it.
                sparkleTransform.DOAnchorPos(target, duration).SetEase(Ease.OutCubic).SetLink(sparkle);
                sparkleTransform.DORotate(new Vector3(0f, 0f, Random.Range(-SparkleMaxSpin, SparkleMaxSpin)), duration, RotateMode.FastBeyond360)
                    .SetLink(sparkle);
                image.DOFade(0f, duration)
                    .SetEase(Ease.InQuad)
                    .SetLink(sparkle)
                    .OnComplete(() => Destroy(sparkle));
            }
        }

        private void OnContinueClicked()
        {
            continueButton.interactable = false;
            _onContinue?.Invoke();
        }
    }
}