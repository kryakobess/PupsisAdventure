using UnityEngine;
using UnityEngine.InputSystem;
using static PupsGame.TardisPowerCircuit;

namespace PupsGame
{
    public sealed class TardisPowerPanel : Interactable
    {
        private const float Width = 648f;
        private const float Height = 428f;
        private const float TileSize = 54f;
        private static readonly Rect Grid = new(189f, 91f, TileSize * Size, TileSize * Size);
        private static readonly Rect CloseButton = new(508f, 383f, 118f, 27f);
        private static readonly Rect ScrewdriverButton = new(22f, 383f, 330f, 27f);

        private static readonly Color Brass = new(0.49f, 0.32f, 0.17f);
        private static readonly Color Gold = new(1f, 0.75f, 0.37f);
        private static readonly Color Cream = new(1f, 0.91f, 0.73f);
        private static readonly Color Teal = new(0.34f, 0.97f, 0.87f);
        private static readonly Color Fault = new(1f, 0.47f, 0.38f);
        private static readonly Color Muted = new(0.65f, 0.63f, 0.56f);
        private static readonly Vector2[] Directions =
            { Vector2.down, Vector2.right, Vector2.up, Vector2.left };

        private readonly TardisPowerCircuit circuit = new();
        private PlayerInteraction player;
        private GUIStyle textStyle;
        private bool crewOperating;
        private TardisSignalDecoder decoder;
        internal TardisScrewdriver Screwdriver { get; private set; }
        private bool RouteToDecoder => decoder != null && !decoder.HasDecodedSignal;
        private bool CanSkipRouting => Screwdriver != null &&
            !(RouteToDecoder ? DecoderPowered : ControlCenterPowered);

        public override string Prompt => crewOperating ? null : base.Prompt;
        internal bool ControlCenterPowered => circuit.ControlCenterPowered;
        internal bool DecoderPowered => circuit.DecoderPowered;
        internal int SignalIndex { get; private set; }
        internal string SignalProgress => $"{SignalIndex + 1}/{TardisPowerCircuit.SignalCount}";

        private void Awake()
        {
            if (GameProgress.IsNormal)
            {
                Screwdriver = new TardisScrewdriver();
                decoder = FindAnyObjectByType<TardisSignalDecoder>();
            }
        }

        internal void PrepareSignal(int index)
        {
            circuit.SetSignal(index);
            SignalIndex = index;
        }

        internal void HandOffToCrew() => crewOperating = true;

