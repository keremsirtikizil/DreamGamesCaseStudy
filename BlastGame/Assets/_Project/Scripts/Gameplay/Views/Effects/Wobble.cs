using UnityEngine;

namespace BlastGame.Gameplay
{
    /// <summary>
    /// Makes its GameObject wobble as if it stood on a spring: a kick tilts it left or right and pushes it a little in a random
    /// direction, then it swings back and forth, calming down until it rests exactly where it was when first kicked.
    /// A kick in the middle of a wobble adds to the swing already going, so it never jumps.
    /// Added in code with AddTo. The component is enabled only while it wobbles, so at rest it costs nothing.
    /// </summary>
    public class Wobble : MonoBehaviour
    {
        // Every wobble swings at its own speed, up to this much faster or slower than its settings,
        // so things kicked at the same moment never swing in step.
        private const float SpeedVariation = 0.2f;

        // A kick is at least this portion of the settings' tilt and slide, so none is too weak to see.
        private const float MinKickPortion = 0.5f;

        // How much the swing has shrunk by the end of the settings' duration: to e^-3, about 5% of its size.
        private const float CalmDownAmount = 3f;

        // Once less swing than this is left, it snaps to rest and stops: in degrees, and as a portion of its size for the slide.
        private const float SettledTilt = 0.05f;
        private const float SettledSlide = 0.001f;

        // The spring moves in steps of at most this long, so one slow frame can't make it swing wildly.
        private const float MaxStep = 1f / 120f;

        private WobbleSettings _settings;
        private float _size;

        // How fast it swings back and forth (radians per second), how fast the swing shrinks (per second),
        // how hard the spring pulls it back, and how fast a kick must be per degree (or unit) of first swing.
        private float _angularFrequency;
        private float _decayRate;
        private float _stiffness;
        private float _kickSpeedPerSwing;

        private Vector3 _restPosition;
        private float _restAngle;
        private float _tilt;
        private float _tiltVelocity;
        private Vector2 _slide;
        private Vector2 _slideVelocity;

        /// <summary>Gives 'target' a wobble. It rests until its first kick.</summary>
        /// <param name="size">What the slide is measured against (the target's width), in its parent's units.</param>
        public static Wobble AddTo(GameObject target, WobbleSettings settings, float size)
        {
            Wobble wobble = target.AddComponent<Wobble>();
            wobble.Setup(settings, size);
            return wobble;
        }

        private void Awake()
        {
            // Rests until its first kick.
            enabled = false;
        }

        private void Update()
        {
            float deltaTime = Time.deltaTime;

            while (deltaTime > 0f)
            {
                float step = Mathf.Min(deltaTime, MaxStep);
                MoveSpring(step);
                deltaTime -= step;
            }

            if (IsSettled())
            {
                // Close enough: back exactly to rest, and no more running until the next kick.
                ClearSwing();
                enabled = false;
            }

            transform.localPosition = _restPosition + (Vector3)_slide;
            transform.localRotation = Quaternion.Euler(0f, 0f, _restAngle + _tilt);
        }

        /// <summary>Tilts it a random way and pushes it in a random direction, on top of any swing still going.</summary>
        public void Kick()
        {
            if (!enabled)
            {
                // Remember where it rests, so it always settles back exactly there.
                _restPosition = transform.localPosition;
                _restAngle = transform.localEulerAngles.z;
                enabled = true;
            }

            float tilt = (Random.value < 0.5f ? -1f : 1f) * Random.Range(MinKickPortion, 1f) * _settings.Tilt;
            Vector2 slide = Random.insideUnitCircle.normalized * (Random.Range(MinKickPortion, 1f) * _settings.Slide * _size);

            _tiltVelocity += tilt * _kickSpeedPerSwing;
            _slideVelocity += slide * _kickSpeedPerSwing;
        }

        /// <summary>Stops wobbling right where it is, without going back to rest, so something else can move it on from there.</summary>
        public void Stop()
        {
            ClearSwing();
            enabled = false;
        }

        private void Setup(WobbleSettings settings, float size)
        {
            _settings = settings;
            _size = size;

            float swingsPerSecond = settings.SwingsPerSecond * Random.Range(1f - SpeedVariation, 1f + SpeedVariation);
            _angularFrequency = 2f * Mathf.PI * swingsPerSecond;
            _decayRate = CalmDownAmount / settings.Duration;

            // Friction slows the swinging down; pulling back this much harder keeps it at exactly swingsPerSecond.
            _stiffness = _angularFrequency * _angularFrequency + _decayRate * _decayRate;

            // Kicked from rest, it swings out furthest a little before a quarter swing later, having lost some speed to
            // friction by then. A kick this much faster makes that first swing reach the size the settings ask for.
            float timeToFirstSwing = Mathf.Atan2(_angularFrequency, _decayRate) / _angularFrequency;
            _kickSpeedPerSwing = Mathf.Sqrt(_stiffness) * Mathf.Exp(_decayRate * timeToFirstSwing);
        }

        /// <summary>The spring pulls it back toward rest while friction slows it down.</summary>
        private void MoveSpring(float step)
        {
            float friction = 2f * _decayRate;

            _tiltVelocity += (-_stiffness * _tilt - friction * _tiltVelocity) * step;
            _tilt += _tiltVelocity * step;

            _slideVelocity += (-_stiffness * _slide - friction * _slideVelocity) * step;
            _slide += _slideVelocity * step;
        }

        private bool IsSettled()
        {
            return GetSwingLeft(_tilt, _tiltVelocity) < SettledTilt
                && GetSwingLeft(_slide.magnitude, _slideVelocity.magnitude) < SettledSlide * _size;
        }

        /// <summary>About how far it would still swing out, from how far out it is and how fast it moves.</summary>
        private float GetSwingLeft(float offset, float velocity)
        {
            float swingFromVelocity = velocity / _angularFrequency;
            return Mathf.Sqrt(offset * offset + swingFromVelocity * swingFromVelocity);
        }

        private void ClearSwing()
        {
            _tilt = 0f;
            _tiltVelocity = 0f;
            _slide = Vector2.zero;
            _slideVelocity = Vector2.zero;
        }
    }
}