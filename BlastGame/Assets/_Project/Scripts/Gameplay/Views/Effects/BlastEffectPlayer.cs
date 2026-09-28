using UnityEngine;

namespace BlastGame.Gameplay
{
    /// <summary>
    /// The flash of a blast square (a TNT, or TNT + TNT): a shockwave ring and a bright starburst, sized to the blasted area.
    /// Like the other effect players, it only knows positions and sizes, nothing about the game rules.
    /// </summary>
    public class BlastEffectPlayer : MonoBehaviour
    {
        [Tooltip("The bright starburst at the centre. Sizes are relative to the blast area's width.")]
        [SerializeField] private ExpandingSprite flash =
            new ExpandingSprite(new Color(1f, 0.96f, 0.8f, 1f), new Vector2(0.6f, 2.2f), 0.45f, 25f);

        [Tooltip("The ring that races outward over the blast area. Sizes are relative to the blast area's width.")]
        [SerializeField] private ExpandingSprite shockwave =
            new ExpandingSprite(new Color(1f, 0.92f, 0.65f, 0.85f), new Vector2(0.2f, 1.5f), 0.35f, 0f);

        /// <param name="localPosition">Centre of the blast, in board space.</param>
        /// <param name="areaWidth">Width of the blasted area in board units (5 cells for a TNT).</param>
        public void Play(Vector3 localPosition, float areaWidth)
        {
            shockwave.Play(transform, localPosition, areaWidth, BoardSortingOrders.BlastShockwave);
            flash.Play(transform, localPosition, areaWidth, BoardSortingOrders.BlastFlash);
        }
    }
}