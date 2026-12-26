using System;
using UnityEngine;
using UnityEngine.InputSystem;

namespace PupsGame
{
    public sealed class TardisTemporalConsole : TardisPoweredInteractable
    {
        [SerializeField] private TardisSignalDecoder decoder;
        [SerializeField] private DialogueLine[] pianoSignal;
        [SerializeField] private DialogueLine[] landingSignal;
        [SerializeField] private DialogueLine[] restoredSignal;

        private const float Width = 520f;
        private const float Height = 434f;
        private const float RingRadius = 75f;
        private const int GlyphSize = 5;
        private static readonly Rect ScrewdriverButton = new(98f, 401f, 324f, 25f);
        private static readonly Vector2 RingCenter = new(260f, 177f);
        private static readonly Color Brass = new(0.49f, 0.32f, 0.17f);
        private static readonly Color Cream = new(1f, 0.91f, 0.73f);
        private static readonly Color Teal = new(0.34f, 0.97f, 0.87f);
        private static readonly Color Fault = new(1f, 0.38f, 0.29f);
        private static readonly Color Muted = new(0.65f, 0.63f, 0.56f);
        private static readonly string[] ButtonGlyphs =
        {
            "..#.." + ".#.#." + "#.#.#" + ".#.#." + "..#..",
            "#..##" + "#..#." + "####." + "...#." + "...##",
            "#.#.#" + "#.#.#" + "#####" + "..#.." + "..#..",
            "###.." + "..#.." + "..###" + "....#" + "..###",
            "#.#.." + "###.." + ".#.#." + "..###" + "..#.#",
            "..#.." + ".###." + "#####" + "..#.." + ".#.#.",
            ".##.." + "#..#." + "..###" + "...#." + ".##..",
            "#.#.." + ".#..." + "..#.." + "...#." + "..#.#"
        };

        private readonly TardisTemporalSequence sequence = new();
        private PlayerInteraction player;
        private GUIStyle textStyle;
        private int lastKey = -1;
        private float feedbackUntil;
        private float dialogueAt;
        private bool fault;
        private bool finalSignalRead;
        private TardisEpilogue controlMenu;

        internal event Action<int> SignalRestored;

        private bool SignalAvailable => decoder != null && decoder.HasDecodedSignal;

        public override string Prompt => !Powered ? null
            : controlMenu != null ? "открыть управление"
            : sequence.Completed ? "прочитать восстановленный сигнал"
            : SignalAvailable ? "восстановить последовательность" : base.Prompt;

        internal void EnableControlMenu(TardisEpilogue owner) => controlMenu = owner;

        public override void Interact(PlayerInteraction interactor)
        {
            if (!Powered || player != null)
                return;

            if (controlMenu != null)
            {
                controlMenu.OpenControlMenu(interactor);
                return;
            }
            if (sequence.Completed)
            {
                ShowRestoredSignal(interactor);
                return;
            }
            if (!SignalAvailable)
            {
                base.Interact(interactor);
                return;
            }

            player = interactor;
            player.BeginActivity();
            player.SetActivityExit(null, Close);
        }

        protected override void OnDisable()
        {
            Close();
            base.OnDisable();
        }

        private void Close()
        {
            PlayerInteraction interactor = player;
            player = null;
            if (interactor != null)
                interactor.EndActivity();
        }

        private void ShowRestoredSignal(PlayerInteraction interactor)
        {
            int index = PowerPanel.SignalIndex;
            if (finalSignalRead)
            {
                interactor.TryShowDialogue(restoredSignal);
                return;
            }

            DialogueLine[] lines = index == 0 ? pianoSignal : index == 1 ? landingSignal : restoredSignal;
            if (!interactor.TryShowDialogue(lines, FinishSignal))
                FinishSignal();
        }

        private void FinishSignal()
        {
            int restoredCount = PowerPanel.SignalIndex + 1;
            if (restoredCount < TardisPowerCircuit.SignalCount)
                AdvanceSignal(restoredCount);
            else
                finalSignalRead = true;
            SignalRestored?.Invoke(restoredCount);
        }

        private void AdvanceSignal(int next)
        {
            PowerPanel.PrepareSignal(next);
            decoder.ResetTuning();
            sequence.SetSignal(next);
            lastKey = -1;
            fault = false;
            feedbackUntil = 0f;
        }

