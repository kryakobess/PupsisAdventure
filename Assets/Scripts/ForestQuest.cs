using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering.Universal;

namespace PupsGame
{
    public sealed class ForestQuest : MonoBehaviour
    {
        public enum ActionId
        {
            NorthGate, GuardNote, GraveKey, GuardDoor, Computer, Crowbar,
            GeneratorDoor, GeneratorNote, Generator, CabinNote, FishingNote,
            ShedDoor, Fuel, LeaveGuard, LeaveGenerator, LeaveShed, Road
        }

        private enum PowerState { Mains, Blackout, Restored }

        [Serializable]
        private struct Room
        {
            public SpriteRenderer floor;
            public Transform spawn;
            public Transform outside;
        }

        [SerializeField] private PlayerInteraction player;
        [SerializeField] private TopDownCameraFollow cameraFollow;
        [SerializeField] private SpriteRenderer forestFloor;
        [SerializeField] private SceneBackgroundMusic backgroundMusic;
        [SerializeField] private AudioClip angelChaseTrack;
        [SerializeField] private AudioClip angelJumpScareSound;
        [SerializeField] private Room guardhouse, generatorHouse, shed;
        [SerializeField] private Transform kurita, doctor, stranger, crashedTardis, secondTardis;
        [SerializeField] private SpriteRenderer secondTardisSprite;
        [SerializeField] private GameObject bloodyJohnSignature;
        [SerializeField] private Sprite closedTardis, openTardis, seatedHeroine;
        [SerializeField] private Sprite unconsciousKurita;
        [SerializeField] private SpriteRenderer crashedTardisSprite;
        [SerializeField] private Transform plazaAngel, cemeteryAngel;
        [SerializeField] private Collider2D gateBarrier;
        [SerializeField] private SpriteRenderer gate;
        [SerializeField] private Transform alice, scooter;
        [SerializeField] private GameObject scooterRiders;
        [SerializeField] private Light2D[] switchedLights, permanentLights;
        [SerializeField] private SpriteRenderer[] switchedLanterns;
        [SerializeField] private DialogueLine[] crashDialogue =
        {
            new("Ксюша", "Доктор... где Курита?"),
            new("Доктор", "Незнакомец забрал его. Вторая ТАРДИС уже ушла."),
            new("Доктор", "Наша едва держится. Я попробую восстановить управление. Найди выход из леса.")
        };
        [SerializeField] private DialogueLine[] computerDialogue =
        {
            new("Компьютер", "Северные ворота. Ошибка питания. Резервный генератор находится в юго-западной постройке."),
            new("Ксюша", "Если открыть генераторную, можно вернуть свет и запитать ворота.")
        };
        [SerializeField] private DialogueLine[] aliceAtGate =
        {
            new("Алиса", "Эй, ты меня слышишь? Я Алиса Авриль. Подъехала с дороги, а ворота заклинило."),
            new("Ксюша", "Мне нужно выбраться отсюда. Сможешь подождать?"),
            new("Алиса", "Конечно. Мотороллер рядом. Поищи, откуда сюда подаётся ток.")
        };
        [SerializeField] private DialogueLine[] aliceAfterKey =
        {
            new("Ксюша", "Нашла ключ на кладбище. Кажется, он от сторожки."),
            new("Алиса", "Загляни туда. Сторож мог оставить что-нибудь про питание ворот.")
        };
        [SerializeField] private DialogueLine[] aliceAfterCrowbar =
        {
            new("Ксюша", "В сторожке нашлась монтировка."),
            new("Алиса", "Попробуй поддеть ей дверь генераторной. Я буду здесь.")
        };
        [SerializeField] private DialogueLine[] aliceAfterFuel =
        {
            new("Ксюша", "Я нашла канистру с бензином."),
            new("Алиса", "Если генератор ещё цел, заправь его. Когда ворота откроются, уедем по дороге.")
        };
        [SerializeField] private DialogueLine[] aliceDeparture =
        {
            new("Алиса", "Ворота открылись! Ксюша, сюда, к мотороллеру."),
            new("Ксюша", "Ты знаешь, куда ведёт эта дорога?"),
            new("Алиса", "На восток, к шоссе. Садись сзади и держись крепче.")
        };

