using System.Collections.Generic;
using UnityEngine;

namespace PupsGame
{
    internal sealed class BirthdayFireworks
    {
        internal const string Greeting = "С днем рождения, Ксюша!";
        private const float LaunchInterval = 1.26f;
        private const float Flight = .83f;
        private const int BurstSize = 35;
        private static readonly Color[] Palette =
        {
            new(1f,.64f,.34f), new(1f,.41f,.69f), new(.53f,.92f,1f), new(.83f,.71f,1f),
            new(.85f,1f,.48f)
        };

        private static readonly Dictionary<char, string[]> Glyphs = new()
        {
            ['С'] = new[] { "01111", "11000", "10000", "10000", "10000", "11000", "01111" },
            ['д'] = new[] { "00000", "00000", "01110", "01010", "01010", "11111", "10001" },
            ['н'] = new[] { "00000", "00000", "10001", "10001", "11111", "10001", "10001" },
            ['е'] = new[] { "00000", "00000", "01110", "10001", "11111", "10000", "01111" },
            ['м'] = new[] { "00000", "00000", "10001", "11011", "10101", "10001", "10001" },
            ['р'] = new[] { "00000", "11110", "10001", "10001", "11110", "10000", "10000" },
            ['о'] = new[] { "00000", "00000", "01110", "10001", "10001", "10001", "01110" },
            ['ж'] = new[] { "00000", "00000", "10101", "10101", "01110", "10101", "10101" },
            ['и'] = new[] { "00000", "00000", "10001", "10011", "10101", "11001", "10001" },
            ['я'] = new[] { "00000", "00000", "01111", "10001", "01111", "00101", "01001" },
            [','] = new[] { "00000", "00000", "00000", "00000", "00110", "00100", "01000" },
            ['К'] = new[] { "10001", "10010", "10100", "11000", "10100", "10010", "10001" },
            ['с'] = new[] { "00000", "00000", "01111", "10000", "10000", "10000", "01111" },
            ['ю'] = new[] { "00000", "00000", "10110", "11001", "11001", "11001", "10110" },
            ['ш'] = new[] { "00000", "00000", "10101", "10101", "10101", "10101", "11111" },
            ['а'] = new[] { "00000", "00000", "01110", "00001", "01111", "10001", "01111" },
            ['!'] = new[] { "00100", "00100", "00100", "00100", "00100", "00000", "00100" }
        };

        private readonly Vector2 center;
        private readonly Vector2[] letters;
        private readonly SpriteRenderer[] sparks;
        private readonly Texture2D texture;
        private readonly Texture2D skyTexture;
        private readonly Sprite sprite;
        private readonly Sprite skySprite;
        private readonly SpriteRenderer sky;
        private readonly AudioSource audio;
        private readonly AudioClip burst;
        private int active;
        private int lastBurst = -1;

