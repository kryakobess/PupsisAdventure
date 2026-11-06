using UnityEngine;

namespace PupsGame
{
    [DefaultExecutionOrder(100)]
    [RequireComponent(typeof(SpriteRenderer))]
    public sealed class CourtyardSnow : MonoBehaviour
    {
        private const int FlakeCount = 56;
        private readonly SpriteRenderer[] flakes = new SpriteRenderer[FlakeCount];
        private readonly float[] speeds = new float[FlakeCount];
        private SpriteRenderer courtyard;
        private Sprite snowSprite;

        private void Awake()
        {
            courtyard = GetComponent<SpriteRenderer>();
            var texture = Texture2D.whiteTexture;
            snowSprite = Sprite.Create(texture, new Rect(0, 0, texture.width, texture.height),
                new Vector2(0.5f, 0.5f), texture.width);

            Bounds bounds = courtyard.sprite.bounds;
            var random = new System.Random(94);
            for (int i = 0; i < flakes.Length; i++)
            {
                var flake = new GameObject("Snowflake").AddComponent<SpriteRenderer>();
                flake.transform.SetParent(transform, false);
                flake.transform.localPosition = new Vector3(
                    Mathf.Lerp(bounds.min.x, bounds.max.x, (float)random.NextDouble()),
                    Mathf.Lerp(bounds.min.y, bounds.max.y, (float)random.NextDouble()), 0f);
                float size = Mathf.Lerp(0.034f, 0.075f, (float)random.NextDouble());
                flake.transform.localScale = new Vector3(size, size * 1.4f, 1f);
                flake.sprite = snowSprite;
                flake.sortingLayerID = courtyard.sortingLayerID;
                flake.sortingOrder = courtyard.sortingOrder + 1;
                flake.color = new Color(0.97f, 0.99f, 1f, 0.85f);
                flake.enabled = false;
                flakes[i] = flake;
                speeds[i] = Mathf.Lerp(0.45f, 1.1f, (float)random.NextDouble());
            }
        }

        private void LateUpdate()
        {
            Bounds bounds = courtyard.sprite.bounds;
            for (int i = 0; i < flakes.Length; i++)
            {
                SpriteRenderer flake = flakes[i];
                flake.enabled = courtyard.enabled;
                if (!flake.enabled)
                    continue;

                Vector3 position = flake.transform.localPosition;
                float distance = speeds[i] * Time.deltaTime;
                position.x = bounds.min.x + Mathf.Repeat(position.x - bounds.min.x + distance * 0.35f, bounds.size.x);
                position.y = bounds.min.y + Mathf.Repeat(position.y - bounds.min.y - distance, bounds.size.y);
                flake.transform.localPosition = position;
            }
        }

        private void OnDestroy()
        {
            Destroy(snowSprite);
        }
    }
}
