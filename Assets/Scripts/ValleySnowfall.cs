using UnityEngine;

namespace PupsGame
{
    [RequireComponent(typeof(Camera))]
    [DefaultExecutionOrder(110)]
    public sealed class ValleySnowfall : MonoBehaviour
    {
        [SerializeField] private GameObject snowfall;
        private readonly SpriteRenderer[] flakes = new SpriteRenderer[85];
        private readonly Vector2[] positions = new Vector2[85];
        private Camera view;
        private Sprite snow;

        private void Awake()
        {
            view = GetComponent<Camera>();
            Texture2D texture = Texture2D.whiteTexture;
            snow = Sprite.Create(texture, new Rect(0, 0, texture.width, texture.height), new Vector2(.5f, .5f), texture.width);
            var random = new System.Random(617);
            for (int i = 0; i < flakes.Length; i++)
            {
                SpriteRenderer flake = new GameObject("Snowflake").AddComponent<SpriteRenderer>();
                flake.transform.SetParent(snowfall.transform, false);
                flake.sprite = snow;
                float size = .018f + i % 3 * .009f;
                flake.transform.localScale = new Vector3(size, size, 1f);
                flake.color = new Color(.95f, .98f, 1f, .38f + i % 4 * .12f);
                flake.sortingOrder = 20000;
                flakes[i] = flake;
                positions[i] = new Vector2((float)random.NextDouble(), (float)random.NextDouble());
            }
        }

        private void LateUpdate()
        {
            if (!snowfall.activeInHierarchy)
                return;
            float depth = view.nearClipPlane + .5f;
            Vector3 bottomLeft = view.ViewportToWorldPoint(new Vector3(0, 0, depth));
            Vector3 topRight = view.ViewportToWorldPoint(new Vector3(1, 1, depth));
            Vector3 size = topRight - bottomLeft;
            for (int i = 0; i < flakes.Length; i++)
            {
                float drift = .12f + .06f * Mathf.Sin(Time.time * .5f + i);
                positions[i].x = Mathf.Repeat(positions[i].x + drift * Time.deltaTime / size.x, 1f);
                positions[i].y = Mathf.Repeat(positions[i].y - (.39f + i % 5 * .1f) * Time.deltaTime / size.y, 1f);
                flakes[i].transform.position = bottomLeft + new Vector3(positions[i].x * size.x, positions[i].y * size.y);
            }
        }

        private void OnDestroy() => Destroy(snow);
    }
}
