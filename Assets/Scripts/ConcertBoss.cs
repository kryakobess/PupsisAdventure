using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using Random = UnityEngine.Random;

namespace PupsGame
{
    public sealed class ConcertBoss : MonoBehaviour
    {
        [SerializeField] private Camera view;
        [SerializeField] private PlayerInteraction player;
        [SerializeField] private Sprite hall;
        [SerializeField] private Sprite arbenina;
        [SerializeField] private Sprite[] rollFrames;
        [SerializeField] private Sprite[] verticalRunFrames;
        [SerializeField] private Sprite[] sideRunFrames;
        [SerializeField] private Sprite[] spellFrames;
        [SerializeField] private Sprite[] performerWalk;
        [SerializeField] private AudioClip soundtrack;
        [SerializeField] private string nextScene = "Location10";

        private enum Travel { Stage, Windup, Charge, Dancefloor, Return }
        private enum Phase { Intro, Survival, Arming, Shielded, Finale, Defeat, Victory }
        private const int MaxLives = 5;
        private const int ShieldHits = 25;
        private const int FinaleHits = 30;
        private const float SurvivalSeconds = 90f;
        private const float RollSeconds = .39f;
        private const float RollCooldown = 1.5f;
        private const float ShotInterval = .5f;
        private const int VerticalRunFrameCount = 4;
        private const float VerticalRunCycle = VerticalRunFrameCount / 9f;
        private const float SideRunCycle = .50f;
        private const float RunPoseLinger = .065f;
        private const float SpellDuration = .70f;
        private const float SpellRelease = .39f;
        private static readonly Rect Dancefloor = Rect.MinMaxRect(-9.55f, -6.05f, 9.55f, 2.75f);
        private static readonly Vector2 Stage = new(0f, 4.78f);
        private static readonly Vector2 BeginAt = new(0f, -2.95f);
        private static readonly Color Pink = new(1f, .26f, .7f);
        private static readonly Color Cyan = new(.26f, .80f, 1f);

        private static readonly string[] Songs =
        {
            "Лиловый вираж", "Последний аккорд", "Режущий свет", "Дождь софитов", "Хлопки в такт"
        };

        [Header("Диалоги")]
        [SerializeField, Tooltip("Ксюша создаёт пистолет после первой фазы")] private DialogueLine[] weaponDialogue;
        [SerializeField, Tooltip("Разговор после победы над Арбениной")] private DialogueLine[] ending;

        private Phase phase;
        private ConcertArt art;
        private ConcertCombat combat;
        private ConcertSound sound;
        private HealingCandy candy;
        private TopDownMovement walking;
        private SpriteRenderer heroine;
        private int lives = MaxLives;
        private int hits;
        private float survival;
        private float rhythm;
        private float cooldown;
        private float rollRemaining;
        private float shotCooldown;
        private float grace;
        private float damageFlash;
        private float visualBurst;
        private int previousAttack = -1;
        private string song;
        private float songUntil;
        private bool victoryDone;
        private float runPhase;
        private float runIdleTime;
        private int runnerFrame = -1;
        private int runnerDirection = 3;
        private Vector2 grip;
        private bool gunBehind;
        private Vector2 bossCenter = Stage;
        private Vector2 bossGoal = new(2.75f, Stage.y);
        private Vector2 chargeGoal;
        private Travel travel;
        private float maneuverTime = 6.2f;
        private float bossStride;
        private int bossDirection;
        private bool bossMoving;
        private int castingAttack = -1;
        private float castElapsed;
        private Vector2 rollHeading;
        private Vector2 facing = Vector2.up;
        private Vector2 aim = Vector2.up;
        private Vector2 cursor;
        private Vector2 position;
        private Vector3 stepAnchor;

        private GUIStyle titleStyle;
        private GUIStyle infoStyle;
        private GUIStyle warningStyle;
        private GUIStyle centreStyle;

        private bool Fighting => phase is Phase.Survival or Phase.Shielded or Phase.Finale;
        private bool Armed => phase is Phase.Shielded or Phase.Finale;
        private bool Shielded => hits < ShieldHits;
        private bool Rolling => rollRemaining > 0f;
        private bool FacingSideways => runnerDirection is 1 or 2;
        private float BossHealth => hits <= ShieldHits ? 1f - .5f * hits / ShieldHits
            : Mathf.Clamp01(.5f * (1f - (hits - ShieldHits) / (float)FinaleHits));