        [Header("Записки")]
        [SerializeField, TextArea(2, 5)] private string guardNoteText =
            "Ключ от сторожки оставил на кладбище, за дальней решёткой, у правого ряда могил.";
        [SerializeField, TextArea(2, 5)] private string generatorNoteText =
            "Если кончится бензин, попроси канистру у лесника. Его хижина за рекой, через мост.";
        [SerializeField, TextArea(2, 5)] private string cabinNoteText =
            "Ушёл рыбачить. Палатка на юго-востоке леса, на южном берегу реки. Записку с кодом сарая взял с собой.";
        [SerializeField, TextArea(2, 5), Tooltip("Вместо {code} в игре подставится действующий код замка.")]
        private string fishingNoteText = "Код от замка на сарае — {code}.";

        [Header("Тексты взаимодействия с предметами")]
        [SerializeField] private string aliceGatePrompt = "поговорить с Алисой";
        [SerializeField, TextArea(2, 5)] private string graveKeyBlackoutText =
            "Ключ от сторожки. Почему погасли фонари?.. За оградой кто-то стоит?";
        [SerializeField, TextArea(2, 5)] private string graveKeyText =
            "Ключ от сторожки. Странно... за оградой кто-то стоит?";
        [SerializeField, TextArea(2, 5)] private string guardDoorLockedText =
            "Заперто. На стене рядом с дверью висит записка.";
        [SerializeField, TextArea(2, 5)] private string crowbarText =
            "Монтировка. Ею можно вскрыть дверь генераторной.";
        [SerializeField, TextArea(2, 5)] private string generatorDoorLockedText =
            "Дверь заклинило. Нужен рычаг, чтобы её поддеть.";
        [SerializeField, TextArea(2, 5)] private string generatorRunningText = "Генератор работает.";
        [SerializeField, TextArea(2, 5)] private string generatorEmptyText =
            "Бак пустой. В генераторной должна быть записка о запасах топлива.";
        [SerializeField, TextArea(2, 5)] private string generatorMainsText =
            "Сеть пока под напряжением. Не стоит запускать резервный генератор.";
        [SerializeField, TextArea(2, 5)] private string generatorRestoredText =
            "Заработало. Теперь можно открыть северные ворота.";
        [SerializeField, TextArea(2, 5)] private string fuelBlackoutText =
            "В канистре есть бензин... Стой, почему фонари погасли?";
        [SerializeField, TextArea(2, 5)] private string fuelText =
            "В канистре ещё есть бензин. Отнесу его к генератору.";

        private const string ShedCode = "8520";
        private const float AngelChaseVolume = .6f;
        private PowerState power;
        private ActionId lastPickup;
        private bool metAlice;
        private bool hasKey, hasCrowbar, hasFuel, shedUnlocked, gateOpened, onRoad, enteringRoom, keypad;
        private bool playerIndoors;
        private Vector2 exteriorDoor;
        private string entry = "";
        private bool wrongCode;
        private TopDownMovement movement;
        private Rigidbody2D body;
        private SpriteRenderer heroine;
        private readonly List<Sprite> gateSections = new();

        internal bool AngelCanMove => !onRoad && !player.IsBusy;
        internal bool PlayerIsOutdoors => !playerIndoors;
        internal Vector2 AngelTarget => playerIndoors ? exteriorDoor : body.position;

        private void UpdateAngelChaseMusic()
        {
            if (!playerIndoors && power == PowerState.Blackout && cemeteryAngel.gameObject.activeInHierarchy)
                backgroundMusic?.PlayTrack(angelChaseTrack, AngelChaseVolume);
            else
                backgroundMusic?.RestoreTrack();
        }

