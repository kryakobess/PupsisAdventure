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
        private const float TitleBlinkAt = 18f;
        private const float DanceAt = 25f;
        private const float BurstDuration = 1.55f;
        private const float WalkOutAt = 110f;
        private const float ChangeViewAt = 121f;
        private const float MessageAt = 171f;
        private const float Duration = 180f;
        private static readonly Vector2 IndoorDoor = new(70f, -9.68f);
        private static readonly Vector2 OutsideDoor = new(3f, 3.34f);
        private static readonly Vector2 SkyCenter = new(-.72f, 8.25f);
        private static readonly Color Night = new(.42f, .51f, .77f);
        private static readonly Color TitleBackground = new(.045f, .032f, .08f);
        private static readonly Color DeepPink = new(1f, .29f, .61f);
        private static readonly Color PalePink = new(1f, .76f, .91f);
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
            new(DanceAt, 74.7f, -.15f, 7.25f),
            new(40f, 73.1f, -4.86f, 3.35f),
            new(55f, 78.65f, -2.73f, 3.35f),
            new(70f, 71.25f, 4.20f, 2.85f),
            new(85f, 74.7f, -.15f, 7.25f),
            new(WalkOutAt, 70.6f, -7.95f, 4.8f)
        };

        private static readonly (string title, string[] lines)[] Credits =
        {
            ("Pupsis Adventure", new[] { "❤❤❤❤❤❤❤❤❤" }),
            ("ГЛАВНЫЕ ГЕРОИ", new[] { "Ксюша", "Курита" }),
            ("ВНЕЗАПНЫЕ ДРУЗЬЯ", new[] { "Алиса Авриль", "Доктор Кто", "Патрик Джейн", "Чайная фея" }),
            ("ВНЕЗАПНЫЕ ВРАГИ", new[] { "Незнакомец (В лице Арбениной)", "Страшная Статуя", "Космические налетчики" }),
            ("ОБИТАТЕЛИ МУМИ-ДОЛИНЫ", new[] { "Муми-тролль", "Фрекен Снорк", "Муми-мама", "Муми-папа", "Малышка Мю"}),
            ("УЧАСТНИКИ ТУРНИРА", new[] { "Арбенина", "Nyota", "Муми-папа" }),
            ("МУЗЫКА", new[] { 
                "Мельница — Прощай",
                "Мельница - Прощай (минус)",
                "Диана Арбенина — Заново",
                "Moomin Music - 01",
                "Wiggle Until You Giggle",
                "Akuran - 180Db_ [130] (Intro Slowed)",
                "La Femme, Marlon Magnee, Saxa Goth - Sur La Planche 2013",
                "Akira Yamaoka - Ordinary Vanity",
                "No Chains Can Last Forever",
                "CA7RIEL & Paco Amoroso, PinkPantheress - Sexy Magic"
            }),
            ("ШАХМАТЫ", new[] { "Brian Provan (Arsonide)", "OpenGameArt · CC0 1.0" }),
            ("С Днем Рождения, Милая!", new[] { "Спасибо тебе за твой пупсеж" })
        };

        private BirthdayDancer[] dancers;
        private BirthdayFireworks fireworks;
        private GUIStyle title, heading, line;
        private double musicStartedAt = double.PositiveInfinity;
        private Texture2D burstGlow, burstRing;
        private AudioSource soundtrack;
        private readonly Light2D[] danceLights = new Light2D[DanceLightCenters.Length];
        private readonly float[] musicSamples = new float[512];
        private float roomIntensity, musicPulse;
        private float elapsed, lastOutdoorArrival;

        public bool IsFinished => elapsed >= Duration;

        private void Start()
        {
            dancers = new BirthdayDancer[costumes.Length];
            for (int i = 0; i < costumes.Length; i++)
            {
                dancers[i] = new BirthdayDancer(transform, i, costumes[i].idle, costumes[i].frames,
                    costumes[i].danceFrames);
                lastOutdoorArrival = Mathf.Max(lastOutdoorArrival, dancers[i].OutdoorArrivalTime);
            }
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
            burstGlow = CreateBurstTexture(false);
            burstRing = CreateBurstTexture(true);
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
        }

        private void Update()
        {
            if (dancers == null || IsFinished)
                return;
            if (double.IsPositiveInfinity(musicStartedAt))
            {
                if (LocationTransition.IsActive || AudioListener.pause)
                    return;
                musicStartedAt = AudioSettings.dspTime + .08;
                soundtrack.PlayScheduled(musicStartedAt);
            }
            elapsed = Mathf.Clamp((float)(AudioSettings.dspTime - musicStartedAt), 0f, Duration);
            if (elapsed < DanceAt)
                return;
            float danceTime = elapsed - DanceAt;
            float outdoorTime = elapsed - ChangeViewAt;
            float saluteTime = outdoorTime - lastOutdoorArrival;
            bool outside = outdoorTime >= 0f;
            for (int i = 0; i < dancers.Length; i++)
            {
                if (outside)
                    dancers[i].Outside(outdoorTime, OutsideDoor, saluteTime);
                else if (elapsed >= WalkOutAt)
                    dancers[i].Leave(elapsed - WalkOutAt, danceTime, IndoorDoor);
                else
                    dancers[i].Dance(danceTime);
            }
            Frame(outside);
            LightDancefloor();
            if (outside)
            {
                roomLight.color = Color.Lerp(Color.white, Night, Mathf.InverseLerp(0f, 6f, outdoorTime));
                fireworks.Shade(view, Mathf.InverseLerp(0f, 7f, outdoorTime));
                if (saluteTime >= 0f)
                    fireworks.Draw(saluteTime, MessageAt - ChangeViewAt - lastOutdoorArrival);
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
                musicPulse = Mathf.Lerp(musicPulse, level, 1f - Mathf.Exp(-response * Time.deltaTime));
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
            var screen = new Rect(0f, 0f, width, height);
            if (elapsed < DanceAt)
            {
                DrawTitle(screen);
            }
            else
            {
                float alpha = SidebarOpacity();
                if (alpha > 0f)
                    DrawCredits(width, height, alpha);
                float blackout = 1f - Mathf.Clamp01(Mathf.Abs(elapsed - ChangeViewAt) / 1.1f);
                if (blackout > 0f)
                    Fill(screen, new Color(TitleBackground.r, TitleBackground.g, TitleBackground.b, blackout));
                if (elapsed < DanceAt + BurstDuration)
                    DrawTitleBurst(screen, elapsed - DanceAt);
            }
            GUI.matrix = previous;
        }

        private void DrawTitle(Rect screen)
        {
            Fill(screen, TitleBackground);
            title ??= new GUIStyle(GUI.skin.label)
            {
                font = font, alignment = TextAnchor.MiddleCenter
            };
            title.fontSize = Mathf.Max(1, Mathf.FloorToInt(Mathf.Min(screen.height * .115f, screen.width * .054f)));
            float shimmer = .5f + .5f * Mathf.Cos(elapsed * 2.1f);
            float brightness = 1f;
            if (elapsed >= TitleBlinkAt)
            {
                float blinkTime = elapsed - TitleBlinkAt;
                float pulse = .5f + .5f * Mathf.Cos((blinkTime * 1.05f + blinkTime * blinkTime * .065f) * 2f * Mathf.PI);
                brightness = Mathf.Lerp(.11f, 1f, Mathf.SmoothStep(0f, 1f, pulse));
            }
            var glow = DeepPink;
            glow.a = .23f * brightness;
            DrawBurstTexture(burstGlow, screen.center, new Vector2(screen.width * .88f, screen.height * .48f), glow);
            Color text = Color.Lerp(DeepPink, PalePink, shimmer);
            text.a = brightness;
            title.normal.textColor = text;
            GUI.Label(screen, GameTitle, title);
        }

        private void DrawTitleBurst(Rect screen, float age)
        {
            float fade = 1f - Mathf.SmoothStep(0f, 1f, age / BurstDuration);
            float reach = screen.size.magnitude;
            var wash = DeepPink;
            wash.a = .84f * Mathf.Exp(-age * 5.6f);
            Fill(screen, wash);
            var core = PalePink;
            core.a = .89f * Mathf.Exp(-age * 3.5f);
            DrawBurstTexture(burstGlow, screen.center, Vector2.one * reach * (.32f + age * 1.8f), core);
            var wave = PalePink;
            wave.a = .82f * fade;
            DrawBurstTexture(burstRing, screen.center, Vector2.one * reach * (.045f + age * 1.95f), wave);

            for (int i = 0; i < 76; i++)
            {
                float angle = i * 2.399963f;
                Vector2 direction = new(Mathf.Cos(angle), Mathf.Sin(angle));
                float distance = reach * age * (.19f + i % 11 * .044f);
                Vector2 position = screen.center + direction * distance;
                float size = (3f + i % 6 * 2.1f) * fade;
                var tint = Color.Lerp(DeepPink, PalePink, i % 5 * .25f);
                tint.a = fade;
                Fill(new Rect(position.x - size * .5f, position.y - size * .5f, size, size), tint);
            }
        }

        private static Texture2D CreateBurstTexture(bool ring)
        {
            const int size = 96;
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp
            };
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float radius = (new Vector2(x, y) / (size - 1f) * 2f - Vector2.one).magnitude;
                float alpha = ring
                    ? 1f - Mathf.SmoothStep(0f, 1f, Mathf.Abs(radius - .82f) / .16f)
                    : 1f - Mathf.SmoothStep(0f, 1f, radius);
                texture.SetPixel(x, y, new Color(1f, 1f, 1f, alpha));
            }
            texture.Apply(false, true);
            return texture;
        }

        private static void DrawBurstTexture(Texture texture, Vector2 center, Vector2 size, Color tint)
        {
            Color before = GUI.color;
            GUI.color = tint;
            GUI.DrawTexture(new Rect(center - size * .5f, size), texture);
            GUI.color = before;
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
            float y = Mathf.Lerp(height * .71f, -totalHeight + height * .32f, Mathf.InverseLerp(DanceAt, 165f, elapsed));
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

        private void OnDestroy()
        {
            fireworks?.Dispose();
            Destroy(burstGlow);
            Destroy(burstRing);
        }
    }
}