        private IEnumerator Start()
        {
            walking = player.GetComponent<TopDownMovement>();
            heroine = player.GetComponent<SpriteRenderer>();
            walking.enabled = false;
            player.GetComponent<Rigidbody2D>().simulated = false;
            heroine.sortingOrder = 15;
            stepAnchor = heroine.transform.localScale;
            SetPosition(BeginAt);
            walking.SetFacing(Vector2.up);
            player.BeginActivity();
            art = new ConcertArt(transform, hall, arbenina, Dancefloor, Stage);
            combat = new ConcertCombat(art, Stage);
            sound = new ConcertSound(gameObject, soundtrack);
            if (GameProgress.IsNormal)
                candy = new HealingCandy(transform, 17, 1f, .71f, 14f);
            FrameArena();
            while (LocationTransition.IsActive)
                yield return null;

            sound.StartMusic();
            for (float t = 0; t < 1.05f; t += Time.deltaTime)
            {
                art.Burst(Stage, t / 1.05f, Pink, 1f);
                yield return null;
            }
            art.Burst(Stage, 1f, Pink, 0f);
            BeginSurvival();
        }

        private void BeginSurvival()
        {
            phase = Phase.Survival;
            player.EndActivity();
            rhythm = 1.15f;
        }

        private void FrameArena()
        {
            float size = Mathf.Max(7.5f, 11.55f / view.aspect);
            view.orthographicSize = size;
        }

        private void Update()
        {
            if (GameMenu.BlocksGameplayInput)
                return;

            if (art == null)
                return;
            FrameArena();
            float dt = Mathf.Min(Time.deltaTime, .05f);
            var keys = Keyboard.current;
            var mouse = Mouse.current;
            if (mouse != null)
            {
                Vector2 pixel = mouse.position.ReadValue();
                cursor = view.ScreenToWorldPoint(new Vector3(pixel.x, pixel.y, -view.transform.position.z));
            }

            if (Fighting && !player.IsBusy)
            {
                Vector2 input = Vector2.zero;
                if (keys != null)
                    input = new Vector2((keys.dKey.isPressed || keys.rightArrowKey.isPressed ? 1 : 0) -
                        (keys.aKey.isPressed || keys.leftArrowKey.isPressed ? 1 : 0),
                        (keys.wKey.isPressed || keys.upArrowKey.isPressed ? 1 : 0) -
                        (keys.sKey.isPressed || keys.downArrowKey.isPressed ? 1 : 0));
                TickFight(dt, input, keys != null && keys.spaceKey.wasPressedThisFrame,
                    mouse != null && mouse.leftButton.isPressed);
            }
            art.Tick(Time.time, Shielded, hits, damageFlash);
            Sprite pose = arbenina;
            if (castingAttack >= 0)
                pose = spellFrames[Mathf.Min(spellFrames.Length - 1, (int)(castElapsed / SpellDuration * spellFrames.Length))];
            else if (bossMoving)
                pose = performerWalk[bossDirection * 4 + 1 + (int)(bossStride * 11f) % 3];
            art.Performer(bossCenter, pose);
            art.Casting(CastPoint, castingAttack >= 0 ? ConcertCombat.AttackColor(castingAttack) : Color.clear,
                castingAttack >= 0 ? castElapsed / SpellDuration : -1f);
            art.Aim(position, grip, aim, cursor, Armed && Fighting, Rolling, gunBehind);
            if (visualBurst > 0f)
            {
                visualBurst = Mathf.Max(0f, visualBurst - dt);
                art.Burst(bossCenter, 1f - visualBurst / .72f, Cyan, .83f);
            }
        }

