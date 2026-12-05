using System.Collections;
using UnityEngine;

namespace PupsGame
{
    [RequireComponent(typeof(SpriteRenderer))]
    public sealed class ChessTardisVisit : Interactable
    {
        [SerializeField] private TopDownCameraFollow cameraFollow;
        [SerializeField] private SceneBackgroundMusic backgroundMusic;
        [SerializeField] private AudioClip arrivalTrack;
        [SerializeField] private Sprite openTardis;
        [SerializeField] private GameObject doctorPrefab;
        [SerializeField] private Vector2 doorstep;
        [SerializeField] private Vector2[] livingRoomRoute;

        private static readonly DialogueLine[] Meeting =
        {
            new("Доктор", "Смотрю я как раз вовремя. Матч уже кипит! Ничего странного не происходило?"),
            new("Ксюша", "Нет, за исключением того, что мы в настоящем Муми-Доле"),
            new("Доктор", "Я думал, ты уже была здесь. Ладно, продолжай побеждать, посмотрим, что произойдет дальше")
        };

        private static readonly DialogueLine[][] DoctorLines =
        {
            new DialogueLine[] { new("Доктор", "Я понаблюдаю за игрой отсюда. Так держать! Продолжай побеждать, у тебя все шансы!") },
            new DialogueLine[] { new("Доктор", "Две победы! Теперь финал с Муми-папой. Мне особенно интересно, как он начнёт партию.") },
            new DialogueLine[] { new("Доктор", "Три победы подряд! Покажешь мне последний ход? Кажется, я понял, в какой момент всё решилось.") }
        };

        private SpriteRenderer tardis;
        private Color normalColor;
        private bool flashing;
        private bool opened;
        private PlayerInteraction actor;
        private Interactable doctorDialogue;
        private int wins;
        private bool playingArrivalTrack;
        internal Interactable Doctor => doctorDialogue;
        internal event System.Action<Interactable> DoctorArrived;

        public override string Prompt => flashing && !opened ? base.Prompt : null;

        private void Awake()
        {
            tardis = GetComponent<SpriteRenderer>();
            normalColor = tardis.color;
        }

        internal void UpdateTournament(int victoryCount)
        {
            wins = victoryCount;
            if (doctorDialogue != null)
                doctorDialogue.SetDialogueLines(DoctorLines[wins - 1]);
        }

        internal void Announce(PlayerInteraction player, DialogueLine[] victoryDialogue)
        {
            gameObject.SetActive(true);
            flashing = true;
            actor = player;
            actor.BeginActivity();
            if (backgroundMusic != null && arrivalTrack != null)
            {
                backgroundMusic.PlayTrack(arrivalTrack);
                playingArrivalTrack = true;
            }
            StartCoroutine(ShowArrival(victoryDialogue));
        }

        private void Update()
        {
            if (flashing)
            {
                Color color = normalColor;
                color.a *= .68f + .32f * Mathf.Cos(Time.unscaledTime * 5f);
                tardis.color = color;
            }
        }

        private IEnumerator ShowArrival(DialogueLine[] victoryDialogue)
        {
            yield return cameraFollow.PanTo(actor.transform, transform, 1.15f);
            var lines = new DialogueLine[victoryDialogue.Length + 2];
            victoryDialogue.CopyTo(lines, 0);
            lines[lines.Length - 2] = new("Ксюша", "Смотрите, на веранде что-то мигает! Это ТАРДИС?");
            lines[lines.Length - 1] = new("Муми-папа", "Да, прямо у перил. Давай посмотрим, кто прилетел.");
            yield return ShowDialogue(lines);
            yield return cameraFollow.PanTo(transform, actor.transform, 1f);
            ReleasePlayer();
        }

        public override void Interact(PlayerInteraction player)
        {
            if (!flashing || opened || actor != null || player.IsBusy)
                return;

            opened = true;
            flashing = false;
            tardis.color = normalColor;
            tardis.sprite = openTardis;
            actor = player;
            actor.BeginActivity();
            StartCoroutine(WelcomeDoctor());
        }

        private IEnumerator WelcomeDoctor()
        {
            yield return new WaitForSeconds(.18f);
            Vector3 door = transform.position + Vector3.up * .12f;
            GameObject doctor = Instantiate(doctorPrefab, door, Quaternion.identity, transform.parent);
            doctor.name = "Doctor";
            var depth = doctor.AddComponent<TopDownDepthSort>();
            depth.OrderOverride = tardis.sortingOrder + 1;
            var appearance = doctor.GetComponent<SpriteRenderer>();
            Color color = appearance.color;
            appearance.color = new Color(color.r, color.g, color.b, 0f);
            const float exitSeconds = .9f;
            Vector3 arrival = new(doorstep.x, doorstep.y, door.z);
            if (Vector2.Distance(actor.transform.position, arrival) < .6f)
                arrival.x += actor.transform.position.x <= arrival.x ? .6f : -.6f;
            for (float elapsed = 0f; elapsed < exitSeconds; elapsed += Time.deltaTime)
            {
                doctor.transform.position = Vector3.Lerp(door, arrival, Mathf.SmoothStep(0f, 1f, elapsed / exitSeconds));
                appearance.color = new Color(color.r, color.g, color.b, color.a * Mathf.Clamp01(elapsed / .3f));
                yield return null;
            }
            doctor.transform.position = arrival;
            appearance.color = color;
            depth.OrderOverride = null;

            yield return ShowDialogue(Meeting);
            yield return cameraFollow.PanTo(actor.transform, doctor.transform, .75f);
            foreach (Vector2 point in livingRoomRoute)
            {
                Vector3 destination = new(point.x, point.y, door.z);
                while (doctor.transform.position != destination)
                {
                    doctor.transform.position = Vector3.MoveTowards(doctor.transform.position, destination, 1.55f * Time.deltaTime);
                    yield return null;
                }
            }

            RestoreBackgroundMusic();
            doctor.GetComponent<NpcDirectionalAnimation>().FaceDown();
            var feet = doctor.AddComponent<BoxCollider2D>();
            feet.offset = new Vector2(0f, .13f);
            feet.size = new Vector2(.34f, .26f);
            doctorDialogue = doctor.AddComponent<Interactable>();
            doctorDialogue.SetDialogueLines(DoctorLines[wins - 1], "поговорить с Доктором");
            DoctorArrived?.Invoke(doctorDialogue);
            yield return cameraFollow.PanTo(doctor.transform, actor.transform, .9f);
            ReleasePlayer();
        }

        private IEnumerator ShowDialogue(DialogueLine[] lines)
        {
            bool done = false;
            if (actor.TryShowDialogue(lines, () => done = true))
                yield return new WaitUntil(() => done);
        }

        private void ReleasePlayer()
        {
            if (actor == null)
                return;

            cameraFollow.SetTarget(actor.transform);
            actor.EndActivity();
            actor = null;
        }

        private void RestoreBackgroundMusic()
        {
            if (!playingArrivalTrack)
                return;

            playingArrivalTrack = false;
            if (backgroundMusic != null)
                backgroundMusic.RestoreTrack();
        }

        protected override void OnDisable()
        {
            base.OnDisable();
            StopAllCoroutines();
            RestoreBackgroundMusic();
            ReleasePlayer();
        }
    }
}
