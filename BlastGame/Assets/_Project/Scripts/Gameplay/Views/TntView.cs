using DG.Tweening;
using UnityEngine;

namespace BlastGame.Gameplay
{
    /// <summary>
    /// A TNT on the board. When a merge creates it, it twirls in: it spins around while it pops in, slowing down until it
    /// stands upright, then rocks a little past upright and settles, along with the shine and stars of every new
    /// special item.
    /// </summary>
    public class TntView : SpecialItemView
    {
        private const float FullTurnDegrees = 360f;

        // How far the settling rock springs back past upright each time (DOTween punch elasticity, 0 to 1).
        private const float WobbleElasticity = 0.5f;

        [Header("Twirl (when created)")]
        [Tooltip("How many full turns it spins (clockwise) while it pops in. Whole turns, so it ends upright.")]
        [Min(1)]
        [SerializeField] private int twirlTurns = 1;

        [Tooltip("How long the twirl takes, in seconds. It starts fast and slows down until it stands upright.")]
        [SerializeField] private float twirlDuration = 0.45f;

        [Tooltip("How far it rocks on past upright as it settles, in degrees.")]
        [SerializeField] private float settleWobbleAngle = 8f;

        [Tooltip("How long the settling rock lasts, in seconds.")]
        [SerializeField] private float settleWobbleDuration = 0.3f;

        [Tooltip("How many times it rocks back and forth while settling.")]
        [SerializeField] private int settleWobbleVibrato = 4;

        public override bool CanShow(Item item)
        {
            return item is Tnt;
        }

        /// <summary>A new TNT also twirls in.</summary>
        protected override void PlayCreationEffects()
        {
            base.PlayCreationEffects();
            Twirl();
        }

        /// <summary>
        /// Spins clockwise by whole turns, fast at first and slowing down until it stands upright, then rocks on a little
        /// past upright (the way it was spinning) and back as it settles. Only its rotation moves, so it can be falling
        /// at the same time.
        /// </summary>
        private void Twirl()
        {
            Vector3 spin = new Vector3(0f, 0f, -FullTurnDegrees * twirlTurns);
            Vector3 overshoot = new Vector3(0f, 0f, -settleWobbleAngle);

            // Targeted at the transform, so OnDestroy's DOKill stops it if the TNT is deleted first.
            Sequence twirl = DOTween.Sequence().SetTarget(transform);
            twirl.Append(transform.DOLocalRotate(spin, twirlDuration, RotateMode.FastBeyond360).SetEase(Ease.OutCubic));
            twirl.Append(transform.DOPunchRotation(overshoot, settleWobbleDuration, settleWobbleVibrato, WobbleElasticity));
        }
    }
}