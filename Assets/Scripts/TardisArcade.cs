using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace PupsGame
{
    public sealed class TardisArcade : MonoBehaviour
    {
        [SerializeField] private Texture2D tardisSheet;
        [SerializeField] private Rect[] tardisFrames;
        [SerializeField] private Texture2D enemySheet;
        [SerializeField] private Rect[] enemyFrames;
        [SerializeField] private Sprite nebula;
        [SerializeField] private Shader scrollingSky;
        [SerializeField] private Font pixelFont;
        [SerializeField] private AudioClip damageSound;
        [SerializeField] private AudioClip shotSound;
        [SerializeField] private TardisArcadeEpilogue epilogue;

        private enum Weapon { Standard, Spread, Rapid }
        private enum RunState { Flying, Lost, Cleared }

        private static readonly (float End, float SpawnEvery, float Pace, int[] Ships)[] Waves =
        {
            (45f, 4.55f, 1.00f, new[] { 0, 0, 0, 0, 0, 0, 0, 0 }),
            (95f, 1.75f, 1.08f, new[]
            {
                0, 0, 1, 0, 1, 0, 0, 1, 0, 1, 0,
                0, 1, 0, 1, 0, 1, 1, 0, 0, 0, 0
            }),
            (150f, 1.52f, 1.16f, new[]
            {
                0, 1, 0, 2, 0, 1, 2, 0, 1, 0, 2, 1, 1, 0,
                0, 1, 2, 0, 1, 2, 1, 2, 1, 1, 0, 0, 0, 0
            }),
            (210f, 1.50f, 1.25f, new[]
            {
                0, 1, 0, 2, 1, 0, 2, 1, 0, 2, 1, 2, 1, 2, 1, 1, 0,
                1, 2, 0, 1, 2, 1, 2, 0, 1, 2, 0, 1, 2, 1, 0, 1, 0
            })
        };
        private static readonly float[] Lanes = { -4.6f, 0f, 4.6f, -2.3f, 2.3f };
        private static readonly float[] EnemySpeeds = { 0.83f, 0.67f, 0.52f };
        private static readonly float[] FireIntervals = { 4.25f, 3.80f, 4.60f };
        private static readonly int[] EnemyHealth = { 1, 2, 4 };
        private static readonly Color Teal = new(0.39f, 0.96f, 1f);
        private static readonly Color Gold = new(1f, 0.78f, 0.40f);
        private static readonly Color Coral = new(1f, 0.38f, 0.39f);
        private static readonly Color RapidColor = new(0.82f, 0.48f, 1f);
        private const float HalfWidth = 1280f / 192f;
        private const float HalfHeight = 720f / 192f;
        private const float PlayerLine = -2.78f;
        private const float PlayerRadius = 0.35f;
        private const int StartingLives = 3;
        private const float WaveLeadIn = 2.2f;
        private const double WeaponDuration = 10.0;
        private static float LevelDuration => Waves[Waves.Length - 1].End;

        private sealed class Enemy
        {
            public SpriteRenderer View;
            public int Kind;
            public int Health;
            public float Lane;
            public float Pace;
            public float Age;
            public float FireIn;
        }

        private sealed class Shot
        {
            public SpriteRenderer View;
            public Vector2 Velocity;
            public bool Hostile;
        }

        private sealed class Pickup
        {
            public SpriteRenderer View;
            public Weapon Weapon;
        }

        private readonly List<Enemy> enemies = new();
        private readonly List<Shot> shots = new();
        private readonly List<Pickup> pickups = new();
        private Sprite[] rotation;
        private Sprite[] ships;
        private Sprite pixel;
        private SpriteRenderer tardis;
        private Material skyMaterial;
        private AudioSource damageAudio;
        private AudioSource shotAudio;
        private GUIStyle label;
        private HealingCandy candy;
        private RunState state;
        private Weapon weapon;
        private double weaponExpiresAt;
        private int lives;
        private int score;
        private int wave;
        private int launched;
        private int destroyed;
        private double spawnAt;
        private float fireIn;
        private float invulnerable;
        private float retryIn;
        private double flightTime;
        private float horizontal;
        private bool fireHeld;

        private void Awake()
        {
            if (tardisSheet == null || enemySheet == null || tardisFrames == null || tardisFrames.Length < 2 ||
                enemyFrames == null || enemyFrames.Length != EnemyHealth.Length)
            {
                Debug.LogError("TardisArcade is missing the arcade sprite sheets or frame rectangles.", this);
                enabled = false;
                return;
            }

            rotation = new Sprite[tardisFrames.Length];
            for (int i = 0; i < rotation.Length; i++)
                rotation[i] = Slice(tardisSheet, tardisFrames[i], 1.10f);
            ships = new Sprite[enemyFrames.Length];
            for (int i = 0; i < ships.Length; i++)
                ships[i] = Slice(enemySheet, enemyFrames[i], 0.55f + i * 0.16f);
            pixel = Sprite.Create(Texture2D.whiteTexture, new Rect(0f, 0f, 1f, 1f), new Vector2(0.5f, 0.5f), 1f);
            tardis = CreateVisual("TARDIS", rotation[0], Vector2.zero, 3);
            damageAudio = CreateSoundSource(damageSound, 0.60f);
            shotAudio = CreateSoundSource(shotSound, 0.12f);
            CreateSky();
            if (GameProgress.IsNormal)
                candy = new HealingCandy(transform, 5, .76f, .54f, 4.5f);
            ResetRun();
        }

        private AudioSource CreateSoundSource(AudioClip clip, float volume)
        {
            AudioSource source = gameObject.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.spatialBlend = 0f;
            source.clip = clip;
            source.volume = volume;
            return source;
        }

        private static Sprite Slice(Texture2D sheet, Rect rect, float height) =>
            Sprite.Create(sheet, rect, new Vector2(0.5f, 0.5f), rect.height / height, 0, SpriteMeshType.FullRect);

        private void CreateSky()
        {
            if (nebula == null || scrollingSky == null)
                return;

            SpriteRenderer sky = CreateVisual("Scrolling nebula", nebula, Vector2.zero, -100);
            sky.transform.localScale = new Vector3(2f * HalfWidth / nebula.bounds.size.x, 2f * HalfHeight / nebula.bounds.size.y, 1f);
            skyMaterial = new Material(scrollingSky);
            sky.sharedMaterial = skyMaterial;
        }

        private SpriteRenderer CreateVisual(string name, Sprite sprite, Vector2 position, int order)
        {
            var visual = new GameObject(name).AddComponent<SpriteRenderer>();
            visual.transform.SetParent(transform, false);
            visual.transform.localPosition = position;
            visual.sprite = sprite;
            visual.sortingOrder = order;
            return visual;
        }

        private void Update()
        {
            if (GameMenu.BlocksGameplayInput)
                return;

            Keyboard keyboard = Keyboard.current;
            horizontal = keyboard == null ? 0f
                : (keyboard.dKey.isPressed || keyboard.rightArrowKey.isPressed ? 1f : 0f)
                - (keyboard.aKey.isPressed || keyboard.leftArrowKey.isPressed ? 1f : 0f);
            fireHeld = keyboard != null && keyboard.spaceKey.isPressed;

            if (state == RunState.Cleared && (epilogue == null || !epilogue.IsPlaying) &&
                keyboard != null && keyboard.rKey.wasPressedThisFrame)
                ResetRun();
        }

        private void FixedUpdate()
        {
            if (LocationTransition.IsActive || state == RunState.Cleared)
                return;

            float step = Time.fixedDeltaTime;
            if (state == RunState.Lost)
            {
                retryIn -= step;
                if (retryIn <= 0f)
                {
                    ResetRun();
                    if (TryGetComponent(out SceneBackgroundMusic music))
                        music.RestartTrack();
                }
                return;
            }

            flightTime += step;
            if (weapon != Weapon.Standard && flightTime + step * 0.5 >= weaponExpiresAt)
                weapon = Weapon.Standard;
            invulnerable = Mathf.Max(0f, invulnerable - step);
            float x = Mathf.Clamp(tardis.transform.localPosition.x + horizontal * 5.5f * step, -HalfWidth + 0.65f, HalfWidth - 0.65f);
            tardis.transform.localPosition = new Vector3(x, PlayerLine, 0f);
            tardis.sprite = rotation[(int)(flightTime * 9f) % rotation.Length];
            tardis.transform.localRotation = Quaternion.Euler(0f, 0f, -8f * horizontal);
            tardis.enabled = invulnerable <= 0f || (int)(invulnerable * 14f) % 2 == 0;

            fireIn -= step;
            if (fireHeld && fireIn <= 0f)
                FirePlayer();
            TickWave(step);
            if (state != RunState.Flying)
                return;
            TickEnemies(step);
            if (state == RunState.Flying)
                TickShots(step);
            if (state != RunState.Flying)
                return;
            TickPickups(step);
            if (candy != null)
            {
                Vector2 at = tardis.transform.localPosition;
                Vector2 spawn = new(Mathf.Clamp(at.x + (at.x < 0f ? 2.1f : -2.1f), -5.6f, 5.6f), 2.7f);
                if (candy.Tick(step, lives, StartingLives, at, spawn, Vector2.down * 1.85f))
                    lives++;
            }
        }

        private void ResetRun()
        {
            ClearEntities();
            candy?.Reset();
            damageAudio.Stop();
            shotAudio.Stop();
            state = RunState.Flying;
            weapon = Weapon.Standard;
            lives = StartingLives;
            score = wave = launched = destroyed = 0;
            flightTime = weaponExpiresAt = 0.0;
            fireIn = invulnerable = retryIn = 0f;
            spawnAt = WaveLeadIn;
            tardis.transform.localPosition = new Vector3(0f, PlayerLine, 0f);
            tardis.transform.localRotation = Quaternion.identity;
            tardis.sprite = rotation[0];
            tardis.enabled = true;
        }

        private void ClearEntities()
        {
            foreach (Enemy enemy in enemies) Destroy(enemy.View.gameObject);
            foreach (Shot shot in shots) Destroy(shot.View.gameObject);
            foreach (Pickup pickup in pickups) Destroy(pickup.View.gameObject);
            enemies.Clear();
            shots.Clear();
            pickups.Clear();
        }

        private void TickWave(float step)
        {
            double tick = flightTime + step * 0.5;
            if (tick >= LevelDuration)
            {
                flightTime = LevelDuration;
                state = RunState.Cleared;
                ClearEntities();
                candy?.Hide();
                tardis.enabled = true;
                if (epilogue != null)
                    epilogue.Begin(tardis, rotation, pixel, HalfHeight);
                return;
            }

            if (tick >= Waves[wave].End)
            {
                spawnAt = Waves[wave].End + WaveLeadIn;
                wave++;
                launched = 0;
            }

            var current = Waves[wave];
            if (launched == current.Ships.Length || tick < spawnAt)
                return;

            int kind = current.Ships[launched];
            float x = Lanes[(launched + wave) % Lanes.Length];
            enemies.Add(new Enemy
            {
                View = CreateVisual("Enemy ship", ships[kind], new Vector2(x, HalfHeight + 0.52f), 2),
                Kind = kind,
                Health = EnemyHealth[kind],
                Lane = x,
                Pace = current.Pace,
                FireIn = (2.10f + 0.34f * (launched % 4)) / current.Pace
            });
            // Start each wave gently, then shorten the gap while leaving room for the last ships to pass.
            float progress = (float)launched / (current.Ships.Length - 2);
            spawnAt += current.SpawnEvery + Mathf.Lerp(0.45f, -0.45f, progress);
            launched++;
        }

        private void TickEnemies(float step)
        {
            for (int i = enemies.Count - 1; i >= 0; i--)
            {
                Enemy enemy = enemies[i];
                int kind = enemy.Kind;
                enemy.Age += step;
                Vector2 position = enemy.View.transform.localPosition;
                float sway = kind == 0 ? 0.95f : kind == 1 ? 1.20f : 0.40f;
                position.x = enemy.Lane + Mathf.Sin(enemy.Age * (kind == 0 ? 1.45f : 1.05f) * enemy.Pace) * sway;
                position.y -= EnemySpeeds[kind] * enemy.Pace * step;
                enemy.View.transform.localPosition = position;

                if (position.y < -HalfHeight - 0.7f)
                {
                    RemoveEnemy(i);
                    continue;
                }
                float radius = 0.26f + kind * 0.09f;
                if (invulnerable <= 0f && Overlaps(position, tardis.transform.localPosition, radius + PlayerRadius))
                {
                    RemoveEnemy(i);
                    DamagePlayer();
                    if (state != RunState.Flying)
                        return;
                    continue;
                }

                enemy.FireIn -= step;
                if (enemy.FireIn > 0f || position.y > HalfHeight - 0.55f || position.y < PlayerLine + 0.75f)
                    continue;

                FireEnemy(kind, position - Vector2.up * (0.28f + kind * 0.08f), enemy.Pace);
                enemy.FireIn = FireIntervals[kind] / enemy.Pace;
            }
        }

        private void FirePlayer()
        {
            if (shotSound != null)
                shotAudio.Play();

            Vector2 muzzle = (Vector2)tardis.transform.localPosition + Vector2.up * 0.56f;
            if (weapon == Weapon.Spread)
            {
                SpawnShot(muzzle, new Vector2(-3.3f, 9.4f), false);
                SpawnShot(muzzle, Vector2.up * 10.2f, false);
                SpawnShot(muzzle, new Vector2(3.3f, 9.4f), false);
            }
            else if (weapon == Weapon.Rapid)
            {
                SpawnShot(muzzle + Vector2.left * 0.16f, Vector2.up * 11.5f, false);
                SpawnShot(muzzle + Vector2.right * 0.16f, Vector2.up * 11.5f, false);
            }
            else
                SpawnShot(muzzle, Vector2.up * 10.2f, false);
            fireIn = weapon == Weapon.Rapid ? 0.14f : 0.28f;
        }

        private void FireEnemy(int kind, Vector2 muzzle, float pace)
        {
            if (kind == 2)
            {
                SpawnShot(muzzle, new Vector2(-0.68f, -1.55f) * pace, true);
                SpawnShot(muzzle, Vector2.down * (1.72f * pace), true);
                SpawnShot(muzzle, new Vector2(0.68f, -1.55f) * pace, true);
            }
            else
            {
                Vector2 aim = kind == 1 ? ((Vector2)tardis.transform.localPosition - muzzle).normalized : Vector2.down;
                SpawnShot(muzzle, aim * ((kind == 1 ? 1.95f : 1.65f) * pace), true);
            }
        }

        private void SpawnShot(Vector2 position, Vector2 velocity, bool hostile)
        {
            SpriteRenderer view = CreateVisual(hostile ? "Enemy shot" : "TARDIS shot", pixel, position, 4);
            view.color = hostile ? Coral : Teal;
            view.transform.localScale = hostile ? new Vector3(0.105f, 0.19f, 1f) : new Vector3(0.078f, 0.30f, 1f);
            view.transform.localRotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(-velocity.x, velocity.y) * Mathf.Rad2Deg);
            shots.Add(new Shot { View = view, Velocity = velocity, Hostile = hostile });
        }

        private void TickShots(float step)
        {
            for (int i = shots.Count - 1; i >= 0; i--)
            {
                Shot shot = shots[i];
                Vector2 position = (Vector2)shot.View.transform.localPosition + shot.Velocity * step;
                shot.View.transform.localPosition = position;
                bool remove = Mathf.Abs(position.x) > HalfWidth + 0.5f || Mathf.Abs(position.y) > HalfHeight + 0.7f;
                if (!remove && shot.Hostile)
                {
                    if (invulnerable <= 0f && Overlaps(position, tardis.transform.localPosition, PlayerRadius + 0.07f))
                    {
                        DamagePlayer();
                        remove = true;
                    }
                }
                else if (!remove)
                    remove = HitEnemy(position);

                if (remove)
                {
                    Destroy(shot.View.gameObject);
                    shots.RemoveAt(i);
                }
                if (state != RunState.Flying)
                    return;
            }
        }

        private bool HitEnemy(Vector2 position)
        {
            for (int i = enemies.Count - 1; i >= 0; i--)
            {
                Enemy enemy = enemies[i];
                if (!Overlaps(position, enemy.View.transform.localPosition, 0.30f + enemy.Kind * 0.09f))
                    continue;

                enemy.Health--;
                if (enemy.Health == 0)
                {
                    score += 100 * (enemy.Kind + 1);
                    destroyed++;
                    if (destroyed == 1 || destroyed % 4 == 0 || enemy.Kind == 2)
                        DropPickup(enemy.View.transform.localPosition, enemy.Kind == 2 || destroyed % 8 == 0 ? Weapon.Rapid : Weapon.Spread);
                    RemoveEnemy(i);
                }
                return true;
            }
            return false;
        }

        private void RemoveEnemy(int index)
        {
            Destroy(enemies[index].View.gameObject);
            enemies.RemoveAt(index);
        }

        private void DropPickup(Vector2 position, Weapon reward)
        {
            SpriteRenderer view = CreateVisual("Weapon pickup", pixel, position, 3);
            view.color = reward == Weapon.Spread ? Gold : RapidColor;
            view.transform.localScale = new Vector3(0.24f, 0.24f, 1f);
            pickups.Add(new Pickup { View = view, Weapon = reward });
        }

        private void TickPickups(float step)
        {
            for (int i = pickups.Count - 1; i >= 0; i--)
            {
                Pickup pickup = pickups[i];
                Vector2 position = (Vector2)pickup.View.transform.localPosition + Vector2.down * (1.85f * step);
                pickup.View.transform.localPosition = position;
                pickup.View.transform.localRotation = Quaternion.Euler(0f, 0f, 45f + (float)flightTime * 90f);
                bool collected = Overlaps(position, tardis.transform.localPosition, PlayerRadius + 0.18f);
                if (collected)
                {
                    weapon = pickup.Weapon;
                    weaponExpiresAt = flightTime + WeaponDuration;
                }
                if (collected || position.y < -HalfHeight - 0.4f)
                {
                    Destroy(pickup.View.gameObject);
                    pickups.RemoveAt(i);
                }
            }
        }

        private void DamagePlayer()
        {
            lives--;
            if (damageSound != null)
                damageAudio.Play();
            invulnerable = 1.45f;
            if (lives == 0)
            {
                state = RunState.Lost;
                candy?.Hide();
                retryIn = 2f;
                tardis.enabled = false;
            }
        }

        private static bool Overlaps(Vector2 a, Vector2 b, float radius) => (a - b).sqrMagnitude <= radius * radius;

        private void OnGUI()
        {
            if (Event.current.type != EventType.Repaint || tardis == null || (epilogue != null && epilogue.IsPlaying))
                return;

            label ??= new GUIStyle(GUI.skin.label) { font = pixelFont, alignment = TextAnchor.MiddleCenter };
            float scale = Mathf.Min(Screen.width / 1280f, Screen.height / 720f);
            Vector2 origin = new((Screen.width - 1280f * scale) * 0.5f, (Screen.height - 720f * scale) * 0.5f);
            Matrix4x4 matrix = GUI.matrix;
            Color color = GUI.color;
            GUI.matrix = Matrix4x4.TRS(origin, Quaternion.identity, new Vector3(scale, scale, 1f));

            Fill(new Rect(0f, 0f, 1280f, 46f), new Color(0.035f, 0.024f, 0.07f, 0.88f));
            int remaining = Mathf.CeilToInt(Mathf.Max(0f, LevelDuration - (float)flightTime));
            Label(new Rect(16f, 4f, 184f, 38f), $"ЖИЗНИ {lives}", lives == 1 ? Coral : Gold, 17);
            Label(new Rect(204f, 4f, 188f, 38f), $"ВОЛНА {wave + 1}/{Waves.Length}", Teal, 16);
            Label(new Rect(404f, 4f, 236f, 38f), $"ВРЕМЯ {remaining / 60:00}:{remaining % 60:00}", Color.white, 16);
            Label(new Rect(650f, 4f, 360f, 38f), WeaponLabel(), weapon == Weapon.Rapid ? RapidColor : weapon == Weapon.Spread ? Gold : Teal, 15);
            Label(new Rect(1020f, 4f, 244f, 38f), $"СЧЁТ {score:00000}", Color.white, 16);

            if (flightTime < 9f && state == RunState.Flying)
            {
                Fill(new Rect(269f, 673f, 742f, 34f), new Color(0.035f, 0.024f, 0.07f, 0.90f));
                Label(new Rect(269f, 673f, 742f, 34f), "A / D   ИЛИ   ← →      ПРОБЕЛ — ОГОНЬ", Color.white, 13);
            }
            if (state == RunState.Flying && launched == 0)
                Label(new Rect(160f, 98f, 960f, 64f), $"ВОЛНА {wave + 1}", Teal, 26);
            else if (state != RunState.Flying)
                DrawResult();

            GUI.color = color;
            GUI.matrix = matrix;
        }

        private string WeaponLabel() => weapon switch
        {
            Weapon.Spread => "ОРУЖИЕ: ВЕЕР",
            Weapon.Rapid => "ОРУЖИЕ: СКОРОСТРЕЛЬНОЕ",
            _ => "ОРУЖИЕ: ИМПУЛЬС"
        };

        private void DrawResult()
        {
            bool cleared = state == RunState.Cleared;
            Fill(new Rect(192f, 250f, 896f, 204f), new Color(0.06f, 0.033f, 0.12f, 0.96f));
            Label(new Rect(210f, 282f, 860f, 56f), cleared ? "СЕКТОР ПРОЙДЕН" : "ТАРДИС ПОДБИТА", cleared ? Teal : Coral, 28);
            Label(new Rect(210f, 362f, 860f, 50f), cleared ? "R — СЫГРАТЬ ЕЩЁ РАЗ" : "ПОВТОРНЫЙ ЗАПУСК...", Color.white, 16);
        }

        private void Label(Rect rect, string text, Color color, int size)
        {
            GUI.color = Color.white;
            label.fontSize = size;
            label.normal.textColor = color;
            GUI.Label(rect, text, label);
        }

        private static void Fill(Rect rect, Color color)
        {
            GUI.color = color;
            GUI.DrawTexture(rect, Texture2D.whiteTexture);
        }

        private void OnDestroy()
        {
            candy?.Dispose();
            if (rotation != null)
                foreach (Sprite sprite in rotation) Destroy(sprite);
            if (ships != null)
                foreach (Sprite sprite in ships) Destroy(sprite);
            Destroy(pixel);
            Destroy(skyMaterial);
        }
    }
}
