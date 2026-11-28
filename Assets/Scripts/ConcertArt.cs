using System.Collections.Generic;
using UnityEngine;
using Object = UnityEngine.Object;

namespace PupsGame
{
    internal sealed class ConcertArt
    {
        private readonly Transform root;
        private readonly List<Object> generated = new();
        private readonly SpriteRenderer[] tiles = new SpriteRenderer[112];
        private readonly SpriteRenderer[] cracks = new SpriteRenderer[10];
        private readonly SpriteRenderer[] burst = new SpriteRenderer[32];
        private readonly SpriteRenderer shield;
        private readonly SpriteRenderer shieldGlow;
        private readonly SpriteRenderer spotlight;
        private readonly SpriteRenderer flash;
        private readonly SpriteRenderer stageEdge;
        private readonly SpriteRenderer crosshair;
        private readonly SpriteRenderer weapon;
        private readonly SpriteRenderer playerMark;
        private readonly Transform performerRig;
        private readonly SpriteRenderer castingRing;
        private readonly SpriteRenderer castingGlow;
        private readonly SpriteRenderer[] castingSparks = new SpriteRenderer[14];
        private readonly SpriteRenderer fingers;
        private readonly SpriteRenderer bossFigure;

        internal Sprite Solid { get; }
        internal Sprite Pellet { get; }
        internal Sprite Halo { get; }
        internal Sprite Ring { get; }
        internal Sprite Warning { get; }
        internal Sprite Diamond { get; }
        internal Rect Floor { get; }

        internal ConcertArt(Transform root, Sprite hall, Sprite performer, Rect floor, Vector2 boss)
        {
            this.root = root;
            Floor = floor;
            Solid = Draw(1, (_, _) => Color.white);
            Halo = Draw(48, (x, y) => new Color(1, 1, 1, Mathf.Pow(Mathf.Clamp01(1f - Radius(x, y, 48)), 1.7f)));
            Pellet = Draw(36, (x, y) =>
            {
                float r = Radius(x, y, 36);
                float opacity = r < .68f ? 1f : Mathf.InverseLerp(1f, .68f, r) * .65f;
                float grade = Mathf.Lerp(1f, .48f, Mathf.InverseLerp(.12f, .71f, r));
                return new Color(grade, grade, grade, opacity);
            });
            Ring = Draw(96, (x, y) =>
            {
                float r = Radius(x, y, 96);
                float border = Mathf.InverseLerp(.075f, .013f, Mathf.Abs(r - .88f));
                return new Color(1, 1, 1, Mathf.Max(border, r < .88f ? .16f * r * r : 0));
            });
            Warning = Draw(60, (x, y) =>
            {
                float r = Radius(x, y, 60);
                if (r > .98f) return Color.clear;
                bool dashed = Mathf.Sin(Mathf.Atan2(y - 29.5f, x - 29.5f) * 16f) > -.25f;
                float alpha = r > .86f && dashed ? 1f : (x + y) % 10 < 2 ? .42f : .14f;
                return new Color(1, 1, 1, alpha);
            });
            Diamond = Draw(24, (x, y) =>
            {
                float r = (Mathf.Abs(x - 11.5f) + Mathf.Abs(y - 11.5f)) / 12f;
                return r > .98f ? Color.clear : new Color(1, 1, 1, r > .67f ? .55f : 1f);
            });

            // The background contains the stage and architecture. The floor is built in world space.
            var background = Make("Концертный зал", hall, new Vector2(0, .7f), -30);
            Fit(background, new Vector2(26.5f, 16.7f));
            var carpet = Make("Основание танцпола", Solid, Floor.center, -21);
            carpet.color = new Color(.055f, .035f, .105f, .92f);
            Fit(carpet, Floor.size + Vector2.one * .25f);
            for (int i = 0; i < tiles.Length; i++)
            {
                Vector2 size = new(Floor.width / 14, Floor.height / 8);
                Vector2 point = Floor.min + Vector2.Scale(new Vector2(i % 14 + .5f, i / 14 + .5f), size);
                tiles[i] = Make("Плитка", Solid, point, -19);
                Fit(tiles[i], size - Vector2.one * .045f);
            }
            for (int i = -1; i <= 1; i += 2)
            {
                var side = Make("Боковое ограждение", Solid, new Vector2(i < 0 ? Floor.xMin : Floor.xMax, Floor.center.y), -17);
                Fit(side, new Vector2(.075f, Floor.height));
                side.color = new Color(.47f, .36f, .74f, .6f);
            }
            stageEdge = Make("Край сцены", Solid, new Vector2(0, Floor.yMax + .16f), -16);
            Fit(stageEdge, new Vector2(Floor.width + .55f, .14f));
            performerRig = new GameObject("Арбенина и свет").transform;
            performerRig.SetParent(root, false);
            performerRig.position = boss;
            spotlight = Make("Свет сцены", Halo, boss, -8);
            Fit(spotlight, Vector2.one * 7.8f);
            bossFigure = Make("Арбенина на сцене", performer, boss + new Vector2(0, -1.02f), 11);
            bossFigure.transform.localScale = Vector3.one * 1.58f;
            shieldGlow = Make("Сияние щита", Halo, boss, 12);
            Fit(shieldGlow, Vector2.one * 4.75f);
            shield = Make("Голубой щит", Ring, boss, 13);
            Fit(shield, Vector2.one * 3.4f);
            for (int i = 0; i < cracks.Length; i++)
            {
                float theta = .38f + i * 2.399f;
                Vector2 normal = new(Mathf.Cos(theta), Mathf.Sin(theta));
                var joint = boss + normal * (i % 2 == 0 ? 1.36f : 1.15f);
                cracks[i] = Make("Трещина щита", Solid, joint, 14);
                Fit(cracks[i], new Vector2(.35f + i % 3 * .17f, .035f));
                cracks[i].transform.localRotation = Quaternion.Euler(0, 0, theta * Mathf.Rad2Deg + (i % 2 == 0 ? 14f : -41f));
            }
            foreach (var item in new[] { spotlight, bossFigure, shieldGlow, shield })
                item.transform.SetParent(performerRig, true);
            foreach (var item in cracks)
                item.transform.SetParent(performerRig, true);

            castingGlow = Make("Свет колдовства", Halo, boss, 21);
            castingRing = Make("Круг колдовства", Ring, boss, 22);
            for (int i = 0; i < castingSparks.Length; i++)
                castingSparks[i] = Make("Искра заклинания", Diamond, boss, 23);
            Casting(boss, Color.white, -1f);

            for (int i = 0; i < burst.Length; i++)
            {
                burst[i] = Make("Осколки силы", i % 3 == 0 ? Halo : Diamond, boss, 25);
                burst[i].enabled = false;
            }
            flash = Make("Вспышка", Solid, Floor.center + Vector2.up, 30);
            Fit(flash, new Vector2(45f, 36f));
            flash.enabled = false;

            crosshair = Make("Прицел", Ring, Vector2.zero, 23);
            Fit(crosshair, Vector2.one * .47f);
            crosshair.color = new Color(.79f, .96f, 1f, .88f);
            Sprite wand = Draw(32, (x, y) =>
            {
                bool barrel = x is > 5 and < 30 && y is > 14 and < 20;
                bool grip = x is > 8 and < 15 && y is > 8 and <= 14;
                if (!barrel && !grip) return Color.clear;
                return y == 19 || x == 29 ? Color.white : new Color(.50f, .72f, .94f);
            }, new Vector2(.36f, .43f));
            weapon = Make("Пупсовый пистолет", wand, Vector2.zero, 16);
            Fit(weapon, Vector2.one * .63f);
            Sprite skin = Draw(18, (x, y) =>
            {
                float r = Radius(x, y, 18);
                if (r > .87f) return Color.clear;
                return r > .63f ? new Color(.43f, .23f, .19f) : new Color(.93f, .67f, .53f);
            });
            fingers = Make("Пальцы на рукояти", skin, Vector2.zero, 17);
            Fit(fingers, new Vector2(.13f, .16f));
            playerMark = Make("Контур Ксюши", Ring, Vector2.zero, -2);
            Fit(playerMark, new Vector2(.7f, .56f));
            Tick(0f, true, 0, 0f);
            Aim(Vector2.zero, Vector2.zero, Vector2.up, Vector2.zero, false, false, false);
        }

