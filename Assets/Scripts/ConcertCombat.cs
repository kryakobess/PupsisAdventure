using System;
using System.Collections.Generic;
using UnityEngine;
using Random = UnityEngine.Random;

namespace PupsGame
{
    internal sealed class ConcertCombat
    {
        private static readonly Color Rose = new(1f, .31f, .69f);
        private static readonly Color Violet = new(.83f, .48f, 1f);
        private static readonly Color Sky = new(.39f, .86f, 1f);
        private static readonly Color Amber = new(1f, .66f, .33f);
        private static readonly Color Shot = new(.72f, 1f, .91f);
        private static readonly Color Mint = new(.42f, 1f, .70f);
        private const float HeroRadius = .20f;
        private const float CullMargin = 3.2f;
        private const float PatternSpacing = 3f;

        private enum Flight { Straight, Ribbon, Orb, Friendly }
        private struct Pellet
        {
            internal Flight Motion;
            internal SpriteRenderer Ink;
            internal Vector2 Position, Origin, Velocity;
            internal float Radius, Age, Lifetime, Wave, WavePhase;
            internal bool Finale;
        }
        private struct Laser
        {
            internal SpriteRenderer Ink, Core;
            internal float At, WarningEnds, Ends, Thickness;
            internal bool Vertical;
        }
        private struct Meteor
        {
            internal SpriteRenderer Mark, Falling;
            internal Vector2 Point;
            internal float At, Strike, Radius;
        }

        private readonly ConcertArt art;
        private readonly Rect floor;
        private readonly Vector2 stage;
        private readonly List<Pellet> pellets = new();
        private readonly List<Laser> lasers = new();
        private readonly List<Meteor> meteors = new();
        private readonly List<(float at, Action spawn)> upcoming = new();
        private readonly Stack<SpriteRenderer> dormant = new();
        private float time;

        internal ConcertCombat(ConcertArt art, Vector2 stage)
        {
            this.art = art;
            this.stage = stage;
            floor = art.Floor;
        }

        internal bool HeroHit { get; private set; }
        internal int BossHits { get; private set; }

        internal void Shoot(Vector2 origin, Vector2 direction) =>
            Spawn(Flight.Friendly, origin, direction * 18f, .105f, 2f, Shot);

        internal static Color AttackColor(int index) => index switch
        {
            0 => Rose, 1 => Amber, 2 => Sky, 3 => Violet, _ => Mint
        };

        internal void StartAttack(int index, Vector2 target, bool finale, Vector2 castPoint)
        {
            switch (index)
            {
                case 0: Ribbon(castPoint, target, finale); break;
                case 1: Orb(castPoint, target, finale); break;
                case 2: Lasers(finale); break;
                case 3: Rain(target); break;
                case 4: Claps(castPoint, target); break;
            }
        }

        private void Ribbon(Vector2 castPoint, Vector2 target, bool finale)
        {
            Vector2 toward = (target - castPoint).normalized;
            bool onStage = castPoint.y > floor.yMax;
            float diagonal = Mathf.Abs(castPoint.x) > 3.7f ? -Mathf.Sign(castPoint.x) * .56f
                : Random.value < .5f ? -.56f : .56f;
            Vector2 straight = onStage || toward.y <= 0f ? Vector2.down : Vector2.up;
            Vector2 heading = Random.Range(0, 3) switch
            {
                0 => straight,
                1 => new Vector2(diagonal, straight.y).normalized,
                _ => toward == Vector2.zero ? straight : toward
            };
            Vector2 sideways = new(-heading.y, heading.x);
            float wave = Random.value < .5f ? -1f : 1f;
            int count = finale ? 11 : 8;
            int width = finale ? 9 : 7;
            float pulseInterval = (finale ? .074f : .093f) * PatternSpacing;
            float laneSpacing = .255f * PatternSpacing;
            float phase = Random.value < .5f ? 0f : Mathf.PI * .5f;
            for (int pulse = 0; pulse < count; pulse++)
            {
                Schedule(pulse * pulseInterval, () =>
                {
                    for (int stripe = 0; stripe < width; stripe++)
                    {
                        float separation = (stripe - (width - 1) * .5f) * laneSpacing;
                        Spawn(Flight.Ribbon, castPoint + sideways * separation, heading * (finale ? 5f : 4.25f),
                            .15f, 4.7f, stripe % 2 == 0 ? Rose : Violet, wave * (finale ? 3.65f : 3.15f), wavePhase: phase);
                    }
                });
            }
        }