        internal void RestartAfterAngelCatch()
        {
            Texture2D angelJumpScare = Resources.Load<Texture2D>("Forest/AngelJumpScare");
            if (LocationTransition.Load(gameObject.scene.name, .35f, angelJumpScare, .65f, angelJumpScareSound))
                player.BeginActivity();
        }

        private IEnumerator Start()
        {
            movement = player.GetComponent<TopDownMovement>();
            body = player.GetComponent<Rigidbody2D>();
            heroine = player.GetComponent<SpriteRenderer>();
            player.BeginActivity();
            Vector3 normalScale = heroine.transform.localScale;
            Quaternion doctorRotation = doctor.rotation;
            Sprite standing = heroine.sprite;
            if (seatedHeroine != null)
            {
                heroine.sprite = seatedHeroine;
                heroine.transform.localScale = normalScale * (0.68f * standing.bounds.size.y / seatedHeroine.bounds.size.y);
            }
            kurita.GetComponent<NpcDirectionalAnimation>().enabled = false;
            kurita.GetComponent<SpriteRenderer>().sprite = unconsciousKurita;
            doctor.rotation = Quaternion.Euler(0, 0, -80);

            while (LocationTransition.IsActive)
                yield return null;
            yield return new WaitForSeconds(0.5f);
            secondTardis.gameObject.SetActive(true);
            for (float time = 0; time < 1.3f; time += Time.deltaTime)
            {
                secondTardisSprite.color = new Color(1, 1, 1, Mathf.Lerp(0.25f, 1f, Mathf.PingPong(time * 4, 1)));
                yield return null;
            }
            secondTardisSprite.color = Color.white;
            secondTardisSprite.sprite = openTardis;
            stranger.gameObject.SetActive(true);
            yield return Walk(stranger, (Vector2)kurita.position + new Vector2(0.5f, 0), 2f);
            kurita.GetComponent<TopDownDepthSort>().enabled = false;
            kurita.GetComponent<SpriteRenderer>().sortingOrder = 12000;
            Vector2 secondDoor = (Vector2)secondTardis.position + Vector2.down * 0.12f;
            yield return Walk(stranger, secondDoor, 1.25f, kurita);
            kurita.gameObject.SetActive(false);
            stranger.gameObject.SetActive(false);
            secondTardisSprite.sprite = closedTardis;
            for (float time = 0; time < 0.8f; time += Time.deltaTime)
            {
                float alpha = Mathf.Clamp01(1 - time / 0.8f) * (0.4f + 0.6f * Mathf.PingPong(time * 11, 1));
                secondTardisSprite.color = new Color(1, 1, 1, alpha);
                yield return null;
            }
            secondTardis.gameObject.SetActive(false);
            bloodyJohnSignature.transform.position = secondTardis.position;
            SpriteRenderer signature = bloodyJohnSignature.GetComponent<SpriteRenderer>();
            Color revealedColor = signature.color;
            Color fadingColor = revealedColor;
            fadingColor.a = 0f;
            signature.color = fadingColor;
            bloodyJohnSignature.SetActive(true);
            const float signatureFadeSeconds = 1f;
            for (float elapsed = 0f; elapsed < signatureFadeSeconds; elapsed += Time.deltaTime)
            {
                fadingColor.a = Mathf.SmoothStep(0f, revealedColor.a, elapsed / signatureFadeSeconds);
                signature.color = fadingColor;
                yield return null;
            }
            signature.color = revealedColor;

            doctor.rotation = doctorRotation;
            heroine.transform.localScale = normalScale;
            movement.SetFacing(Vector2.left);
            bool finished = false;
            if (player.TryShowDialogue(crashDialogue, () => finished = true))
                yield return new WaitUntil(() => finished);
            crashedTardisSprite.sprite = openTardis;
            yield return Walk(doctor, (Vector2)crashedTardis.position + Vector2.down * 0.1f, 2f);
            doctor.gameObject.SetActive(false);
            crashedTardisSprite.sprite = closedTardis;
            player.EndActivity();
        }

