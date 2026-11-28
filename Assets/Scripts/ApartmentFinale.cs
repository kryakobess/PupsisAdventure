using System;
using System.Collections;
using UnityEngine;

namespace PupsGame
{
    public sealed class ApartmentFinale : MonoBehaviour
    {
        [SerializeField] private PlayerInteraction player;
        [SerializeField] private TopDownCameraFollow cameraFollow;
        [SerializeField] private GameObject strangerPrefab;
        [SerializeField] private GameObject doctorPrefab;
        [SerializeField] private GameObject kuritaPrefab;
        [SerializeField] private Sprite closedTardis;
        [SerializeField] private Sprite openTardis;
        [SerializeField] private Sprite unconsciousKurita;
        [SerializeField] private SpriteRenderer bed;
        [SerializeField] private SpriteRenderer blanket;
        [SerializeField] private SpriteRenderer kettle;
        [SerializeField] private TeaFairyFlight fairy;
        [SerializeField] private Sprite moominhouse;
        [SerializeField] private Sprite spruce;
        [SerializeField] private Sprite[] arbeninaFrames;
        [SerializeField] private Sprite[] patrickFrames;
        [SerializeField] private Sprite[] kissFrames;

        private static readonly Vector2 KsyushaPlace = new(2.82f, -.16f);
        private static readonly Vector2 ArbeninaPlace = new(1.76f, .42f);
        private static readonly Vector2 KuritaPlace = new(3.43f, -.79f);
        private static readonly Vector2 TardisPlace = new(.42f, .5f);
        private static readonly Vector2 Door = new(.53f, .56f);
        private static readonly Vector2 Doorstep = new(.53f, -.40f);
        private static readonly Vector2 DoctorPlace = new(1.15f, -.46f);
        private static readonly Vector2 PatrickPlace = new(.16f, -.91f);
        private static readonly Vector2 KissCenter = new(2.78f, -.59f);
        private const float KissHalfSpacing = .247f;
        private static readonly Vector2 PortalPlace = new(1.15f, .81f);
        private static readonly Color Pink = new(1f, .38f, .70f);
        private static readonly Color Blue = new(.47f, .76f, 1f);
        private static readonly Color Green = new(.70f, 1f, .60f);

        private const string Ksyusha = "Ксюша";
        private const string Kurita = "Курита";
        private const string Arbenina = "Арбенина";
        private const string Doctor = "Доктор";
        private const string Patrick = "Патрик";
        private const string Fairy = "Фея";

        private static readonly DialogueLine[] Reunion =
        {
            new(Kurita, "Ксюш?.. Это наша квартира? Ты правда здесь?"),
            new(Ksyusha, "Я здесь. Мы победили. Твоя сила вернулась, и моя тоже."),
            new(Kurita, "Погоди. Я вспомнил, зачем вчера прятал коробку за молоком. У тебя же сегодня день рождения!"),
            new(Ksyusha, "Так вот почему в холодильнике стоит торт! А я всё гадала, откуда он взялся."),
            new(Arbenina, "Пожалуйста… пощади меня. Я всё отдала. Только не оставляй меня здесь одну."),
            new(Ksyusha, "Я…")
        };

        private static readonly DialogueLine[] Visitors =
        {
            new(Doctor, "Наконец-то. На веранде остался след от взлёта. Мы с Патриком по нему нашли вторую ТАРДИС и вытащили из её памяти последний адрес."),
            new(Patrick, "Твой выброс энергии подсказал, в какой именно момент вас искать. Доктор вёл машину, я сверял след."),
            new(Ksyusha, "А с Арбениной что теперь будет?"),
            new(Doctor, "Мы возьмём её с собой. Поможем ей прийти в себя и проследим, чтобы она больше никому не навредила."),
            new(Arbenina, "Вы… правда поможете мне?"),
            new(Patrick, "Да. Начнём с того, что ты расскажешь нам всё по дороге. Пойдём."),
            new(Doctor, "А вы двое побудьте вместе. Кажется, у вас ещё есть планы на сегодня.")
        };

