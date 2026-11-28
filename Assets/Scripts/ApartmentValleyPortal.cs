using UnityEngine;

namespace PupsGame
{
    internal sealed class ApartmentValleyPortal
    {
        private readonly Transform root;
        private readonly Texture2D discTexture, rimTexture, skyTexture;
        private readonly Sprite discSprite, rimSprite, skySprite;
        private readonly SpriteRenderer rim, shimmer;
        private readonly SpriteRenderer[] flakes = new SpriteRenderer[22];

        internal ApartmentValleyPortal(Transform parent, ApartmentReturnEffects effects, Vector2 location,
            Sprite house, Sprite pine)
        {
            root = new GameObject("Портал в Муми-долину").transform;
            root.SetParent(parent, false);
            root.position = location;
            discTexture = Paint(96, (p, radius, angle) => new Color(1f, 1f, 1f, radius <= .83f ? 1f : 0f));
            rimTexture = Paint(128, (p, radius, angle) =>
            {
                float edge = Mathf.Abs(radius - (.83f + .014f * Mathf.Sin(angle * 12f)));
                float light = 1f - Mathf.SmoothStep(0f, 1f, edge / .135f);
                return new Color(.52f + .48f * light, 1f, .64f + .29f * light, light * light);
            });
            skyTexture = Paint(96, (p, radius, angle) =>
            {
                Color sky = Color.Lerp(new Color(.88f, .96f, 1f), new Color(.32f, .56f, .79f), (p.y + 1f) * .5f);
                float snowline = -.33f + .08f * Mathf.Sin(p.x * 6f);
                Color landscape = p.y < snowline ? Color.Lerp(new Color(.77f, .86f, .97f), Color.white, p.y + 1f) : sky;
                landscape.a = 1f - Mathf.InverseLerp(.79f, .85f, radius);
                return landscape;
            });
            discSprite = ToSprite(discTexture);
            rimSprite = ToSprite(rimTexture);
            skySprite = ToSprite(skyTexture);

            Place(effects, "Зимнее небо", skySprite, Vector2.zero, 3611, 1f);
            Place(effects, "Заснеженная ель", pine, new Vector2(-.23f, -.20f), 3612, .30f);
            Place(effects, "Заснеженная ель", pine, new Vector2(.23f, -.22f), 3612, .26f);
            Place(effects, "Муми-дом за порталом", house, new Vector2(-.02f, -.30f), 3613, .63f);
            rim = Place(effects, "Светящийся край портала", rimSprite, Vector2.zero, 3615, 1f);
            shimmer = Place(effects, "Отблеск портала", rimSprite, Vector2.zero, 3616, 1.09f);
            for (int i = 0; i < flakes.Length; i++)
                flakes[i] = Place(effects, "Искра портала", discSprite, Vector2.zero, 3617, .02f);
            Draw(0f, 0f);
        }

        internal void Draw(float progress, float time)
        {
            float reveal = Mathf.Max(.01f, progress);
            root.localScale = new Vector3(2.34f * reveal, 3.10f * reveal, 1f);
            rim.color = new Color(.83f, 1f, .86f, progress);
            shimmer.color = new Color(.58f, 1f, .77f, progress * (.31f + .13f * Mathf.Sin(time * 5f)));
            shimmer.transform.localRotation = Quaternion.Euler(0f, 0f, time * 24f);
            for (int i = 0; i < flakes.Length; i++)
            {
                float angle = time * (i % 2 == 0 ? 1.1f : -.67f) + i * 2.399963f;
                float distance = .41f + i % 4 * .022f;
                flakes[i].transform.localPosition = new Vector3(Mathf.Cos(angle), Mathf.Sin(angle)) * distance;
                flakes[i].color = new Color(.88f, 1f, .72f,
                    progress * (.4f + .6f * Mathf.Abs(Mathf.Sin(i + time * 3f))));
            }
        }

        private SpriteRenderer Place(ApartmentReturnEffects effects, string label, Sprite sprite,
            Vector2 at, int order, float height)
        {
            SpriteRenderer renderer = effects.MakeSprite(label, sprite, Vector2.zero, order);
            renderer.transform.SetParent(root, false);
            renderer.transform.localPosition = at;
            renderer.transform.localScale = Vector3.one * (height / sprite.bounds.size.y);
            return renderer;
        }

        private static Texture2D Paint(int size, System.Func<Vector2, float, float, Color> sample)
        {
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp
            };
            var pixels = new Color[size * size];
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                Vector2 p = new Vector2(x + .5f, y + .5f) * (2f / size) - Vector2.one;
                pixels[y * size + x] = sample(p, p.magnitude, Mathf.Atan2(p.y, p.x));
            }
            texture.SetPixels(pixels);
            texture.Apply();
            return texture;
        }

        private static Sprite ToSprite(Texture2D image) => Sprite.Create(image,
            new Rect(0, 0, image.width, image.height), Vector2.one * .5f, image.height, 0, SpriteMeshType.FullRect);

        internal void Dispose()
        {
            Object.Destroy(discSprite);
            Object.Destroy(rimSprite);
            Object.Destroy(skySprite);
            Object.Destroy(discTexture);
            Object.Destroy(rimTexture);
            Object.Destroy(skyTexture);
        }
    }
}