        private void Orb(Vector2 castPoint, Vector2 target, bool finale)
        {
            Vector2 aim = (target - castPoint).normalized;
            aim.x += Random.Range(-.3f, .3f);
            if (castPoint.y > floor.yMax)
                aim.y = Mathf.Min(-.28f, aim.y);
            aim = aim.sqrMagnitude > .001f ? aim.normalized : Vector2.down;
            Spawn(Flight.Orb, castPoint, aim * (finale ? 2.55f : 1.9f), .54f,
                Random.Range(3f, 7f), Amber, finale: finale);
        }

        private void Scatter(Vector2 at, bool finale)
        {
            int number = finale ? 43 : 31;
            float offset = Random.Range(0f, Mathf.PI * 2f);
            for (int i = 0; i < number; i++)
            {
                float radians = offset + i * Mathf.PI * 2 / number;
                Vector2 ray = new(Mathf.Cos(radians), Mathf.Sin(radians));
                float speed = (finale ? 6.8f : 5.05f) + i % 3 * .45f;
                Spawn(Flight.Straight, at, ray * speed, .145f, 4.6f, i % 2 == 0 ? Amber : Rose);
            }
        }

        private void Lasers(bool finale)
        {
            bool vertical = Random.value < .5f;
            QueueLanes(vertical, finale, 0f);
            if (finale)
                QueueLanes(!vertical, true, .86f);
        }

        private void QueueLanes(bool vertical, bool finale, float delay)
        {
            Schedule(delay, () =>
            {
                int count = vertical ? 11 : 7;
                int dangerous = vertical ? (finale ? 7 : 5) : (finale ? 5 : 3);
                float start = vertical ? floor.xMin : floor.yMin;
                float span = vertical ? floor.width : floor.height;
                var chosen = new HashSet<int>();
                while (chosen.Count < dangerous)
                    chosen.Add(Random.Range(0, count));

                foreach (int lane in chosen)
                {
                    float at = start + span / count * (lane + .5f + Random.Range(-.28f, .28f));
                    float thickness = finale ? .69f : .60f;
                    Vector2 centre = vertical ? new Vector2(at, floor.center.y) : new Vector2(floor.center.x, at);
                    Vector2 size = vertical ? new Vector2(thickness, floor.height) : new Vector2(floor.width, thickness);
                    var ink = Rent(art.Solid, centre, 2);
                    ConcertArt.Fit(ink, size);
                    var core = Rent(art.Solid, centre, 3);
                    ConcertArt.Fit(core, vertical ? new Vector2(.20f, floor.height) : new Vector2(floor.width, .20f));
                    core.enabled = false;
                    float warning = finale ? .88f : 1.13f;
                    lasers.Add(new Laser { Ink = ink, Core = core, At = at, WarningEnds = time + warning,
                        Ends = time + warning + .32f, Thickness = thickness, Vertical = vertical });
                }
            });
        }

        private void Rain(Vector2 target)
        {
            for (int group = 0; group < 5; group++)
            {
                Schedule(group * .23f, () =>
                {
                    for (int j = 0; j < 5; j++)
                    {
                        Vector2 point = j == 0 ? target + Random.insideUnitCircle * .95f :
                            new Vector2(Random.Range(floor.xMin + .4f, floor.xMax - .4f),
                                Random.Range(floor.yMin + .4f, floor.yMax - .4f));
                        point.x = Mathf.Clamp(point.x, floor.xMin + .35f, floor.xMax - .35f);
                        point.y = Mathf.Clamp(point.y, floor.yMin + .35f, floor.yMax - .35f);
                        float radius = Random.Range(.49f, .73f);
                        var mark = Rent(art.Warning, point, 1);
                        ConcertArt.Fit(mark, Vector2.one * radius * 2f);
                        var falling = Rent(art.Pellet, point, 9);
                        ConcertArt.Fit(falling, Vector2.one * radius * 1.92f);
                        falling.enabled = false;
                        meteors.Add(new Meteor { Point = point, Radius = radius, At = time, Strike = time + .91f,
                            Mark = mark, Falling = falling });
                    }
                });
            }
        }

        private void Claps(Vector2 castPoint, Vector2 target)
        {
            Vector2 heading = castPoint.y > floor.yMax ? Vector2.down : (target - castPoint).normalized;
            if (heading == Vector2.zero)
                heading = Vector2.down;
            Vector2 across = new(-heading.y, heading.x);
            float sway = Random.Range(-.10f, .10f);
            float angleSpacing = (2.24f / 19f) * PatternSpacing;
            for (int row = 0; row < 5; row++)
            {
                int wave = row;
                Schedule(.27f * PatternSpacing * row, () =>
                {
                    for (int i = -3; i <= 3; i++)
                    {
                        float theta = (i + wave % 2 * .5f) * angleSpacing + sway + Mathf.Sin(wave * .95f) * .032f;
                        Vector2 ray = heading * Mathf.Cos(theta) + across * Mathf.Sin(theta);
                        // Open the fan far enough from its centre to leave a gap on release.
                        Spawn(Flight.Straight, castPoint + ray * 2.5f, ray * (6.3f + wave * .18f), .15f, 4f,
                            wave % 2 == 0 ? Mint : Sky);
                    }
                });
            }
        }