        private static IEnumerator Walk(Transform actor, Vector2 target, float speed, Transform companion = null)
        {
            Vector2 offset = companion != null ? (Vector2)(companion.position - actor.position) : Vector2.zero;
            float elapsed = 0f;
            while (Vector2.Distance(actor.position, target) > 0.01f)
            {
                actor.position = Vector2.MoveTowards(actor.position, target, speed * Time.deltaTime);
                if (companion != null)
                {
                    elapsed += Time.deltaTime;
                    float pickup = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(elapsed / 0.22f));
                    Vector2 carriedOffset = Vector2.Lerp(offset, new Vector2(-0.24f, 0.42f), pickup);
                    companion.position = (Vector2)actor.position + carriedOffset;
                    companion.localRotation = Quaternion.Euler(0, 0, 4f * Mathf.Sin(elapsed * 10f));
                }
                yield return null;
            }
        }

        public bool IsLanternSafe(Vector2 point)
        {
            return WithinLights(point, permanentLights) || WithinLights(point, switchedLights);
        }

        private static bool WithinLights(Vector2 point, Light2D[] lights)
        {
            foreach (Light2D light in lights)
                if (light.isActiveAndEnabled && Vector2.Distance(light.transform.position, point) <= light.pointLightOuterRadius)
                    return true;
            return false;
        }

        internal string PromptFor(ActionId action, string prompt)
        {
            if ((action == ActionId.Road && (!gateOpened || onRoad)) ||
                (action == ActionId.NorthGate && gateOpened))
                return null;
            if (action == ActionId.NorthGate && metAlice && power != PowerState.Restored)
                return aliceGatePrompt;
            return prompt;
        }

        internal void Perform(ActionId action, GameObject interaction)
        {
            if (enteringRoom)
                return;
            switch (action)
            {
                case ActionId.NorthGate:
                    movement.SetFacing(Vector2.up);
                    bool lightsFailed = power == PowerState.Mains;
                    if (lightsFailed)
                        SetPower(PowerState.Blackout);
                    if (power == PowerState.Restored)
                    {
                        if (!gateOpened && !player.IsBusy)
                            StartCoroutine(OpenNorthGate());
                    }
                    else
                        TalkToAlice(lightsFailed);
                    break;
                case ActionId.GuardNote:
                    Read(guardNoteText);
                    break;
                case ActionId.GraveKey:
                    hasKey = true;
                    lastPickup = action;
                    interaction.SetActive(false);
                    if (power == PowerState.Mains)
                    {
                        SetPower(PowerState.Blackout);
                        Say(graveKeyBlackoutText);
                        break;
                    }
                    if (power == PowerState.Blackout)
                        SetPower(PowerState.Blackout);
                    Say(graveKeyText);
                    break;
                case ActionId.GuardDoor:
                    if (hasKey) Enter(guardhouse);
                    else Say(guardDoorLockedText);
                    break;
                case ActionId.Computer:
                    player.TryShowDialogue(computerDialogue);
                    break;
                case ActionId.Crowbar:
                    hasCrowbar = true;
                    lastPickup = action;
                    interaction.SetActive(false);
                    Say(crowbarText);
                    break;
                case ActionId.GeneratorDoor:
                    if (hasCrowbar) Enter(generatorHouse);
                    else Say(generatorDoorLockedText);
                    break;
                case ActionId.GeneratorNote:
                    Read(generatorNoteText);
                    break;
                case ActionId.Generator:
                    if (power == PowerState.Restored)
                        Say(generatorRunningText);
                    else if (!hasFuel)
                        Say(generatorEmptyText);
                    else if (power != PowerState.Blackout)
                        Say(generatorMainsText);
                    else
                    {
                        hasFuel = false;
                        SetPower(PowerState.Restored);
                        Say(generatorRestoredText);
                    }
                    break;
                case ActionId.CabinNote:
                    Read(cabinNoteText);
                    break;
                case ActionId.FishingNote:
                    Read(fishingNoteText.Replace("{code}", ShedCode));
                    break;
                case ActionId.ShedDoor:
                    if (shedUnlocked) Enter(shed);
                    else OpenKeypad();
                    break;
                case ActionId.Fuel:
                    hasFuel = true;
                    lastPickup = action;
                    interaction.SetActive(false);
                    bool fuelCausedBlackout = power == PowerState.Mains;
                    if (power != PowerState.Restored)
                        SetPower(PowerState.Blackout);
                    Say(fuelCausedBlackout ? fuelBlackoutText : fuelText);
                    break;
                case ActionId.LeaveGuard: Exit(guardhouse); break;
                case ActionId.LeaveGenerator: Exit(generatorHouse); break;
                case ActionId.LeaveShed: Exit(shed); break;
                case ActionId.Road:
                    StartDeparture();
                    break;
            }
        }