        private void TickFight(float delta, Vector2 input, bool rollPressed, bool firing)
        {
            cooldown = Mathf.Max(0, cooldown - delta);
            shotCooldown = Mathf.Max(0, shotCooldown - delta);
            grace = Mathf.Max(0, grace - delta);
            damageFlash = Mathf.Max(0, damageFlash - delta * 4.4f);
            input = Vector2.ClampMagnitude(input, 1f);
            if (rollPressed && cooldown <= 0f && !Rolling)
            {
                rollHeading = input != Vector2.zero ? input.normalized : facing;
                rollRemaining = RollSeconds;
                cooldown = RollCooldown;
            }

            bool dodged = Rolling;
            MovePerformer(delta);
            Move(delta, input);
            AdvanceCast(delta);
            if (Armed && !dodged && firing && shotCooldown <= 0f)
            {
                Vector2 muzzle = grip + aim * .36f;
                combat.Shoot(muzzle, aim);
                sound.Shot();
                shotCooldown = ShotInterval;
            }

            Vector2 hero = position + Vector2.up * .20f;
            bool vulnerable = !dodged && grace <= 0f;
            combat.Step(delta, hero, vulnerable, Shielded, bossCenter);
            rollRemaining = Mathf.Max(0, rollRemaining - delta);
            if (combat.HeroHit || vulnerable && Shielded && (hero - bossCenter).sqrMagnitude < 1.65f * 1.65f)
            {
                LoseLife();
                if (!Fighting)
                    return;
            }

            if (Armed)
                ApplyHits(combat.BossHits);
            if (!Fighting)
                return;
            if (candy != null)
            {
                float x = position.x + (position.x < 0f ? 2.7f : -2.7f);
                float y = Mathf.Clamp(position.y + (position.y < -2f ? 1.25f : -1.25f),
                    Dancefloor.yMin + .5f, Dancefloor.yMax - 1.1f);
                if (candy.Tick(delta, lives, MaxLives, hero, new Vector2(x, y), Vector2.zero))
                    lives++;
            }
            if (phase == Phase.Survival)
            {
                survival = Mathf.Min(SurvivalSeconds, survival + delta);
                if (survival >= SurvivalSeconds)
                {
                    phase = Phase.Arming;
                    StopForSceneBeat();
                    StartCoroutine(CreateWeapon());
                    return;
                }
            }
            rhythm -= delta;
            if (rhythm <= 0f && castingAttack < 0)
                Cast();
        }

        private void Move(float delta, Vector2 input)
        {
            if (Rolling)
            {
                runnerFrame = -1;
                runPhase = 0f;
                runIdleTime = 0f;
                facing = rollHeading;
                SetPosition(position + rollHeading * 11.8f * delta);
                float progress = 1f - rollRemaining / RollSeconds;
                heroine.sprite = rollFrames[Mathf.Min(rollFrames.Length - 1, (int)(progress * rollFrames.Length))];
                heroine.flipX = rollHeading.x < -.05f;
                // The dedicated atlas rolls horizontally, so orient its axis along the dodge.
                float angle = Mathf.Atan2(rollHeading.y, Mathf.Abs(rollHeading.x)) * Mathf.Rad2Deg;
                heroine.transform.localRotation = Quaternion.Euler(0, 0, angle * (heroine.flipX ? -1 : 1) * .42f);
            }
            else
            {
                SetPosition(position + input * (delta * 5.15f));
                heroine.transform.localRotation = Quaternion.identity;
                if (input != Vector2.zero)
                {
                    facing = input.normalized;
                    runnerDirection = DirectionIndex(facing, runnerDirection);
                    int frameCount = FacingSideways ? sideRunFrames.Length : VerticalRunFrameCount;
                    runnerFrame = (int)(runPhase * frameCount);
                    heroine.sprite = FacingSideways ? sideRunFrames[runnerFrame]
                        : verticalRunFrames[VerticalRunOffset + runnerFrame];
                    float cycleSeconds = FacingSideways ? SideRunCycle : VerticalRunCycle;
                    runPhase = Mathf.Repeat(runPhase + delta / cycleSeconds, 1f);
                    runIdleTime = 0f;
                }
                else if (runnerFrame < 0 || (runIdleTime += delta) >= RunPoseLinger)
                {
                    Vector2 stillFacing = Armed ? cursor - position - Vector2.up * .64f : facing;
                    if (stillFacing.sqrMagnitude > .009f)
                        facing = stillFacing.normalized;
                    runnerDirection = DirectionIndex(facing);
                    walking.SetFacing(Cardinal[runnerDirection]);
                    runnerFrame = -1;
                    runPhase = 0f;
                }
                heroine.flipX = runnerFrame >= 0 && runnerDirection == 1;
            }
            Vector2 wrist = WristOffset();
            grip = position + wrist;
            Vector2 target = cursor - grip;
            if (target.sqrMagnitude > .01f)
                aim = target.normalized;
            gunBehind = runnerDirection == 3 || aim.x * wrist.x < -.16f;
            heroine.color = grace > 0f && Mathf.Sin(grace * 44f) > .1f
                ? new Color(1f, .61f, .68f, .36f) : Color.white;
        }

