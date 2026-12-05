using System;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace PupsGame
{
    public sealed class BirthdayCredits : MonoBehaviour
    {
        [Serializable]
        private sealed class Costume
        {
            public Sprite idle;
            public Sprite[] frames;
            public Sprite[] danceFrames;
        }

        [SerializeField] private Camera view;
        [SerializeField] private Light2D roomLight;
        [SerializeField] private SpriteRenderer chessTable;
        [SerializeField] private Sprite cake;
        [SerializeField] private Font font;
        [SerializeField] private AudioClip music;
        [SerializeField] private Costume[] costumes;

        private const string GameTitle = "Pupsis Adventure";
        private const float TitleHold = 10f;
        private const float TitleFade = 1.5f;
        private const float IntroDuration = TitleHold + TitleFade;
        private const float WalkOutAt = 136f;
        private const float ChangeViewAt = 147f;
        private const float SaluteAt = 156f;
        private const float MessageAt = 171f;
        private const float Duration = 180f;
        private static readonly Vector2 IndoorDoor = new(70f, -9.68f);
        private static readonly Vector2 OutsideDoor = new(3f, 3.34f);
        private static readonly Vector2 SkyCenter = new(-.72f, 8.25f);
        private static readonly Color Night = new(.42f, .51f, .77f);
        private static readonly Vector2[] DanceLightCenters =
        {
            new(73.6f, -5f), new(79f, -3.1f), new(71.4f, 3.95f)
        };

        private readonly struct Shot
        {
            internal readonly float time, zoom;
            internal readonly Vector2 focus;

            internal Shot(float time, float x, float y, float zoom)
            {
                this.time = time;
                this.zoom = zoom;
                focus = new Vector2(x, y);
            }
        }

        private static readonly Shot[] Shots =
        {
            new(0, 74, -4, 5.85f), new(11, 73.1f, -4.86f, 3.35f),
            new(29, 78.65f, -2.73f, 3.35f), new(46, 71.25f, 4.20f, 2.85f),
            new(65, 74.78f, -4.65f, 3.6f), new(83, 70.68f, 3.7f, 3.5f),
            new(101, 78.5f, -3f, 3.52f), new(118, 73.2f, -4.5f, 4.25f),
            new(WalkOutAt, 70.6f, -7.95f, 4.8f)
        };

        private static readonly (string title, string[] lines)[] Credits =
        {
            ("ПУПСЁЖ", new[] { "Финальные титры" }),
            ("ГЛАВНЫЕ ГЕРОИ", new[] { "Ксюша", "Курита" }),
            ("ДРУЗЬЯ", new[] { "Алиса Авриль", "Доктор Кто", "Патрик Джейн", "Чайная фея" }),
            ("МУМИ-ДОЛИНА", new[] { "Муми-тролль", "Фрекен Снорк", "Муми-мама", "Муми-папа",
                "Малышка Мю", "Снусмумрик" }),
            ("ШАХМАТНЫЙ ТУРНИР", new[] { "Арбенина", "Nyota", "Муми-папа" }),
            ("МУЗЫКА", new[] { "Fleur — Сегодня", "Диана Арбенина — Заново", "Moomin Music",
                "SergePavkinMusic", "Pathway to the Stars", "Wiggle Until You Giggle" }),
            ("ШАХМАТНЫЕ ФИГУРЫ", new[] { "Brian Provan (Arsonide)", "OpenGameArt · CC0 1.0" }),
            ("СПАСИБО", new[] { "Что были с нами!" })
        };

        private BirthdayDancer[] dancers;
        private BirthdayFireworks fireworks;
        private GUIStyle title, heading, line;
        private float startedAt;
        private AudioSource soundtrack;
        private readonly Light2D[] danceLights = new Light2D[DanceLightCenters.Length];
        private readonly float[] musicSamples = new float[512];
        private float roomIntensity, musicPulse;
        private float elapsed;

        public bool IsFinished => elapsed >= Duration;

        private void Start()
        {
            dancers = new BirthdayDancer[costumes.Length];
            for (int i = 0; i < costumes.Length; i++)
                dancers[i] = new BirthdayDancer(transform, i, costumes[i].idle, costumes[i].frames,
                    costumes[i].danceFrames);
            var dessert = new GameObject("Торт на шахматном столе").AddComponent<SpriteRenderer>();
            dessert.transform.SetParent(transform, false);
            Bounds table = chessTable.bounds;
            dessert.transform.position = new Vector2(table.center.x, Mathf.Lerp(table.min.y, table.max.y, .73f));
            dessert.transform.localScale = Vector3.one * (1.16f / cake.bounds.size.x);
            dessert.sortingOrder = chessTable.sortingOrder + 1;
            dessert.sprite = cake;
            fireworks = new BirthdayFireworks(transform, SkyCenter);
            soundtrack = gameObject.AddComponent<AudioSource>();
            soundtrack.clip = music;
            soundtrack.loop = true;
            soundtrack.volume = .30f;
            soundtrack.Play();
            roomIntensity = roomLight.intensity;
            for (int i = 0; i < danceLights.Length; i++)
            {
                var lamp = new GameObject("Светомузыка").AddComponent<Light2D>();
                lamp.transform.SetParent(transform, false);
                lamp.lightType = Light2D.LightType.Point;
                lamp.blendStyleIndex = roomLight.blendStyleIndex;
                lamp.pointLightInnerRadius = .55f;
                lamp.pointLightOuterRadius = 4.9f;
                danceLights[i] = lamp;
            }
            startedAt = Time.unscaledTime;
            Update();
        }

        private void Update()
        {
            if (dancers == null || IsFinished)
                return;
            float sceneTime = Time.unscaledTime - startedAt;
            if (sceneTime < IntroDuration)
                return;
            elapsed = Mathf.Min(Duration, sceneTime - IntroDuration);
            bool outside = elapsed >= ChangeViewAt;
            for (int i = 0; i < dancers.Length; i++)
            {
                if (outside)
                    dancers[i].Outside(elapsed - ChangeViewAt, OutsideDoor, elapsed - SaluteAt);
                else if (elapsed >= WalkOutAt)
                    dancers[i].Leave(elapsed - WalkOutAt, elapsed, IndoorDoor);
                else
                    dancers[i].Dance(elapsed);
            }
            Frame(outside);
            LightDancefloor();
            if (outside)
            {
                roomLight.color = Color.Lerp(Color.white, Night, Mathf.InverseLerp(0f, 6f, elapsed - ChangeViewAt));
                fireworks.Shade(view, Mathf.InverseLerp(0f, 7f, elapsed - ChangeViewAt));
                fireworks.Draw(elapsed - SaluteAt, MessageAt - SaluteAt);
            }
            if (elapsed >= Duration - 3f)
                soundtrack.volume = .30f * (1f - Mathf.InverseLerp(Duration - 3f, Duration, elapsed));
        }

        private void LightDancefloor()
        {
            float fade = 1f - Mathf.InverseLerp(WalkOutAt - 1.8f, WalkOutAt + 1.8f, elapsed);
            roomLight.intensity = Mathf.Lerp(roomIntensity, roomIntensity * .69f, fade);
            if (fade > 0f)
            {
                soundtrack.GetOutputData(musicSamples, 0);
                float power = 0f;
                foreach (float sample in musicSamples)
                    power += sample * sample;
                float level = Mathf.Clamp01(Mathf.Sqrt(power / musicSamples.Length) * 5f);
                float response = level > musicPulse ? 17f : 5f;
                musicPulse = Mathf.Lerp(musicPulse, level, 1f - Mathf.Exp(-response * Time.unscaledDeltaTime));
            }
            for (int i = 0; i < danceLights.Length; i++)
            {
                Light2D lamp = danceLights[i];
                lamp.enabled = fade > 0f;
                if (!lamp.enabled)
                    continue;
                float sweep = elapsed * .80f + i * 2.05f;
                lamp.transform.position = DanceLightCenters[i] +
                    new Vector2(Mathf.Sin(sweep) * 1.15f, Mathf.Cos(sweep * .86f) * .72f);
                lamp.color = Color.HSVToRGB(Mathf.Repeat(.84f + i * .24f + elapsed * .082f, 1f), .67f, 1f);
                lamp.intensity = fade * (.66f + musicPulse * .48f);
            }
        }

        private void Frame(bool outside)
        {
            Vector2 point;
            float zoom;
            float sidebar = SidebarOpacity();
            if (outside)
            {
                float rise = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0f, 17f, elapsed - ChangeViewAt));
                point = Vector2.Lerp(new Vector2(1.5f, 2.8f), new Vector2(.6f, 5.25f), rise);
                zoom = Mathf.Lerp(4.6f, 6.1f, rise);
            }
            else
            {
                int index = Shots.Length - 1;
                while (index > 0 && elapsed < Shots[index].time)
                    index--;
                Shot from = Shots[Mathf.Max(0, index - 1)], to = Shots[index];
                float pan = Mathf.SmoothStep(0f, 1f, (elapsed - to.time) / 3.6f);
                point = Vector2.Lerp(from.focus, to.focus, pan);
                zoom = Mathf.Lerp(from.zoom, to.zoom, pan);
            }
            view.orthographicSize = zoom;
            view.transform.position = new Vector3(point.x + view.aspect * zoom * .33f * sidebar,
                point.y, view.transform.position.z);
        }

        private float SidebarOpacity() => Mathf.InverseLerp(169f, 164f, elapsed);

        private void OnGUI()
        {
            if (Event.current.type != EventType.Repaint || dancers == null)
                return;
            float zoom = Mathf.Clamp(Screen.height / 780f, .46f, 2f);
            Matrix4x4 previous = GUI.matrix;
            GUI.matrix = Matrix4x4.Scale(new Vector3(zoom, zoom, 1f));
            float width = Screen.width / zoom, height = Screen.height / zoom;
            float sceneTime = Time.unscaledTime - startedAt;
            if (sceneTime < IntroDuration)
            {
                DrawTitle(width, height, sceneTime);
                GUI.matrix = previous;
                return;
            }
            float alpha = SidebarOpacity();
            if (alpha > 0f)
                DrawCredits(width, height, alpha);
            float blackout = Mathf.Max(1f - Mathf.InverseLerp(0f, 1.15f, elapsed),
                1f - Mathf.Clamp01(Mathf.Abs(elapsed - ChangeViewAt) / 1.1f));
            if (blackout > 0f)
                Fill(new Rect(0f, 0f, width, height), new Color(.045f, .032f, .08f, blackout));
            GUI.matrix = previous;
        }

        private void DrawTitle(float width, float height, float sceneTime)
        {
            var screen = new Rect(0f, 0f, width, height);
            Fill(screen, new Color(.045f, .032f, .08f));
            title ??= new GUIStyle(GUI.skin.label)
            {
                font = font, alignment = TextAnchor.MiddleCenter
            };
            title.fontSize = Mathf.Max(1, Mathf.FloorToInt(Mathf.Min(height * .115f, width * .074f)));
            float opacity = 1f - Mathf.SmoothStep(0f, 1f, (sceneTime - TitleHold) / TitleFade);
            title.normal.textColor = new Color(.98f, .92f, .86f, opacity);
            GUI.Label(screen, GameTitle, title);
        }

        private void DrawCredits(float width, float height, float opacity)
        {
            heading ??= new GUIStyle(GUI.skin.label)
            {
                font = font, fontSize = 14, alignment = TextAnchor.UpperLeft, wordWrap = true
            };
            line ??= new GUIStyle(heading) { fontSize = 13 };
            float panel = width * .33f;
            float left = width - panel;
            Fill(new Rect(left, 0, panel, height), new Color(.10f, .067f, .15f, .94f * opacity));
            Fill(new Rect(left, 0, 2f, height), new Color(.93f, .63f, .46f, .77f * opacity));
            heading.normal.textColor = new Color(1f, .73f, .53f, opacity);
            line.normal.textColor = new Color(.98f, .92f, .86f, opacity);
            float pad = Mathf.Min(panel * .095f, 42f);
            Rect clip = new(left + pad, 0f, panel - pad * 2f, height);
            GUI.BeginGroup(clip);
            float totalHeight = 0f;
            foreach (var section in Credits)
                totalHeight += 95f + section.lines.Length * 32f;
            float y = Mathf.Lerp(height * .71f, -totalHeight + height * .32f, Mathf.InverseLerp(0f, 165f, elapsed));
            foreach (var section in Credits)
            {
                GUI.Label(new Rect(0, y, clip.width, 42f), section.title, heading);
                y += 40f;
                foreach (string name in section.lines)
                {
                    GUI.Label(new Rect(0, y, clip.width, 32f), name, line);
                    y += 32f;
                }
                y += 55f;
            }
            GUI.EndGroup();
        }

        private static void Fill(Rect rect, Color tint)
        {
            Color before = GUI.color;
            GUI.color = tint;
            GUI.DrawTexture(rect, Texture2D.whiteTexture);
            GUI.color = before;
        }

        private void OnDestroy() => fireworks?.Dispose();
    }
}