        internal void Tick(float time, bool shielded, int damage, float hitFlash)
        {
            for (int i = 0; i < tiles.Length; i++)
            {
                int x = i % 14, y = i / 14;
                float wave = .5f + .5f * Mathf.Sin(time * 1.95f - x * .52f - y * .48f);
                float hue = .5f + .5f * Mathf.Sin(time * .58f + x * .31f - y * .33f);
                Color bottom = Color.Lerp(new Color(.08f, .08f, .18f), new Color(.18f, .07f, .19f), hue);
                tiles[i].color = Color.Lerp(bottom,
                    Color.Lerp(new Color(.15f, .22f, .34f), new Color(.32f, .12f, .26f), hue), wave * .53f);
            }
            stageEdge.color = Color.Lerp(new Color(.31f, .55f, .88f), new Color(.72f, .30f, .74f), .5f + .5f * Mathf.Sin(time * .75f));
            spotlight.color = new Color(.68f, .27f, .83f, .36f + .11f * Mathf.Sin(time * 1.8f));
            bossFigure.color = Color.Lerp(Color.white, new Color(1f, .45f, .78f), hitFlash);
            shield.enabled = shieldGlow.enabled = shielded;
            shield.color = new Color(.27f, .75f, 1f, .78f + .1f * Mathf.Sin(time * 4f));
            shieldGlow.color = new Color(.18f, .51f, 1f, .47f + hitFlash * .32f);
            for (int i = 0; i < cracks.Length; i++)
            {
                cracks[i].enabled = shielded && damage >= 3 + i * 2;
                cracks[i].color = new Color(.76f, .94f, 1f, .91f);
            }
        }