        private static readonly Vector2[] Cardinal = { Vector2.down, Vector2.left, Vector2.right, Vector2.up };

        private int VerticalRunOffset => runnerDirection == 3 ? VerticalRunFrameCount : 0;

        private Vector2 WristOffset()
        {
            if (runnerFrame < 0)
                return IdleGrip[runnerDirection];
            if (!FacingSideways)
                return VerticalRunGrip[VerticalRunOffset + runnerFrame];

            Vector2 wrist = SideRunGrip[runnerFrame];
            wrist.x *= runnerDirection == 1 ? -1f : 1f;
            return wrist;
        }

        private static readonly Vector2[] IdleGrip =
        {
            new(-.22f, .61f), new(.03f, .55f), new(-.03f, .55f), new(.23f, .62f)
        };

        // Wrist coordinates measured from each sprite's pivot in the run atlases.
        private static readonly Vector2[] VerticalRunGrip =
        {
            new(-.18f, .76f), new(-.30f, .715f), new(-.16f, .71f), new(-.28f, .715f),
            new(.26f, .92f), new(.24f, .875f), new(.30f, .85f), new(.32f, .835f)
        };

        private static readonly Vector2[] SideRunGrip =
        {
            new(0.365f, 0.908f), new(0.323f, 0.792f), new(0.285f, 0.877f), new(0.362f, 0.881f),
            new(0.350f, 0.877f), new(0.312f, 0.785f), new(0.292f, 0.873f), new(0.350f, 0.873f)
        };

        private static int DirectionIndex(Vector2 heading, int previous = -1)
        {
            int sideways = heading.x < 0f ? 1 : 2;
            int vertical = heading.y > 0f ? 3 : 0;
            float x = Mathf.Abs(heading.x);
            float y = Mathf.Abs(heading.y);
            // Either cardinal pose fits a diagonal. Keep the current one when it does.
            if (x == y && y > 0f && previous == vertical)
                return vertical;
            return x >= y ? sideways : vertical;
        }

        private Vector2 CastPoint => bossCenter + Vector2.up * .54f;

        private void MovePerformer(float dt)
        {
            bossMoving = false;
            if (castingAttack >= 0)
                return;

            float speed = phase == Phase.Finale ? 3.45f : 2.65f;
            maneuverTime -= dt;
            switch (travel)
            {
                case Travel.Stage:
                    if (maneuverTime <= 0f)
                    {
                        travel = Travel.Windup;
                        maneuverTime = .46f;
                        chargeGoal = new Vector2(Mathf.Clamp(position.x, -7.6f, 7.6f),
                            Mathf.Clamp(position.y + .28f, -4.8f, 1.1f));
                        return;
                    }
                    if ((bossGoal - bossCenter).sqrMagnitude < .0225f)
                    {
                        float x = Random.Range(2.4f, 5.9f);
                        bossGoal = new Vector2(bossCenter.x > 0f ? -x : x, Stage.y);
                    }
                    break;
                case Travel.Windup:
                    if (maneuverTime <= 0f)
                    {
                        travel = Travel.Charge;
                        bossGoal = chargeGoal;
                    }
                    return;
                case Travel.Charge:
                    speed = phase == Phase.Finale ? 5.6f : 4.55f;
                    if ((bossGoal - bossCenter).sqrMagnitude < .0225f)
                    {
                        travel = Travel.Dancefloor;
                        maneuverTime = 1.0f;
                        rhythm = Mathf.Min(rhythm, .36f);
                        return;
                    }
                    break;
                case Travel.Dancefloor:
                    if (maneuverTime <= 0f)
                    {
                        travel = Travel.Return;
                        bossGoal = new Vector2(Mathf.Clamp(bossCenter.x, -5.7f, 5.7f), Stage.y);
                    }
                    return;
                case Travel.Return:
                    speed += .85f;
                    if ((bossGoal - bossCenter).sqrMagnitude < .0225f)
                    {
                        bossCenter = bossGoal;
                        travel = Travel.Stage;
                        maneuverTime = Random.Range(7.3f, 11.5f);
                        return;
                    }
                    break;
            }
            Vector2 difference = bossGoal - bossCenter;
            bossDirection = DirectionIndex(difference);
            bossStride += dt;
            bossCenter = Vector2.MoveTowards(bossCenter, bossGoal, speed * dt);
            bossMoving = difference.sqrMagnitude > .0001f;
        }

