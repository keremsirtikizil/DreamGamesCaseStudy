using UnityEngine;

namespace BlastGame.Gameplay
{
    /// <summary>The on-screen version of one board item.</summary>
    [RequireComponent(typeof(SpriteRenderer))]
    public class ItemView : MonoBehaviour
    {
        private SpriteRenderer _spriteRenderer;

        public Item Item { get; private set; }

        private void Awake()
        {
            _spriteRenderer = GetComponent<SpriteRenderer>();
        }

        /// <param name="width">How wide the item should be, in world units.</param>
        /// <param name="sortingOrder">Higher numbers are drawn on top.</param>
        public void Show(Item item, Sprite sprite, float width, int sortingOrder)
        {
            Item = item;
            _spriteRenderer.sprite = sprite;
            _spriteRenderer.sortingOrder = sortingOrder;

            // Scale the sprite so its width matches the cells it covers.
            float scale = width / sprite.bounds.size.x;
            transform.localScale = new Vector3(scale, scale, 1f);

            gameObject.name = $"{item.GetType().Name} {item.Position}";
        }
    }
}