        public override void Interact(PlayerInteraction interactor)
        {
            if (crewOperating || player != null)
                return;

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

        private void Update()
        {
            if (GameMenu.BlocksGameplayInput)
                return;

            var mouse = Mouse.current;
            if (player == null || mouse == null || !mouse.leftButton.wasPressedThisFrame)
                return;

            Vector2 pointer = PanelPointer(mouse);
            if (CloseButton.Contains(pointer))
            {
                Close();
                return;
            }
            if (CanSkipRouting && ScrewdriverButton.Contains(pointer))
            {
                if (Screwdriver.TryUse())
                    circuit.RoutePower(SignalIndex, RouteToDecoder);
                return;
            }

            if (Grid.Contains(pointer))
            {
                Vector2 offset = (pointer - Grid.position) / TileSize;
                circuit.RotateClockwise(Mathf.FloorToInt(offset.y) * Size + Mathf.FloorToInt(offset.x));
            }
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
            Vector2 pointer = Mouse.current != null ? PanelPointer(Mouse.current) : new Vector2(-1f, -1f);

            Plate(new Rect(0f, 0f, Width, Height), new Color(0.12f, 0.085f, 0.07f), Brass);
            Label(new Rect(22f, 13f, 604f, 26f), $"ЭНЕРГОСИСТЕМА  /  СИГНАЛ {SignalProgress}", Cream, 18);
            Fill(new Rect(22f, 44f, 604f, 2f), Brass);
            DrawStatus();
            DrawTerminals();
            for (int i = 0; i < Size * Size; i++)
                DrawTile(i, pointer);
            Label(new Rect(21f, 268f, 147f, 22f), "Клик: поворот", Cream, 10);
            Label(new Rect(21f, 290f, 147f, 20f), "90° по часовой", Muted, 10);
            Label(new Rect(21f, 323f, 147f, 20f), "Парные провода", Muted, 10);
            Label(new Rect(21f, 342f, 147f, 18f), "изолированы", Muted, 10);
            DrawCloseButton(pointer);
            if (CanSkipRouting)
                Screwdriver.Draw(ScrewdriverButton, pointer, player.PixelFont);

            GUI.color = previousColor;
            GUI.matrix = previousMatrix;
        }

        private void DrawStatus()
        {
            string status = circuit.BothConnected ? "Защита: соединены оба выхода"
                : circuit.DecoderPowered ? "Питание подано на левый дешифратор"
                : circuit.ControlCenterPowered ? "Питание подано в центр управления"
                : "Цепь разомкнута";
            Color color = circuit.BothConnected ? Fault : circuit.DecoderPowered ? Teal : Gold;
            Label(new Rect(22f, 51f, 604f, 24f), status, color, 13);
        }

        private void DrawTerminals()
        {
            Rect source = Terminal(2, 22f);
            Plate(source, new Color(0.23f, 0.15f, 0.08f), Brass);
            Label(new Rect(source.x, source.y + 3f, source.width, 20f), "ЯДРО", Gold, 15);
            Label(new Rect(source.x, source.y + 22f, source.width, 16f), "ИСТОЧНИК", Gold, 10);
            DrawSegment(new Vector2(source.xMax, source.center.y), new Vector2(Grid.xMin, source.center.y), true);
            DrawOutput(0, "ЦЕНТР", "УПРАВЛЕНИЯ", circuit.ControlCenterPowered);
            DrawOutput(Size - 1, "ДЕШИФРАТОР", "ЛЕВЫЙ ПУЛЬТ", circuit.DecoderPowered);
        }

        private static Rect Terminal(int row, float x) => new(x, Grid.y + row * TileSize + 5f, 147f, TileSize - 10f);

        private void DrawOutput(int row, string name, string caption, bool powered)
        {
            Rect output = Terminal(row, 479f);
            Color color = powered ? Teal : circuit.BothConnected ? Fault : Muted;
            DrawSegment(new Vector2(Grid.xMax, output.center.y), new Vector2(output.x, output.center.y), powered);
            Plate(output, new Color(0.10f, 0.15f, 0.14f), powered ? Teal : Brass);
            Fill(new Rect(output.x + 7f, output.y + 28f, 5f, 5f), color);
            Label(new Rect(output.x, output.y + 3f, output.width, 20f), name, color, 13);
            Label(new Rect(output.x + 14f, output.y + 22f, output.width - 14f, 16f), caption, color, 10);
        }

        private void DrawTile(int index, Vector2 pointer)
        {
            Rect tile = new(Grid.x + index % Size * TileSize, Grid.y + index / Size * TileSize, TileSize, TileSize);
            Rect plate = new(tile.x + 1f, tile.y + 1f, TileSize - 2f, TileSize - 2f);
            bool hovered = tile.Contains(pointer);
            Plate(plate, hovered ? new Color(0.27f, 0.21f, 0.16f) : new Color(0.17f, 0.15f, 0.14f), hovered ? Gold : Brass);
            Fill(new Rect(tile.x + 5f, tile.y + 5f, 3f, 3f), Brass);
            Fill(new Rect(tile.xMax - 8f, tile.yMax - 8f, 3f, 3f), Brass);
            TileKind kind = circuit.KindAt(index);
            DrawWire(tile.center, index, circuit.FirstWireAt(index), kind == TileKind.Elbow || kind == TileKind.Parallel);
            if (kind == TileKind.Parallel)
                DrawWire(tile.center, index, circuit.SecondWireAt(index), true);
        }

        private void DrawWire(Vector2 center, int index, int ports, bool bend)
        {
            bool live = circuit.IsLive(index, ports);
            Vector2 previousInner = center;
            for (int i = 0; i < Directions.Length; i++)
            {
                if ((ports & (1 << i)) == 0)
                    continue;

                Vector2 edge = center + Directions[i] * (TileSize * 0.5f);
                Vector2 inner = bend ? center + Directions[i] * (TileSize * 0.26f) : center;
                DrawSegment(edge, inner, live);
                if (previousInner != center)
                    DrawSegment(previousInner, inner, live);
                previousInner = inner;
            }
            if (!bend)
                Fill(new Rect(center.x - 3f, center.y - 3f, 6f, 6f), live ? Gold : Brass);
        }

        private static void DrawSegment(Vector2 from, Vector2 to, bool live)
        {
            Vector2 direction = to - from;
            float length = direction.magnitude;
            Matrix4x4 previous = GUI.matrix;
            Quaternion rotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg);
            GUI.matrix = previous * Matrix4x4.TRS(from, rotation, Vector3.one) * Matrix4x4.Translate(-from);
            Fill(new Rect(from.x - 2f, from.y - 4f, length + 4f, 8f),
                live ? new Color(0.43f, 0.27f, 0.09f) : new Color(0.07f, 0.05f, 0.04f));
            Fill(new Rect(from.x - 1f, from.y - 2f, length + 2f, 4f), live ? Gold : Brass);
            if (live)
                Fill(new Rect(from.x, from.y - 0.6f, length, 1.2f), Cream);
            GUI.matrix = previous;
        }

        private void DrawCloseButton(Vector2 pointer)
        {
            bool hovered = CloseButton.Contains(pointer);
            Plate(CloseButton, hovered ? new Color(0.33f, 0.22f, 0.13f) : new Color(0.18f, 0.13f, 0.09f), hovered ? Gold : Brass);
            Label(CloseButton, "Закрыть", Cream, 12);
            Label(new Rect(22f, 383f, 130f, 27f), "Esc — выход", Muted, 10);
        }

        private void Label(Rect rect, string text, Color color, int size)
        {
            GUI.color = Color.white;
            textStyle.fontSize = size;
            textStyle.normal.textColor = color;
            GUI.Label(rect, text, textStyle);
        }

        private static void Plate(Rect rect, Color fill, Color border)
        {
            Fill(rect, border);
            Fill(new Rect(rect.x + 2f, rect.y + 2f, rect.width - 4f, rect.height - 4f), fill);
        }

        private static void Fill(Rect rect, Color color)
        {
            GUI.color = color;
            GUI.DrawTexture(rect, Texture2D.whiteTexture);
        }
    }
}
