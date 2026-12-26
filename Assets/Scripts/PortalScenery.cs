using System;
using System.Collections.Generic;
using UnityEngine;
using Object = UnityEngine.Object;

namespace PupsGame
{
    internal sealed class PortalScenery : IDisposable
    {
        private readonly Transform root;
        private readonly Camera view;
        private readonly Sprite[] fairyFrames;
        private readonly List<Object> native = new();
        private readonly SpriteRenderer[] sky = new SpriteRenderer[3];
        private readonly SpriteRenderer[] dust = new SpriteRenderer[58];
        private readonly SpriteRenderer[] trail = new SpriteRenderer[13];
        private readonly SpriteRenderer fairy;
        private readonly Sprite diamond;
        private readonly Sprite glow;
        private readonly Sprite pixel;
        private readonly Sprite grain;
        private Vector2 fairyVelocity;
        private Vector2[] trailPoints = new Vector2[13];
        private float nextSample;

        internal PortalScenery(Transform parent, Camera camera, Sprite backdrop, Sprite[] flight)
        {
            root = parent;
            view = camera;
            fairyFrames = flight;
            pixel = Draw("Solid", 1, 1, (_, _) => Color.white);
            grain = Draw("Veined stone", 64, 32, (x, y) =>
            {
                float band = Mathf.Sin((x + y * 1.4f) * .6f + Mathf.Sin(x * .48f) * 2f);
                float a = Mathf.Abs(band) > .92f ? .38f : .05f + Hash(x, y) * .12f;
                return new Color(.77f, .67f, 1f, a);
            });
            diamond = Draw("Facet", 32, 32, (x, y) =>
            {
                float u = (x - 15.5f) / 16, v = (y - 15.5f) / 16;
                float d = Mathf.Abs(u) + Mathf.Abs(v);
                if (d > 1)
                    return Color.clear;
                float light = d > .8f ? .95f : u > .04f ? .5f : .78f;
                return new Color(light, light, light, 1);
            });
            glow = Draw("Glow", 32, 32, (x, y) =>
            {
                float r = new Vector2(x - 15.5f, y - 15.5f).magnitude / 15.5f;
                return new Color(1, 1, 1, Mathf.Pow(Mathf.Clamp01(1f - r), 2f));
            });
            for (int i = 0; i < sky.Length; i++)
                sky[i] = Paint(root, "Portal sky", backdrop, Vector2.zero, Vector2.one, Color.white, -100);
            for (int i = 0; i < dust.Length; i++)
                dust[i] = Paint(root, "Drifting mote", i % 11 == 0 ? diamond : glow, Vector2.zero, Vector2.one, Color.white, -38);
            fairy = Paint(root, "Tea fairy", fairyFrames[0], Vector2.zero, Vector2.one, Color.white, 14);
            for (int i = 0; i < trail.Length; i++)
                trail[i] = Paint(root, "Fairy light", glow, Vector2.zero, Vector2.one, Color.white, 12);
        }

        internal Transform MakePlatform(string label, Vector2 center, Vector2 size, Color tint)
        {
            var p = new GameObject(label).transform;
            p.SetParent(root, false);
            p.localPosition = center;
            bool upright = size.y > size.x;
            float length = upright ? size.y : size.x;
            float thickness = upright ? size.x : size.y;
            var art = new GameObject("Crystal edges").transform;
            art.SetParent(p, false);
            if (upright)
                art.localRotation = Quaternion.Euler(0, 0, 90);

            Color baseColor = Color.Lerp(new Color(.105f, .055f, .215f), tint, .22f);
            Paint(art, "Rock", pixel, Vector2.zero, new Vector2(length, thickness), baseColor, 0);
            float segment = Mathf.Min(3.8f, length);
            int chunks = Mathf.CeilToInt(length / segment);
            segment = length / chunks;
            for (int i = 0; i < chunks; i++)
            {
                float x = (i + .5f) * segment - length * .5f;
                Paint(art, "Marbling", grain, new Vector2(x, 0), new Vector2(segment, thickness), Color.white, 1)
                    .flipX = i % 2 == 1;
                if (length > 3)
                    Paint(art, "Facet", diamond, new Vector2(x, 0), new Vector2(.22f, thickness * .53f), tint, 2);
            }
            for (int side = -1; side <= 1; side += 2)
            {
                float lip = side * (thickness * .5f - .055f);
                Paint(art, "Stone edge", pixel, new Vector2(0, lip), new Vector2(length, .11f), tint, 2);
                Paint(art, "Reflected light", pixel, new Vector2(0, lip - side * .078f),
                    new Vector2(length, .04f), Color.Lerp(tint, Color.white, .37f), 2);
            }
            return p;
        }

