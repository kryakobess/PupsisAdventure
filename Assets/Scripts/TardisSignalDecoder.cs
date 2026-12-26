using UnityEngine;
using UnityEngine.InputSystem;

namespace PupsGame
{
    public sealed class TardisSignalDecoder : TardisPoweredInteractable
    {
        private const float Width = 648f;
        private const float Height = 435f;
        private const float DialRadius = 32f;
        private const int GraphWidth = 600;
        private const int GraphHeight = 208;
        private const int PhaseSteps = 12;
        private const int InitialPhase = 1;
        private const int InitialLengthIndex = 2;

        private static readonly (int Phase, int LengthIndex)[] TargetSettings = { (7, 5), (3, 1), (10, 6) };
        private static readonly int[] Wavelengths = { 92, 104, 116, 128, 144, 160, 180, 200 };
        private static readonly Rect Graph = new(24f, 83f, GraphWidth, GraphHeight);
        private static readonly Vector2 PhaseDial = new(76f, 339f);
        private static readonly Vector2 LengthDial = new(385f, 339f);
        private static readonly Rect CloseButton = new(480f, 386f, 144f, 29f);
        private static readonly Rect ScrewdriverButton = new(24f, 386f, 325f, 29f);

        private static readonly Color Brass = new(0.49f, 0.32f, 0.17f);
        private static readonly Color Cream = new(1f, 0.91f, 0.73f);
        private static readonly Color32 ReferenceColor = new(240, 183, 84, 255);
        private static readonly Color32 SignalColor = new(79, 244, 221, 255);
        private static readonly Color Muted = new(0.65f, 0.63f, 0.56f);

        private int phaseIndex = InitialPhase;
        private int lengthIndex = InitialLengthIndex;
        private (int Phase, int LengthIndex) Target => TargetSettings[PowerPanel.SignalIndex];
        internal bool HasDecodedSignal => PowerPanel != null && (phaseIndex, lengthIndex) == Target;

        private PlayerInteraction player;
        private Texture2D scopeTexture;
        private Color32[] scopePixels;
        private GUIStyle textStyle;

        internal void ResetTuning()
        {
            phaseIndex = InitialPhase;
            lengthIndex = InitialLengthIndex;
            if (scopeTexture != null)
                RedrawScope();
        }

