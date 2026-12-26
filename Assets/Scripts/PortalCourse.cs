using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace PupsGame
{
    public sealed class PortalCourse : MonoBehaviour
    {
        [SerializeField] private Camera view;
        [SerializeField] private Sprite backdrop;
        [SerializeField] private Sprite heroine;
        [SerializeField] private Sprite[] walking;
        [SerializeField] private PortalAirFrames airFrames;
        [SerializeField] private Sprite[] fairyFlight;
        [SerializeField] private Font font;
        [SerializeField] private string nextScene = "Location08";

        private sealed class Anchor
        {
            internal Vector2 Spawn;
            internal SpriteRenderer Lamp;
            internal string Title;
            internal string Hint;
        }

        private static readonly Color[] Colors =
        {
            new(.72f, .48f, .94f), new(.88f, .49f, .83f), new(.72f, .55f, 1f), new(.57f, .62f, 1f),
            new(.59f, .70f, 1f), new(.85f, .53f, .98f), new(.96f, .59f, .82f),
            new(.63f, .62f, .99f), new(.78f, .58f, 1f), new(.94f, .69f, 1f)
        };

        private readonly List<Anchor> anchors = new();
        private readonly List<(float start, float end, float floor, float roof)> chambers = new();
        private PortalRunner player;
        private PortalScenery scenery;
        private PhysicsMaterial2D surface;
        private SpriteRenderer door;
        private float edge;
        private float top;
        private float doorX;
        private int current;
        private float hintUntil;
        private float openingAt = -1f;
        private const float FairyCooldown = 120f;
        private bool fairyCanHelp;
        private float fairyReadyAt;
        private const float VoidBelow = -8.5f;
        private const float VoidAbove = 24f;
        private Vector2 cameraSpeed;
        private float normalViewSize;
        private GUIStyle heading;
        private GUIStyle caption;

        private Color Accent => Colors[Mathf.Max(0, anchors.Count - 1)];
        private bool NearDoor => Mathf.Abs(player.Position.x - doorX) < 1.45f &&
                                 Mathf.Abs(player.Position.y - .74f) < 1.35f;
        private bool NearFairy => fairyCanHelp && current + 1 < anchors.Count &&
                                  (player.Position - scenery.FairyPosition).sqrMagnitude <= 2.7f * 2.7f;

        private void Awake()
        {
            normalViewSize = view.orthographicSize;
            surface = new PhysicsMaterial2D("Portal stone") { friction = 0f, bounciness = 0f };
            scenery = new PortalScenery(transform, view, backdrop, fairyFlight);
            fairyCanHelp = GameProgress.IsNormal;
            var actor = new GameObject("Ksyusha");
            actor.transform.SetParent(transform, false);
            player = actor.AddComponent<PortalRunner>();
            player.SetUp(heroine, walking, airFrames, surface);
            BuildRoute();
            scenery.Decorate(doorX);
            player.Respawn(anchors[0].Spawn);
            SetCheckpoint(0);
            ResetFrame();
        }

        private void BuildRoute()
        {
            edge = -9;
            Checkpoint("Порог портала", "A / D или стрелки — движение   •   Пробел — прыжок", 19);
            Ledges((2.8f, 4.7f, 1.1f), (2.65f, 2.3f, 2.65f), (3.6f, 4.6f, .75f));
            Ramp(5.6f, 2.65f);
            Drop(2.3f, 2.65f, -.95f);
            Ledges((2.4f, 2.45f, .65f), (2.6f, 2.7f, 2.15f));
            Ferry(13.3f, 3.8f, 0, 6.5f, 2.7f);

            Checkpoint("Лиловые разломы", "Shift — рывок в воздухе.", 8);
            Ledges((6.7f, 3.1f, .1f), (2.55f, 2.45f, 1.85f), (7.05f, 3.7f, .35f));
            Rotor(10.8f, 3.4f, 0, 5.6f, 5.4f);
            Switchback();
            Ledges((6.85f, 3.8f, .55f), (3.0f, 2.2f, 2.15f));
            Rotor(10.9f, 4.6f, 0, 5.7f, 5.7f);

            Checkpoint("Изнанка", "F — сменить гравитацию.", 8);
            Ceiling(8.4f, 4.4f, 8.75f, 15.8f, -1.25f, 2.35f, true);
            Drop(2.25f, 3.55f, -1.65f);
            Ledges((2.45f, 2.6f, .3f), (6.55f, 3.9f, 0));
            Ceiling(10, 6.45f, 9.8f, 17.7f, .8f, 1.25f, true);
            Drop(2.25f, 3.25f, -2.05f);
            Ledges((2.45f, 4.1f, -.15f));
            Ceiling(10.5f, 4.7f, 11.2f, 12.2f, 1.15f, 0);
            InvertedCircuit(12.2f, 2.25f, false);

            Checkpoint("Дрейфующие острова", width: 8);
            Ferry(8.4f, 2.8f, 6.1f, 6.5f, 2.5f);
            Ledges((2.55f, 2.4f, 7.75f), (2.75f, 3.9f, 4.75f));
            Ferry(15.7f, 3.4f, -1.5f, 7f, 2.6f);
            Ledges((2.35f, 2.25f, .55f), (2.6f, 3.5f, 1.95f));
            Checkpoint("Высокая пристань", width: 7, height: 1.95f);
            Ferry(12.8f, 3.4f, 6.1f, 6.65f, 2.45f);
            Drop(2.55f, 3.3f, 1.15f);
            Ferry(15.2f, 3.8f, -.55f, 6.75f, 2.65f);
            Rotor(10.6f, 3.7f, 0, 5.65f, 5.35f);

            Checkpoint("Зеркальные шахты", "Пробел у стены — оттолкнуться.", 8);
            Shaft(12.5f);
            Ledges((6.85f, 4.6f, 0));
            Switchback();
            Ferry(11.7f, 4, 0, 6.3f, 2.35f);
            MirroredShaft(12.4f, 17.6f);
            Shaft(14.25f);

            Checkpoint("Оси вращения", width: 8);
            Rotor(10.8f, 2.85f, 1.05f, 5.4f, 5.45f);
            Ledges((2.4f, 2.3f, 2.3f), (3.2f, 3.75f, .5f));
            Rotor(11.35f, 3.45f, -.3f, 5.9f, 5.85f);
            Ferry(13.7f, 3.4f, 3.45f, 6.5f, 2.65f);
            Drop(2.35f, 3.2f, -.8f);
            Rotor(10.95f, 2.9f, .65f, 6.2f, 5.5f);
            Ledges((6.4f, 3.7f, 1.35f), (3.4f, 3.6f, -.65f));
            Rotor(10.95f, 3.8f, 0, 5.6f, 5.35f);
            InvertedCircuit(10.6f, -2.35f, true);

            Checkpoint("Складка времени", width: 8);
            Switchback();
            Ceiling(9.6f, 6.45f, 8.9f, 18.6f, .75f, -.95f, true);
            Ferry(12.7f, 3.8f, 3.4f, 6.4f, 2.55f);
            Drop(2.6f, 3.05f, -3.4f);
            Ferry(9.3f, 3.75f, 0, 6.35f, 2.5f);
            Checkpoint("Подножие шахты", width: 7.5f);
            Shaft(15f);
            Ceiling(9.7f, 4.7f, 10.5f, 16.1f, -1.35f, 0);

            Checkpoint("Последний свет", width: 8);
            Rotor(11.1f, 3.7f, .95f, 5.4f, 5.7f);
            Ceiling(9.8f, 6.55f, 9.2f, 16.9f, .6f, 2.4f, true);
            Drop(2.3f, 3f, -1.35f);
            Ferry(12.6f, 2.9f, 4.75f, 6.8f, 2.5f);
            Rotor(10.55f, 3.5f, 3.1f, 5.9f, 5.4f);
            Drop(2.5f, 3.2f, -3.15f);
            Ferry(9.95f, 6.8f, 0, 6.4f, 2.45f);
            InvertedCircuit(15.2f, -3.1f, false, true);
            Ledges((3.8f, 14, 0));
            doorX = edge - 8;
            door = scenery.MakeDoor(new Vector2(doorX, 0));
            Stone("Изнанка портала", edge + 1, edge + 2, -1, 5);
            Stone("Начало портала", -10, -9, -1, 5);
        }

        private void Checkpoint(string title, string hint = null, float width = 13f, float height = 0f)
        {
            float x = anchors.Count == 0 ? 0 : edge + 4;
            var anchor = new Anchor { Title = title, Hint = hint, Spawn = new Vector2(x, height + .76f) };
            anchors.Add(anchor);
            Ledge(width, height);
            anchor.Lamp = scenery.MakeAnchor(anchor.Spawn, Accent);
        }

        private void Ledges(params (float gap, float length, float height)[] steps)
        {
            foreach (var (gap, length, height) in steps)
            {
                edge += gap;
                Ledge(length, height);
            }
        }

        private void Ledge(float length, float height)
        {
            if (length < 5.1f)
                CrystalLedge(edge, length, height);
            else
                Stone("Каменная платформа", edge, edge + length, height - .65f, height);
            edge += length;
            top = height;
        }

        private void CrystalLedge(float left, float width, float height, float maxDepth = 2.55f)
        {
            float depth = Mathf.Min(maxDepth, Mathf.Lerp(2.55f, 1.2f, Mathf.InverseLerp(2.5f, 5.1f, width)));
            Facet("Кристальный уступ", new Vector2(left, height), new[]
            {
                new Vector2(0, 0), new Vector2(width, 0), new Vector2(width, -.48f),
                new Vector2(width * .67f, -depth), new Vector2(width * .31f, -depth * .76f),
                new Vector2(0, -.54f)
            });
        }

        private void Ramp(float width, float height)
        {
            float rise = height - top;
            Facet("Наклонная плита", new Vector2(edge, top), new[]
            {
                new Vector2(0, 0), new Vector2(width, rise),
                new Vector2(width, rise - .65f), new Vector2(0, -.65f)
            });
            edge += width;
            top = height;
        }

        private void Drop(float gap, float length, float height)
        {
            Stone("Низкий свод", edge - 3.2f, edge + .78f, top + 1.82f, top + 2.47f);
            edge += gap;
            Ledge(length, height);
        }

        private void Switchback()
        {
            float start = edge;
            float floor = top;
            chambers.Add((start - 2f, start + 19f, floor, floor + 12.9f));
            CrystalLedge(start + 2.55f, 2.95f, floor + 2.05f);
            CrystalLedge(start - 2.5f, 2.55f, floor + 4.3f, .7f);
            CrystalLedge(start + 4.45f, 2.9f, floor + 6.05f);
            CrystalLedge(start - 2.45f, 2.55f, floor + 8.6f, .62f);
            CrystalLedge(start + 5.45f, 2.85f, floor + 10.35f, .9f);

            // The lower fork ends inside the divider. It can be retraced via the low shelf.
            CrystalLedge(start + 9.35f, 2.65f, floor + 5.05f);
            Stone("Свод тупика", start + 9.8f, start + 12.55f, floor + 7.25f, floor + 7.9f);
            Stone("Вертикальная перегородка", start + 12.25f, start + 12.95f, VoidBelow + .3f, floor + 10.95f);
            edge = start + 11.5f;
            Ledge(2.2f, floor + 11.6f);
            Ledges((2.65f, 2.65f, floor + 8.4f), (3.6f, 2.9f, floor + 4.7f), (3.8f, 4.25f, 0));
        }

        private void Ceiling(float first, float gap, float second, float underside, float offset, float landing,
            bool alcove = false)
        {
            float roof = edge - 5.5f;
            Stone("Входная потолочная плита", roof, roof + first, underside, underside + .75f);
            if (alcove)
            {
                CrystalLedge(edge + 3.2f, 2.2f, top - 1.9f);
                CrystalLedge(edge + 9.8f, 2f, top - 3.3f);
            }
            roof += first + gap;
            float secondHeight = underside + offset;
            chambers.Add((edge - 3f, roof + second, Mathf.Min(top, landing), Mathf.Max(underside, secondHeight) + 1.15f));
            Stone("Выходная потолочная плита", roof, roof + second, secondHeight, secondHeight + .75f);
            edge = roof + second - 4.65f;
            Ledge(7, landing);
        }

        private void Facet(string label, Vector2 origin, Vector2[] outline)
        {
            Transform facet = scenery.MakeFacet(label, origin, outline, Accent);
            var collider = facet.gameObject.AddComponent<PolygonCollider2D>();
            collider.SetPath(0, outline);
            collider.sharedMaterial = surface;
        }

        private void Shaft(float height)
        {
            float left = edge + 3;
            float right = left + 4.65f;
            chambers.Add((edge - 3f, right + 5f, 0, height + 4.5f));
            Stone("Дно шахты", edge + 2, right + .55f, -.65f, 0);
            Stone("Левая стена шахты", left - .58f, left, 2.3f, height + 5.45f);
            Stone("Правая стена шахты", right, right + .58f, -.65f, height);
            edge = right + .58f;
            Ledge(3.8f, height);
            Ledges((3.05f, 2.5f, height - 3.25f), (3.55f, 2.65f, height - 7.3f),
                (3.7f, 2.85f, height - 10.25f), (3.45f, 4.4f, 0));
        }

        private void MirroredShaft(float depth, float ceiling)
        {
            float entry = edge;
            float left = entry + 11f;
            float right = left + 4.65f;
            float lowerCeiling = ceiling - depth;
            chambers.Add((entry - 5f, right + 14f, 0f, ceiling + 1.35f));
            CeilingPlate(entry - 5f, left - 3f, ceiling);
            CeilingPlate(left - 1f, right + .55f, ceiling);
            Stone("Левая стена зеркальной шахты", left - .58f, left,
                lowerCeiling - 5.45f, ceiling - 2.3f);
            Stone("Правая стена зеркальной шахты", right, right + .58f,
                lowerCeiling, ceiling + .65f);
            CeilingPlate(right + .58f, right + 15f, lowerCeiling);
            edge = right + 9.6f;
            Ledge(11f, 0f);
        }

        private void InvertedCircuit(float ceiling, float offset, bool rotorFirst, bool movingExit = false)
        {
            float start = edge;
            float shelfEnd = start + 5.8f;
            float middle = ceiling + offset;
            float exitCeiling = ceiling + offset * .32f;
            float firstGap = rotorFirst ? 10.4f : 12.8f;
            float secondGap = rotorFirst ? 13.8f : 10.4f;
            float middleStart = shelfEnd + firstGap;
            float middleEnd = middleStart + 4.15f;
            float exitStart = middleEnd + secondGap;
            chambers.Add((start - 5f, exitStart + (movingExit ? 13.5f : 6.6f), Mathf.Min(top, 0),
                Mathf.Max(ceiling, middle) + 1.35f));

            CeilingPlate(start - 3.25f, shelfEnd, ceiling);
            CeilingPlate(middleStart, middleEnd, middle);
            CeilingPlate(exitStart, exitStart + 7.25f, exitCeiling);
            if (rotorFirst)
            {
                MovingRotor(shelfEnd, middleStart, ceiling, middle, 5.9f, 6.15f, true);
                MovingDeck(middleEnd, exitStart, middle, exitCeiling, 6.8f, 2.65f, true);
            }
            else
            {
                MovingDeck(shelfEnd, middleStart, ceiling, middle, 6.45f, 2.65f, true);
                MovingRotor(middleEnd, exitStart, middle, exitCeiling, 6.15f, 6.1f, true);
            }

            edge = exitStart + 2.25f;
            if (movingExit)
            {
                edge = exitStart + 16.7f;
                MovingDeck(exitStart + 3.75f, edge, .95f, 0f, 6.8f, 2.6f, false);
            }
            Ledge(8.7f, 0f);
        }

        private void CeilingPlate(float from, float to, float underside) =>
            Stone("Зеркальная потолочная плита", from, to, underside, underside + .65f);

        private void Ferry(float gap, float length, float height, float duration, float deck)
        {
            MovingDeck(edge, edge + gap, top, height, duration, deck, false);
            edge += gap;
            Ledge(length, height);
        }

        private void MovingDeck(float left, float right, float entry, float exit, float seconds, float width, bool inverted)
        {
            float half = width * .5f;
            float offset = inverted ? .33f : -.33f;
            var start = new Vector2(left + half + .14f, entry + offset);
            var end = new Vector2(right - half - .14f, exit + offset);
            string label = inverted ? "Зеркальная парящая платформа" : "Парящая платформа";
            var platform = Stone(label, start.x - half, start.x + half, start.y - .32f, start.y + .32f);
            platform.gameObject.AddComponent<PortalPlatformMotion>().SetUp(start, end, seconds + .8f, 0, 1.15f);
        }

        private void Rotor(float gap, float length, float height, float duration, float span)
        {
            MovingRotor(edge, edge + gap, top, height, duration, span, false);
            edge += gap;
            Ledge(length, height);
        }

        private void MovingRotor(float left, float right, float entry, float exit, float seconds, float span, bool inverted)
        {
            float height = inverted ? Mathf.Max(entry, exit) + .22f : Mathf.Min(entry, exit) - .22f;
            var center = new Vector2((left + right) * .5f, height);
            scenery.MakeHub(center, Accent);
            string label = inverted ? "Зеркальная вращающаяся балка" : "Вращающаяся балка";
            var beam = Stone(label, center.x - span * .5f, center.x + span * .5f, center.y - .29f, center.y + .29f);
            beam.gameObject.AddComponent<PortalPlatformMotion>().SetUp(center, center, seconds, 55f, 0f);
        }

        private Collider2D Stone(string label, float from, float to, float bottom, float ceiling)
        {
            var size = new Vector2(to - from, ceiling - bottom);
            var center = new Vector2((from + to) * .5f, (bottom + ceiling) * .5f);
            var root = scenery.MakePlatform(label, center, size, Accent);
            var box = root.gameObject.AddComponent<BoxCollider2D>();
            box.sharedMaterial = surface;
            box.size = size;
            return box;
        }

        private void SetCheckpoint(int index)
        {
            current = index;
            anchors[index].Lamp.color = new Color(.84f, 1f, .75f);
            hintUntil = Time.time + (index == 0 ? 15 : 10);
        }

        private void Update()
        {
            if (GameMenu.BlocksGameplayInput)
                return;

            player.Locked = LocationTransition.IsActive || openingAt >= 0f;
            if (openingAt >= 0f)
            {
                float passage = Mathf.Clamp01((Time.time - openingAt) / .7f);
                scenery.OpenDoor(door, passage);
                if (passage >= 1f && !LocationTransition.IsActive)
                    if (!LocationTransition.Advance(nextScene, 1.05f))
                        openingAt = -1f;
                return;
            }
            if (player.Locked)
            {
                hintUntil = Time.time + 15f;
                return;
            }

            Vector2 p = player.Position;
            if (p.y < VoidBelow || p.y > VoidAbove)
            {
                player.Respawn(anchors[current].Spawn);
                ResetFrame();
                return;
            }
            if (player.Grounded && player.GravityDirection < 0 && current + 1 < anchors.Count)
            {
                Vector2 next = anchors[current + 1].Spawn;
                if (Mathf.Abs(p.x - next.x) < 4.2f && Mathf.Abs(p.y - next.y) < .82f)
                    SetCheckpoint(current + 1);
            }
            var keys = Keyboard.current;
            if (keys?.eKey.wasPressedThisFrame != true)
                return;

            if (NearDoor)
                openingAt = Time.time;
            else
                TryFairyTransfer();
        }

        private bool TryFairyTransfer()
        {
            if (!NearFairy || Time.time < fairyReadyAt)
                return false;

            SetCheckpoint(current + 1);
            player.Respawn(anchors[current].Spawn);
            ResetFrame();
            fairyReadyAt = Time.time + FairyCooldown;
            return true;
        }

        private Vector2 Frame(out float size)
        {
            Vector2 p = player.Position;
            size = normalViewSize;
            float y = Mathf.Clamp(4.8f + p.y * .53f, -1.1f, 15.2f);
            foreach (var (start, end, floor, roof) in chambers)
            {
                float blend = Mathf.Min(Mathf.InverseLerp(start - 4f, start, p.x),
                    Mathf.InverseLerp(end + 5f, end, p.x));
                if (blend <= 0f)
                    continue;

                float bottom = Mathf.Min(floor - 1.7f, p.y - 2.2f);
                float upper = Mathf.Max(roof, p.y + 2.2f);
                y = Mathf.Lerp(y, (upper + bottom) * .5f, blend);
                size = Mathf.Lerp(size, Mathf.Max(size, (upper - bottom) * .5f), blend);
                break;
            }
            return new Vector2(Mathf.Clamp(p.x + player.Facing * 2.6f, 2f, doorX - 1f), y);
        }

        private void ResetFrame()
        {
            cameraSpeed = Vector2.zero;
            Vector2 at = Frame(out float size);
            view.orthographicSize = size;
            view.transform.position = new Vector3(at.x, at.y, -20f);
            scenery.ResetFairy(player.Position);
        }

        private void LateUpdate()
        {
            Vector3 before = view.transform.position;
            Vector2 at = Vector2.SmoothDamp(before, Frame(out float size), ref cameraSpeed, .22f);
            view.orthographicSize = Mathf.Lerp(view.orthographicSize, size, 1f - Mathf.Exp(-Time.deltaTime * 5f));
            view.transform.position = new Vector3(at.x, at.y, before.z);
            scenery.UpdateView(player.transform.position, player.Facing, player.GravityDirection, player.Dashing);
        }

        private void OnGUI()
        {
            if (Event.current.type != EventType.Repaint)
                return;

            float scale = Mathf.Clamp(Screen.height / 720f, .75f, 2f);
            Matrix4x4 previous = GUI.matrix;
            GUI.matrix = Matrix4x4.Scale(new Vector3(scale, scale, 1));
            float width = Screen.width / scale;
            float height = Screen.height / scale;
            heading ??= NewStyle(17, new Color(.95f, .89f, 1f));
            caption ??= NewStyle(14, new Color(.89f, .77f, .97f));

            Panel(new Rect(22, 21, 350, 66), .86f);
            GUI.Label(new Rect(37, 29, 320, 26), anchors[current].Title, heading);
            for (int i = 0; i < anchors.Count; i++)
                Meter(new Rect(39 + 23 * i, 64, 16, 4), i <= current ? new Color(.95f, .66f, 1f) : new Color(.31f, .22f, .48f));

            string message = NearDoor && openingAt < 0f ? "E — открыть дверь"
                : Time.time < hintUntil ? anchors[current].Hint : null;
            if (NearFairy && !player.Locked && !NearDoor)
            {
                int seconds = Mathf.Max(0, Mathf.CeilToInt(fairyReadyAt - Time.time));
                string help = seconds == 0 ? "E — перенестись с феей"
                    : $"Фея восстановит силы через {seconds / 60}:{seconds % 60:00}";
                float box = Mathf.Min(width - 34, 670);
                float y = height - (message == null ? 72 : 124);
                Panel(new Rect((width - box) * .5f, y, box, 47), .91f);
                GUI.Label(new Rect((width - box) * .5f + 15, y, box - 30, 47), help, caption);
            }
            if (message != null)
            {
                float box = Mathf.Min(width - 34, 670);
                Panel(new Rect((width - box) * .5f, height - 72, box, 47), .91f);
                GUI.Label(new Rect((width - box) * .5f + 15, height - 72, box - 30, 47), message, caption);
            }
            GUI.matrix = previous;
        }

        private GUIStyle NewStyle(int size, Color color) => new(GUI.skin.label)
        {
            font = font,
            fontSize = size,
            alignment = TextAnchor.MiddleLeft,
            wordWrap = true,
            normal = { textColor = color }
        };

        private static void Panel(Rect rect, float opacity)
        {
            Meter(rect, new Color(.085f, .04f, .16f, opacity));
            Meter(new Rect(rect.x, rect.y, 2, rect.height), new Color(.67f, .37f, .89f));
        }

        private static void Meter(Rect rect, Color tint)
        {
            Color old = GUI.color;
            GUI.color = tint;
            GUI.DrawTexture(rect, Texture2D.whiteTexture);
            GUI.color = old;
        }

        private void OnDestroy()
        {
            scenery?.Dispose();
            if (surface != null)
                Destroy(surface);
        }
    }

    [DefaultExecutionOrder(-20)]
    internal sealed class PortalPlatformMotion : MonoBehaviour
    {
        private Rigidbody2D body;
        private Vector2 from;
        private Vector2 to;
        private float period;
        private float angle;
        private float pause;
        private float elapsed;
        private Vector2 displacement;
        private Quaternion rotationStep = Quaternion.identity;

        internal void SetUp(Vector2 start, Vector2 end, float seconds, float tilt, float dwell)
        {
            from = start;
            to = end;
            period = seconds;
            angle = tilt;
            pause = dwell;
            body = gameObject.AddComponent<Rigidbody2D>();
            body.bodyType = RigidbodyType2D.Kinematic;
            body.interpolation = RigidbodyInterpolation2D.Interpolate;
        }

        // MovePosition/MoveRotation do not retain a velocity for riders to read after contact.
        internal Vector2 CarryVelocity(Vector2 point)
        {
            Vector2 local = point - body.position;
            Vector2 rotated = rotationStep * local;
            return (displacement + rotated - local) / Time.fixedDeltaTime;
        }

        private void FixedUpdate()
        {
            elapsed += Time.fixedDeltaTime;
            float half = period * .5f;
            float phase = Mathf.Repeat(elapsed, period);
            float travel = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(pause, half, phase % half));
            if (angle == 0)
            {
                Vector2 destination = Vector2.Lerp(from, to, phase < half ? travel : 1f - travel);
                displacement = destination - body.position;
                body.MovePosition(destination);
            }
            else
            {
                float destination = Mathf.Sin(elapsed / period * Mathf.PI * 2f) * angle;
                rotationStep = Quaternion.Euler(0, 0, destination - body.rotation);
                body.MoveRotation(destination);
            }
        }
    }
}

