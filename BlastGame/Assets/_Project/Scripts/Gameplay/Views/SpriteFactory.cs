using UnityEngine;

namespace BlastGame.Gameplay
{
    /// <summary>
    /// Creates the plain sprite objects that views and effects are made of (fragments, puffs, flashes, rocket parts,
    /// shelf chalices), so that setup lives in one place. Callers add what makes theirs different (colour, mask, rotation).
    /// </summary>
    public static class SpriteFactory
    {
        private const float FullTurnDegrees = 360f;

        /// <summary>A new GameObject under 'parent' showing 'sprite' at 'localPosition', scaled evenly by 'scale'.</summary>
        public static SpriteRenderer Create(Sprite sprite, Transform parent, Vector3 localPosition, float scale, int sortingOrder)
        {
            GameObject spriteObject = new GameObject(sprite.name);
            Transform spriteTransform = spriteObject.transform;
            spriteTransform.SetParent(parent, false);
            spriteTransform.localPosition = localPosition;
            spriteTransform.localScale = new Vector3(scale, scale, 1f);

            SpriteRenderer spriteRenderer = spriteObject.AddComponent<SpriteRenderer>();
            spriteRenderer.sprite = sprite;
            spriteRenderer.sortingOrder = sortingOrder;
            return spriteRenderer;
        }

        /// <summary>A random turn around the screen axis, so effects played side by side don't look identical.</summary>
        public static Quaternion RandomRotation()
        {
            return Quaternion.Euler(0f, 0f, Random.Range(0f, FullTurnDegrees));
        }
    }
}