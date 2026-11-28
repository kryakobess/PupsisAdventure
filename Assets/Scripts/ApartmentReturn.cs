using System;
using System.Collections;
using UnityEngine;

namespace PupsGame
{
    public sealed class ApartmentReturn : MonoBehaviour
    {
        [SerializeField] private PlayerInteraction player;
        [SerializeField] private TopDownCameraFollow cameraFollow;
        [SerializeField] private SceneBackgroundMusic music;
        [SerializeField] private AudioClip strangerMusic;
        [SerializeField] private GameObject strangerPrefab;
        [SerializeField] private GameObject tardisPrefab;
        [SerializeField] private Sprite openTardis;
        [SerializeField] private Sprite sleepingHeroine;
        [SerializeField] private Sprite unconsciousKurita;
        [SerializeField] private SpriteRenderer bed;
        [SerializeField] private SpriteRenderer blanket;
        [SerializeField] private SpriteRenderer kettle;
        [SerializeField] private Sprite[] unmaskedFrames;
        [SerializeField] private Sprite[] fairyFrames;
        [SerializeField] private string nextScene = "Location09";
        [SerializeField] private Vector2 entrance;
        [SerializeField] private Vector2[] entranceRoute;
        [SerializeField] private Vector2 livingRoomStop;

        private static readonly Vector2 KitchenArrival = new(-4.29f, .44f);
        private static readonly Vector2 Bedside = new(3.04f, .2f);
        private static readonly Vector2 NightTardisPosition = new(.98f, .40f);
        private const float WalkSpeed = 2.05f;
        private const string Ksyusha = "Ксюша";
        private const string Arbenina = "Арбенина";
        private const string Stranger = "Незнакомец";
        private const string Fairy = "Фея";
        private static readonly Color PortalColor = new(.77f, 1f, .62f);
        private static readonly Color EnergyColor = new(1f, .37f, .66f);
        private static readonly DialogueLine[] EntranceDialogue =
        {
            new(Stranger, "Уже ушли."),
            new(Stranger, "След ещё тёплый."),
            new(Stranger, "Значит, я как раз вовремя.")
        };
        private static readonly DialogueLine[] RevealDialogue =
        {
            new(Arbenina, "Вот я и вернулась. С этой квартиры всё началось."),
            new(Arbenina, "Курита, подожди ещё минуту. Я оставила тебя за дверью, чтобы сначала оглядеться.")
        };
        private static readonly DialogueLine[] BedDialogue =
        {
            new(Arbenina, "Осталось недолго, Курита. Ты даже не проснёшься."),
            new(Arbenina, "С твоей помощью я наконец осуществлю то, что задумала. Столько лет я ждала этого момента.")
        };
        private static readonly DialogueLine[] KitchenDialogue =
        {
            new(Fairy, "Ксюша… получилось. Ты дома."),
            new(Ksyusha, "Тише. В гостиной кто-то есть. Если там Курита, я заберу его."),
            new(Fairy, "Я совсем выдохлась после такой магии. Мне надо набраться сил. Можно я побуду в твоём чайнике?"),
            new(Ksyusha, "Конечно. Отдыхай. Дальше я сама.")
        };
        private static readonly DialogueLine[] PlanDialogue =
        {
            new(Ksyusha, "Отойди от Куриты. Что тебе от нас нужно?"),
            new(Arbenina, "Сила Пупсёжа. Я давно охочусь на пупсов. Понадобились годы, чтобы найти тех, у кого столько энергии, сколько у вас двоих."),
            new(Arbenina, "В Муми-долине я почти уговорила тебя довериться мне. Ещё немного — и ты сама отдала бы мне нужную силу. Потом влез Патрик."),
            new(Arbenina, "Пришлось угнать ТАРДИС. Внутри лежали эта маска и костюм. С ними я могла вернуться сюда, пока вы с Куритой спали."),
            new(Ksyusha, "Что ты с нами сделала?")
        };
        private static readonly DialogueLine[] MemoryDialogue =
        {
            new(Arbenina, "Я приходила сюда ночью и забирала по капле. Хотела, чтобы вы списывали усталость и провалы в памяти на плохой сон."),
            new(Arbenina, "Из вас обоих энергия текла легко. К утру вы уже ничего не помнили."),
            new(Arbenina, "А потом объявился Доктор. Я поняла, что он рано или поздно заметит, как меняется ваша ветка времени."),
            new(Arbenina, "Ждать больше было нельзя. Я напала на его ТАРДИС и забрала Куриту. Теперь у меня почти всё, что нужно.")
        };
        private static readonly DialogueLine[] LastDialogue =
        {
            new(Ksyusha, "Я остановлю тебя. Курита останется со мной."),
            new(Arbenina, "Это мы ещё посмотрим, Ксюша.")
        };