        private void Read(string text) => player.TryShowDialogue(new[] { new DialogueLine("Записка", text) });
        private void Say(string text) => player.TryShowDialogue(new[] { new DialogueLine("Ксюша", text) });

        private void TalkToAlice(bool lightsFailed)
        {
            DialogueLine[] progress = lastPickup switch
            {
                ActionId.GraveKey => aliceAfterKey,
                ActionId.Crowbar => aliceAfterCrowbar,
                ActionId.Fuel => aliceAfterFuel,
                _ => Array.Empty<DialogueLine>()
            };

            var lines = new List<DialogueLine>();
            if (lightsFailed)
                lines.Add(new DialogueLine("Ксюша", "Заклинило... И фонари погасли."));
            if (!metAlice)
                lines.AddRange(aliceAtGate);
            else if (progress.Length == 0)
                lines.Add(new DialogueLine("Алиса", "Я всё ещё здесь. Проверь сторожку или поищи генератор."));
            lines.AddRange(progress);
            metAlice = player.TryShowDialogue(lines.ToArray()) || metAlice;
        }

        private void StartDeparture()
        {
            if (!onRoad && player.TryShowDialogue(aliceDeparture, () => StartCoroutine(DepartByScooter())))
                onRoad = true;
        }

        private IEnumerator OpenNorthGate()
        {
            player.BeginActivity();

            // Split the original 158 px sprite at the posts and where the leaves meet.
            const int leftHinge = 43, center = 88, rightHinge = 132;
            int width = Mathf.RoundToInt(gate.sprite.rect.width);
            CreateGateSection("West post", 0, leftHinge, 0, gate.sortingOrder + 1);
            CreateGateSection("East post", rightHinge, width, 0, gate.sortingOrder + 1);
            Transform westLeaf = CreateGateSection("West leaf", leftHinge, center, 0, gate.sortingOrder);
            Transform eastLeaf = CreateGateSection("East leaf", center, rightHinge, 1, gate.sortingOrder);
            gate.enabled = false;

            // Tilt the rotation axis into the view so the doors swing along the ground.
            const float axisTilt = 55f;
            Quaternion upright = Quaternion.Euler(axisTilt, 0f, 0f);
            Vector3 leafScale = new(1f, 1f / Mathf.Cos(axisTilt * Mathf.Deg2Rad), 1f);
            westLeaf.localScale = leafScale;
            eastLeaf.localScale = leafScale;

            const float duration = 1.25f;
            const float openAngle = 82f;
            for (float elapsed = 0f; elapsed < duration; elapsed += Time.deltaTime)
            {
                float angle = Mathf.SmoothStep(0f, openAngle, elapsed / duration);
                westLeaf.localRotation = upright * Quaternion.Euler(0f, -angle, 0f);
                eastLeaf.localRotation = upright * Quaternion.Euler(0f, angle, 0f);
                yield return null;
            }
            westLeaf.localRotation = upright * Quaternion.Euler(0f, -openAngle, 0f);
            eastLeaf.localRotation = upright * Quaternion.Euler(0f, openAngle, 0f);

            gateBarrier.enabled = false;
            gateOpened = true;
            player.EndActivity();
            StartDeparture();
        }