        private void Update()
        {
            if (GameMenu.BlocksGameplayInput)
                return;

            if (player == null)
                return;
            if (!Powered)
            {
                Close();
                return;
            }

            float now = Time.time;
            if (sequence.Completed)
            {
                if (now >= dialogueAt)
                {
                    PlayerInteraction interactor = player;
                    Close();
                    ShowRestoredSignal(interactor);
                }
                return;
            }

            Mouse mouse = Mouse.current;
            if (mouse == null || !mouse.leftButton.wasPressedThisFrame)
                return;

            Vector2 pointer = PanelPointer(mouse);
            if (PowerPanel.Screwdriver != null && ScrewdriverButton.Contains(pointer))
            {
                if (PowerPanel.Screwdriver.TryUse())
                {
                    sequence.Complete();
                    fault = false;
                    feedbackUntil = 0f;
                    ScheduleDialogue(now);
                }
                return;
            }
            if (fault && now < feedbackUntil)
                return;

            for (int key = 0; key < TardisTemporalSequence.LampCount; key++)
            {
                if (!ButtonRect(key).Contains(pointer))
                    continue;

                lastKey = key;
                fault = !sequence.Press(key);
                feedbackUntil = now + (fault ? 0.55f : 0.15f);
                if (sequence.Completed)
                    ScheduleDialogue(now);
                return;
            }
        }

        private void ScheduleDialogue(float now)
        {
            dialogueAt = now + 0.45f;
            player.SetActivityExit(null, null);
        }

        private static float Scale => Mathf.Min(Screen.width / (Width + 24f), Screen.height / (Height + 24f));

        private static Vector2 Origin(float scale) =>
            new((Screen.width - Width * scale) * 0.5f, (Screen.height - Height * scale) * 0.5f);

        private static Vector2 PanelPointer(Mouse mouse)
        {
            Vector2 pointer = mouse.position.ReadValue();
            pointer.y = Screen.height - pointer.y;
            float scale = Scale;
            return (pointer - Origin(scale)) / scale;
        }

        private void OnGUI()
        {
            if (GameMenu.BlocksGameplayInput && Event.current.type != EventType.Repaint)
                return;

            if (player == null || Event.current.type != EventType.Repaint)
                return;

            textStyle ??= new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter };
            textStyle.font = player.PixelFont;
            Matrix4x4 previousMatrix = GUI.matrix;
            Color previousColor = GUI.color;
            Fill(new Rect(0f, 0f, Screen.width, Screen.height), new Color(0.02f, 0.015f, 0.02f, 0.72f));
            float scale = Scale;
            GUI.matrix = Matrix4x4.TRS(Origin(scale), Quaternion.identity, new Vector3(scale, scale, 1f));

            Plate(new Rect(0f, 0f, Width, Height), new Color(0.12f, 0.085f, 0.07f));
            Label(new Rect(20f, 14f, 480f, 25f), $"ТЕМПОРАЛЬНЫЙ КОНТУР  /  {PowerPanel.SignalProgress}", Cream, 16);
            Fill(new Rect(24f, 45f, 472f, 2f), Brass);
            Label(new Rect(24f, 53f, 472f, 20f), "Пройдите круг против часовой стрелки", Cream, 12);

            bool showingFeedback = Time.time < feedbackUntil;
            DrawRing(fault && showingFeedback ? sequence.LampForKey(lastKey) : -1);
            Vector2 pointer = Mouse.current != null ? PanelPointer(Mouse.current) : new Vector2(-1f, -1f);
            for (int key = 0; key < TardisTemporalSequence.LampCount; key++)
                DrawButton(key, showingFeedback && key == lastKey, pointer);

            string status = sequence.Completed ? "Контур восстановлен"
                : fault && showingFeedback ? "Сбой. Начните заново"
                : "Выберите символ   /   Esc — выход";
            bool showScrewdriver = !sequence.Completed && PowerPanel.Screwdriver != null;
            Label(new Rect(20f, showScrewdriver ? 372f : 384f, 480f, 27f), status,
                sequence.Completed ? Teal : fault && showingFeedback ? Fault : Muted, 12);
            if (showScrewdriver)
                PowerPanel.Screwdriver.Draw(ScrewdriverButton, pointer, player.PixelFont);

            GUI.matrix = previousMatrix;
            GUI.color = previousColor;
        }

        private void DrawRing(int failedLamp)
        {
            Disc(RingCenter, 95f, Brass);
            Disc(RingCenter, 92f, new Color(0.09f, 0.13f, 0.13f));
            Disc(RingCenter, 58f, Brass);
            Disc(RingCenter, 55f, new Color(0.06f, 0.12f, 0.12f));

            float spacing = 2f * Mathf.PI / TardisTemporalSequence.LampCount;
            for (int lamp = 0; lamp < TardisTemporalSequence.LampCount; lamp++)
            {
                float angle = lamp * spacing;
                Vector2 center = RingPoint(angle);
                bool lit = sequence.IsLit(lamp);
                Disc(center, 13f, Brass);
                Disc(center, 10f, lamp == failedLamp ? Fault : lit ? Teal : new Color(0.12f, 0.28f, 0.26f));
                if (lit)
                    Disc(center - Vector2.one * 2f, 3f, Cream);

                DrawArrow(angle + spacing / 2f);
            }

            Label(new Rect(211f, 147f, 98f, 21f), "КОНТУР", Muted, 11);
            Label(new Rect(211f, 174f, 98f, 26f), $"{sequence.LitCount}/{TardisTemporalSequence.LampCount}", Teal, 17);
        }