        internal BirthdayFireworks(Transform parent, Vector2 center)
        {
            this.center = center;
            var container = new GameObject("Салют над Муми-долиной");
            container.transform.SetParent(parent, false);
            texture = new Texture2D(20, 20, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear };
            var pixels = new Color[400];
            for (int y = 0; y < 20; y++)
            for (int x = 0; x < 20; x++)
            {
                Vector2 p = new Vector2(x - 9.5f, y - 9.5f) / 9.5f;
                float glow = 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.26f, 1f, p.magnitude));
                pixels[x + y * 20] = new Color(1f, 1f, 1f, glow);
            }
            texture.SetPixels(pixels);
            texture.Apply();
            sprite = Sprite.Create(texture, new Rect(0f, 0f, 20f, 20f), Vector2.one * .5f, 20f);
            skyTexture = new Texture2D(1, 96, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp
            };
            for (int y = 0; y < skyTexture.height; y++)
            {
                float alpha = Mathf.SmoothStep(0f, .94f, Mathf.InverseLerp(.27f, .70f, y / 95f));
                skyTexture.SetPixel(0, y, new Color(.04f, .057f, .15f, alpha));
            }
            skyTexture.Apply();
            skySprite = Sprite.Create(skyTexture, new Rect(0f, 0f, 1f, 96f), Vector2.one * .5f, 96f);
            sky = new GameObject("Ночное небо").AddComponent<SpriteRenderer>();
            sky.transform.SetParent(container.transform, false);
            sky.sprite = skySprite;
            sky.sortingOrder = 26000;
            sky.enabled = false;
            letters = MakeGreeting();
            sparks = new SpriteRenderer[letters.Length + BurstSize * 3 + 48];
            for (int i = 0; i < sparks.Length; i++)
            {
                var spark = new GameObject("Искра").AddComponent<SpriteRenderer>();
                spark.transform.SetParent(container.transform, false);
                spark.sprite = sprite;
                spark.sortingOrder = 27000;
                spark.enabled = false;
                sparks[i] = spark;
            }
            audio = container.AddComponent<AudioSource>();
            audio.playOnAwake = false;
            burst = MakeSound();
        }

        internal void Shade(Camera camera, float opacity)
        {
            sky.enabled = opacity > 0f;
            Vector3 position = camera.transform.position;
            sky.transform.position = new Vector3(position.x, position.y, 0f);
            float height = camera.orthographicSize * 2.01f;
            sky.transform.localScale = new Vector3(height * camera.aspect * skyTexture.height, height, 1f);
            sky.color = new Color(1f, 1f, 1f, opacity);
        }

        internal void Draw(float time, float greetingAt)
        {
            int previous = active;
            active = 0;
            int newest = Mathf.FloorToInt(time / LaunchInterval);
            if (time >= 0f)
            {
                bool last = time >= greetingAt - Flight;
                for (int shot = Mathf.Max(0, newest - 2); shot <= newest; shot++)
                {
                    float launch = shot * LaunchInterval;
                    if (launch < greetingAt - Flight - .25f)
                        Shell(shot, time - launch);
                }
                if (last)
                    BirthdayMessage(time - greetingAt);

                int sounded = Mathf.FloorToInt((time - Flight) / LaunchInterval);
                if (sounded > lastBurst && time < greetingAt - .25f)
                {
                    lastBurst = sounded;
                    audio.PlayOneShot(burst, .55f);
                }
                if (time >= greetingAt && lastBurst != int.MaxValue)
                {
                    lastBurst = int.MaxValue;
                    audio.PlayOneShot(burst, .82f);
                }
            }
            for (int i = active; i < previous; i++)
                sparks[i].enabled = false;
        }

        private void Shell(int index, float age)
        {
            Vector2 start = new(-4.7f + (index * 1.97f) % 9.9f, 1f + index % 2 * .4f);
            Vector2 end = new(-5.8f + (index * 3.16f) % 13f, 6.05f + index % 4 * .83f);
            Color tint = Palette[index % Palette.Length];
            if (age < Flight)
            {
                Trail(start, end, age / Flight, tint);
                return;
            }

            float burstAge = age - Flight;
            float radius = (1f - Mathf.Exp(-burstAge * 2f)) * (1.2f + index % 4 * .24f);
            float alpha = 1f - Mathf.InverseLerp(.65f, 2.07f, burstAge);
            if (alpha <= 0f)
                return;
            for (int i = 0; i < BurstSize; i++)
            {
                float angle = i * (Mathf.PI * 2f / BurstSize) + index * .74f;
                Vector2 radial = new(Mathf.Cos(angle), Mathf.Sin(angle));
                Vector2 at = end + radial * radius * (.64f + i % 5 * .092f) + Vector2.down * (burstAge * burstAge * .22f);
                Color color = Color.Lerp(tint, Color.white, (i % 4) * .14f);
                Point(at, .12f + .1f * Mathf.Abs(Mathf.Sin(i + burstAge * 10f)), color, alpha);
            }
        }

        private void BirthdayMessage(float time)
        {
            Vector2 start = new(.4f, .85f);
            if (time < 0f)
            {
                Trail(start, center, Mathf.InverseLerp(-Flight, 0f, time), Palette[1]);
                return;
            }
            for (int i = 0; i < letters.Length; i++)
            {
                float arrival = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(i % 7 * .039f, 1.12f, time));
                Vector2 at = Vector2.Lerp(center, center + letters[i], arrival);
                float sparkle = .5f + .5f * Mathf.Sin(time * 8.2f + i * 2.399963f);
                Color color = Color.Lerp(letters[i].y < 0f ? Palette[1] : Palette[0], Color.white, .55f + sparkle * .3f);
                Point(at, .210f + sparkle * .027f, color, Mathf.InverseLerp(0f, .54f, time) * (.90f + sparkle * .10f));
            }
        }

        private void Trail(Vector2 start, Vector2 end, float height, Color color)
        {
            for (int i = 0; i < 9; i++)
            {
                float p = Mathf.Clamp01(height - i * .019f);
                Point(Vector2.Lerp(start, end, p), .28f - i * .02f, color, 1f - i * .085f);
            }
        }

        private void Point(Vector2 position, float size, Color color, float opacity)
        {
            var item = sparks[active++];
            item.enabled = true;
            item.transform.position = position;
            item.transform.localScale = Vector3.one * size;
            item.color = new Color(color.r, color.g, color.b, opacity);
        }

        private static Vector2[] MakeGreeting()
        {
            int wrap = Greeting.IndexOf(',');
            string[] lines = { Greeting[..(wrap + 1)], Greeting[(wrap + 1)..].TrimStart() };
            var points = new List<Vector2>();
            const float pitch = .133f;
            for (int line = 0; line < lines.Length; line++)
            {
                string phrase = lines[line];
                for (int letter = 0; letter < phrase.Length; letter++)
                {
                    if (!Glyphs.TryGetValue(phrase[letter], out string[] glyph))
                        continue;
                    for (int row = 0; row < glyph.Length; row++)
                    for (int col = 0; col < glyph[row].Length; col++)
                        if (glyph[row][col] == '1')
                            points.Add(new Vector2((letter * 6 + col - (phrase.Length * 6 - 2) * .5f) * pitch,
                                (3 - row) * pitch + (line == 0 ? .61f : -.61f)));
                }
            }
            return points.ToArray();
        }

        private static AudioClip MakeSound()
        {
            const int rate = 22050;
            var samples = new float[rate / 2];
            float noise = 0f;
            var random = new System.Random(2174);
            for (int i = 0; i < samples.Length; i++)
            {
                float t = i / (float)rate;
                noise = .77f * noise + .23f * ((float)random.NextDouble() * 2f - 1f);
                samples[i] = (noise * .42f + Mathf.Sin(t * (401f - t * 480f)) * .16f) *
                    Mathf.Clamp01(t * 170f) * Mathf.Exp(-t * 12f);
            }
            var clip = AudioClip.Create("Праздничный салют", samples.Length, 1, rate, false);
            clip.SetData(samples, 0);
            return clip;
        }

        internal void Dispose()
        {
            Object.Destroy(burst);
            Object.Destroy(sprite);
            Object.Destroy(texture);
            Object.Destroy(skySprite);
            Object.Destroy(skyTexture);
        }
    }
}