        internal void Performer(Vector2 centre, Sprite pose)
        {
            performerRig.position = centre;
            bossFigure.sprite = pose;
        }

        internal void Casting(Vector2 centre, Color tint, float progress)
        {
            bool showing = progress >= 0f && progress < 1f;
            castingRing.enabled = castingGlow.enabled = showing;
            foreach (var mote in castingSparks) mote.enabled = showing;
            if (!showing)
                return;

            float fade = 1f - Mathf.InverseLerp(.62f, 1f, progress);
            float charge = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0f, .56f, progress));
            float release = Mathf.InverseLerp(.54f, 1f, progress);
            castingGlow.transform.position = centre;
            castingGlow.color = new Color(tint.r, tint.g, tint.b, fade * (.45f + charge * .45f));
            Fit(castingGlow, Vector2.one * (1.2f + charge * 1.3f + release));
            castingRing.transform.position = centre;
            castingRing.color = new Color(tint.r, tint.g, tint.b, fade * charge * .76f);
            Fit(castingRing, Vector2.one * (.45f + charge * .55f + release * 2.4f));
            for (int i = 0; i < castingSparks.Length; i++)
            {
                float angle = i * 2.39996f + progress * 3.7f;
                float radius = Mathf.Lerp(1.1f, .36f, charge) + release * (1.4f + i % 4 * .23f);
                var mote = castingSparks[i];
                mote.transform.position = centre + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle) * .65f) * radius;
                mote.color = new Color(tint.r, tint.g, tint.b, fade * Mathf.Clamp01(progress * 6f));
                Fit(mote, Vector2.one * (.095f + i % 3 * .05f));
            }
        }

        internal void Aim(Vector2 feet, Vector2 grip, Vector2 direction, Vector2 pointer, bool armed,
            bool rolling, bool behind)
        {
            playerMark.transform.position = feet + Vector2.up * .10f;
            playerMark.color = rolling ? new Color(.73f, .88f, 1f, .92f) : new Color(.92f, .63f, .96f, .65f);
            crosshair.enabled = armed;
            crosshair.transform.position = pointer;
            weapon.enabled = armed && !rolling;
            weapon.sortingOrder = behind ? 14 : 16;
            weapon.transform.position = grip;
            float angle = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg;
            weapon.transform.localRotation = Quaternion.Euler(0, 0, angle);
            weapon.flipY = direction.x < 0f;
            fingers.enabled = weapon.enabled && !behind;
            fingers.transform.position = grip;
            fingers.transform.localRotation = weapon.transform.localRotation;
        }

        internal void Burst(Vector2 origin, float progress, Color tint, float strength)
        {
            float opacity = (1f - progress) * strength;
            flash.enabled = opacity > .012f;
            flash.color = new Color(tint.r, tint.g, tint.b, opacity * Mathf.Pow(1f - progress, 3f) * .63f);
            for (int i = 0; i < burst.Length; i++)
            {
                float theta = i * 2.399963f + .18f * progress;
                float speed = 3.6f + i % 7 * .6f;
                var r = burst[i];
                r.enabled = opacity > .012f;
                r.color = new Color(tint.r, tint.g, tint.b, opacity);
                r.transform.position = origin + new Vector2(Mathf.Cos(theta), Mathf.Sin(theta)) * speed * progress;
                Fit(r, Vector2.one * (.12f + i % 4 * .13f) * (1f + progress));
            }
        }

        internal SpriteRenderer Make(string name, Sprite sprite, Vector2 point, int order)
        {
            var renderer = new GameObject(name).AddComponent<SpriteRenderer>();
            renderer.transform.SetParent(root, false);
            renderer.sprite = sprite;
            renderer.transform.position = point;
            renderer.sortingOrder = order;
            return renderer;
        }

        internal static void Fit(SpriteRenderer renderer, Vector2 size)
        {
            Vector3 bounds = renderer.sprite.bounds.size;
            renderer.transform.localScale = new Vector3(size.x / bounds.x, size.y / bounds.y, 1);
        }

        private static float Radius(int x, int y, int size) =>
            new Vector2(x + .5f - size * .5f, y + .5f - size * .5f).magnitude / (size * .5f);

        private Sprite Draw(int size, System.Func<int, int, Color> shade, Vector2? pivot = null)
        {
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false) {filterMode = FilterMode.Bilinear};
            var pixels = new Color[size * size];
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
                pixels[y * size + x] = shade(x, y);
            texture.SetPixels(pixels);
            texture.Apply();
            var sprite = Sprite.Create(texture, new Rect(0, 0, size, size), pivot ?? new Vector2(.5f, .5f), size,
                0, SpriteMeshType.FullRect);
            generated.Add(sprite);
            generated.Add(texture);
            return sprite;
        }

        internal void Dispose()
        {
            foreach (Object asset in generated)
                Object.Destroy(asset);
        }
    }
}

