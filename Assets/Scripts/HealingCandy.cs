using UnityEngine;

namespace PupsGame
{
    internal sealed class HealingCandy
    {
        private const float RegularInterval = 60f;
        private const float CriticalInterval = 30f;

        private readonly Transform parent;
        private readonly int sortingOrder;
        private readonly float width, reach, lifetime;
        private Texture2D texture;
        private Sprite sprite;
        private SpriteRenderer view;
        private Vector2 position;
        private float sinceSpawn, remaining;

        internal HealingCandy(Transform parent, int sortingOrder, float width, float reach, float lifetime)
        {
            this.parent = parent;
            this.sortingOrder = sortingOrder;
            this.width = width;
            this.reach = reach;
            this.lifetime = lifetime;
        }

        internal bool Tick(float delta, int lives, int maxLives, Vector2 collector, Vector2 spawn, Vector2 velocity)
        {
            if (lives <= 0)
            {
                Hide();
                return false;
            }

            sinceSpawn += delta;
            if (remaining <= 0f)
            {
                if (sinceSpawn < (lives == 1 ? CriticalInterval : RegularInterval))
                    return false;

                Show(spawn);
            }

            position += velocity * delta;
            remaining -= delta;
            Vector2 bob = Vector2.up * (.08f * Mathf.Sin(sinceSpawn * 6f));
            view.transform.localPosition = position + bob;
            if (lives < maxLives && (collector - position).sqrMagnitude <= reach * reach)
            {
                Hide();
                return true;
            }

            if (remaining <= 0f)
                Hide();
            return false;
        }

        internal void Reset()
        {
            sinceSpawn = 0f;
            Hide();
        }

        internal void Hide()
        {
            remaining = 0f;
            if (view != null)
                view.enabled = false;
        }

        private void Show(Vector2 spawn)
        {
            if (view == null)
            {
                texture = MakeTexture();
                sprite = Sprite.Create(texture, new Rect(0, 0, texture.width, texture.height),
                    new Vector2(.5f, .5f), texture.width / width);
                var candy = new GameObject("Чернослив в шоколаде");
                candy.transform.SetParent(parent, false);
                view = candy.AddComponent<SpriteRenderer>();
                view.sprite = sprite;
                view.sortingOrder = sortingOrder;
            }
            position = spawn;
            remaining = lifetime;
            sinceSpawn = 0f;
            view.enabled = true;
        }

        private static Texture2D MakeTexture()
        {
            string[] pixels =
            {
                "........#######........",
                ".#.....#wwwwwww#.....#.",
                ".#...##wWWwwWWWw##...#.",
                "#pp##PwWWbbWWWwwq##gG#",
                "#pPPpPwWbbbbnwWWqQgGG#",
                ".#pPppwWbbbbnWwWqQgG#.",
                "#Ppp#PwWWbnWWwwq##gQ#",
                "#pP##p#wWWwWWw#q##Qg#",
                ".#p...##wwwww##...#G#.",
                "..#.....#####.......#.."
            };
            var result = new Texture2D(23, pixels.Length, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Point,
                wrapMode = TextureWrapMode.Clamp
            };
            for (int y = 0; y < result.height; y++)
            for (int x = 0; x < result.width; x++)
            {
                string row = pixels[y];
                var color = (x < row.Length ? row[x] : '.') switch
                {
                    '#' => new Color32(37, 22, 47, 255),
                    'p' => new Color32(109, 44, 145, 255),
                    'P' => new Color32(218, 140, 246, 255),
                    'w' => new Color32(187, 185, 206, 255),
                    'W' => new Color32(255, 242, 222, 255),
                    'b' => new Color32(72, 38, 37, 255),
                    'n' => new Color32(190, 116, 52, 255),
                    'q' => new Color32(97, 126, 125, 255),
                    'Q' => new Color32(181, 255, 205, 255),
                    'g' => new Color32(20, 116, 71, 255),
                    'G' => new Color32(53, 202, 119, 255),
                    _ => new Color32(0, 0, 0, 0)
                };
                result.SetPixel(x, result.height - y - 1, color);
            }
            result.Apply(false, true);
            return result;
        }

        internal void Dispose()
        {
            if (view != null) Object.Destroy(view.gameObject);
            if (sprite != null) Object.Destroy(sprite);
            if (texture != null) Object.Destroy(texture);
        }
    }
}
