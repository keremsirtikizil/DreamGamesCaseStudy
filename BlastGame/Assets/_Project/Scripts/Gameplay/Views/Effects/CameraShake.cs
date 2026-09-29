using DG.Tweening;
using UnityEngine;

namespace BlastGame.Gameplay
{
    /// <summary>
    /// Shakes the camera it sits on, sideways and up/down, and always settles it back exactly where it started.
    /// A weaker shake never interrupts a stronger one that is still going; a stronger one takes over.
    /// </summary>
    public class CameraShake : MonoBehaviour
    {
        // How much the direction changes between jolts (DOTween shake randomness, 0-180 degrees).
        private const float Randomness = 90f;

        private Vector3 _restPosition;
        private float _currentStrength;
        private float _shakeEndTime;

        private void Awake()
        {
            _restPosition = transform.localPosition;
        }

        private void OnDestroy()
        {
            transform.DOKill();
        }

        public void Shake(ShakeSettings shake)
        {
            bool stillShaking = Time.time < _shakeEndTime;

            if (stillShaking && shake.Strength <= _currentStrength)
                return;

            // Start every shake from rest, so shakes that follow each other never make the camera drift.
            transform.DOKill();
            transform.localPosition = _restPosition;

            _currentStrength = shake.Strength;
            _shakeEndTime = Time.time + shake.Duration;

            // Only x and y: moving an orthographic camera toward the scene would change nothing.
            Vector3 strength = new Vector3(shake.Strength, shake.Strength, 0f);

            transform.DOShakePosition(shake.Duration, strength, shake.Vibrato, Randomness, false, true)
                .OnComplete(() => transform.localPosition = _restPosition);
        }
    }
}