        private Rigidbody2D body;
        private SpriteRenderer heroine;
        private Transform arbenina;
        private SpriteRenderer costume;
        private NpcDirectionalAnimation walkAnimation;
        private SpriteRenderer kurita;
        private SpriteRenderer fairy;
        private ApartmentConfrontation confrontation;
        private float siphonStartedAt = -1f;
        private ApartmentReturnEffects effects;

        private IEnumerator Start()
        {
            body = player.GetComponent<Rigidbody2D>();
            heroine = player.GetComponent<SpriteRenderer>();
            effects = new ApartmentReturnEffects(transform);
            player.BeginActivity();
            body.simulated = false;
            heroine.enabled = false;

            arbenina = SpawnStranger("Незнакомец", entrance);
            costume = arbenina.GetComponent<SpriteRenderer>();
            walkAnimation = arbenina.GetComponent<NpcDirectionalAnimation>();
            cameraFollow.SetTarget(arbenina);
            while (LocationTransition.IsActive)
                yield return null;

            music.PlayTrack(strangerMusic);
            foreach (Vector2 point in entranceRoute)
                yield return Walk(arbenina, point, 1.6f);
            yield return Walk(arbenina, livingRoomStop, 1.6f);
            walkAnimation.FaceDown();
            yield return Show(EntranceDialogue);
            yield return Reveal();
            yield return Show(RevealDialogue);
            yield return BringKurita();
            yield return Show(BedDialogue);
            yield return ArriveInKitchen();
            EnableConfrontation();
        }

        private Transform SpawnStranger(string label, Vector2 position)
        {
            Transform figure = Instantiate(strangerPrefab, position, Quaternion.identity, transform).transform;
            figure.name = label;
            return figure;
        }

        private IEnumerator Reveal()
        {
            float size = costume.bounds.size.y;
            Vector2 face = (Vector2)arbenina.position + new Vector2(0f, size * .72f);
            SpriteRenderer mask = effects.MakeMask(face, size * .22f);
            Sprite previous = costume.sprite;
            Rect spriteRect = previous.rect;
            spriteRect.yMin = spriteRect.yMax - 52f;
            Sprite hatSprite = Sprite.Create(previous.texture, spriteRect, new Vector2(.5f, .5f),
                previous.pixelsPerUnit, 0, SpriteMeshType.FullRect);
            Vector2 hatStart = (Vector2)arbenina.position + Vector2.up * (size - .15f);
            SpriteRenderer hat = effects.MakeSprite("Снятая шляпа", hatSprite, hatStart, 2799);
            walkAnimation.ChangeCostume(unmaskedFrames);
            arbenina.name = Arbenina;
            for (float elapsed = 0f; elapsed < .75f; elapsed += Time.deltaTime)
            {
                float p = Mathf.SmoothStep(0f, 1f, elapsed / .75f);
                mask.transform.position = face + new Vector2(-.43f, -.57f) * p;
                mask.transform.rotation = Quaternion.Euler(0f, 0f, 39f * p);
                mask.color = new Color(1f, 1f, 1f, 1f - Mathf.InverseLerp(.62f, 1f, p));
                hat.transform.position = hatStart + new Vector2(.65f, -.48f) * p + Vector2.up * Mathf.Sin(p * Mathf.PI) * .24f;
                hat.transform.rotation = Quaternion.Euler(0f, 0f, -32f * p);
                hat.color = mask.color;
                yield return null;
            }
            Destroy(mask.gameObject);
            Destroy(hat.gameObject);
            Destroy(hatSprite);
        }

