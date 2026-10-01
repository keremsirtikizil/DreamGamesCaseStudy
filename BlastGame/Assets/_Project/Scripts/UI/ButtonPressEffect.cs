using DG.Tweening;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace BlastGame.UI
{
    /// <summary>
    /// Makes a button feel pressed: it squashes (a little wider and flatter) while held down, and springs back
    /// with a small bounce when released or when the finger slides off. It does nothing while the button can't be pressed.
    /// </summary>
    [RequireComponent(typeof(Button))]
    public class ButtonPressEffect : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerExitHandler
    {
        // How springy the button is as it comes back to its size (DOTween OutBack overshoot; higher = springier).
        private const float ReleaseOvershoot = 2.5f;

        [Tooltip("The button's size while held down, compared to its normal size (x = width, y = height).")]
        [SerializeField] private Vector2 pressedScale = new Vector2(1.05f, 0.9f);

        [Tooltip("How long the squash takes when pressed, in seconds.")]
        [SerializeField] private float pressDuration = 0.08f;

        [Tooltip("How long it takes to spring back when released, in seconds.")]
        [SerializeField] private float releaseDuration = 0.25f;

        private Button _button;
        private Vector3 _restScale;
        private bool _isPressed;

        private void Awake()
        {
            _button = GetComponent<Button>();
            _restScale = transform.localScale;
        }

        private void OnDisable()
        {
            // Hidden while pressed (e.g. a popup closing): come back to normal right away.
            transform.DOKill();
            transform.localScale = _restScale;
            _isPressed = false;
        }

        private void OnDestroy()
        {
            transform.DOKill();
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            if (!_button.IsInteractable())
                return;

            _isPressed = true;
            Vector3 squashed = new Vector3(_restScale.x * pressedScale.x, _restScale.y * pressedScale.y, _restScale.z);

            transform.DOKill();
            transform.DOScale(squashed, pressDuration).SetEase(Ease.OutQuad);
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            Release();
        }

        public void OnPointerExit(PointerEventData eventData)
        {
            Release();
        }

        /// <summary>Springs back to the normal size with a small bounce, if the button was being held down.</summary>
        private void Release()
        {
            if (!_isPressed)
                return;

            _isPressed = false;

            transform.DOKill();
            transform.DOScale(_restScale, releaseDuration).SetEase(Ease.OutBack, ReleaseOvershoot);
        }
    }
}