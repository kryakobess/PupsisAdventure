using UnityEngine;

namespace PupsGame
{
    internal sealed class BirthdayDancer
    {
        private const int South = 0, West = 1, East = 2, North = 3;
        private const int Moominpappa = 9, Snorkmaiden = 10;

        private readonly struct Pose
        {
            internal readonly Vector2 step;
            internal readonly float lift, tilt;

            internal Pose(float x, float y, float lift, float tilt)
            {
                step = new Vector2(x, y);
                this.lift = lift;
                this.tilt = tilt;
            }
        }

        private sealed class Choreography
        {
            internal readonly string name;
            internal readonly Vector2 spot, gathering;
            internal readonly float height, duration, phase;
            internal readonly Pose[] poses;

            internal Choreography(string name, Vector2 spot, Vector2 gathering, float height, float duration, float phase,
                params Pose[] poses)
            {
                this.name = name;
                this.spot = spot;
                this.gathering = gathering;
                this.height = height;
                this.duration = duration;
                this.phase = phase;
                this.poses = poses;
            }
        }

        private static readonly Choreography[] Ensemble =
        {
            new("Ксюша", new(72.45f,-5.86f), new(-1.6f,-.55f), 1.56f, 2.4f, 0f,
                new(0,0,0,-8), new(.26f,.09f,.13f,4), new(.16f,.26f,.09f,17),
                new(-.23f,.20f,0,-9), new(-.4f,0,.17f,-14), new(-.14f,-.11f,0,4)),
            new("Курита", new(74.36f,-5.83f), new(-.35f,-.61f), 1.66f, 2.4f, 0f,
                new(0,0,0,7), new(-.27f,.09f,.09f,-11), new(-.18f,.24f,.04f,-14),
                new(.21f,.2f,.12f,10), new(.38f,0,0,13), new(.1f,-.08f,.09f,-5)),
            new("Алиса Авриль", new(70.25f,2.47f), new(-4.2f,1.2f), 1.67f, 2.05f,.14f,
                new(-.32f,0,0,-14), new(.03f,.17f,.22f,6), new(.39f,0,0,14),
                new(.27f,-.17f,.08f,-7), new(-.07f,-.02f,0,15), new(-.22f,-.16f,.10f,-6)),
            new("Доктор Кто", new(72.02f,2.78f), new(2.14f,-.43f), 1.76f, 2.75f,.08f,
                new(0,0,0,4), new(-.35f,.07f,0,-18), new(-.16f,.30f,.12f,-5),
                new(.32f,.29f,0,18), new(.22f,-.14f,.08f,6), new(0,-.08f,0,-11)),
            new("Патрик Джейн", new(71.55f,4.4f), new(3.51f,-.13f), 1.75f, 3.1f,.29f,
                new(0,0,0,-7), new(-.15f,-.07f,0,-12), new(.09f,.02f,.07f,7),
                new(.36f,.13f,0,13), new(.25f,.15f,.03f,-4)),
            new("Арбенина", new(69.92f,4.2f), new(-2.78f,.28f), 1.70f, 2.68f,.4f,
                new(-.22f,.04f,0,17), new(-.06f,0,.1f,-8), new(.26f,.05f,0,-16),
                new(.39f,.25f,.19f,-23), new(.09f,.22f,0,13), new(-.12f,-.11f,.07f,3)),
            new("Nyota", new(75.90f,-5.78f), new(4.77f,1.35f), 1.31f, 1.72f,.05f,
                new(-.35f,0,0,-9), new(-.18f,.12f,.34f,14), new(.1f,.25f,0,22),
                new(.34f,.05f,.27f,-14), new(.12f,-.14f,0,-15), new(-.16f,-.16f,.12f,6)),
            new("Муми-тролль", new(78.26f,-4.1f), new(-4.6f,2.08f), 1.72f, 2.85f,.04f,
                new(-.26f,0,0,-9), new(-.03f,.39f,.08f,13), new(.27f,.24f,0,7),
                new(.30f,-.12f,0,11), new(.08f,-.41f,.08f,-13), new(-.24f,-.24f,0,-7)),
            new("Муми-мама", new(76.98f,-2.41f), new(-3.04f,1.85f), 1.73f, 3.42f,.32f,
                new(-.21f,-.12f,0,-11), new(-.19f,.16f,0,-4), new(.09f,.3f,.08f,8),
                new(.31f,.12f,0,15), new(.13f,-.17f,0,4), new(-.13f,-.23f,.04f,-5)),
            new("Муми-папа", new(79.59f,-2.5f), new(5.96f,1.96f), 1.86f, 3.56f,.35f,
                new(-.24f,0,0,-12), new(-.15f,.12f,.11f,-23), new(.03f,.02f,0,2),
                new(.39f,.05f,0,17), new(.24f,-.14f,.13f,26), new(.07f,-.12f,0,3)),
            new("Фрекен Снорк", new(79.92f,-4.1f), new(-1.73f,1.45f), 1.70f, 2.85f,.49f,
                new(-.27f,0,0,-16), new(-.1f,.28f,.26f,11), new(.2f,.4f,0,19),
                new(.32f,-.03f,.09f,13), new(.04f,-.30f,.14f,-16), new(-.31f,-.21f,0,-5)),
            new("Малышка Мю", new(71.0f,-5.75f), new(.92f,-.48f), 1.24f, 1.38f,.38f,
                new(-.28f,0,0,-17), new(-.11f,.05f,.33f,28), new(.12f,.16f,.09f,17),
                new(.32f,.03f,0,-12), new(.17f,-.11f,.39f,-26), new(-.08f,-.09f,.08f,7)),
            new("Снусмумрик", new(72.9f,5.58f), new(4.51f,2.09f), 1.63f, 3.7f,.23f,
                new(-.35f,0,0,-10), new(-.11f,.11f,.03f,4), new(.13f,.18f,0,10),
                new(.39f,.05f,.055f,16), new(.12f,-.08f,0,0), new(-.17f,-.12f,.05f,-8)),
            new("Чайная фея", new(73.75f,-3.97f), new(.4f,1.8f), .88f, 2.55f,.22f,
                new(-.72f,0,1f,-31), new(-.31f,.47f,1.6f,-5), new(.51f,.24f,1.67f,27),
                new(.71f,-.3f,1.2f,36), new(.1f,-.52f,.72f,-15), new(-.5f,-.35f,.8f,-28))
        };