        private IEnumerator BringKurita()
        {
            for (int i = entranceRoute.Length - 1; i >= 0; i--)
                yield return Walk(arbenina, entranceRoute[i], WalkSpeed);
            yield return Walk(arbenina, entrance, WalkSpeed);
            walkAnimation.FaceDown();
            kurita = effects.MakeSprite("Курита без сознания", unconsciousKurita,
                (Vector2)arbenina.position + new Vector2(.47f, .16f), 1008);
            Vector3 onFloor = kurita.transform.position;
            yield return Animate(.48f, progress => kurita.transform.position =
                Vector3.Lerp(onFloor, CarryPosition(), progress));

            Action carry = () =>
            {
                kurita.transform.position = CarryPosition();
                kurita.sortingOrder = costume.sortingOrder + 4;
            };
            foreach (Vector2 point in entranceRoute)
                yield return Walk(arbenina, point, 1.65f, carry);
            yield return Walk(arbenina, livingRoomStop, 1.65f, carry);
            yield return Walk(arbenina, Bedside, 1.65f, carry);
            walkAnimation.FaceRight();
            Vector3 inArms = kurita.transform.position;
            Vector3 bedPosition = MattressPoint(.53f, .55f);
            yield return Animate(.62f, progress =>
            {
                kurita.transform.position = Vector3.Lerp(inArms, bedPosition, progress);
                kurita.transform.rotation = Quaternion.Euler(0, 0, Mathf.Lerp(0, 118f, progress));
            });
            kurita.sortingOrder = bed.sortingOrder + 1;
            blanket.sortingOrder = bed.sortingOrder + 2;
        }

        private Vector3 CarryPosition() => arbenina.position + new Vector3(.1f,
            .7f + Mathf.Sin(Time.time * 11f) * .036f);

        private Vector3 MattressPoint(float x, float y)
        {
            Bounds area = bed.bounds;
            return new Vector3(Mathf.Lerp(area.min.x, area.max.x, x), Mathf.Lerp(area.min.y, area.max.y, y), 0f);
        }

        private IEnumerator ArriveInKitchen()
        {
            TeleportPlayer(KitchenArrival);
            yield return cameraFollow.PanTo(arbenina, player.transform, .95f);
            Vector2 fairyHome = KitchenArrival + new Vector2(.62f, 1.16f);
            fairy = effects.MakeSprite("Чайная фея", fairyFrames[0], fairyHome, 1010);
            fairy.transform.localScale = Vector3.one * .42f;
            yield return Animate(1.15f, t =>
            {
                effects.Burst(KitchenArrival + Vector2.up * .65f, PortalColor, t);
                heroine.enabled = t > .36f;
                fairy.color = new Color(1, 1, 1, Mathf.InverseLerp(.19f, .58f, t));
                AnimateFairy(fairyHome, t);
            });
            effects.Clear();
            heroine.enabled = true;
            player.GetComponent<TopDownMovement>().SetFacing(Vector2.right);
            bool done = false;
            if (!player.TryShowDialogue(KitchenDialogue, () => done = true))
                done = true;
            while (!done)
            {
                AnimateFairy(fairyHome, Time.time);
                yield return null;
            }

            Vector2 start = fairy.transform.position;
            Vector2 spout = (Vector2)kettle.bounds.center + new Vector2(.04f, .16f);
            yield return Animate(1.3f, t =>
            {
                Vector2 place = Vector2.Lerp(start, spout, t) + Vector2.up * Mathf.Sin(t * Mathf.PI) * .42f;
                AnimateFairy(place, Time.time, .055f);
                fairy.transform.localScale = Vector3.one * Mathf.Lerp(.42f, .055f, t * t);
                fairy.color = new Color(1, 1, 1, 1f - Mathf.InverseLerp(.8f, 1f, t));
                if (t >= .8f)
                    effects.Burst(spout, PortalColor, Mathf.InverseLerp(.8f, 1f, t), .38f);
            });
            fairy.gameObject.SetActive(false);
            effects.Clear();
        }