        private static Vector2 RingPoint(float angle) =>
            RingCenter + RingRadius * new Vector2(Mathf.Sin(angle), -Mathf.Cos(angle));

        private static void DrawArrow(float angle)
        {
            Matrix4x4 previous = GUI.matrix;
            // The arrow points left in local space, toward decreasing lamp angles.
            Quaternion rotation = Quaternion.Euler(0f, 0f, angle * Mathf.Rad2Deg);
            GUI.matrix = previous * Matrix4x4.TRS(RingPoint(angle), rotation, Vector3.one);
            Fill(new Rect(-7f, -1f, 14f, 2f), Muted);
            for (int step = 1; step <= 4; step++)
            {
                Fill(new Rect(-7f + step, -1f - step, 2f, 2f), Muted);
                Fill(new Rect(-7f + step, -1f + step, 2f, 2f), Muted);
            }
            GUI.matrix = previous;
        }

        private static Rect ButtonRect(int key)
        {
            const int columns = 4;
            return new Rect(125f + key % columns * 72f, 290f + key / columns * 43f, 54f, 34f);
        }

        private void DrawButton(int key, bool selected, Vector2 pointer)
        {
            Rect rect = ButtonRect(key);
            bool hovered = !sequence.Completed && !(fault && Time.time < feedbackUntil) && rect.Contains(pointer);
            Plate(rect, selected || hovered ? new Color(0.39f, 0.26f, 0.14f) : new Color(0.20f, 0.15f, 0.11f));
            Color color = selected ? (fault ? Fault : Teal) : Cream;
            const float pixelSize = 3f;
            Vector2 corner = rect.center - Vector2.one * (GlyphSize * pixelSize / 2f);
            string glyph = ButtonGlyphs[key];
            for (int pixel = 0; pixel < glyph.Length; pixel++)
            {
                if (glyph[pixel] == '#')
                    Fill(new Rect(corner.x + pixel % GlyphSize * pixelSize,
                        corner.y + pixel / GlyphSize * pixelSize, pixelSize, pixelSize), color);
            }
        }

        private void Label(Rect rect, string text, Color color, int size)
        {
            GUI.color = Color.white;
            textStyle.fontSize = size;
            textStyle.normal.textColor = color;
            GUI.Label(rect, text, textStyle);
        }

        private static void Disc(Vector2 center, float radius, Color color)
        {
            GUI.color = Color.white;
            Rect rect = new(center.x - radius, center.y - radius, 2f * radius, 2f * radius);
            GUI.DrawTexture(rect, Texture2D.whiteTexture, ScaleMode.StretchToFill, true, 0f, color, 0f, radius);
        }

        private static void Plate(Rect rect, Color color)
        {
            Fill(rect, Brass);
            Fill(new Rect(rect.x + 2f, rect.y + 2f, rect.width - 4f, rect.height - 4f), color);
        }

        private static void Fill(Rect rect, Color color)
        {
            GUI.color = color;
            GUI.DrawTexture(rect, Texture2D.whiteTexture);
        }
    }

    internal sealed class TardisTemporalSequence
    {
        internal const int LampCount = 8;
        // Lamp 0 is at the top, and lamp indices increase clockwise.
        private static readonly int[][] ClockwiseLampByKey =
        {
            new[] { 3, 0, 6, 2, 7, 4, 1, 5 },
            new[] { 1, 6, 3, 0, 5, 7, 4, 2 },
            new[] { 6, 2, 0, 5, 3, 1, 7, 4 }
        };
        private int signalIndex;
        private int litMask;
        private int lastLamp;

        internal int LitCount { get; private set; }
        internal bool Completed => LitCount == LampCount;
        internal int LampForKey(int key) => ClockwiseLampByKey[signalIndex][key];
        internal bool IsLit(int lamp) => (litMask & (1 << lamp)) != 0;

        internal void Complete()
        {
            litMask = (1 << LampCount) - 1;
            LitCount = LampCount;
        }

        internal void SetSignal(int index)
        {
            signalIndex = index;
            Clear();
        }

        internal bool Press(int key)
        {
            int lamp = LampForKey(key);
            if (LitCount > 0 && lamp != (lastLamp + LampCount - 1) % LampCount)
            {
                Clear();
                return false;
            }

            litMask |= 1 << lamp;
            lastLamp = lamp;
            LitCount++;
            return true;
        }

        private void Clear()
        {
            litMask = 0;
            LitCount = 0;
        }
    }
}
