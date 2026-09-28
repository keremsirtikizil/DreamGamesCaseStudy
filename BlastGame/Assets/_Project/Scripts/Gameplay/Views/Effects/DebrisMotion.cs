using DG.Tweening;
using UnityEngine;

namespace BlastGame.Gameplay
{
    /// <summary>
    /// Throws a piece of debris (a break fragment, a popped chalice): it flies off with a starting speed, gravity pulls it
    /// down while it spins, and it is deleted only once it has fallen below the bottom of the screen. It never fades out.
    /// </summary>
    public static class DebrisMotion
    {
        /// <summary>
        /// How fast debris speeds up as it falls, in units per second squared.
        /// One value for every piece, so all debris falls alike.
        /// </summary>
        public const float Gravity = 20f;

        /// <summary>
        /// Throws 'piece' from where it is now with 'velocity' (its parent's units per second; positive y = up),
        /// spinning at 'spinSpeed' degrees per second. The screen's edge comes from the orthographic camera tagged MainCamera.
        /// </summary>
        public static void Throw(SpriteRenderer piece, Vector2 velocity, float spinSpeed)
        {
            Transform pieceTransform = piece.transform;
            GameObject pieceObject = piece.gameObject;
            Vector3 start = pieceTransform.localPosition;
            float startAngle = pieceTransform.localEulerAngles.z;

            // Out of view once even its farthest corner is below the screen (the half-diagonal covers any rotation).
            float bottomY = GetScreenBottomY(pieceTransform.parent, piece.bounds.extents.magnitude);
            float duration = GetTimeToFallTo(start.y, velocity.y, bottomY);

            DOVirtual.Float(0f, duration, duration, time =>
                {
                    float x = start.x + velocity.x * time;
                    float y = start.y + velocity.y * time - 0.5f * Gravity * time * time;
                    pieceTransform.localPosition = new Vector3(x, y, start.z);
                    pieceTransform.localRotation = Quaternion.Euler(0f, 0f, startAngle + spinSpeed * time);
                })
                .SetEase(Ease.Linear)
                .SetLink(pieceObject)
                .OnComplete(() => Object.Destroy(pieceObject));
        }

        /// <summary>The height, in 'space' local coordinates, that lies 'worldMargin' below the bottom edge of the screen.</summary>
        private static float GetScreenBottomY(Transform space, float worldMargin)
        {
            Camera camera = Camera.main;
            float bottomWorldY = camera.transform.position.y - camera.orthographicSize - worldMargin;
            return space.InverseTransformPoint(new Vector3(0f, bottomWorldY, 0f)).y;
        }

        /// <summary>How long something starting at 'startY' and moving up at 'upwardSpeed' takes to fall to 'bottomY'.</summary>
        private static float GetTimeToFallTo(float startY, float upwardSpeed, float bottomY)
        {
            // The positive solution of: startY + upwardSpeed * t - Gravity * t * t / 2 = bottomY.
            float drop = Mathf.Max(0f, startY - bottomY);
            return (upwardSpeed + Mathf.Sqrt(upwardSpeed * upwardSpeed + 2f * Gravity * drop)) / Gravity;
        }
    }
}