        private readonly Choreography dance;
        private readonly Sprite idle;
        private readonly Sprite[] frames;
        private readonly Sprite[] danceFrames;
        private readonly SpriteRenderer actor;
        private readonly Vector2[] indoorRoute;
        private readonly int index;
        private readonly float scale;
        private readonly float danceScale;

        internal BirthdayDancer(Transform parent, int index, Sprite idle, Sprite[] frames, Sprite[] danceFrames)
        {
            this.index = index;
            this.idle = idle;
            this.frames = frames;
            this.danceFrames = danceFrames;
            dance = Ensemble[index];
            actor = new GameObject(dance.name).AddComponent<SpriteRenderer>();
            actor.transform.SetParent(parent, false);
            actor.sprite = idle;
            scale = dance.height / idle.bounds.size.y;
            danceScale = dance.height / danceFrames[0].bounds.size.y;
            indoorRoute = BuildExitRoute(dance.spot);
        }

        internal void Dance(float seconds)
        {
            actor.enabled = true;
            float phrase = Mathf.Repeat(seconds / (dance.duration * .76f) + dance.phase, 1f);
            float beat = phrase * dance.poses.Length;
            int beatIndex = (int)beat;
            Pose from = dance.poses[beatIndex], to = dance.poses[(beatIndex + 1) % dance.poses.Length];
            float turn = Mathf.SmoothStep(0f, 1f, beat - beatIndex);
            Vector2 feet = dance.spot + Vector2.Lerp(from.step, to.step, turn);
            bool fairy = frames.Length == 6;
            actor.sprite = danceFrames[(int)(phrase * danceFrames.Length)];
            actor.flipX = index is Moominpappa or Snorkmaiden;
            float lift = Mathf.Lerp(from.lift, to.lift, turn) * (fairy ? 1f : .35f);
            float tilt = Mathf.Lerp(from.tilt, to.tilt, turn) * (actor.flipX ? -.28f : .28f);
            Position(feet, lift, tilt, Vector3.one * danceScale);
        }