        private static readonly DialogueLine[] AfterDeparture =
        {
            new(Kurita, "Я ничего не помнил, но всё время чувствовал, что должен дождаться тебя."),
            new(Ksyusha, "А я боялась, что найду тебя и ты меня не узнаешь. Мне так хорошо снова слышать твой голос."),
            new(Kurita, "Я тебя узнал бы даже по тому, как ты ставишь чайник. Только вот когда нам теперь праздновать?"),
            new(Ksyusha, "Торт-то ещё в холодильнике. Но как успеть собрать всех до полуночи?")
        };

        private static readonly DialogueLine[] AfterKiss =
        {
            new(Kurita, "С днём рождения, Ксюш. Я хотел сказать это ещё утром."),
            new(Ksyusha, "Я так рада, что ты рядом. Побудь со мной ещё минутку?"),
            new(Kurita, "Конечно. А с праздником мы что-нибудь придумаем.")
        };

        private static readonly DialogueLine[] FairyPlan =
        {
            new(Fairy, "Это вы зря переживаете. Я уже придумала, как всё устроить!"),
            new(Fairy, "Берите торт. В Муми-долине как раз самое время зажигать свечи."),
            new(Kurita, "Снова через портал?"),
            new(Fairy, "Не пугайтесь. Этот я открою прямо к Муми-дому. Смотрите!")
        };

        private ApartmentReturnEffects effects;
        private ApartmentValleyPortal portal;
        private Transform focus;
        private SpriteRenderer arbenina, kurita, doctor, patrick, tardis;

        public bool IsReadyForCredits { get; private set; }

        private IEnumerator Start()
        {
            player.BeginActivity();
            var body = player.GetComponent<Rigidbody2D>();
            body.simulated = false;
            body.position = KsyushaPlace;
            player.transform.position = KsyushaPlace;
            var movement = player.GetComponent<TopDownMovement>();
            movement.SetFacing(Vector2.right);
            effects = new ApartmentReturnEffects(transform);
            focus = new GameObject("Кадр эпилога").transform;
            focus.SetParent(transform, false);
            focus.position = new Vector2(2.66f, -.22f);
            cameraFollow.SetTarget(focus);
            cameraFollow.SetFocusZoom(.24f);

            arbenina = Spawn(strangerPrefab, Arbenina, ArbeninaPlace);
            arbenina.GetComponent<NpcDirectionalAnimation>().ChangeCostume(arbeninaFrames);
            arbenina.GetComponent<NpcDirectionalAnimation>().FaceRight();
            tardis = effects.MakeSprite("ТАРДИС", closedTardis, TardisPlace, 970);
            tardis.enabled = false;

            Bounds mattress = bed.bounds;
            Vector2 asleepAt = new(Mathf.Lerp(mattress.min.x, mattress.max.x, .53f),
                Mathf.Lerp(mattress.min.y, mattress.max.y, .55f));
            var asleep = effects.MakeSprite("Курита на кровати", unconsciousKurita, asleepAt, bed.sortingOrder + 1);
            asleep.transform.rotation = Quaternion.Euler(0, 0, 118f);
            blanket.sortingOrder = bed.sortingOrder + 2;
            while (LocationTransition.IsActive)
                yield return null;

            yield return Animate(2.25f, t => effects.DrawEnergy(KsyushaPlace + Vector2.up * .82f,
                asleepAt + Vector2.up * .27f, ArbeninaPlace + Vector2.up * .91f, Pink,
                Mathf.SmoothStep(0f, 1f, t * 3f) * (1f - Mathf.InverseLerp(.68f, 1f, t)), returning: true));
            effects.Clear();
            yield return WakeKurita(asleep);
            yield return Speak(Reunion);

            movement.SetFacing(Vector2.left);
            kurita.GetComponent<NpcDirectionalAnimation>().FaceLeft();
            StartCoroutine(Frame(new Vector2(1.95f, -.35f), .55f));
            yield return Materialize(false);
            yield return ReceiveVisitors();
            yield return Speak(Visitors);
            yield return Depart();

            yield return Frame(new Vector2(2.44f, -.28f), .63f);
            yield return WalkKsyusha(movement, new Vector2(2.12f, -.53f), .75f);
            movement.SetFacing(Vector2.right);
            yield return Speak(AfterDeparture);
            yield return Kiss(movement);
            yield return Speak(AfterKiss);

            fairy.Begin((Vector2)kettle.bounds.center + new Vector2(.04f, .15f));
            yield return new WaitForSecondsRealtime(1.15f);
            yield return Speak(FairyPlan);
            movement.SetFacing(Vector2.left);
            fairy.Intensify();
            portal = new ApartmentValleyPortal(transform, effects, PortalPlace, moominhouse, spruce);
            yield return Animate(2.1f, t =>
            {
                portal.Draw(t, Time.unscaledTime);
                effects.Burst(PortalPlace, Green, t, 1.28f);
            });
            effects.Clear();
            fairy.enabled = false;
            cameraFollow.enabled = false;
            IsReadyForCredits = true;
            yield return new WaitForSecondsRealtime(1.5f);
            LocationTransition.Load("Location11", .75f);
        }