        private void AdvanceCast(float dt)
        {
            if (castingAttack < 0)
                return;
            float before = castElapsed;
            castElapsed += dt;
            if (before < SpellRelease && castElapsed >= SpellRelease)
            {
                combat.StartAttack(castingAttack, position + Vector2.up * .20f, phase == Phase.Finale, CastPoint);
                sound.PlayAttack(castingAttack);
            }
            if (castElapsed >= SpellDuration)
                castingAttack = -1;
        }

        private void SetPosition(Vector2 feet)
        {
            position = new Vector2(Mathf.Clamp(feet.x, Dancefloor.xMin + .27f, Dancefloor.xMax - .27f),
                Mathf.Clamp(feet.y, Dancefloor.yMin + .30f, Dancefloor.yMax - 1.05f));
            player.transform.position = position;
        }

        private void Cast()
        {
            bool finale = phase == Phase.Finale;
            int options = finale ? 5 : 3;
            int next = Random.Range(0, previousAttack >= 0 ? options - 1 : options);
            if (previousAttack >= 0 && next >= previousAttack)
                next++;
            previousAttack = next;
            castingAttack = next;
            castElapsed = 0f;
            song = Songs[next];
            songUntil = Time.time + 1.22f;
            rhythm = finale ? Random.Range(1.72f, 2.48f)
                : phase == Phase.Shielded ? Random.Range(2.74f, 3.55f) : Random.Range(3.25f, 4.12f);
        }

        private void LoseLife()
        {
            lives = Mathf.Max(0, lives - 1);
            grace = 1.08f;
            damageFlash = .55f;
            sound.Hurt();
            if (lives > 0)
                return;
            phase = Phase.Defeat;
            sound.StopMusic();
            StopForSceneBeat();
            StartCoroutine(Retry());
        }

        private void ApplyHits(int amount)
        {
            if (amount <= 0)
                return;
            bool hadShield = Shielded;
            hits = Mathf.Min(ShieldHits + FinaleHits, hits + amount);
            damageFlash = .9f;
            if (hadShield && !Shielded)
            {
                phase = Phase.Finale;
                visualBurst = .72f;
                sound.BreakShield();
                rhythm = Mathf.Min(rhythm, .85f);
            }
            if (hits < ShieldHits + FinaleHits)
                return;

            phase = Phase.Victory;
            sound.StopMusic();
            StopForSceneBeat();
            sound.BreakShield();
            StartCoroutine(Win());
        }

        private void StopForSceneBeat()
        {
            candy?.Hide();
            combat.Clear();
            castingAttack = -1;
            bossMoving = false;
            songUntil = 0f;
            rollRemaining = 0f;
            heroine.flipX = false;
            heroine.transform.localRotation = Quaternion.identity;
            heroine.transform.localScale = stepAnchor;
            heroine.color = Color.white;
            walking.SetFacing(facing);
            player.BeginActivity();
        }

        private IEnumerator CreateWeapon()
        {
            yield return Speak(weaponDialogue);
            for (float t = 0; t < .62f; t += Time.deltaTime)
            {
                art.Burst(position + Vector2.up * .65f, t / .62f, Cyan, .68f);
                yield return null;
            }
            art.Burst(position, 1, Cyan, 0);
            player.EndActivity();
            phase = Phase.Shielded;
            rhythm = 1.25f;
        }

        private IEnumerator Retry()
        {
            player.SetActivityScreen(.27f, "Силы кончились");
            yield return new WaitForSeconds(1.1f);
            if (!LocationTransition.Load(SceneManager.GetActiveScene().name, .6f))
                player.EndActivity();
        }

        private IEnumerator Win()
        {
            for (float t = 0; t < .75f; t += Time.deltaTime)
            {
                art.Burst(bossCenter, t / .75f, Pink, .64f);
                yield return null;
            }
            art.Burst(Stage, 1, Pink, 0f);
            yield return Speak(ending);
            Vector2 release = bossCenter;
            for (float t = 0; t < 1.3f; t += Time.deltaTime)
            {
                float progress = t / 1.3f;
                art.Burst(release, progress, Pink, 2.8f);
                yield return null;
            }
            art.Burst(release, 1f, Pink, 0f);
            if (LocationTransition.Advance(nextScene, .55f))
                yield break;
            player.EndActivity();
            victoryDone = true;
        }