        private void Spawn(Flight motion, Vector2 origin, Vector2 velocity, float radius, float lifetime, Color tint,
            float wave = 0f, bool finale = false, float wavePhase = 0f)
        {
            var image = Rent(motion == Flight.Friendly ? art.Diamond : art.Pellet, origin, motion == Flight.Friendly ? 16 : 19);
            bool smallEnemyShot = motion is Flight.Straight or Flight.Ribbon;
            // The visible energy is larger, while its collision core still fits the gaps.
            ConcertArt.Fit(image, Vector2.one * radius * (smallEnemyShot ? 5.6f : 2.8f));
            image.color = tint;
            pellets.Add(new Pellet { Motion = motion, Ink = image, Position = origin, Origin = origin,
                Velocity = velocity, Radius = radius, Lifetime = lifetime, Wave = wave, WavePhase = wavePhase, Finale = finale });
        }

        private void Schedule(float delay, Action spawn) => upcoming.Add((time + delay, spawn));

        internal void Step(float delta, Vector2 hero, bool targetable, bool shielded, Vector2 boss)
        {
            time += delta;
            HeroHit = false;
            BossHits = 0;
            // Play due cues chronologically, including a frame that crosses several cue times.
            while (true)
            {
                int next = -1;
                float earliest = float.PositiveInfinity;
                for (int i = 0; i < upcoming.Count; i++)
                {
                    float at = upcoming[i].at;
                    if (at <= time && at < earliest)
                    {
                        next = i;
                        earliest = at;
                    }
                }
                if (next < 0)
                    break;
                Action play = upcoming[next].spawn;
                upcoming.RemoveAt(next);
                play();
            }

            for (int i = pellets.Count - 1; i >= 0; i--)
            {
                Pellet pellet = pellets[i];
                Vector2 previous = pellet.Position;
                pellet.Age += delta;
                if (pellet.Motion == Flight.Ribbon)
                {
                    var axis = pellet.Velocity.normalized;
                    Vector2 sideways = new(-axis.y, axis.x);
                    pellet.Position = pellet.Origin + pellet.Velocity * pellet.Age +
                        sideways * pellet.Wave * (Mathf.Sin(pellet.Age * 2.72f + pellet.WavePhase) - Mathf.Sin(pellet.WavePhase));
                }
                else
                {
                    pellet.Position += pellet.Velocity * delta;
                    if (pellet.Motion == Flight.Orb)
                    {
                        Bounce(ref pellet.Position.x, ref pellet.Velocity.x, floor.xMin, floor.xMax, pellet.Radius);
                        if (pellet.Velocity.y > 0f)
                            Bounce(ref pellet.Position.y, ref pellet.Velocity.y, floor.yMin, floor.yMax, pellet.Radius);
                        else if (pellet.Position.y < floor.yMin + pellet.Radius)
                        {
                            pellet.Position.y = floor.yMin + pellet.Radius;
                            pellet.Velocity.y *= -1f;
                        }
                    }
                }

                bool remove = pellet.Age >= pellet.Lifetime || pellet.Position.x < floor.xMin - CullMargin ||
                    pellet.Position.x > floor.xMax + CullMargin || pellet.Position.y < floor.yMin - CullMargin ||
                    pellet.Position.y > stage.y + CullMargin;
                bool split = pellet.Motion == Flight.Orb && pellet.Age >= pellet.Lifetime;
                if (pellet.Motion == Flight.Friendly)
                {
                    if (PassesCircle(previous, pellet.Position, boss, pellet.Radius + (shielded ? 1.48f : .96f)))
                    {
                        BossHits++;
                        remove = true;
                    }
                }
                else if (!HeroHit && targetable && PassesCircle(previous, pellet.Position, hero, pellet.Radius + HeroRadius))
                {
                    HeroHit = true;
                    remove |= pellet.Motion != Flight.Orb;
                }

                if (remove)
                {
                    Pool(pellet.Ink);
                    pellets.RemoveAt(i);
                    if (split)
                        Scatter(pellet.Position, pellet.Finale);
                    continue;
                }
                pellet.Ink.transform.position = pellet.Position;
                if (pellet.Motion == Flight.Orb)
                {
                    float urgency = Mathf.InverseLerp(pellet.Lifetime - 1f, pellet.Lifetime, pellet.Age);
                    pellet.Ink.color = Color.Lerp(Amber, Color.white,
                        urgency * (.5f + .5f * Mathf.Sin(pellet.Age * 35f)) * .8f);
                }
                pellets[i] = pellet;
            }

            for (int i = lasers.Count - 1; i >= 0; i--)
            {
                Laser laser = lasers[i];
                if (time >= laser.Ends)
                {
                    Pool(laser.Ink);
                    Pool(laser.Core);
                    lasers.RemoveAt(i);
                    continue;
                }
                bool active = time >= laser.WarningEnds;
                float pulse = .5f + Mathf.Sin(time * 29f) * .5f;
                laser.Ink.color = active ? new Color(.23f, .76f, 1f, .88f) : new Color(.35f, .74f, 1f, .11f + pulse * .18f);
                laser.Core.enabled = active;
                laser.Core.color = new Color(.84f, .96f, 1f, .98f);
                float axis = laser.Vertical ? hero.x : hero.y;
                if (targetable && active && Mathf.Abs(axis - laser.At) < laser.Thickness * .5f + HeroRadius)
                    HeroHit = true;
            }

            for (int i = meteors.Count - 1; i >= 0; i--)
            {
                Meteor drop = meteors[i];
                float remaining = drop.Strike - time;
                if (remaining < -.23f)
                {
                    Pool(drop.Mark);
                    Pool(drop.Falling);
                    meteors.RemoveAt(i);
                    continue;
                }
                drop.Mark.color = new Color(.72f, .42f, 1f,
                    .43f + .45f * Mathf.Clamp01((time - drop.At) / (drop.Strike - drop.At)));
                if (remaining <= .33f)
                {
                    drop.Falling.enabled = true;
                    drop.Falling.transform.position = drop.Point + Vector2.up * Mathf.Max(0f, remaining / .33f * 5.8f);
                    drop.Falling.color = Color.Lerp(Violet, Color.white, Mathf.Clamp01(1f - remaining * 4f) * .9f);
                }
                if (targetable && remaining <= 0f && (hero - drop.Point).sqrMagnitude < Mathf.Pow(drop.Radius + HeroRadius, 2))
                    HeroHit = true;
            }
        }

