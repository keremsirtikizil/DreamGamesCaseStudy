using UnityEngine;

namespace BlastGame.Gameplay
{
    /// <summary>What the main camera shows, so effects know where the screen ends.</summary>
    public static class ScreenBounds
    {
        /// <summary>
        /// The area the main (orthographic) camera shows, in 'space' local coordinates, grown on every side by 'worldMargin'.
        /// Anything outside it is completely out of view. 'space' must not be rotated (the board never is).
        /// </summary>
        public static Rect GetLocalRect(Transform space, float worldMargin)
        {
            Camera camera = Camera.main;
            Vector3 center = camera.transform.position;
            float halfHeight = camera.orthographicSize + worldMargin;
            float halfWidth = camera.orthographicSize * camera.aspect + worldMargin;

            Vector3 min = space.InverseTransformPoint(new Vector3(center.x - halfWidth, center.y - halfHeight, 0f));
            Vector3 max = space.InverseTransformPoint(new Vector3(center.x + halfWidth, center.y + halfHeight, 0f));
            return Rect.MinMaxRect(min.x, min.y, max.x, max.y);
        }
    }
}