        private IEnumerator Kiss(TopDownMovement movement)
        {
            var heroine = player.GetComponent<SpriteRenderer>();
            var kuritaWalk = kurita.GetComponent<NpcDirectionalAnimation>();
            var heroineFeet = KissCenter - Vector2.right * KissHalfSpacing;
            var kuritaFeet = KissCenter + Vector2.right * KissHalfSpacing;
            Vector2 kuritaStart = kurita.transform.position;
            const float approachSeconds = .67f;
            StartCoroutine(WalkKsyusha(movement, heroineFeet, approachSeconds));
            yield return Animate(approachSeconds, t => kurita.transform.position = Vector2.Lerp(kuritaStart, kuritaFeet, t));
            movement.SetFacing(Vector2.right);
            kuritaWalk.FaceLeft();

            var pose = effects.MakeSprite("Ксюша и Курита — поцелуй", kissFrames[0], KissCenter,
                Mathf.Max(heroine.sortingOrder, kurita.sortingOrder) + 1);
            heroine.enabled = kurita.enabled = false;
            yield return new WaitForSecondsRealtime(.20f);
            pose.sprite = kissFrames[1];
            yield return new WaitForSecondsRealtime(.78f);
            pose.sprite = kissFrames[2];
            yield return new WaitForSecondsRealtime(.34f);
            pose.enabled = false;
            Destroy(pose.gameObject);
            heroine.enabled = kurita.enabled = true;
            yield return new WaitForSecondsRealtime(.25f);
        }

        private IEnumerator WalkKsyusha(TopDownMovement movement, Vector2 target, float seconds)
        {
            var heroine = player.GetComponent<SpriteRenderer>();
            Vector2 from = player.transform.position;
            Vector2 heading = target - from;
            movement.SetFacing(heading);
            yield return Animate(seconds, t =>
            {
                player.transform.position = Vector2.Lerp(from, target, t);
                heroine.sprite = movement.GetWalkPose(heading, t * seconds);
            });
            movement.SetFacing(heading);
        }

        private IEnumerator WakeKurita(SpriteRenderer asleep)
        {
            Vector2 lying = asleep.transform.position;
            Vector2 edge = new(bed.bounds.min.x + .25f, Mathf.Lerp(bed.bounds.min.y, bed.bounds.max.y, .45f));
            kurita = Spawn(kuritaPrefab, Kurita, edge);
            var animation = kurita.GetComponent<NpcDirectionalAnimation>();
            animation.FaceLeft();
            animation.enabled = false;
            kurita.enabled = false;
            yield return Animate(.52f, t =>
            {
                asleep.transform.position = Vector2.Lerp(lying, edge, t);
                asleep.transform.rotation = Quaternion.Euler(0f, 0f, Mathf.Lerp(118f, 76f, t));
                asleep.color = new Color(1f, 1f, 1f, 1f - Mathf.InverseLerp(.7f, 1f, t));
            });
            Destroy(asleep.gameObject);
            kurita.enabled = true;
            yield return Animate(.46f, t => kurita.transform.position =
                Vector2.Lerp(edge, KuritaPlace, t) + Vector2.up * Mathf.Sin(t * Mathf.PI) * .20f);
            animation.enabled = true;
            animation.FaceLeft();
        }

