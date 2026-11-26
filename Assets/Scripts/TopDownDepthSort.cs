using UnityEngine;
using UnityEngine.Rendering;

namespace PupsGame
{
    [RequireComponent(typeof(SpriteRenderer))]
    [DefaultExecutionOrder(100)]
    public sealed class TopDownDepthSort : MonoBehaviour
    {
        private SpriteRenderer spriteRenderer;
        private SortingGroup sortingGroup;
        internal int? OrderOverride { get; set; }

        private void Awake()
        {
            spriteRenderer = GetComponent<SpriteRenderer>();
            sortingGroup = GetComponent<SortingGroup>();
        }

        private void LateUpdate()
        {
            // The transform sits at the character's feet or at the prop's footprint.
            int order = OrderOverride ?? 1000 - Mathf.RoundToInt(transform.position.y * 256f);
            if (sortingGroup != null)
                sortingGroup.sortingOrder = order;
            else
                spriteRenderer.sortingOrder = order;
        }
    }
}
