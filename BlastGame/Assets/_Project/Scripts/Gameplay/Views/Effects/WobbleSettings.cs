using UnityEngine;

namespace BlastGame.Gameplay
{
    /// <summary>How one wobble feels: how far a hit tilts and pushes it, how fast it swings back and forth, and how soon it calms down.</summary>
    [System.Serializable]
    public class WobbleSettings
    {
        [Tooltip("How far a hit tilts it on the first swing, in degrees. Each hit picks between half and all of this, left or right.")]
        [SerializeField] private float tilt = 6f;

        [Tooltip("How far a hit pushes it on the first swing, as a portion of its width. Each hit picks between half and all of this, in a random direction.")]
        [SerializeField] private float slide = 0.04f;

        [Tooltip("Swings per second. Higher = a faster rattle. Each wobble picks a little faster or slower, so no two swing in step.")]
        [Min(0.05f)]
        [SerializeField] private float swingsPerSecond = 6f;

        [Tooltip("About how long it keeps wobbling after a hit, in seconds.")]
        [Min(0.05f)]
        [SerializeField] private float duration = 0.3f;

        public WobbleSettings()
        {
        }

        public WobbleSettings(float tilt, float slide, float swingsPerSecond, float duration)
        {
            this.tilt = tilt;
            this.slide = slide;
            this.swingsPerSecond = swingsPerSecond;
            this.duration = duration;
        }

        public float Tilt => tilt;
        public float Slide => slide;
        public float SwingsPerSecond => swingsPerSecond;
        public float Duration => duration;
    }
}