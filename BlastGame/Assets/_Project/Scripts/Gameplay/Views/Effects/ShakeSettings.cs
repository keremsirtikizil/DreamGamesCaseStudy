using UnityEngine;

namespace BlastGame.Gameplay
{
    /// <summary>How one camera shake feels: how far the camera jolts, for how long, and how many jolts.</summary>
    [System.Serializable]
    public class ShakeSettings
    {
        [Tooltip("How far the camera jolts, in world units.")]
        [SerializeField] private float strength = 0.2f;

        [Tooltip("How long the shake lasts, in seconds. It calms down towards the end.")]
        [SerializeField] private float duration = 0.3f;

        [Tooltip("How many jolts the shake has. More = a faster rattle.")]
        [SerializeField] private int vibrato = 20;

        public ShakeSettings()
        {
        }

        public ShakeSettings(float strength, float duration, int vibrato)
        {
            this.strength = strength;
            this.duration = duration;
            this.vibrato = vibrato;
        }

        public float Strength => strength;
        public float Duration => duration;
        public int Vibrato => vibrato;
    }
}