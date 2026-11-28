using UnityEngine;

namespace PupsGame
{
    internal sealed class ApartmentReturnEffects
    {
        private readonly Transform parent;
        private readonly Texture2D glowTexture;
        private readonly Texture2D maskTexture;
        private readonly Sprite glow;
        private readonly Sprite mask;
        private readonly Sprite fill;
        private readonly SpriteRenderer[] sparks = new SpriteRenderer[44];

        internal ApartmentReturnEffects(Transform parent)
        {
            this.parent = parent;
            glowTexture = new Texture2D(32, 32, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear };
            maskTexture = new Texture2D(22, 28, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point };
            for (int y = 0; y < glowTexture.height; y++)
            for (int x = 0; x < glowTexture.width; x++)
            {
                float distance = new Vector2(x - 15.5f, y - 15.5f).magnitude / 15.5f;
                glowTexture.SetPixel(x, y, new Color(1f, 1f, 1f, Mathf.Pow(Mathf.Clamp01(1f - distance), 1.9f)));
            }
            for (int y = 0; y < maskTexture.height; y++)
            for (int x = 0; x < maskTexture.width; x++)
            {
                float center = Mathf.Abs(x - 10.5f);
                float rim = Mathf.Lerp(3f, 10f, Mathf.InverseLerp(1f, 12f, y));
                bool eye = y is >= 14 and <= 17 && center is >= 2.5f and <= 6.5f;
                if (y < 2 || y > 25 || center > rim)
                    maskTexture.SetPixel(x, y, Color.clear);
                else if (eye || center > rim - 1f || y is 2 or 25)
                    maskTexture.SetPixel(x, y, new Color(.19f, .14f, .19f));
                else
                    maskTexture.SetPixel(x, y, Color.Lerp(new Color(.75f, .65f, .59f), new Color(.97f, .9f, .8f), y / 28f));
            }
            glowTexture.Apply();
            maskTexture.Apply();
            glow = MakeImage(glowTexture);
            mask = MakeImage(maskTexture);
            fill = MakeImage(Texture2D.whiteTexture);
            for (int i = 0; i < sparks.Length; i++)
                sparks[i] = MakeSprite("Свет магии", glow, Vector2.zero, 3500);
            Clear();
        }

        private static Sprite MakeImage(Texture2D image) => Sprite.Create(image, new Rect(0, 0, image.width, image.height),
            new Vector2(.5f, .5f), image.height, 0, SpriteMeshType.FullRect);

        internal SpriteRenderer MakeSprite(string name, Sprite image, Vector2 position, int order)
        {
            var renderer = new GameObject(name).AddComponent<SpriteRenderer>();
            renderer.transform.SetParent(parent, false);
            renderer.transform.position = position;
            renderer.sprite = image;
            renderer.sortingOrder = order;
            return renderer;
        }

        internal SpriteRenderer MakeMask(Vector2 face, float size)
        {
            var renderer = MakeSprite("Снятая маска", mask, face, 2800);
            renderer.transform.localScale = Vector3.one * size;
            return renderer;
        }

        internal SpriteRenderer MakeNight()
        {
            var night = MakeSprite("Холодный свет ночной квартиры", fill, Vector2.zero, 2900);
            night.transform.localScale = new Vector3(70f, 70f, 1f);
            night.color = new Color(.045f, .018f, .16f, .64f);
            return night;
        }

        internal void Burst(Vector2 center, Color tint, float progress, float scale = 1f)
        {
            float flash = Mathf.Sin(progress * Mathf.PI);
            Paint(sparks[0], center, scale * (2f + progress * 3f), tint, flash * .97f);
            for (int i = 1; i < sparks.Length; i++)
            {
                float angle = i * 2.399963f + progress * (i % 2 == 0 ? -1f : 1f);
                float distance = Mathf.Lerp(.1f, (1.23f + (i % 11) * .08f) * scale, progress);
                Vector2 direction = new(Mathf.Cos(angle), Mathf.Sin(angle));
                Paint(sparks[i], center + direction * distance, scale * (.2f + i % 5 * .066f), tint,
                    flash * (.47f + .53f * Mathf.Abs(Mathf.Sin(i + progress * 8f))));
            }
        }

        internal void DrawEnergy(Vector2 first, Vector2? second, Vector2 hands, Color tint, float intensity,
            bool returning = false)
        {
            float time = Time.unscaledTime;
            Paint(sparks[0], first, .95f, tint, .52f * intensity);
            Paint(sparks[1], second.GetValueOrDefault(), .95f, tint, second.HasValue ? .52f * intensity : 0f);
            Paint(sparks[2], hands, 1.2f, tint, (.68f + .12f * Mathf.Sin(time * 5f)) * intensity);
            for (int i = 3; i < sparks.Length; i++)
            {
                bool secondStream = second.HasValue && i % 2 != 0;
                Vector2 source = secondStream ? second.GetValueOrDefault() : first;
                float phase = Mathf.Repeat(time * (.38f + i % 3 * .018f) + i * .105f, 1f);
                float spread = Mathf.Sin(phase * Mathf.PI);
                float weave = Mathf.Sin(phase * 7f + time * 1.6f + (secondStream ? 2.4f : 0f));
                Vector2 where = Vector2.Lerp(source, hands, returning ? 1f - phase : phase) +
                    new Vector2(weave * .16f, (.36f + weave * .17f) * spread);
                float alpha = Mathf.Min(Mathf.InverseLerp(0f, .16f, phase), Mathf.InverseLerp(1f, .78f, phase));
                Paint(sparks[i], where, .19f + (i % 4) * .078f, tint, alpha * intensity * .95f);
            }
        }

        private static void Paint(SpriteRenderer sprite, Vector2 point, float size, Color tint, float opacity)
        {
            sprite.transform.position = point;
            sprite.transform.localScale = Vector3.one * size;
            sprite.color = new Color(tint.r, tint.g, tint.b, Mathf.Clamp01(opacity));
            sprite.enabled = opacity > .005f;
        }

        internal void Clear()
        {
            foreach (SpriteRenderer spark in sparks)
                spark.enabled = false;
        }

        internal void Dispose()
        {
            Object.Destroy(glow);
            Object.Destroy(mask);
            Object.Destroy(fill);
            Object.Destroy(glowTexture);
            Object.Destroy(maskTexture);
        }
    }
}