        private Transform CreateGateSection(string name, int left, int right, float pivotX, int order)
        {
            Sprite source = gate.sprite;
            Rect rect = source.rect;
            float width = right - left;
            Vector2 pivot = new(pivotX, source.pivot.y / rect.height);
            Sprite section = Sprite.Create(source.texture, new Rect(rect.x + left, rect.y, width, rect.height),
                pivot, source.pixelsPerUnit, 0, SpriteMeshType.FullRect);
            gateSections.Add(section);

            SpriteRenderer renderer = new GameObject(name).AddComponent<SpriteRenderer>();
            renderer.transform.SetParent(gate.transform, false);
            renderer.transform.localPosition = Vector3.right * ((left + width * pivotX - source.pivot.x) / source.pixelsPerUnit);
            renderer.sprite = section;
            renderer.sharedMaterial = gate.sharedMaterial;
            renderer.color = gate.color;
            renderer.sortingLayerID = gate.sortingLayerID;
            renderer.sortingOrder = order;
            return renderer.transform;
        }

        private void OnDestroy()
        {
            foreach (Sprite section in gateSections)
                Destroy(section);
        }

        private IEnumerator DepartByScooter()
        {
            player.BeginActivity();
            body.simulated = false;

            Vector2 road = scooter.position;
            Transform ksyusha = player.transform;
            yield return WalkToScooter(ksyusha, new Vector2(0f, ksyusha.position.y));
            yield return WalkToScooter(ksyusha, new Vector2(0f, road.y - .03f));
            Coroutine aliceApproach = StartCoroutine(WalkToScooter(alice, road + new Vector2(.24f, .13f)));
            yield return WalkToScooter(ksyusha, road + new Vector2(-.58f, -.03f));
            yield return aliceApproach;
            yield return new WaitForSeconds(.18f);

            alice.gameObject.SetActive(false);
            heroine.enabled = false;
            scooterRiders.SetActive(true);
            cameraFollow.SetTarget(scooter);
            yield return new WaitForSeconds(.22f);
            float endX = forestFloor.bounds.max.x + 2f;
            float speed = 0f;
            while (scooter.position.x < endX)
            {
                speed = Mathf.MoveTowards(speed, 10f, 7f * Time.deltaTime);
                scooter.position += Vector3.right * (speed * Time.deltaTime);
                yield return null;
            }

            LocationTransition.Advance("ScooterRide", .8f);
        }

        private IEnumerator WalkToScooter(Transform actor, Vector2 destination)
        {
            Vector2 origin = actor.position;
            Vector2 heading = destination - origin;
            if (heading.sqrMagnitude <= .0001f)
                yield break;

            bool isHeroine = actor == player.transform;
            float duration = heading.magnitude / 1.9f;
            for (float elapsed = 0f; elapsed < duration; elapsed += Time.deltaTime)
            {
                float progress = Mathf.SmoothStep(0f, 1f, elapsed / duration);
                actor.position = Vector2.Lerp(origin, destination, progress);
                if (isHeroine)
                    heroine.sprite = movement.GetWalkPose(heading, progress * duration);
                yield return null;
            }
            actor.position = destination;
            if (isHeroine)
                movement.SetFacing(heading);
        }

        private void SetPower(PowerState state)
        {
            power = state;
            bool lightsOn = state != PowerState.Blackout;
            foreach (Light2D light in switchedLights)
                light.enabled = lightsOn;
            foreach (SpriteRenderer lantern in switchedLanterns)
                lantern.color = lightsOn ? Color.white : new Color(.56f, .59f, .64f);
            bool pursuitActive = state == PowerState.Blackout && (hasKey || hasFuel);
            cemeteryAngel.gameObject.SetActive(pursuitActive);
            plazaAngel.gameObject.SetActive(lightsOn);
            UpdateAngelChaseMusic();
        }

        private void Enter(Room room)
        {
            exteriorDoor = room.outside.position;
            StartCoroutine(ChangeRoom(room.floor, room.spawn));
        }
        private void Exit(Room room) => StartCoroutine(ChangeRoom(forestFloor, room.outside));

