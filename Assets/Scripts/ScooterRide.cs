using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using static PupsGame.ScooterRideCourse;

namespace PupsGame
{
    public sealed class ScooterRide : MonoBehaviour
    {
        [SerializeField] private Shader sceneryShader;
        [SerializeField] private Texture2D nightForest, dawnForest, snowyForest;
        [SerializeField] private Sprite scooter, alice, ksyusha, cow, sheep, ramp;
        [SerializeField] private Font pixelFont;
        [SerializeField] private string nextScene = "Location06";
        [SerializeField] private DialogueLine[] endingDialogue =
        {
            new("Ксюша", "Снег... Когда мы выехали из леса, его ещё не было."),
            new("Алиса", "Вижу. Держись крепче, дорога может стать скользкой."),
            new("Ксюша", "Спасибо, что дождалась меня у ворот."),
            new("Алиса", "Хорошо, что ты выбралась. Давай посмотрим, куда приведёт эта дорога.")
        };
        private const float EndingDialogueTime = 200f;

        private const float HalfWidth = 1280f / 192f, HalfHeight = 720f / 192f;
        private const float RoadBottom = -2.67f, RoadTop = .13f, RoadCenter = (RoadBottom + RoadTop) / 2f;
        private const float StartSpeed = 4f, MaxSpeed = 11.4f, Acceleration = 1.4f;
        private const float JumpSeconds = .93f, MinRampJumpSeconds = 1.55f;
        private const float GapWidth = HalfWidth, RampY = RoadCenter, RampLaunchLead = .62f;
        private const float HorizontalSpeed = 2.65f;
        private const float SimulationStep = 1f / 120f;
        private const int MaxLives = 3;
        private static readonly Color WarningColor = new(1f, .68f, .27f);
        private static readonly int DistanceId = Shader.PropertyToID("_Distance");
        private static readonly int DawnId = Shader.PropertyToID("_Dawn");
        private static readonly int SnowId = Shader.PropertyToID("_Snow");

        private sealed class Obstacle
        {
            internal Hazard Kind;
            internal Transform View;
            internal float X;
            internal bool Consumed;
            internal bool RampUsed;
        }

        private readonly List<Obstacle> obstacles = new();
        private List<(float Time, Hazard Kind)> course;
        private Transform bike;
        private SpriteRenderer bikeShadow;
        private SpriteRenderer[] riders;
        private Sprite pixel;
        private HealingCandy candy;
        private Material scenery;
        private SceneBackgroundMusic music;
        private Vector2 position, velocity;
        private double elapsed;
        private float distance, speed, jumpRemaining, jumpLength, jumpHeight;
        private float invulnerability, restartIn, breakIn;
        private int nextEvent, lives;
        private bool rampJump, finished, endingStarted;
        private int dialogueIndex = -1;
        private GUIStyle hud, centered, dialogueStyle;

        private void Awake()
        {
            music = GetComponent<SceneBackgroundMusic>();
            pixel = Sprite.Create(Texture2D.whiteTexture, new Rect(0, 0, 1, 1), new Vector2(.5f, .5f), 1f);
            scenery = new Material(sceneryShader);
            scenery.SetTexture("_NightTex", nightForest);
            scenery.SetTexture("_DawnTex", dawnForest);
            scenery.SetTexture("_SnowTex", snowyForest);
            SpriteRenderer backdrop = Block(transform, "Scrolling road and forest", Vector2.zero,
                new Vector2(HalfWidth * 2, HalfHeight * 2), Color.white, -100);
            backdrop.sharedMaterial = scenery;

            bike = new GameObject("Alice and Ksyusha").transform;
            bike.SetParent(transform, false);
            riders = new[]
            {
                Visual(bike, "Scooter", scooter, Vector2.zero, 2),
                Visual(bike, "Alice", alice, new Vector2(.02f, .41f), 4, .744f),
                Visual(bike, "Ksyusha", ksyusha, new Vector2(-.53f, .43f), 3, .708f)
            };
            bikeShadow = Block(transform, "Scooter shadow", Vector2.zero, new Vector2(1.25f, .12f),
                new Color(.045f, .05f, .08f, .52f), -15);
            if (GameProgress.IsNormal)
                candy = new HealingCandy(transform, 85, .85f, .55f, 6f);
            ResetRide();
        }

