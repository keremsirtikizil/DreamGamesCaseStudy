using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace BlastGame.Gameplay
{
    /// <summary>Shown when the player runs out of moves: try the level again, or close and return to the main scene.</summary>
    [RequireComponent(typeof(CanvasGroup))]
    public class FailPopupView : MonoBehaviour
    {
        private const float FadeDuration = 0.25f;
        private const float PopDuration = 0.4f;
        private const float StartScale = 0.6f;

        [SerializeField] private RectTransform panel;
        [SerializeField] private TMP_Text titleText;
        [SerializeField] private Button tryAgainButton;
        [SerializeField] private Button closeButton;

        private CanvasGroup _canvasGroup;
        private System.Action _onTryAgain;
        private System.Action _onClose;

        private void Awake()
        {
            _canvasGroup = GetComponent<CanvasGroup>();
            tryAgainButton.onClick.AddListener(OnTryAgainClicked);
            closeButton.onClick.AddListener(OnCloseClicked);
        }

        private void OnDestroy()
        {
            tryAgainButton.onClick.RemoveListener(OnTryAgainClicked);
            closeButton.onClick.RemoveListener(OnCloseClicked);
            _canvasGroup.DOKill();
            panel.DOKill();
        }

        public void Show(int levelNumber, System.Action onTryAgain, System.Action onClose)
        {
            _onTryAgain = onTryAgain;
            _onClose = onClose;
            gameObject.SetActive(true); // the first activation also runs Awake

            titleText.text = $"Level {levelNumber}";
            SetButtonsInteractable(false);
            _canvasGroup.alpha = 0f;
            panel.localScale = Vector3.one * StartScale;

            // Linked to this object: DOKill can't reach tweens nested in a sequence, so the link stops them if the scene closes.
            Sequence sequence = DOTween.Sequence().SetLink(gameObject);
            sequence.Append(_canvasGroup.DOFade(1f, FadeDuration));
            sequence.Join(panel.DOScale(1f, PopDuration).SetEase(Ease.OutBack));
            sequence.OnComplete(() => SetButtonsInteractable(true));
        }

        private void OnTryAgainClicked()
        {
            SetButtonsInteractable(false);
            _onTryAgain?.Invoke();
        }

        private void OnCloseClicked()
        {
            SetButtonsInteractable(false);
            _onClose?.Invoke();
        }

        private void SetButtonsInteractable(bool interactable)
        {
            tryAgainButton.interactable = interactable;
            closeButton.interactable = interactable;
        }
    }
}