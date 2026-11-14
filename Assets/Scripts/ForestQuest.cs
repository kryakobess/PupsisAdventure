using System;
using System.Collections;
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
        [SerializeField] private Room guardhouse, generatorHouse, shed;
        [SerializeField] private Transform kurita, doctor, stranger, crashedTardis, secondTardis;
        [SerializeField] private SpriteRenderer secondTardisSprite;
        [SerializeField] private Sprite closedTardis, openTardis, seatedHeroine;
        [SerializeField] private Sprite unconsciousKurita;
        [SerializeField] private SpriteRenderer crashedTardisSprite;
        [SerializeField] private Transform plazaAngel, cemeteryAngel;
        [SerializeField] private Collider2D gateBarrier;
        [SerializeField] private SpriteRenderer gate;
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
        [SerializeField] private DialogueLine[] roadDialogue =
        {
            new("Ксюша", "Дорога... Интересно, куда она ведёт?")
        };

        private const string ShedCode = "8520";
        private PowerState power;
        private bool hasKey, hasCrowbar, hasFuel, shedUnlocked, gateOpened, onRoad, enteringRoom, keypad;
        private bool playerIndoors;
        private Vector2 exteriorDoor;
        private string entry = "";
        private bool wrongCode;
        private TopDownMovement movement;
        private Rigidbody2D body;
        private SpriteRenderer heroine;

        internal bool AngelCanMove => !onRoad && !player.IsBusy;
        internal bool PlayerIsOutdoors => !playerIndoors;
        internal Vector2 AngelTarget => playerIndoors ? exteriorDoor : (Vector2)player.transform.position;

        internal void RestartAfterAngelCatch()
        {
            Texture2D angelJumpScare = Resources.Load<Texture2D>("Forest/AngelJumpScare");
            if (LocationTransition.Load(gameObject.scene.name, .35f, angelJumpScare, .65f))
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
            yield return Walk(stranger, secondDoor, 2f, kurita);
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
            return prompt;
        }

        internal void Perform(ActionId action, GameObject interaction)
        {
            if (enteringRoom)
                return;
            switch (action)
            {
                case ActionId.NorthGate:
                    if (power == PowerState.Mains)
                    {
                        SetPower(PowerState.Blackout);
                        Say("Заклинило... И фонари погасли. Нужно вернуть электричество.");
                    }
                    else if (power == PowerState.Restored)
                    {
                        gateOpened = true;
                        gateBarrier.enabled = false;
                        gate.enabled = false;
                        cemeteryAngel.GetComponent<ForestAngel>().RefreshObstacles();
                        Say("Ворота открылись. Теперь можно выйти на дорогу.");
                    }
                    else
                        Say("Без электричества ворота не откроются.");
                    break;
                case ActionId.GuardNote:
                    Read("Ключ от сторожки оставил на кладбище, за дальней решёткой, у правого ряда могил.");
                    break;
                case ActionId.GraveKey:
                    hasKey = true;
                    interaction.SetActive(false);
                    if (power == PowerState.Mains)
                    {
                        SetPower(PowerState.Blackout);
                        Say("Ключ от сторожки. Почему погасли фонари?.. За оградой кто-то стоит?");
                        break;
                    }
                    if (power == PowerState.Blackout)
                        cemeteryAngel.gameObject.SetActive(true);
                    Say("Ключ от сторожки. Странно... за оградой кто-то стоит?");
                    break;
                case ActionId.GuardDoor:
                    if (hasKey) Enter(guardhouse);
                    else Say("Заперто. На стене рядом с дверью висит записка.");
                    break;
                case ActionId.Computer:
                    player.TryShowDialogue(computerDialogue);
                    break;
                case ActionId.Crowbar:
                    hasCrowbar = true;
                    interaction.SetActive(false);
                    Say("Монтировка. Ею можно вскрыть дверь генераторной.");
                    break;
                case ActionId.GeneratorDoor:
                    if (hasCrowbar) Enter(generatorHouse);
                    else Say("Дверь заклинило. Нужен рычаг, чтобы её поддеть.");
                    break;
                case ActionId.GeneratorNote:
                    Read("Если кончится бензин, попроси канистру у лесника. Его хижина за рекой, через мост.");
                    break;
                case ActionId.Generator:
                    if (power == PowerState.Restored)
                        Say("Генератор работает.");
                    else if (!hasFuel)
                        Say("Бак пустой. В генераторной должна быть записка о запасах топлива.");
                    else if (power != PowerState.Blackout)
                        Say("Сеть пока под напряжением. Не стоит запускать резервный генератор.");
                    else
                    {
                        hasFuel = false;
                        SetPower(PowerState.Restored);
                        Say("Заработало. Теперь можно открыть северные ворота.");
                    }
                    break;
                case ActionId.CabinNote:
                    Read("Ушёл рыбачить. Палатка на юго-востоке леса, на южном берегу реки. Записку с кодом сарая взял с собой.");
                    break;
                case ActionId.FishingNote:
                    Read("Код от замка на сарае — 8520.");
                    break;
                case ActionId.ShedDoor:
                    if (shedUnlocked) Enter(shed);
                    else OpenKeypad();
                    break;
                case ActionId.Fuel:
                    hasFuel = true;
                    interaction.SetActive(false);
                    Say("В канистре ещё есть бензин. Отнесу его к генератору.");
                    break;
                case ActionId.LeaveGuard: Exit(guardhouse); break;
                case ActionId.LeaveGenerator: Exit(generatorHouse); break;
                case ActionId.LeaveShed: Exit(shed); break;
                case ActionId.Road:
                    onRoad = true;
                    player.TryShowDialogue(roadDialogue);
                    break;
            }
        }

        private void Read(string text) => player.TryShowDialogue(new[] { new DialogueLine("Записка", text) });
        private void Say(string text) => player.TryShowDialogue(new[] { new DialogueLine("Ксюша", text) });

        private void SetPower(PowerState state)
        {
            power = state;
            bool lightsOn = state != PowerState.Blackout;
            foreach (Light2D light in switchedLights)
                light.enabled = lightsOn;
            foreach (SpriteRenderer lantern in switchedLanterns)
                lantern.color = lightsOn ? Color.white : new Color(.56f, .59f, .64f);
            plazaAngel.gameObject.SetActive(state == PowerState.Mains);
            if (state == PowerState.Blackout && hasKey)
                cemeteryAngel.gameObject.SetActive(true);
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
            if (!playerIndoors && cemeteryAngel.gameObject.activeInHierarchy)
                cemeteryAngel.GetComponent<ForestAngel>().RelocateAfterRoomExit(destination.position);
            yield return null;
            yield return Fade(1, 0);
            player.EndActivity();
            enteringRoom = false;
        }

        private IEnumerator Fade(float from, float to)
        {
            const float seconds = .22f;
            for (float time = 0; time < seconds; time += Time.unscaledDeltaTime)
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