        private IEnumerator ChangeRoom(SpriteRenderer floor, Transform destination)
        {
            enteringRoom = true;
            player.BeginActivity();
            yield return Fade(0, 1);
            body.position = destination.position;
            body.transform.position = destination.position;
            playerIndoors = floor != forestFloor;
            cameraFollow.SetPlayArea(floor);
            UpdateAngelChaseMusic();
            if (!playerIndoors && cemeteryAngel.gameObject.activeInHierarchy)
                cemeteryAngel.GetComponent<ForestAngel>().RelocateAfterRoomExit(destination.position);
            yield return null;
            yield return Fade(1, 0);
            player.EndActivity();
            enteringRoom = false;
        }

        private IEnumerator Fade(float from, float to, float seconds = .22f)
        {
            for (float time = 0; time < seconds; time += Time.deltaTime)
            {
                player.SetActivityScreen(Mathf.Lerp(from, to, time / seconds));
                yield return null;
            }
            player.SetActivityScreen(to);
        }

        private void OpenKeypad()
        {
            player.BeginActivity();
            player.SetActivityExit(null, CloseKeypad);
            keypad = true;
            entry = "";
            wrongCode = false;
        }

        private void CloseKeypad()
        {
            keypad = false;
            player.EndActivity();
        }

        private void AddDigit(int digit)
        {
            if (entry.Length == ShedCode.Length)
                entry = "";
            wrongCode = false;
            entry += digit;
            if (entry.Length != ShedCode.Length)
                return;
            if (entry == ShedCode)
            {
                shedUnlocked = true;
                CloseKeypad();
                Enter(shed);
            }
            else
                wrongCode = true;
        }

        private void Update()
        {
            if (GameMenu.BlocksGameplayInput)
                return;

            if (!keypad || Keyboard.current == null)
                return;
            var keyboard = Keyboard.current;
            for (int digit = 0; digit <= 9 && keypad; digit++)
                if (keyboard[(Key)((int)Key.Digit0 + digit)].wasPressedThisFrame ||
                    keyboard[(Key)((int)Key.Numpad0 + digit)].wasPressedThisFrame)
                    AddDigit(digit);
            if (keyboard.backspaceKey.wasPressedThisFrame && entry.Length > 0)
            {
                entry = entry.Substring(0, entry.Length - 1);
                wrongCode = false;
            }
        }

        private void OnGUI()
        {
            if (GameMenu.BlocksGameplayInput && Event.current.type != EventType.Repaint)
                return;

            if (!keypad)
                return;
            var style = new GUIStyle(GUI.skin.button) { font = player.PixelFont, fontSize = 15, wordWrap = true };
            var label = new GUIStyle(style) { normal = { textColor = new Color(1, .83f, .55f) } };
            const float width = 272, height = 338;
            var pane = new Rect((Screen.width - width) / 2, (Screen.height - height) / 2, width, height);
            var tint = GUI.color;
            GUI.color = new Color(.07f, .085f, .075f, .98f);
            GUI.DrawTexture(pane, Texture2D.whiteTexture);
            GUI.color = tint;
            GUI.BeginGroup(pane);
            GUI.Label(new Rect(12, 12, 248, 32), "Замок сарая", label);
            GUI.Label(new Rect(12, 50, 248, 38), entry.PadRight(4, '·'), label);
            for (int i = 1; i < 10; i++)
                if (GUI.Button(new Rect(25 + (i - 1) % 3 * 76, 99 + (i - 1) / 3 * 40, 69, 34), i.ToString(), style))
                    AddDigit(i);
            if (GUI.Button(new Rect(25, 219, 69, 34), "Сброс", style))
            {
                entry = "";
                wrongCode = false;
            }
            if (GUI.Button(new Rect(101, 219, 69, 34), "0", style))
                AddDigit(0);
            if (GUI.Button(new Rect(177, 219, 69, 34), "Выйти", style))
                CloseKeypad();
            if (wrongCode)
                GUI.Label(new Rect(12, 265, 248, 42), "Неверный код", label);
            GUI.EndGroup();
        }
    }
}