        internal void Leave(float seconds, float danceTime, Vector2 door)
        {
            float start = index * .21f;
            if (seconds < start)
            {
                Dance(danceTime);
                return;
            }
            float progress = Mathf.InverseLerp(start, start + 7.6f, seconds);
            actor.enabled = progress < 1f;
            if (actor.enabled)
                WalkPath(indoorRoute, door, progress, seconds);
        }

        internal void Outside(float seconds, Vector2 door, float cheering)
        {
            float departure = .42f + .24f * index;
            actor.enabled = seconds >= departure;
            if (!actor.enabled)
                return;
            float time = Mathf.InverseLerp(departure, departure + 3.9f, seconds);
            if (time < 1f)
            {
                Vector2 firstStep = door + new Vector2(0f, -1.1f);
                bool onPath = time > .25f;
                Vector2 from = onPath ? firstStep : door;
                Vector2 to = onPath ? dance.gathering : firstStep;
                Vector2 position = Vector2.Lerp(from, to, onPath ? (time - .25f) / .75f : time * 4f);
                WalkPose(position, to - from, seconds);
                return;
            }
            float clapping = cheering >= 0f ? Mathf.Max(0f, Mathf.Sin(cheering * 4.7f + index * .63f)) : 0f;
            Draw(dance.gathering, clapping * .12f + (index == 13 ? .69f : 0f),
                Mathf.Sin(seconds * 3f + index) * clapping * 7f, North, clapping > .45f ? 1 : 0, seconds);
        }

        private void WalkPath(Vector2[] points, Vector2 door, float progress, float seconds)
        {
            float total = Vector2.Distance(points[^1], door);
            for (int j = 1; j < points.Length; j++)
                total += Vector2.Distance(points[j - 1], points[j]);
            float travelled = progress * total;
            for (int j = 1; j <= points.Length; j++)
            {
                Vector2 from = points[j - 1], to = j < points.Length ? points[j] : door;
                float length = Vector2.Distance(from, to);
                if (travelled <= length || j == points.Length)
                {
                    WalkPose(Vector2.Lerp(from, to, length > .001f ? travelled / length : 1f), to - from, seconds);
                    return;
                }
                travelled -= length;
            }
        }

        private void WalkPose(Vector2 position, Vector2 heading, float seconds)
        {
            int along = Mathf.Abs(heading.x) > Mathf.Abs(heading.y)
                ? (heading.x < 0 ? West : East) : (heading.y < 0 ? South : North);
            int stride = (int)(seconds * 7f) % 3 + 1;
            float step = Mathf.Sin(seconds * 23f + index);
            Draw(position, index == 13 ? .72f : Mathf.Abs(step) * .10f, step * 6f, along, stride, seconds);
        }

        private void Draw(Vector2 feet, float lift, float tilt, int direction, int frame, float time)
        {
            bool fairy = frames.Length == 6;
            bool directional = frames.Length == 16;
            actor.sprite = fairy ? frames[(int)(time * 11f) % frames.Length] : directional ? frames[direction * 4 + frame] : idle;
            actor.flipX = !directional && (index == Snorkmaiden ? direction == East : direction == West);
            float spring = Mathf.Clamp01(lift * 2.2f) * (fairy ? 0f : .08f);
            Position(feet, lift, tilt, new Vector3(scale * (1f - spring), scale * (1f + spring), 1f));
        }

        private void Position(Vector2 feet, float lift, float tilt, Vector3 size)
        {
            actor.transform.position = feet + Vector2.up * lift;
            actor.transform.rotation = Quaternion.Euler(0f, 0f, tilt);
            actor.transform.localScale = size;
            actor.sortingOrder = 1000 - Mathf.RoundToInt(feet.y * 256f) + (frames.Length == 6 ? 450 : 0);
        }

        private static Vector2[] BuildExitRoute(Vector2 spot)
        {
            if (spot.y > 1f)
                return new[] { spot, new Vector2(72.88f, 1.87f), new Vector2(72.88f, -.16f),
                    new Vector2(70.4f, -2.13f), new Vector2(70.1f, -7.94f) };
            if (spot.x > 76.4f)
                return new[] { spot, new Vector2(76.3f, -4.31f), new Vector2(76.04f, -6.62f),
                    new Vector2(70.49f, -7.55f), new Vector2(70.1f, -8.43f) };
            return new[] { spot, new Vector2(70.65f, -6.64f), new Vector2(70.1f, -8.43f) };
        }
    }
}