        private IEnumerator Speak(DialogueLine[] dialogue)
        {
            bool finished = false;
            if (player.TryShowDialogue(dialogue, () => finished = true))
                yield return new WaitUntil(() => finished);
        }

        private void OnGUI()
        {
            if (GameMenu.BlocksGameplayInput && Event.current.type != EventType.Repaint)
                return;

            if (Event.current.type != EventType.Repaint || art == null)
                return;

            float scale = Mathf.Clamp(Screen.height / 760f, .52f, 2f);
            Matrix4x4 before = GUI.matrix;
            GUI.matrix = Matrix4x4.Scale(new Vector3(scale, scale, 1));
            float width = Screen.width / scale, height = Screen.height / scale;
            titleStyle ??= Label(16, TextAnchor.MiddleLeft, new Color(.98f, .89f, 1f));
            infoStyle ??= Label(12, TextAnchor.MiddleLeft, new Color(.90f, .80f, 1f));
            centreStyle ??= Label(13, TextAnchor.MiddleCenter, new Color(.93f, .79f, 1f));
            warningStyle ??= Label(23, TextAnchor.MiddleCenter, new Color(1, .56f, .74f));

            bool surviving = phase == Phase.Survival;
            Rect status = new(22, 22, 265, surviving ? 114 : 91);
            Ink(status, new Color(.06f, .035f, .125f, .93f));
            GUI.Label(new Rect(36, 31, 230, 23), "КСЮША", titleStyle);
            for (int i = 0; i < MaxLives; i++)
                Ink(new Rect(38 + i * 25, 60, 17, 11), i < lives ? Pink : new Color(.29f, .20f, .37f));
            GUI.Label(new Rect(38, 78, 219, 18), cooldown <= 0f ? "КУВЫРОК ГОТОВ" : "КУВЫРОК", infoStyle);
            if (cooldown > 0f)
                Ink(new Rect(159, 86, 96 * (1f - cooldown / RollCooldown), 3), Cyan);
            if (surviving)
            {
                int secondsLeft = Mathf.CeilToInt(SurvivalSeconds - survival);
                GUI.Label(new Rect(38, 102, 219, 18), $"ВЫЖИТЬ  {secondsLeft / 60:00}:{secondsLeft % 60:00}", infoStyle);
            }

            float left = width - 313;
            Ink(new Rect(left, 22, 291, 64), new Color(.06f, .035f, .125f, .93f));
            GUI.Label(new Rect(left + 15, 31, 255, 23), "АРБЕНИНА", titleStyle);
            Ink(new Rect(left + 15, 61, 260, 8), new Color(.23f, .17f, .37f));
            Ink(new Rect(left + 15, 61, 260 * BossHealth, 8), Shielded ? Cyan : Pink);

            if (Fighting)
            {
                string controls = Armed ? "WASD · ПРОБЕЛ · ЛКМ" : "WASD · ПРОБЕЛ";
                Ink(new Rect((width - 280) * .5f, height - 45, 280, 27), new Color(.06f, .035f, .125f, .90f));
                GUI.Label(new Rect((width - 280) * .5f, height - 45, 280, 27), controls, centreStyle);
                if (Time.time < songUntil)
                {
                    Ink(new Rect((width - 286) * .5f, 29, 286, 31), new Color(.06f, .035f, .125f, .91f));
                    GUI.Label(new Rect((width - 286) * .5f, 29, 286, 31), song, centreStyle);
                }
                combat.DrawWarnings(view, warningStyle, scale);
            }
            else if (victoryDone)
                GUI.Label(new Rect(0, height - 76, width, 40), "АРБЕНИНА ПОВЕРЖЕНА", centreStyle);

            GUI.matrix = before;
        }

        private GUIStyle Label(int size, TextAnchor anchor, Color tint) => new(GUI.skin.label)
        {
            font = player.PixelFont,
            fontSize = size, alignment = anchor,
            normal = { textColor = tint }
        };

        private static void Ink(Rect rectangle, Color color)
        {
            Color before = GUI.color;
            GUI.color = color;
            GUI.DrawTexture(rectangle, Texture2D.whiteTexture);
            GUI.color = before;
        }

        private void OnDestroy()
        {
            candy?.Dispose();
            art?.Dispose();
            sound?.Dispose();
        }
    }
}