        internal Transform MakeFacet(string label, Vector2 origin, Vector2[] outline, Color tint)
        {
            Vector2 min = outline[0];
            Vector2 max = min;
            foreach (Vector2 point in outline)
            {
                min = Vector2.Min(min, point);
                max = Vector2.Max(max, point);
            }

            Vector2 size = max - min;
            var rootObject = new GameObject(label).transform;
            rootObject.SetParent(root, false);
            rootObject.localPosition = origin;
            Color stone = Color.Lerp(new Color(.105f, .055f, .215f), tint, .24f);
            Sprite facet = Draw(label, Mathf.CeilToInt(size.x * 30), Mathf.CeilToInt(size.y * 30), (x, y) =>
            {
                Vector2 point = min + new Vector2(x + .5f, y + .5f) / 30f;
                bool inside = false;
                float nearest = float.PositiveInfinity;
                for (int i = 0; i < outline.Length; i++)
                {
                    Vector2 a = outline[i];
                    Vector2 b = outline[(i + 1) % outline.Length];
                    Vector2 side = b - a;
                    if ((a.y > point.y) != (b.y > point.y) &&
                        point.x < a.x + side.x * (point.y - a.y) / side.y)
                        inside = !inside;
                    float t = Mathf.Clamp01(Vector2.Dot(point - a, side) / side.sqrMagnitude);
                    nearest = Mathf.Min(nearest, (point - a - side * t).sqrMagnitude);
                }

                if (!inside)
                    return Color.clear;
                float top = Mathf.Lerp(outline[0].y, outline[1].y, point.x / size.x);
                if (top - point.y < .12f)
                    return Color.Lerp(tint, Color.white, .36f);
                if (nearest < .0036f)
                    return tint;
                float vane = Mathf.Sin(point.x * 4.6f + point.y * 10f + Mathf.Sin(point.x * 11f) * .55f);
                float light = (vane > .89f ? .28f : .06f) + .13f * Hash(x, y);
                return Color.Lerp(stone, tint, light);
            });
            Paint(rootObject, "Crystal face", facet, (min + max) * .5f, size, Color.white, 1);
            return rootObject;
        }

        internal SpriteRenderer MakeAnchor(Vector2 at, Color tint)
        {
            Paint(root, "Anchor base", diamond, at + Vector2.down * .58f, new Vector2(1.8f, .4f), tint, -1);
            Paint(root, "Anchor aura", glow, at, new Vector2(3.7f, 3.7f), new Color(tint.r, tint.g, tint.b, .54f), -2);
            return Paint(root, "Anchor crystal", diamond, at, new Vector2(.65f, 1.45f), tint, 4);
        }

        internal void MakeHub(Vector2 center, Color tint)
        {
            Paint(root, "Axis", diamond, center, Vector2.one * .78f, Color.Lerp(tint, Color.white, .3f), 3);
            Paint(root, "Axis aura", glow, center, Vector2.one * 2.6f, tint, -2);
        }

