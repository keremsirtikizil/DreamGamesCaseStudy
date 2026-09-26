using UnityEngine;

namespace BlastGame.Gameplay
{
    public class ChaliceBox : Obstacle
    {
        public const int ChalicesToCollect = 10;
        private const int DoorHealth = 1;

        private int _doorHealth = DoorHealth;
        private DamageSource _doorBreakingSource;

        public ChaliceBox() : base(ChalicesToCollect)
        {
        }

        public override Vector2Int Size => new Vector2Int(2, 2);
        public override bool CanFall => false;

        public bool IsDoorOpen => _doorHealth <= 0;
        public int ChalicesCollected => ChalicesToCollect - Health;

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