        private IEnumerator ReceiveVisitors()
        {
            tardis.sprite = openTardis;
            doctor = Spawn(doctorPrefab, Doctor, Door);
            doctor.GetComponent<NpcDirectionalAnimation>().FaceDown();
            yield return ExitTardis(doctor, DoctorPlace);

            patrick = effects.MakeSprite("Патрик Джейн", patrickFrames[0], Door, 999);
            patrick.transform.localScale = Vector3.one * .89f;
            patrick.gameObject.AddComponent<NpcDirectionalAnimation>().ChangeCostume(patrickFrames);
            yield return ExitTardis(patrick, PatrickPlace);
            tardis.sprite = closedTardis;
            doctor.GetComponent<NpcDirectionalAnimation>().FaceRight();
            patrick.GetComponent<NpcDirectionalAnimation>().FaceRight();
        }

        private IEnumerator ExitTardis(SpriteRenderer actor, Vector2 stop)
        {
            actor.color = new Color(1f, 1f, 1f, 0f);
            yield return Walk(actor, Doorstep, 1.9f, appearing: true);
            yield return Walk(actor, stop, 1.8f);
        }

        private IEnumerator Depart()
        {
            tardis.sprite = openTardis;
            yield return EnterTardis(patrick);
            yield return EnterTardis(arbenina);
            yield return EnterTardis(doctor);
            tardis.sprite = closedTardis;
            yield return new WaitForSecondsRealtime(.28f);
            yield return Materialize(true);
        }

        private IEnumerator EnterTardis(SpriteRenderer actor)
        {
            yield return Walk(actor, Doorstep, 1.65f);
            yield return Walk(actor, Door, 1.56f, disappearing: true);
            actor.gameObject.SetActive(false);
        }

        private IEnumerator Materialize(bool leaving)
        {
            tardis.enabled = true;
            yield return Animate(1.5f, t =>
            {
                float presence = leaving ? 1f - t : t;
                float pulse = .46f + .54f * Mathf.Pow(Mathf.Abs(Mathf.Cos(t * 20f)), 2f);
                tardis.color = new Color(1f, 1f, 1f, presence * pulse);
                effects.Burst(TardisPlace + Vector2.up * .98f, Blue, t, .9f);
            });
            tardis.enabled = !leaving;
            tardis.color = Color.white;
            effects.Clear();
        }

        private IEnumerator Frame(Vector2 point, float seconds)
        {
            Vector2 from = focus.position;
            yield return Animate(seconds, t => focus.position = Vector2.Lerp(from, point, t));
        }

        private SpriteRenderer Spawn(GameObject prefab, string label, Vector2 position)
        {
            GameObject actor = Instantiate(prefab, position, Quaternion.identity, transform);
            actor.name = label;
            if (actor.TryGetComponent(out Collider2D collider))
                collider.enabled = false;
            if (actor.TryGetComponent(out Interactable interaction))
                interaction.enabled = false;
            return actor.GetComponent<SpriteRenderer>();
        }

        private IEnumerator Speak(DialogueLine[] lines)
        {
            bool done = false;
            if (player.TryShowDialogue(lines, () => done = true))
                yield return new WaitUntil(() => done);
        }

        private static IEnumerator Walk(SpriteRenderer actor, Vector2 point, float speed,
            bool appearing = false, bool disappearing = false)
        {
            Vector2 from = actor.transform.position;
            yield return Animate(Vector2.Distance(from, point) / speed, t =>
            {
                actor.transform.position = Vector2.Lerp(from, point, t);
                if (appearing || disappearing)
                    actor.color = new Color(1f, 1f, 1f, appearing ? t : 1f - t);
            });
        }

        private static IEnumerator Animate(float seconds, Action<float> draw)
        {
            for (float time = 0f; time < seconds; time += Time.unscaledDeltaTime)
            {
                draw(Mathf.SmoothStep(0f, 1f, time / seconds));
                yield return null;
            }
            draw(1f);
        }

        private void OnDestroy()
        {
            portal?.Dispose();
            effects?.Dispose();
        }
    }
}
