using UnityEngine;

namespace PupsGame
{
    [RequireComponent(typeof(SpriteRenderer))]
    [DefaultExecutionOrder(100)]
    public sealed class TopDownDepthSort : MonoBehaviour
    {
        private SpriteRenderer spriteRenderer;

        private void Awake()
        {
            spriteRenderer = GetComponent<SpriteRenderer>();
        }

        private void LateUpdate()
        {
            // The transform sits at the character's feet or at the prop's footprint.
            spriteRenderer.sortingOrder = 1000 - Mathf.RoundToInt(transform.position.y * 256f);
        }
    }
}