        private void AnimateFairy(Vector2 center, float time, float amplitude = .10f)
        {
            fairy.sprite = fairyFrames[(int)(Time.time * 11f) % fairyFrames.Length];
            fairy.transform.position = center + Vector2.up * Mathf.Sin(time * 5.1f) * amplitude;
        }

        private void EnableConfrontation()
        {
            var obstacle = arbenina.gameObject.AddComponent<BoxCollider2D>();
            obstacle.size = new Vector2(.32f, .23f);
            obstacle.offset = new Vector2(0, .15f);
            var zone = new GameObject("Поговорить с Арбениной");
            zone.transform.SetParent(arbenina, false);
            var area = zone.AddComponent<BoxCollider2D>();
            area.isTrigger = true;
            area.offset = new Vector2(0, .17f);
            area.size = new Vector2(1.2f, .78f);
            confrontation = zone.AddComponent<ApartmentConfrontation>();
            confrontation.Talk = TalkToArbenina;
            walkAnimation.FaceRight();
            siphonStartedAt = Time.unscaledTime;
            body.simulated = true;
            player.EndActivity();
        }

        private void LateUpdate()
        {
            if (siphonStartedAt < 0f)
                return;

            Vector2 source = kurita.transform.position + Vector3.up * .28f;
            Vector2 hands = arbenina.position + new Vector3(.43f, .96f);
            float strength = Mathf.InverseLerp(0f, .45f, Time.unscaledTime - siphonStartedAt);
            effects.DrawEnergy(source, null, hands, EnergyColor, strength);
        }

        private void TalkToArbenina(PlayerInteraction visitor)
        {
            if (visitor.IsBusy || !visitor.TryShowDialogue(PlanDialogue, StartMemory, completeOnSkip: false))
                return;

            siphonStartedAt = -1f;
            effects.Clear();
            if (visitor.transform.position.x < arbenina.position.x)
                walkAnimation.FaceLeft();
            else
                walkAnimation.FaceRight();
        }

        private void StartMemory()
        {
            confrontation.enabled = false;
            player.BeginActivity();
            StartCoroutine(MemoryAndEnd());
        }

