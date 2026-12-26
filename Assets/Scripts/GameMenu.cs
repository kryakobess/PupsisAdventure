using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace PupsGame
{
    [DefaultExecutionOrder(-1000)]
    internal sealed class GameMenu : MonoBehaviour
    {
        private enum Page { Home, Chapters, Difficulty, Pause, Settings, ConfirmStart, ConfirmLoad, ConfirmExit }

        private const string VolumeKey = "pups.audio.volume";
        private const string MutedKey = "pups.audio.muted";
        private const string WidthKey = "pups.display.width";
        private const string HeightKey = "pups.display.height";
        private const string FullscreenKey = "pups.display.fullscreen";
        private static readonly Color Ink = new(.062f, .046f, .10f);
        private static readonly Color Cream = new(.99f, .93f, .87f);
        private static readonly Color Pink = new(1f, .71f, .77f);
        private static readonly Vector2Int[] CommonResolutions =
        {
            new(960, 540), new(1280, 720), new(1600, 900), new(1920, 1080), new(2560, 1440)
        };
        private static readonly (string Title, string Scene)[] Chapters =
        {
            ("Квартирка", GameProgress.FirstLevel),
            ("ТАРДИС", "TardisQuest"),
            ("Космическая баталия", "TardisArcade"),
            ("Маленький Пурих", "Location04"),
            ("Коровкина Дорога", "ScooterRide"),
            ("Шахматный Турнир", "Location06"),
            ("На грани", "Location07"),
            ("Маски сорваны", "Location08"),
            ("Заново", "Location09"),
            ("Пупсеж", "Location10")
        };
        private readonly List<Vector2Int> resolutions = new();
        private Page page;
        private bool home, paused, muted, fullscreen;
        private float volume, previousTimeScale;
        private bool previousAudioPause;
        private int resolution;
        private (string Title, string Scene) selectedStart;
        private GameDifficulty selectedDifficulty;
        private string savedLevel, notice;
        private Font pixelFont;
        private GUIStyle title, heading, body, button, toggle;
        private Texture2D backdropShade;

        private static GameMenu instance;
        private static int blockInputFrame = -1;
        internal static bool BlocksGameplayInput => (instance != null && instance.paused) || blockInputFrame == Time.frameCount;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Install()
        {
            blockInputFrame = -1;
            var root = new GameObject("Game Menu");
            DontDestroyOnLoad(root);
            instance = root.AddComponent<GameMenu>();
        }

        private void Awake()
        {
            pixelFont = Resources.Load<Font>("Fonts/PressStart2P-Regular");
            volume = Mathf.Clamp01(PlayerPrefs.GetFloat(VolumeKey, 1f));
            muted = PlayerPrefs.GetInt(MutedKey, 0) != 0;
            ApplyAudio();
            if (PlayerPrefs.HasKey(WidthKey) && PlayerPrefs.HasKey(HeightKey))
                Screen.SetResolution(PlayerPrefs.GetInt(WidthKey), PlayerPrefs.GetInt(HeightKey),
                    PlayerPrefs.GetInt(FullscreenKey, 0) != 0);

            backdropShade = new Texture2D(64, 1) { wrapMode = TextureWrapMode.Clamp };
            for (int x = 0; x < backdropShade.width; x++)
            {
                var tint = Ink;
                tint.a = Mathf.Lerp(.98f, .08f, Mathf.SmoothStep(0f, 1f, x / 43f));
                backdropShade.SetPixel(x, 0, tint);
            }
            backdropShade.Apply();
            SceneManager.sceneLoaded += OnSceneLoaded;
        }

        private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            Resume();
            home = scene.name == GameProgress.MenuScene;
            page = home ? Page.Home : Page.Pause;
            savedLevel = GameProgress.SavedLevel;
            notice = null;
        }

        private void Update()
        {
            if (LocationTransition.IsActive || Keyboard.current?.escapeKey.wasPressedThisFrame != true)
                return;
            if (page == Page.Chapters || page == Page.Difficulty || page == Page.Settings ||
                page == Page.ConfirmStart || page == Page.ConfirmLoad || page == Page.ConfirmExit)
                Back();
            else if (paused)
                Resume();
            else if (!home)
            {
                var table = FindAnyObjectByType<ChessTable>();
                var player = FindAnyObjectByType<PlayerInteraction>();
                if ((table != null && table.IsBoardOpen) || (player != null && player.HandlesActivityEscape))
                    return;
                previousTimeScale = Time.timeScale;
                previousAudioPause = AudioListener.pause;
                Time.timeScale = 0f;
                AudioListener.pause = true;
                paused = true;
                page = Page.Pause;
                savedLevel = GameProgress.SavedLevel;
                notice = null;
            }
            blockInputFrame = Time.frameCount;
        }

        private void Resume()
        {
            if (!paused)
                return;
            paused = false;
            Time.timeScale = previousTimeScale;
            AudioListener.pause = previousAudioPause;
            blockInputFrame = Time.frameCount;
        }

        private void OpenSettings()
        {
            resolutions.Clear();
            foreach (Resolution option in Screen.resolutions)
            {
                var size = new Vector2Int(option.width, option.height);
                if (!resolutions.Contains(size))
                    resolutions.Add(size);
            }
            foreach (Vector2Int size in CommonResolutions)
                if (size.x <= Display.main.systemWidth && size.y <= Display.main.systemHeight && !resolutions.Contains(size))
                    resolutions.Add(size);
            var current = new Vector2Int(Screen.width, Screen.height);
            if (!resolutions.Contains(current))
                resolutions.Add(current);
            resolutions.Sort((a, b) => a.x == b.x ? a.y.CompareTo(b.y) : a.x.CompareTo(b.x));
            var preferred = new Vector2Int(PlayerPrefs.GetInt(WidthKey, current.x), PlayerPrefs.GetInt(HeightKey, current.y));
            resolution = resolutions.IndexOf(preferred);
            if (resolution < 0)
                resolution = resolutions.IndexOf(current);
            fullscreen = Screen.fullScreen;
            page = Page.Settings;
        }

        private void SaveDisplay()
        {
            Vector2Int size = resolutions[resolution];
            Screen.SetResolution(size.x, size.y, fullscreen);
            PlayerPrefs.SetInt(WidthKey, size.x);
            PlayerPrefs.SetInt(HeightKey, size.y);
            PlayerPrefs.SetInt(FullscreenKey, fullscreen ? 1 : 0);
            PlayerPrefs.Save();
        }

        private void ApplyAudio() => AudioListener.volume = muted ? 0f : volume;

        private void Back()
        {
            page = page switch
            {
                Page.ConfirmStart => Page.Difficulty,
                Page.Difficulty when selectedStart.Title != null => Page.Chapters,
                _ => home ? Page.Home : Page.Pause
            };
            blockInputFrame = Time.frameCount;
        }

        private void GoTo(string scene, bool saveCheckpoint = false, GameDifficulty? difficulty = null)
        {
            if (!LocationTransition.Load(scene, .4f, saveCheckpoint: saveCheckpoint, difficulty: difficulty))
                return;
            Back();
        }

        private void OnGUI()
        {
            if ((!home && !paused) || LocationTransition.IsActive)
                return;

            int previousDepth = GUI.depth;
            Matrix4x4 previousMatrix = GUI.matrix;
            GUI.depth = -500;
            float scale = Mathf.Min(Screen.width / 960f, Screen.height / 680f);
            GUI.matrix = Matrix4x4.Scale(new Vector3(scale, scale, 1f));
            float width = Screen.width / scale;
            float height = Screen.height / scale;
            var screen = new Rect(0f, 0f, width, height);
            if (home)
            {
                Fill(screen, new Color(.07f, .035f, .20f, .34f));
                GUI.DrawTexture(screen, backdropShade);
            }
            else
                Fill(screen, new Color(.035f, .024f, .068f, .79f));

            InitStyles();
            var panel = home ? new Rect(width * .066f, height * .50f - 230f, 410f, 460f)
                             : new Rect((width - 508f) * .5f, (height - 460f) * .5f, 508f, 460f);
            if (page == Page.Chapters)
                panel.width = 684f;
            if (page != Page.Home)
            {
                Fill(panel, new Color(.10f, .077f, .15f, .98f));
                Fill(new Rect(panel.x, panel.y, panel.width, 2f), Pink);
                panel = new Rect(panel.x + 30f, panel.y + 24f, panel.width - 60f, panel.height - 48f);
            }
            GUI.BeginGroup(panel);
            switch (page)
            {
                case Page.Home: DrawHome(panel.width); break;
                case Page.Chapters: DrawChapters(panel.width); break;
                case Page.Difficulty: DrawDifficulty(panel.width); break;
                case Page.Pause: DrawPause(panel.width); break;
                case Page.Settings: DrawSettings(panel.width); break;
                default: DrawConfirmation(panel.width); break;
            }
            GUI.EndGroup();
            if (Event.current.isMouse || Event.current.isKey || Event.current.type == EventType.ScrollWheel)
                Event.current.Use();
            GUI.depth = previousDepth;
            GUI.matrix = previousMatrix;
        }

        private void InitStyles()
        {
            if (button != null)
                return;
            body = new GUIStyle(GUI.skin.label)
            {
                font = pixelFont, fontSize = 12, wordWrap = true, normal = { textColor = Cream }
            };
            heading = new GUIStyle(body) { fontSize = 21 };
            title = new GUIStyle(heading) { fontSize = 23, wordWrap = false, normal = { textColor = Pink } };
            button = new GUIStyle(GUI.skin.label)
            {
                font = pixelFont, fontSize = 14, alignment = TextAnchor.MiddleLeft,
                padding = new RectOffset(16, 8, 0, 0),
                normal = { textColor = Cream }, hover = { textColor = Color.white }, active = { textColor = Pink }
            };
            toggle = new GUIStyle(GUI.skin.toggle) { font = pixelFont, fontSize = 12 };
        }

        private void DrawHome(float width)
        {
            GUI.Label(new Rect(0f, 4f, width, 66f), "Pupsis Adventure", title);
            Fill(new Rect(0f, 76f, 53f, 3f), Pink);
            float y = 110f;
            if (savedLevel != null && Row(width, ref y, "Продолжить"))
                GoTo(savedLevel);
            if (Row(width, ref y, "Новая игра"))
            {
                selectedStart = (null, GameProgress.FirstLevel);
                page = Page.Difficulty;
            }
            if (Row(width, ref y, "Выбрать главу"))
                page = Page.Chapters;
            if (Row(width, ref y, "Настройки"))
                OpenSettings();
            if (Row(width, ref y, "Выход"))
                Quit();
        }

        private void DrawChapters(float width)
        {
            GUI.Label(new Rect(0f, 6f, width, 42f), "Выбор главы", heading);
            const float gap = 16f;
            float columnWidth = (width - gap) / 2f;
            int rows = (Chapters.Length + 1) / 2;
            for (int i = 0; i < Chapters.Length; i++)
            {
                var chapter = Chapters[i];
                float x = i / rows * (columnWidth + gap);
                float y = 62f + i % rows * 52f;
                if (!DrawButton(new Rect(x, y, columnWidth, 44f), chapter.Title))
                    continue;

                selectedStart = chapter;
                page = Page.Difficulty;
                return;
            }

            if (DrawButton(new Rect(0f, 338f, columnWidth, 44f), "Назад"))
                Back();
        }

        private void DrawDifficulty(float width)
        {
            GUI.Label(new Rect(0f, 6f, width, 65f), "Выбор сложности", heading);
            float y = 75f;
            if (Row(width, ref y, "Нормальная"))
                ChooseDifficulty(GameDifficulty.Normal);
            GUI.Label(new Rect(16f, y - 1f, width - 16f, 65f),
                "Конфеты, звуковая отвёртка и помощь феи.", body);
            y += 62f;
            if (Row(width, ref y, "Сложная"))
                ChooseDifficulty(GameDifficulty.Hard);
            GUI.Label(new Rect(16f, y - 1f, width - 16f, 55f), "Исходные правила игры.", body);
            y += 62f;
            if (Row(width, ref y, "Назад"))
                Back();
        }

        private void ChooseDifficulty(GameDifficulty difficulty)
        {
            selectedDifficulty = difficulty;
            if (savedLevel == null)
                GoTo(selectedStart.Scene, saveCheckpoint: true, difficulty: difficulty);
            else
                page = Page.ConfirmStart;
        }

        private void DrawPause(float width)
        {
            GUI.Label(new Rect(0f, 6f, width, 42f), "Пауза", heading);
            float y = 61f;
            if (Row(width, ref y, "Вернуться в игру"))
                Resume();
            if (Row(width, ref y, "Сохраниться"))
            {
                bool saved = GameProgress.Save(SceneManager.GetActiveScene().name);
                savedLevel = GameProgress.SavedLevel;
                notice = saved ? "Начало текущего уровня сохранено." : "Не удалось сохранить игру.";
            }
            if (Row(width, ref y, "Загрузить последнее сохранение", savedLevel != null))
                page = Page.ConfirmLoad;
            if (Row(width, ref y, "Настройки"))
                OpenSettings();
            if (Row(width, ref y, "Выход"))
                page = Page.ConfirmExit;
            GUI.Label(new Rect(0f, y + 6f, width, 55f),
                notice ?? "Загрузка начнёт сохранённый уровень с начала.", body);
        }

        private void DrawSettings(float width)
        {
            GUI.Label(new Rect(0f, 6f, width, 40f), "Настройки", heading);
            GUI.Label(new Rect(0f, 62f, width, 30f), $"Громкость  {Mathf.RoundToInt(volume * 100f)}%", body);
            float newVolume = GUI.HorizontalSlider(new Rect(0f, 98f, width, 25f), volume, 0f, 1f);
            bool newMuted = GUI.Toggle(new Rect(0f, 126f, width, 24f), muted, "Выключить звук", toggle);
            if (newMuted != muted || newVolume != volume)
            {
                volume = newVolume;
                muted = newMuted;
                ApplyAudio();
                PlayerPrefs.SetFloat(VolumeKey, volume);
                PlayerPrefs.SetInt(MutedKey, muted ? 1 : 0);
                PlayerPrefs.Save();
            }
            GUI.Label(new Rect(0f, 172f, width, 28f), "Разрешение", body);
            if (DrawButton(new Rect(0f, 208f, 54f, 42f), "<"))
                resolution = (resolution + resolutions.Count - 1) % resolutions.Count;
            if (DrawButton(new Rect(width - 54f, 208f, 54f, 42f), ">"))
                resolution = (resolution + 1) % resolutions.Count;
            Vector2Int size = resolutions[resolution];
            GUI.Label(new Rect(76f, 213f, width - 152f, 32f), $"{size.x} × {size.y}", body);
            fullscreen = GUI.Toggle(new Rect(0f, 263f, width, 24f), fullscreen, "Полноэкранный режим", toggle);
            float y = 299f;
            if (Row(width, ref y, "Применить"))
            {
                SaveDisplay();
                Back();
            }
            if (Row(width, ref y, "Назад"))
                Back();
        }

        private void DrawConfirmation(float width)
        {
            string message = page switch
            {
                Page.ConfirmStart when selectedStart.Title == null => "Начать новую игру? Текущее сохранение будет заменено.",
                Page.ConfirmStart => $"Начать главу «{selectedStart.Title}»? Текущее сохранение будет заменено.",
                Page.ConfirmLoad => "Загрузить последнее сохранение? Текущий уровень будет закрыт.",
                _ => "Выйти в главное меню? Текущий уровень будет закрыт."
            };
            GUI.Label(new Rect(0f, 12f, width, 60f), message, body);
            float y = 92f;
            if (Row(width, ref y, "Подтвердить"))
            {
                if (page == Page.ConfirmStart)
                    GoTo(selectedStart.Scene, saveCheckpoint: true, difficulty: selectedDifficulty);
                else if (page == Page.ConfirmLoad && savedLevel != null)
                    GoTo(savedLevel);
                else if (page == Page.ConfirmExit)
                    GoTo(GameProgress.MenuScene);
            }
            if (Row(width, ref y, "Отмена"))
                Back();
        }

        private bool Row(float width, ref float y, string label, bool enabled = true)
        {
            var rect = new Rect(0f, y, width, 44f);
            y += 52f;
            return DrawButton(rect, label, enabled);
        }

        private bool DrawButton(Rect rect, string label, bool enabled = true)
        {
            bool hovered = enabled && rect.Contains(Event.current.mousePosition);
            Fill(rect, hovered ? new Color(.35f, .20f, .33f) : new Color(.17f, .12f, .23f));
            Fill(new Rect(rect.x, rect.y, 2f, rect.height), hovered ? Pink : new Color(.31f, .23f, .39f));
            bool wasEnabled = GUI.enabled;
            GUI.enabled = enabled;
            bool pressed = GUI.Button(rect, label, button);
            GUI.enabled = wasEnabled;
            return pressed;
        }

        private static void Fill(Rect rect, Color tint)
        {
            Color previous = GUI.color;
            GUI.color = tint;
            GUI.DrawTexture(rect, Texture2D.whiteTexture);
            GUI.color = previous;
        }

        private static void Quit()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        private void OnDestroy()
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
            Resume();
            Destroy(backdropShade);
            if (instance == this)
                instance = null;
        }
    }
}