        internal void Decorate(float end)
        {
            for (int i = 0; i < end / 5 + 5; i++)
            {
                float x = i * 5.5f - 12f;
                float y = i % 2 == 0 ? -2.7f + Hash(i, 2) * 1.1f : 14.4f + Hash(i, 3) * 1.35f;
                var p = new Vector2(x + Hash(i, 8) * 3.5f, y);
                float h = .45f + Hash(i, 7) * 1.75f;
                var crystal = Paint(root, "Distant shard", diamond, p, new Vector2(h * .32f, h),
                    i % 3 == 0 ? new Color(.57f, .37f, .88f, .42f) : new Color(.37f, .19f, .56f, .65f), -12);
                crystal.transform.localRotation = Quaternion.Euler(0, 0, Hash(i, 9) * 64 - 32);
            }
        }

        internal SpriteRenderer MakeDoor(Vector2 threshold)
        {
            Sprite frame = Draw("Archway", 108, 160, (x, y) =>
            {
                float u = Mathf.Abs(x - 53.5f);
                float r = Arch(u, y);
                if (r > 49f || y < 5)
                    return Color.clear;
                if (r > 45f || r > 36.5f && r < 39f || y < 11)
                    return new Color(.98f, .72f, .95f);
                if (r > 38f)
                    return new Color(.44f, .20f, .61f);
                float ray = .5f + .5f * Mathf.Sin((x + y * .7f) * .059f + Mathf.Sin(y * .051f) * 5f);
                return Color.Lerp(new Color(.17f, .06f, .37f), new Color(.78f, .64f, 1f), ray);
            });
            Sprite panel = Draw("Sealed door", 108, 160, (x, y) =>
            {
                float u = Mathf.Abs(x - 53.5f);
                float r = Arch(u, y);
                if (r > 35 || y < 11)
                    return Color.clear;
                if (Mathf.Abs(u - 23) < 2 && y > 28 && y < 100 || u < 1 || r > 33)
                    return new Color(.68f, .39f, .72f);
                if (Mathf.Abs(x - 67) + Mathf.Abs(y - 63) < 5)
                    return new Color(1f, .78f, .63f);
                float bands = .54f + .27f * Mathf.Sin(x * .28f);
                return Color.Lerp(new Color(.17f, .07f, .27f), new Color(.45f, .23f, .5f), bands);
            });
            Vector2 center = threshold + Vector2.up * 2.08f;
            Paint(root, "Threshold aura", glow, center, new Vector2(9, 8), new Color(.76f, .45f, 1f, .8f), -4);
            Paint(root, "Door frame", frame, center, new Vector2(2.85f, 4.45f), Color.white, 3);
            return Paint(root, "Door leaf", panel, center, new Vector2(2.85f, 4.45f), Color.white, 4);
        }

        internal void OpenDoor(SpriteRenderer leaf, float amount)
        {
            float open = Mathf.SmoothStep(0, 1, amount);
            leaf.transform.localScale = new Vector3(2.85f * (1f - .97f * open), 4.45f, 1);
            leaf.color = new Color(1, 1, 1, 1f - open);
        }

        internal Vector2 FairyPosition => fairy.transform.position;

        internal void ResetFairy(Vector2 spawn)
        {
            fairy.transform.position = spawn + new Vector2(-1.8f, 1.0f);
            foreach (var mote in trail)
                mote.transform.position = fairy.transform.position;
            for (int i = 0; i < trailPoints.Length; i++)
                trailPoints[i] = fairy.transform.position;
            fairyVelocity = Vector2.zero;
        }