        public override void Interact(PlayerInteraction interactor)
        {
            if (!Powered || player != null)
                return;

            if (scopeTexture == null)
            {
                scopeTexture = new Texture2D(GraphWidth, GraphHeight, TextureFormat.RGBA32, false)
                {
                    name = "TARDIS oscilloscope",
                    filterMode = FilterMode.Point,
                    wrapMode = TextureWrapMode.Clamp
                };
                scopePixels = new Color32[GraphWidth * GraphHeight];
                RedrawScope();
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

        private void OnDestroy()
        {
            if (scopeTexture != null)
                Destroy(scopeTexture);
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

            if (player == null)
                return;
            if (!Powered)
            {
                Close();
                return;
            }

            Mouse mouse = Mouse.current;
            if (mouse == null || !mouse.leftButton.wasPressedThisFrame)
                return;

            Vector2 pointer = PanelPointer(mouse);
            if (CloseButton.Contains(pointer))
            {
                Close();
                return;
            }
            if (HasDecodedSignal)
                return;
            if (PowerPanel.Screwdriver != null && ScrewdriverButton.Contains(pointer))
            {
                if (PowerPanel.Screwdriver.TryUse())
                {
                    (phaseIndex, lengthIndex) = Target;
                    RedrawScope();
                }
                return;
            }

            if (DialContains(PhaseDial, pointer))
                phaseIndex = (phaseIndex + 1) % PhaseSteps;
            else if (DialContains(LengthDial, pointer))
                lengthIndex = (lengthIndex + 1) % Wavelengths.Length;
            else
                return;

            RedrawScope();
        }

        private void RedrawScope()
        {
            var background = new Color32(8, 22, 23, 255);
            var grid = new Color32(19, 46, 47, 255);
            var axis = new Color32(31, 68, 67, 255);
            for (int y = 0; y < GraphHeight; y++)
            {
                for (int x = 0; x < GraphWidth; x++)
                {
                    scopePixels[y * GraphWidth + x] = y == GraphHeight / 2 ? axis
                        : x % 24 == 0 || (y - GraphHeight / 2) % 24 == 0 ? grid : background;
                }
            }

            // Draw the dashed reference first so the active signal stays legible at crossings.
            var (targetPhase, targetLength) = Target;
            Plot(Wavelengths[targetLength], targetPhase, ReferenceColor, dashed: true);
            Plot(Wavelengths[lengthIndex], phaseIndex, SignalColor, dashed: false);
            scopeTexture.SetPixels32(scopePixels);
            scopeTexture.Apply(updateMipmaps: false);
        }

        private void Plot(int wavelength, int phase, Color32 color, bool dashed)
        {
            int previous = WaveHeight(0, wavelength, phase);
            for (int x = 0; x < GraphWidth; x++)
            {
                int y = WaveHeight(x, wavelength, phase);
                if (!dashed || x % 16 < 9)
                {
                    int lower = Mathf.Min(previous, y);
                    int upper = Mathf.Max(previous, y) + 1;
                    for (int pixel = lower; pixel <= upper; pixel++)
                        scopePixels[pixel * GraphWidth + x] = color;
                }
                previous = y;
            }
        }

        private static int WaveHeight(int x, int wavelength, int phase) =>
            GraphHeight / 2 + Mathf.RoundToInt(70f * Mathf.Sin(2f * Mathf.PI * ((float)x / wavelength - (float)phase / PhaseSteps)));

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
            Label(new Rect(24f, 13f, 600f, 26f), $"ДЕШИФРАТОР  /  СИГНАЛ {PowerPanel.SignalProgress}", Cream, 20);
            Fill(new Rect(24f, 44f, 600f, 2f), Brass);
            Fill(new Rect(130f, 63f, 8f, 2f), ReferenceColor);
            Fill(new Rect(142f, 63f, 8f, 2f), ReferenceColor);
            Fill(new Rect(154f, 63f, 8f, 2f), ReferenceColor);
            Label(new Rect(170f, 55f, 100f, 20f), "ЭТАЛОН", ReferenceColor, 12);
            Fill(new Rect(380f, 63f, 32f, 2f), SignalColor);
            Label(new Rect(420f, 55f, 100f, 20f), "СИГНАЛ", SignalColor, 12);
            Fill(new Rect(Graph.x - 2f, Graph.y - 2f, Graph.width + 4f, Graph.height + 4f), Brass);
            GUI.color = Color.white;
            GUI.DrawTexture(Graph, scopeTexture);

            DrawDial(PhaseDial, "Сдвиг", phaseIndex, PhaseSteps, pointer);
            DrawDial(LengthDial, "Длина волны", lengthIndex, Wavelengths.Length, pointer);
            DrawCloseButton(pointer);
            if (HasDecodedSignal)
            {
                Label(new Rect(24f, 383f, 432f, 18f), "СИГНАЛ ЗАХВАЧЕН", SignalColor, 13);
                Label(new Rect(24f, 402f, 432f, 18f), "Верните питание центру управления", Cream, 10);
            }
            else if (PowerPanel.Screwdriver != null)
            {
                PowerPanel.Screwdriver.Draw(ScrewdriverButton, pointer, player.PixelFont);
                Label(new Rect(355f, 384f, 117f, 34f), "Совместите\nдве волны", Cream, 10);
            }
            else
                Label(new Rect(24f, 386f, 432f, 29f), "Совместите две волны", Cream, 14);

            GUI.matrix = previousMatrix;
            GUI.color = previousColor;
        }

        private static bool DialContains(Vector2 center, Vector2 pointer) =>
            (pointer - center).sqrMagnitude <= DialRadius * DialRadius;

        private void DrawDial(Vector2 center, string caption, int index, int steps, Vector2 pointer)
        {
            bool hovered = !HasDecodedSignal && DialContains(center, pointer);
            Disc(center + Vector2.up * 2f, DialRadius, new Color(0.06f, 0.045f, 0.035f));
            Disc(center, DialRadius, hovered ? ReferenceColor : Brass);
            Disc(center, 29f, new Color(0.16f, 0.12f, 0.09f));

            for (int step = 0; step < steps; step++)
            {
                float angle = step * 2f * Mathf.PI / steps;
                Vector2 direction = new(Mathf.Sin(angle), -Mathf.Cos(angle));
                Disc(center + direction * 25f, step == index ? 2f : 1.3f,
                    step == index ? SignalColor : Muted);
            }

            Disc(center, 21f, Brass);
            Disc(center, 18f, new Color(0.59f, 0.53f, 0.44f));
            Disc(center + Vector2.down, 16f, new Color(0.35f, 0.31f, 0.26f));
            Matrix4x4 previousMatrix = GUI.matrix;
            Quaternion rotation = Quaternion.Euler(0f, 0f, index * 360f / steps);
            GUI.matrix = previousMatrix * Matrix4x4.TRS(center, rotation, Vector3.one) * Matrix4x4.Translate(-center);
            Fill(new Rect(center.x - 2f, center.y - 16f, 4f, 13f), new Color(0.13f, 0.10f, 0.08f));
            Fill(new Rect(center.x - 1f, center.y - 15f, 2f, 9f), SignalColor);
            GUI.matrix = previousMatrix;

            Label(new Rect(center.x + 42f, center.y - 22f, 180f, 22f), caption, Cream, 12);
            Label(new Rect(center.x + 42f, center.y + 2f, 180f, 22f), $"{index + 1}/{steps}", SignalColor, 12);
        }

        private static void Disc(Vector2 center, float radius, Color color)
        {
            GUI.color = Color.white;
            var rect = new Rect(center.x - radius, center.y - radius, 2f * radius, 2f * radius);
            GUI.DrawTexture(rect, Texture2D.whiteTexture, ScaleMode.StretchToFill, true, 0f, color, 0f, radius);
        }

        private void DrawCloseButton(Vector2 pointer)
        {
            bool hovered = CloseButton.Contains(pointer);
            Plate(CloseButton, hovered ? new Color(0.33f, 0.22f, 0.13f) : new Color(0.18f, 0.13f, 0.09f), Brass);
            Label(CloseButton, "Выход / Esc", Cream, 12);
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