        private void ResetRide()
        {
            foreach (Obstacle obstacle in obstacles)
                Destroy(obstacle.View.gameObject);
            obstacles.Clear();
            course = Build();
            elapsed = 0d;
            distance = jumpRemaining = jumpHeight = invulnerability = breakIn = restartIn = 0f;
            nextEvent = 0;
            lives = MaxLives;
            candy?.Reset();
            speed = StartSpeed;
            finished = rampJump = false;
            endingStarted = false;
            dialogueIndex = -1;
            position = new Vector2(-3.95f, RoadCenter);
            velocity = Vector2.zero;
            DrawRide();
        }

        private void Update()
        {
            if (GameMenu.BlocksGameplayInput)
                return;

            if (LocationTransition.IsActive)
                return;

            Keyboard keyboard = Keyboard.current;
            if (finished)
                return;
            if (lives == 0)
            {
                if ((restartIn -= Time.deltaTime) <= 0f)
                {
                    ResetRide();
                    music?.RestartTrack();
                }
                return;
            }

            bool showingDialogue = dialogueIndex >= 0;
            if (showingDialogue && keyboard != null && (keyboard.eKey.wasPressedThisFrame || keyboard.spaceKey.wasPressedThisFrame))
            {
                AdvanceEndingDialogue();
                if (finished)
                    return;
            }

            Vector2 input = showingDialogue || keyboard == null ? Vector2.zero : new Vector2(
                Axis(keyboard.dKey.isPressed || keyboard.rightArrowKey.isPressed,
                    keyboard.aKey.isPressed || keyboard.leftArrowKey.isPressed),
                Axis(keyboard.wKey.isPressed || keyboard.upArrowKey.isPressed,
                    keyboard.sKey.isPressed || keyboard.downArrowKey.isPressed));
            if (!showingDialogue && keyboard?.spaceKey.wasPressedThisFrame == true && jumpRemaining <= 0f)
                Jump(false);

            float remaining = Time.deltaTime;
            while (remaining > 0f && lives > 0)
            {
                float step = Mathf.Min(remaining, SimulationStep);
                Advance(step, input);
                remaining -= step;
            }
            if (!endingStarted && elapsed >= EndingDialogueTime && lives > 0)
            {
                endingStarted = true;
                AdvanceEndingDialogue();
            }
            DrawRide();
        }

        private void AdvanceEndingDialogue()
        {
            dialogueIndex++;
            while (endingDialogue != null && dialogueIndex < endingDialogue.Length &&
                   string.IsNullOrWhiteSpace(endingDialogue[dialogueIndex].Text))
                dialogueIndex++;
            if (endingDialogue == null || dialogueIndex >= endingDialogue.Length)
            {
                dialogueIndex = -1;
                finished = true;
                candy?.Hide();
                StartCoroutine(Depart());
            }
        }

        private IEnumerator Depart()
        {
            velocity = Vector2.zero;
            float departureSpeed = 0f;
            while (position.x < HalfWidth + 2.5f)
            {
                float dt = Time.deltaTime;
                departureSpeed = Mathf.MoveTowards(departureSpeed, 5.5f, 3f * dt);
                position.x += departureSpeed * dt;
                position.y = Mathf.MoveTowards(position.y, RoadCenter, .65f * dt);
                elapsed += dt;
                distance += speed * dt;
                DrawRide();
                yield return null;
            }
            LocationTransition.Advance(nextScene, 1.5f);
        }

        private static int Axis(bool positive, bool negative) => (positive ? 1 : 0) - (negative ? 1 : 0);

        private void Advance(float dt, Vector2 input)
        {
            elapsed += dt;
            while (nextEvent < course.Count && course[nextEvent].Time <= elapsed)
                Spawn(course[nextEvent++].Kind);

            invulnerability = Mathf.Max(0, invulnerability - dt);
            jumpRemaining = Mathf.Max(0, jumpRemaining - dt);
            float jumpProgress = jumpRemaining > 0f ? 1f - jumpRemaining / jumpLength : 0f;
            jumpHeight = Mathf.Sin(jumpProgress * Mathf.PI) * (rampJump ? 1.58f : 1.04f);
            breakIn = Mathf.Max(0f, breakIn - dt);
            if (breakIn <= 0f)
                speed = Mathf.MoveTowards(speed, MaxSpeed, Acceleration * dt);

            velocity = Vector2.MoveTowards(velocity, Vector2.Scale(input, new Vector2(HorizontalSpeed, 4.761f)), 19f * dt);
            position += dt * velocity;
            position.x = Mathf.Clamp(position.x, -5f, -1.65f);
            position.y = Mathf.Clamp(position.y, RoadBottom + .22f, RoadTop - .23f);
            float scroll = speed * dt;
            distance += scroll;

            for (int i = obstacles.Count - 1; i >= 0; i--)
            {
                Obstacle obstacle = obstacles[i];
                obstacle.X -= scroll;
                if (!obstacle.Consumed)
                    CheckCollision(obstacle);
                if (obstacle.X < -HalfWidth - GapWidth - 2f)
                {
                    Destroy(obstacle.View.gameObject);
                    obstacles.RemoveAt(i);
                }
            }
            if (candy != null)
            {
                Vector2 rider = position + Vector2.up * (jumpHeight + .30f);
                Vector2 spawn = new(HalfWidth - .4f, Mathf.Clamp(position.y + .32f, RoadBottom + .55f, RoadTop));
                if (candy.Tick(dt, lives, MaxLives, rider, spawn, Vector2.left * speed * .62f))
                    lives++;
            }
        }