        internal void DrawWarnings(Camera view, GUIStyle label, float uiScale)
        {
            if (Mathf.Sin(time * 35f) < -.15f)
                return;
            foreach (Laser beam in lasers)
            {
                if (time >= beam.WarningEnds)
                    continue;
                Vector2 world = beam.Vertical ? new Vector2(beam.At, floor.yMax + .31f)
                    : new Vector2(floor.xMin - .38f, beam.At);
                Vector3 point = view.WorldToScreenPoint(world);
                GUI.Label(new Rect(point.x / uiScale - 15f, (Screen.height - point.y) / uiScale - 19f, 30f, 38f), "!", label);
            }
        }

        internal void Clear()
        {
            foreach (Pellet pellet in pellets) Pool(pellet.Ink);
            foreach (Laser laser in lasers) { Pool(laser.Ink); Pool(laser.Core); }
            foreach (Meteor drop in meteors) { Pool(drop.Mark); Pool(drop.Falling); }
            pellets.Clear();
            lasers.Clear();
            meteors.Clear();
            upcoming.Clear();
        }

        private SpriteRenderer Rent(Sprite sprite, Vector2 at, int order)
        {
            if (!dormant.TryPop(out SpriteRenderer renderer))
                renderer = art.Make("Энергия", sprite, at, order);
            renderer.sprite = sprite;
            renderer.transform.position = at;
            renderer.sortingOrder = order;
            renderer.color = Color.white;
            renderer.enabled = true;
            return renderer;
        }

        private void Pool(SpriteRenderer renderer)
        {
            renderer.enabled = false;
            dormant.Push(renderer);
        }

        private static void Bounce(ref float coordinate, ref float speed, float min, float max, float radius)
        {
            if (coordinate < min + radius)
            {
                coordinate = min + radius;
                speed = Mathf.Abs(speed);
            }
            else if (coordinate > max - radius)
            {
                coordinate = max - radius;
                speed = -Mathf.Abs(speed);
            }
        }

        private static bool PassesCircle(Vector2 from, Vector2 to, Vector2 center, float radius)
        {
            Vector2 movement = to - from;
            float distance = movement.sqrMagnitude;
            float along = distance > .0000001f ? Mathf.Clamp01(Vector2.Dot(center - from, movement) / distance) : 0f;
            return (from + movement * along - center).sqrMagnitude <= radius * radius;
        }
    }
}