        internal void UpdateView(Vector2 player, int facing, int gravity, bool dash)
        {
            Vector2 camera = view.transform.position;
            float t = Time.time;
            float skyOffset = (6f - camera.y) * .32f;
            float height = (view.orthographicSize + Mathf.Max(2f, Mathf.Abs(skyOffset) + .2f)) * 2f;
            float width = Mathf.Max(height * 1.5f, view.orthographicSize * 2 * view.aspect + 3);
            float backgroundX = camera.x * .19f;
            int tile = Mathf.FloorToInt((backgroundX + width * .5f) / width);
            for (int i = 0; i < sky.Length; i++)
            {
                int index = tile + i - 1;
                sky[i].transform.position = new Vector3(camera.x + index * width - backgroundX,
                    camera.y + skyOffset);
                Fit(sky[i], new Vector2(width + .04f, height));
                sky[i].flipX = (index & 1) == 1;
            }
            for (int i = 0; i < dust.Length; i++)
            {
                float drift = .10f + Hash(i, 0) * .21f;
                float spread = view.orthographicSize * 2 * view.aspect + 3f;
                float x = Mathf.Repeat(Hash(i, 11) * spread - camera.x * drift + t * drift, spread) - spread * .5f;
                float y = Hash(i, 12) * 18f - 2.5f + Mathf.Sin(t * drift + i) * .55f;
                float s = .045f + Hash(i, 13) * .21f;
                dust[i].transform.position = new Vector2(camera.x + x, y);
                dust[i].transform.localScale = new Vector3(s, s, 1);
                dust[i].color = new Color(.82f, .6f, 1f, .25f + .55f * Mathf.Abs(Mathf.Sin(i + t * drift)));
            }
            Vector2 desired = player + new Vector2(-facing * 1.75f, -gravity * .65f + Mathf.Sin(t * 4) * .26f);
            fairy.transform.position = Vector2.SmoothDamp(fairy.transform.position, desired, ref fairyVelocity, .24f, dash ? 14f : 12f);
            fairy.sprite = fairyFrames[(int)(t * 11) % fairyFrames.Length];
            fairy.flipX = facing < 0;
            Fit(fairy, Vector2.one * .8f);
            if (t >= nextSample)
            {
                nextSample = t + .035f;
                for (int i = trailPoints.Length - 1; i > 0; i--)
                    trailPoints[i] = trailPoints[i - 1];
                trailPoints[0] = fairy.transform.position;
            }
            for (int i = 0; i < trail.Length; i++)
            {
                float s = 1f - i / (float)trail.Length;
                trail[i].transform.position = trailPoints[i] + Vector2.up * Mathf.Sin(t * 5 + i) * .10f;
                trail[i].transform.localScale = Vector3.one * (.17f + s * .37f);
                trail[i].color = new Color(.74f, 1f, .55f, s * .83f);
            }
        }

        private static float Arch(float x, float y) => new Vector2(x, Mathf.Max(0, y - 106)).magnitude;

        private static float Hash(int x, int y)
        {
            uint code = unchecked((uint)(x * 374761393 + y * 668265263));
            code = unchecked((code ^ (code >> 13)) * 1274126177);
            return ((code ^ (code >> 16)) & 0xffffff) / 16777215f;
        }

        private Sprite Draw(string label, int w, int h, Func<int, int, Color> shade)
        {
            var texture = new Texture2D(w, h, TextureFormat.RGBA32, false) { name = label, filterMode = FilterMode.Point };
            var pixels = new Color[w * h];
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                    pixels[y * w + x] = shade(x, y);
            texture.SetPixels(pixels);
            texture.Apply(false, true);
            var sprite = Sprite.Create(texture, new Rect(0, 0, w, h), new Vector2(.5f, .5f), h,
                0, SpriteMeshType.FullRect);
            native.Add(texture);
            native.Add(sprite);
            return sprite;
        }

        private static SpriteRenderer Paint(Transform parent, string label, Sprite sprite, Vector2 at,
            Vector2 size, Color tint, int order)
        {
            var r = new GameObject(label).AddComponent<SpriteRenderer>();
            r.transform.SetParent(parent, false);
            r.transform.localPosition = at;
            r.sprite = sprite;
            r.color = tint;
            r.sortingOrder = order;
            Fit(r, size);
            return r;
        }

        private static void Fit(SpriteRenderer renderer, Vector2 size)
        {
            Vector3 extent = renderer.sprite.bounds.size;
            renderer.transform.localScale = new Vector3(size.x / extent.x, size.y / extent.y, 1);
        }

        public void Dispose()
        {
            foreach (Object asset in native)
                Object.Destroy(asset);
        }
    }
}