        private void CheckCollision(Obstacle obstacle)
        {
            float localX = position.x - obstacle.X;
            if (obstacle.Kind == Hazard.Ribbon)
            {
                if (localX >= -.15f)
                {
                    obstacle.Consumed = true;
                    obstacle.View.gameObject.SetActive(false);
                    speed = StartSpeed;
                    breakIn = .9f;
                }
                return;
            }

            if (obstacle.Kind == Hazard.Ravine)
            {
                if (!obstacle.RampUsed && localX >= -RampLaunchLead && localX < -.08f &&
                    Mathf.Abs(position.y - RampY) <= .64f && jumpHeight < .25f)
                {
                    obstacle.RampUsed = true;
                    Jump(true);
                }
                if (localX >= .10f && localX <= GapWidth - .10f &&
                    (!obstacle.RampUsed || !rampJump || jumpRemaining <= 0f))
                {
                    obstacle.Consumed = true;
                    Hit();
                }
                return;
            }

            bool inLane = obstacle.Kind == Hazard.Sheep ||
                (obstacle.Kind == Hazard.UpperCows ? position.y > RoadCenter - .06f : position.y < RoadCenter + .06f);
            if (Mathf.Abs(localX + .24f) > .62f || !inLane ||
                (obstacle.Kind == Hazard.Sheep && jumpHeight >= .42f))
                return;

            obstacle.Consumed = true;
            Hit();
        }

        private void Jump(bool fromRamp)
        {
            rampJump = fromRamp;
            // Allow for the rider holding back during the jump, including at reduced road speed.
            jumpLength = fromRamp
                ? Mathf.Max(MinRampJumpSeconds, (GapWidth + RampLaunchLead + .25f) / (speed - HorizontalSpeed))
                : JumpSeconds;
            jumpRemaining = jumpLength;
        }

        private void Hit()
        {
            if (invulnerability > 0f || lives == 0)
                return;
            lives--;
            invulnerability = 1.15f;
            if (lives == 0)
                restartIn = 1.25f;
        }

        private void DrawRide()
        {
            scenery.SetFloat(DistanceId, distance);
            float rideTime = (float)elapsed;
            scenery.SetFloat(DawnId, Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(Duration / 3f, Duration / 3f + 17f, rideTime)));
            scenery.SetFloat(SnowId, Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(Duration * 2f / 3f, Duration * 2f / 3f + 24f, rideTime)));
            bikeShadow.transform.localPosition = position + Vector2.right * .05f;
            bikeShadow.transform.localScale = new Vector3(1.25f - jumpHeight * .23f, .12f, 1f);
            float bounce = Mathf.Sin(distance * 15f) * .014f;
            bike.localPosition = position + Vector2.up * (jumpHeight + bounce);
            float pitch = jumpRemaining > 0f ? Mathf.Cos((1f - jumpRemaining / jumpLength) * Mathf.PI) * 12f : 0f;
            bike.localRotation = Quaternion.Euler(0f, 0f, pitch);
            int order = DepthOrder(position.y) + Mathf.RoundToInt(jumpHeight * 12f);
            foreach (SpriteRenderer rider in riders)
                rider.enabled = lives > 0 && (invulnerability <= 0f || Mathf.FloorToInt(invulnerability * 15f) % 2 == 0);
            riders[0].sortingOrder = order;
            riders[1].sortingOrder = order + 2;
            riders[2].sortingOrder = order + 1;