        private IEnumerator MemoryAndEnd()
        {
            Vector2 currentPosition = player.transform.position;
            yield return Animate(.72f, t => player.SetActivityScreen(t));

            heroine.enabled = false;
            arbenina.gameObject.SetActive(false);
            kurita.gameObject.SetActive(false);
            SpriteRenderer night = effects.MakeNight();
            Vector3 xushaBed = MattressPoint(.31f, .1f);
            Vector3 kuritaBed = MattressPoint(.71f, .56f);
            var asleep = effects.MakeSprite("Ксюша спит", sleepingHeroine, xushaBed, bed.sortingOrder + 1);
            var sleepingKurita = effects.MakeSprite("Курита спит", unconsciousKurita, kuritaBed, bed.sortingOrder + 1);
            sleepingKurita.transform.rotation = Quaternion.Euler(0, 0, 118f);
            sleepingKurita.transform.localScale = Vector3.one * .88f;

            GameObject tardis = Instantiate(tardisPrefab, NightTardisPosition, Quaternion.identity, transform);
            tardis.name = "ТАРДИС — воспоминание";
            SpriteRenderer policeBox = tardis.GetComponent<SpriteRenderer>();
            policeBox.enabled = false;
            tardis.GetComponent<Collider2D>().enabled = false;
            var view = new GameObject("Night camera focus").transform;
            view.SetParent(transform, false);
            view.position = new Vector3(2.65f, -.05f);
            cameraFollow.SetTarget(view);
            cameraFollow.SetFocusZoom(.42f);
            yield return Animate(.75f, t => player.SetActivityScreen(1f - t));

            yield return Animate(1.35f, t =>
            {
                policeBox.enabled = true;
                policeBox.color = new Color(1, 1, 1, Mathf.SmoothStep(0, 1, t) *
                    (.8f + .2f * Mathf.Cos(t * 29f)));
            });
            policeBox.color = Color.white;
            Sprite closedTardis = policeBox.sprite;
            policeBox.sprite = openTardis;
            Transform visitor = SpawnStranger("Арбенина в маске — воспоминание", NightTardisPosition + new Vector2(.2f, -.16f));
            var visitingAnimation = visitor.GetComponent<NpcDirectionalAnimation>();
            visitingAnimation.FaceDown();
            yield return Walk(visitor, new Vector2(1.16f, -.43f), 1.25f);
            policeBox.sprite = closedTardis;
            yield return Walk(visitor, new Vector2(2.83f, -.43f), 1.25f);
            yield return Walk(visitor, Bedside, 1.15f);
            visitingAnimation.FaceRight();

            Vector2 xushaSource = xushaBed + Vector3.up * .78f;
            Vector2 kuritaSource = kuritaBed + Vector3.up * .28f;
            Vector2 hands = (Vector2)visitor.position + new Vector2(.43f, .96f);
            yield return Animate(.95f, t => effects.DrawEnergy(xushaSource, kuritaSource, hands, EnergyColor, t));
            bool memoryDone = false;
            if (!player.TryShowDialogue(MemoryDialogue, () => memoryDone = true))
                memoryDone = true;
            while (!memoryDone)
            {
                effects.DrawEnergy(xushaSource, kuritaSource, hands, EnergyColor, 1f);
                yield return null;
            }
            yield return Animate(.75f, t =>
            {
                effects.DrawEnergy(xushaSource, kuritaSource, hands, EnergyColor, 1f - t);
                player.SetActivityScreen(t);
            });

            effects.Clear();
            foreach (GameObject memoryObject in new[] { visitor.gameObject, tardis, night.gameObject,
                         asleep.gameObject, sleepingKurita.gameObject, view.gameObject })
            {
                memoryObject.SetActive(false);
                Destroy(memoryObject);
            }
            arbenina.gameObject.SetActive(true);
            kurita.gameObject.SetActive(true);
            heroine.enabled = true;
            TeleportPlayer(currentPosition);
            cameraFollow.SetFocusZoom(0f);
            cameraFollow.SetTarget(player.transform);
            yield return Animate(.8f, t => player.SetActivityScreen(1f - t));
            yield return Show(LastDialogue);
            Vector2 release = arbenina.position + Vector3.up * .88f;
            yield return Animate(.8f, t =>
            {
                effects.Burst(release, EnergyColor, t, 2.25f);
                cameraFollow.SetShakeOffset(new Vector2(Mathf.Sin(t * 54f), Mathf.Cos(t * 41f)) *
                    Mathf.Sin(t * Mathf.PI) * .19f);
            });
            cameraFollow.SetShakeOffset(Vector2.zero);
            effects.Clear();
            if (!LocationTransition.Load(nextScene, 1.4f))
                player.EndActivity();
        }

        private void TeleportPlayer(Vector2 point)
        {
            player.transform.position = point;
            body.position = point;
            Physics2D.SyncTransforms();
        }

        private IEnumerator Show(DialogueLine[] lines)
        {
            bool done = false;
            if (player.TryShowDialogue(lines, () => done = true))
                yield return new WaitUntil(() => done);
        }

        private static IEnumerator Walk(Transform actor, Vector2 target, float speed, Action afterMove = null)
        {
            Vector3 destination = new(target.x, target.y, actor.position.z);
            while (actor.position != destination)
            {
                actor.position = Vector3.MoveTowards(actor.position, destination, speed * Time.deltaTime);
                afterMove?.Invoke();
                yield return null;
            }
        }

        private static IEnumerator Animate(float seconds, Action<float> update)
        {
            for (float elapsed = 0f; elapsed < seconds; elapsed += Time.unscaledDeltaTime)
            {
                update(Mathf.SmoothStep(0f, 1f, elapsed / seconds));
                yield return null;
            }
            update(1f);
        }

        private void OnDestroy() => effects?.Dispose();
    }

    internal sealed class ApartmentConfrontation : Interactable
    {
        internal Action<PlayerInteraction> Talk { get; set; }

        public override string Prompt => "поговорить с Арбениной";
        public override void Interact(PlayerInteraction player) => Talk?.Invoke(player);
    }
}

