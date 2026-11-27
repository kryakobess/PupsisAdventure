using UnityEngine;

namespace PupsGame
{
    [DefaultExecutionOrder(115)]
    public sealed class TeaFairyFlight : MonoBehaviour
    {
        [SerializeField] private Camera view;
        [SerializeField] private Sprite[] flightFrames;

        private const int SparkCount = 36;
        private readonly SpriteRenderer[] sparks = new SpriteRenderer[SparkCount];
        private readonly Vector2[] trail = new Vector2[SparkCount];
        private SpriteRenderer fairy, halo;
        private Texture2D glowTexture;
        private Sprite glowSprite;
        private Vector3 teapotOpening;
        private float startedAt;
        private float flourishAt = -1f;
        private float nextTrailSample;
        private int newestSample;

        internal void Begin(Vector3 opening)
        {
            teapotOpening = opening;
            gameObject.SetActive(true);
            startedAt = Time.unscaledTime;
            nextTrailSample = startedAt;
            Vector2 origin = view.WorldToViewportPoint(teapotOpening);
            for (int i = 0; i < trail.Length; i++)
                trail[i] = origin;
        }

        internal void Intensify() => flourishAt = Time.unscaledTime;

        private void Awake()
        {
            glowTexture = new Texture2D(32, 32, TextureFormat.RGBA32, false);
            var pixels = new Color[32 * 32];
            for (int y = 0; y < 32; y++)
            for (int x = 0; x < 32; x++)
            {
                float distance = new Vector2(x - 15.5f, y - 15.5f).magnitude / 15.5f;
                pixels[y * 32 + x] = new Color(1f, 1f, 1f, Mathf.Pow(Mathf.Clamp01(1f - distance), 2f));
            }
            glowTexture.SetPixels(pixels);
            glowTexture.Apply();
            glowSprite = Sprite.Create(glowTexture, new Rect(0f, 0f, 32f, 32f), new Vector2(.5f, .5f), 32f);

            fairy = CreateSprite("Tea fairy", flightFrames[0], 21503);
            halo = CreateSprite("Fairy glow", glowSprite, 21501);
            for (int i = 0; i < sparks.Length; i++)
                sparks[i] = CreateSprite("Fairy spark", glowSprite, 21502);
        }

        private SpriteRenderer CreateSprite(string label, Sprite sprite, int order)
        {
            var renderer = new GameObject(label).AddComponent<SpriteRenderer>();
            renderer.transform.SetParent(transform, false);
            renderer.sprite = sprite;
            renderer.sortingOrder = order;
            return renderer;
        }

        private void LateUpdate()
        {
            float time = Time.unscaledTime;
            float age = time - startedAt;
            float energize = flourishAt < 0f ? 0f : Mathf.Clamp01((time - flourishAt) / .8f);
            float emergence = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(age / 1.25f));
            var orbit = new Vector2(
                .51f + (.23f + .08f * energize) * Mathf.Sin(age * 1.43f),
                .67f + .12f * Mathf.Sin(age * 2.2f + .6f));
            Vector2 origin = view.WorldToViewportPoint(teapotOpening);
            Vector2 position = Vector2.Lerp(origin, orbit, emergence);
            fairy.transform.position = InView(position);
            fairy.transform.localScale = Vector3.one * Mathf.Lerp(.16f, .7f, emergence);
            fairy.sprite = flightFrames[(int)(age * 10f) % flightFrames.Length];
            fairy.flipX = Mathf.Cos(age * 1.43f) < 0f;
            halo.transform.position = fairy.transform.position;
            halo.transform.localScale = Vector3.one * (1.35f + energize * 4f);
            halo.color = new Color(.56f, 1f, .64f, .8f);

            if (time >= nextTrailSample)
            {
                nextTrailSample = time + .035f;
                newestSample = (newestSample + 1) % trail.Length;
                trail[newestSample] = position;
            }
            for (int i = 0; i < sparks.Length; i++)
            {
                float progress = i / (float)sparks.Length;
                Vector2 drift = new(Mathf.Sin(age * 4f + i * 2.39f), Mathf.Cos(age * 3f + i * 1.9f));
                Vector2 sample = trail[(newestSample + trail.Length - i) % trail.Length] + drift * progress * (.025f + energize * .23f);
                sparks[i].transform.position = InView(sample);
                sparks[i].transform.localScale = Vector3.one * (.08f + .14f * (1f - progress) + .20f * energize);
                sparks[i].color = new Color(.76f, 1f, .48f, (1f - progress) * (.45f + .5f * Mathf.Abs(Mathf.Sin(age * 7f + i))));
            }
        }

        private Vector3 InView(Vector2 point) => view.ViewportToWorldPoint(new Vector3(point.x, point.y, -view.transform.position.z));

        private void OnDestroy()
        {
            if (glowSprite != null)
                Destroy(glowSprite);
            if (glowTexture != null)
                Destroy(glowTexture);
        }
    }
}
