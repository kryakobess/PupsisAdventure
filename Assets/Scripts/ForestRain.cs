using UnityEngine;

namespace PupsGame
{
    [DefaultExecutionOrder(100)]
    [RequireComponent(typeof(Camera))]
    public sealed class ForestRain : MonoBehaviour
    {
        [SerializeField] private ForestQuest quest;
        [SerializeField] private AudioClip rainClip;
        [SerializeField, Range(0f, 1f)] private float rainVolume = 0.18f;

        private const int DropCount = 112;
        private const float Drift = 0.24f;
        private const float Padding = 0.08f;

        private struct Raindrop
        {
            public SpriteRenderer renderer;
            public Vector2 position;
            public float speed;
        }

        private readonly Raindrop[] drops = new Raindrop[DropCount];
        private Camera sceneCamera;
        private Sprite dropSprite;
        private GameObject rain;
        private AudioSource ambience;
        private float depth;

        private void Awake()
        {
            sceneCamera = GetComponent<Camera>();
            if (rainClip != null)
            {
                ambience = gameObject.AddComponent<AudioSource>();
                ambience.playOnAwake = false;
                ambience.loop = true;
                ambience.spatialBlend = 0f;
                ambience.clip = rainClip;
                ambience.volume = quest.PlayerIsOutdoors ? rainVolume : 0f;
            }
            depth = sceneCamera.nearClipPlane + 0.5f;
            rain = new GameObject("Rain Streaks");
            rain.transform.SetParent(transform, false);

            Texture2D texture = Texture2D.whiteTexture;
            dropSprite = Sprite.Create(texture, new Rect(0, 0, texture.width, texture.height),
                new Vector2(0.5f, 0.5f), texture.width);
            var random = new System.Random(501);
            for (int i = 0; i < drops.Length; i++)
            {
                float strength = (float)random.NextDouble();
                var streak = new GameObject("Raindrop").AddComponent<SpriteRenderer>();
                streak.transform.SetParent(rain.transform, false);
                streak.transform.localRotation = Quaternion.Euler(0f, 0f, Mathf.Atan(Drift) * Mathf.Rad2Deg);
                streak.transform.localScale = new Vector3(
                    Mathf.Lerp(0.009f, 0.022f, strength), Mathf.Lerp(0.13f, 0.29f, strength), 1f);
                streak.sprite = dropSprite;
                streak.sortingOrder = 20000;
                streak.color = new Color(0.68f, 0.78f, 0.88f, Mathf.Lerp(0.17f, 0.34f, strength));
                drops[i] = new Raindrop
                {
                    renderer = streak,
                    position = new Vector2((float)random.NextDouble(), (float)random.NextDouble()),
                    speed = Mathf.Lerp(6f, 11f, strength)
                };
            }
        }

        private void LateUpdate()
        {
            bool outdoors = quest.PlayerIsOutdoors;
            if (ambience != null)
            {
                float targetVolume = outdoors ? rainVolume : 0f;
                ambience.volume = Mathf.MoveTowards(ambience.volume, targetVolume,
                    rainVolume * Time.unscaledDeltaTime / 0.45f);
            }
            if (rain.activeSelf != outdoors)
                rain.SetActive(outdoors);
            if (!outdoors)
                return;

            Vector3 bottomLeft = sceneCamera.ViewportToWorldPoint(new Vector3(0f, 0f, depth));
            Vector3 topRight = sceneCamera.ViewportToWorldPoint(new Vector3(1f, 1f, depth));
            Vector3 viewSize = topRight - bottomLeft;

            for (int i = 0; i < drops.Length; i++)
            {
                ref Raindrop drop = ref drops[i];
                float fall = drop.speed * Time.deltaTime;
                drop.position.x = Wrap(drop.position.x + fall * Drift / viewSize.x);
                drop.position.y = Wrap(drop.position.y - fall / viewSize.y);
                drop.renderer.transform.position = bottomLeft + new Vector3(
                    drop.position.x * viewSize.x, drop.position.y * viewSize.y, 0f);
            }
        }

        private static float Wrap(float value) => Mathf.Repeat(value + Padding, 1f + 2f * Padding) - Padding;

        private void OnEnable()
        {
            if (ambience != null)
                ambience.Play();
        }

        private void OnDisable()
        {
            if (ambience != null)
                ambience.Stop();
        }

        private void OnDestroy()
        {
            Destroy(dropSprite);
        }
    }
}

