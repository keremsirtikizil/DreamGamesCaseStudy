using UnityEngine;

namespace BlastGame.Gameplay
{
    /// <summary>
    /// A 2x2 box that doesn't fall. Door phase: each damage source deals exactly 1 damage, however many of its cells it
    /// hits, and breaking the door moves it on. Chalice phase: every hit cell (or adjacent blasted cube) collects one
    /// chalice. Its goal is to collect all its chalices.
    /// </summary>
    public class ChaliceBox : Obstacle
    {
        public const int ChalicesToCollect = 10;
        private const int DoorHealth = 1;

        private static readonly Vector2Int BoxSize = new Vector2Int(2, 2);

        private int _doorHealth = DoorHealth;
        private DamageSource _doorBreakingSource;

        public ChaliceBox() : base(ChalicesToCollect)
        {
        }

        public override Vector2Int Size => BoxSize;
        public override bool CanFall => false;

        /// <summary>Whether the door has been broken, so the chalices show and can be collected.</summary>
        public bool IsDoorOpen => _doorHealth <= 0;

        /// <summary>The goal is to collect all chalices, so each one left counts.</summary>
        public override int GoalAmount => Health;

        public override void TakeHit(DamageSource source)
        {
            if (!IsDoorOpen)
            {
                // Door phase: each source deals exactly 1 damage, however many cells it hits.
                if (IsNewSource(source))
                {
                    _doorHealth--;

                    if (IsDoorOpen)
                        _doorBreakingSource = source;
                }

                return;
            }

            // The rest of the hit that broke the door doesn't collect chalices.
            if (source == _doorBreakingSource)
                return;

            // Chalice phase: every hit cell (or adjacent popped cube) collects one chalice.
            ReduceHealth(1);
        }
    }
}