            foreach (Obstacle obstacle in obstacles)
                obstacle.View.localPosition = Vector2.right * obstacle.X;
        }

        private void Spawn(Hazard kind)
        {
            Transform view = new GameObject(kind.ToString()).transform;
            view.SetParent(transform, false);
            var obstacle = new Obstacle { Kind = kind, View = view, X = HalfWidth + .46f };
            obstacles.Add(obstacle);
            switch (kind)
            {
                case Hazard.UpperCows: Animals(view, cow, -.93f, -.02f, 3, .79f); break;
                case Hazard.LowerCows: Animals(view, cow, -2.55f, -1.58f, 3, .79f); break;
                case Hazard.Sheep: Animals(view, sheep, -2.55f, -.05f, 6, .63f); break;
                case Hazard.Ravine: BuildRavine(view); break;
                case Hazard.Ribbon: BuildRibbon(view); break;
            }
        }

        private void Animals(Transform view, Sprite animal, float bottom, float top, int count, float height)
        {
            for (int i = 0; i < count; i++)
            {
                float y = Mathf.Lerp(bottom, top, i / (float)(count - 1));
                Block(view, "Shadow", new Vector2(.03f, y), new Vector2(.68f, .11f),
                    new Color(.035f, .03f, .052f, .53f), -14);
                Visual(view, animal.name, animal, new Vector2(0f, y), DepthOrder(y), height / animal.bounds.size.y);
            }
        }

        private void BuildRavine(Transform view)
        {
            float height = RoadTop - RoadBottom + .34f;
            Block(view, "Ravine", new Vector2(GapWidth / 2f, RoadCenter), new Vector2(GapWidth, height), new Color(.075f, .081f, .12f), -23);
            Block(view, "Ravine shadow", new Vector2(GapWidth / 2f, RoadCenter - .12f), new Vector2(GapWidth - .34f, height - .29f), new Color(.038f, .052f, .087f), -22);
            for (int i = 0; i < 10; i++)
            {
                float y = RoadBottom + i * .30f;
                float width = .20f + (i * 7 % 5) * .055f;
                Color stone = i % 2 == 0 ? new Color(.33f, .30f, .32f) : new Color(.24f, .23f, .27f);
                Block(view, "Rock edge", new Vector2(0f, y), new Vector2(width, .32f), stone, -21);
                Block(view, "Rock edge", new Vector2(GapWidth, y), new Vector2(width, .32f), stone, -21);
            }
            SpriteRenderer jumpRamp = Visual(view, "Red wooden ramp", ramp, new Vector2(-.79f, RampY), DepthOrder(RampY), 1.55f / ramp.bounds.size.x);
            jumpRamp.transform.localScale = new Vector3(jumpRamp.transform.localScale.x, .49f / ramp.bounds.size.y, 1f);
        }

        private void BuildRibbon(Transform view)
        {
            float height = RoadTop - RoadBottom;
            Color ribbon = new(.90f, .26f, .23f);
            Block(view, "Ribbon across road", new Vector2(0f, RoadCenter + .24f), new Vector2(.15f, height), ribbon, 42);
            for (int i = 0; i < 7; i++)
                Block(view, "Ribbon stripe", new Vector2(0f, RoadBottom + .42f + i * .40f),
                    new Vector2(.16f, .16f), new Color(.97f, .83f, .67f), 43);
            foreach (float y in new[] { RoadBottom, RoadTop })
                Block(view, "Ribbon post", new Vector2(0f, y + .19f), new Vector2(.13f, .55f), new Color(.75f, .57f, .38f), 44);
        }

        private static int DepthOrder(float groundY) => 20 - Mathf.RoundToInt(groundY * 20f);

        private static SpriteRenderer Visual(Transform parent, string name, Sprite sprite, Vector2 pos, int order, float scale = 1f)
        {
            SpriteRenderer view = new GameObject(name).AddComponent<SpriteRenderer>();
            view.transform.SetParent(parent, false);
            view.transform.localPosition = pos;
            view.transform.localScale = new Vector3(scale, scale, 1f);
            view.sprite = sprite;
            view.sortingOrder = order;
            return view;
        }

        private SpriteRenderer Block(Transform parent, string name, Vector2 pos, Vector2 size, Color color, int order)
        {
            SpriteRenderer view = Visual(parent, name, pixel, pos, order);
            view.transform.localScale = new Vector3(size.x, size.y, 1f);
            view.color = color;
            return view;
        }

        private void OnGUI()
        {
            if (Event.current.type != EventType.Repaint)
                return;

            hud ??= new GUIStyle(GUI.skin.label) { font = pixelFont, fontSize = 21, normal = { textColor = new Color(.96f, .91f, .82f) } };
            centered ??= new GUIStyle(hud) { alignment = TextAnchor.MiddleCenter };
            dialogueStyle ??= new GUIStyle(hud) { wordWrap = true };
            Matrix4x4 matrix = GUI.matrix;
            Color originalColor = GUI.color;
            float scale = Mathf.Min(Screen.width / 1280f, Screen.height / 720f);
            GUI.matrix = Matrix4x4.TRS(new Vector3((Screen.width - 1280f * scale) / 2f, (Screen.height - 720f * scale) / 2f), Quaternion.identity, Vector3.one * scale);
            Fill(new Rect(24, 22, 164, 48), new Color(.031f, .051f, .083f, .9f));
            for (int i = 0; i < 3; i++)
                Heart(44 + i * 47, 37, i < lives ? new Color(.94f, .36f, .33f) : new Color(.33f, .34f, .42f));

            if (elapsed < 6f)
                Banner(new Rect(313, 620, 654, 55), "WASD / стрелки   ·   Пробел — прыжок");
            if (!finished && lives > 0 && nextEvent < course.Count)
            {
                var next = course[nextEvent];
                float timeLeft = (float)(next.Time - elapsed);
                if (next.Kind != Hazard.Ribbon && timeLeft is > 0f and <= WarningSeconds && Mathf.FloorToInt(timeLeft * 12f) % 2 == 1)
                    DrawWarning(next.Kind);
            }
            if (dialogueIndex >= 0)
            {
                DialogueLine line = endingDialogue[dialogueIndex];
                Rect panel = new(140, 515, 1000, 170);
                Fill(panel, new Color(.034f, .054f, .087f, .96f));
                Fill(new Rect(panel.x, panel.y, panel.width, 2f), new Color(.65f, .43f, .26f));
                GUI.Label(new Rect(166, 532, 948, 30), line.Speaker, hud);
                GUI.Label(new Rect(166, 570, 948, 76), line.Text, dialogueStyle);
                GUI.Label(new Rect(166, 649, 948, 27), "E / Пробел — дальше", hud);
            }
            else if (lives == 0)
                Banner(new Rect(390, 315, 500, 72), "Возвращаемся к началу");

            GUI.color = originalColor;
            GUI.matrix = matrix;
        }

        private void DrawWarning(Hazard kind)
        {
            float top = kind == Hazard.LowerCows ? 482f : 347f;
            bool cows = kind is Hazard.UpperCows or Hazard.LowerCows;
            float height = cows ? 135f : 269f;
            Fill(new Rect(1200f, top, 60f, height), new Color(.19f, .12f, .067f, .86f));
            Fill(new Rect(1200f, top, 4f, height), WarningColor);
            Sprite preview = cows ? cow : kind == Hazard.Sheep ? sheep : ramp;
            Rect source = preview.rect;
            Texture2D texture = preview.texture;
            Rect uv = new(source.x / texture.width, source.y / texture.height, source.width / texture.width, source.height / texture.height);
            float previewHeight = 48f * source.height / source.width;
            GUI.DrawTextureWithTexCoords(new Rect(1208f, top + (height - previewHeight) / 2f, 48f, previewHeight), texture, uv);
        }

        private void Banner(Rect rect, string text)
        {
            Fill(rect, new Color(.034f, .054f, .087f, .92f));
            Fill(new Rect(rect.x, rect.y, rect.width, 2f), new Color(.65f, .43f, .26f));
            GUI.Label(rect, text, centered);
        }

        private static void Heart(float x, float y, Color color)
        {
            Fill(new Rect(x + 4, y, 8, 4), color);
            Fill(new Rect(x + 16, y, 8, 4), color);
            Fill(new Rect(x, y + 4, 28, 8), color);
            Fill(new Rect(x + 4, y + 12, 20, 4), color);
            Fill(new Rect(x + 8, y + 16, 12, 4), color);
            Fill(new Rect(x + 12, y + 20, 4, 4), color);
        }

        private static void Fill(Rect rect, Color color)
        {
            GUI.color = color;
            GUI.DrawTexture(rect, Texture2D.whiteTexture);
            GUI.color = Color.white;
        }

        private void OnDestroy()
        {
            candy?.Dispose();
            Destroy(pixel);
            Destroy(scenery);
        }
    }
}
