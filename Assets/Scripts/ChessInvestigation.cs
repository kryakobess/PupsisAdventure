using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace PupsGame
{
    public sealed class ChessInvestigation : Interactable
    {
        [Serializable]
        private sealed class Guest
        {
            public Interactable person;
            public string name;
            [TextArea] public string testimony;
            [TextArea] public string alibi;
        }

        [SerializeField] private TopDownCameraFollow cameraFollow;
        [SerializeField] private ChessTardisVisit tardisVisit;
        [SerializeField] private Interactable arbenina;
        [SerializeField] private Guest[] guests;
        [SerializeField] private Vector2[] escapeRoute;
        [SerializeField] private SpriteRenderer moominmamma;
        [SerializeField] private Vector2[] teapotRoute;
        [SerializeField] private Sprite[] mammaWalkRight;
        [SerializeField] private Sprite[] mammaWalkDown;
        [SerializeField] private Sprite mammaCarry;
        [SerializeField] private Sprite[] mammaOpenTeapot;
        [SerializeField] private Vector2 teapotOpening;
        [SerializeField] private TeaFairyFlight fairy;
        [SerializeField] private string nextLocation = "Location07";

        private const string Patrick = "Патрик Джейн";
        private const string Doctor = "Доктор";
        private static readonly DialogueLine[] Question =
        {
            new(Patrick, "Ты поговорила со всеми. Кого ты подозреваешь в похищении Куриты?")
        };

        private static readonly DialogueLine[] Explanation =
        {
            new(Patrick, "Люблю я сплетни. Спасибо Фрекен Снорк за ее дружелюбность! Да и я уверен, что такой начитаный человек способен играть в шахматы куда лучше Ньоты, которая впервые видела шахматную доску!"),
            new(Patrick, "Да и эти попытки поторопить отчаявшуюся Ксюшу, чтобы она скорее поехала на концерт со своим кумиром! Очень очень низко с вашей стороны, Диана Арбенина!"),
            new("Арбенина", "Нет! Это не правда! Я не похищала никакого Куриту! Я его и знать не знала!"),
            new(Patrick, "Хм.. Я верю ей. Она говорит правду. Она правда не похищала Куриту. А что вы скажете насчет Ксюши? Ее же вы явно хотели похитить? "),
            new("Арбенина", "Это все клевета! Зачем мне это делать?"),
            new(Patrick, "Ха! Точно. Вы хотели ее похитить. Вы очень плохо врете, Диана. Я думаю вам что-то было нужно от Ксюши... Я вижу это по вам. Вы бледны, вся в поту и это никак не связано с вашим поражением."),
            new("Арбенина", "Меня мутит от ваших слов! Я оскорблена! Мне нужно подышать свежим воздухом на веранде..")
        };

        private static readonly DialogueLine[] AfterEscape =
        {
            new("Муми-тролль", "Она исчезла вместе с будкой! Что нам теперь делать?"),
            new("Алиса", "Доктор, как она смогла угнать вашу ТАРДИС?"),
            new(Doctor, "Так я и думал! Теперь понятно, откуда взялась вторая ТАРДИС. Арбенина пришла из этой ветки времени. ТАРДИС всегда была одна. А этот костюм - он как раз валялся у меня в бардачке на всякий случай, я о нем уже и забыл! Значит тот незнакомец как раз и была Арбенина!"),
            new(Doctor, "Похоже с помощью ТАРДИС ей удалось вернуться назад во времени. Вот почему вы с Куритой понемногу забываете то, что с вами уже случилось. Все-таки Патрик был прав и она не так глупа, как хочет выглядеть, ведь она сама разобралась в управлении.."),
            new(Patrick, "Но зачем ей это, мы пока не знаем."),
            new("Ксюша", "Я совсем запуталась. То есть эта Арбенина еще не похищала Куриту? Но похитит его в будущем, которое уже стало прошлым?"),
            new(Doctor, "Да, примерно так."),
            new("Ксюша", "И как мне тогда понять куда отправилась Арбенина сейчас?"),
            new(Doctor, "Этого я не знаю. Но знаю, куда она точно отправится... Это ваша квартира, она будет в вашей квартире через пару часов. Только как теперь туда попасть.. Ведь мы так далеко."),
            new("Алиса", "Моя мотоциклетка точно не доставит нас до квартиры Ксюши в такой короткий срок..."),
        };

        private static readonly DialogueLine[] MammaCallsFairy =
        {
            new("Муми-мама", "Дорогая, не беспокойся. Я знаю, кто нам поможет. Фея, выходи из чайника. Тут кое-кому нужна твоя помощь.")
        };

        private static readonly DialogueLine[] FairyDialogue =
        {
            new("Фея", "Ахх! Уже весна? Муми-мама, что происходит? Я чувствую, что вы переживаете! Что случилось?"),
            new("Ксюша", "Мне нужно найти Куриту. Ты можешь помочь?"),
            new("Фея", "Ты очень напоминаешь мою первую хозяйку! Я помогу тебе! Интересно, твой чайник похож на тот, в котором я когда-то родилась?"),
            new(Doctor, "Итак. Вам нужно попасть в квартиру пупсов. Желательно отправиться прямо сейчас, чтобы успеть к тому моменту, когда туда зайдет Арбенина."),
            new("Фея", "Магия! Вам нужна моя магия! Мы перепрыгнем в другое место через мой портал! И да. Мы будем прыгать. Так что лучше разомнись!")
        };

        private readonly HashSet<Interactable> heard = new();
        private readonly Dictionary<Interactable, Action<PlayerInteraction>> witnesses = new();
        private PlayerInteraction actor;
        private bool ready;
        private bool resolving;
        private int WitnessCount => guests.Length + 1;

        public override string Prompt => ready && !resolving
            ? $"поговорить с Патриком ({heard.Count}/{WitnessCount})" : null;

        internal void Begin(PlayerInteraction player, DialogueLine[] victoryDialogue)
        {
            if (ready)
                return;

            ready = true;
            foreach (Guest guest in guests)
                RegisterWitness(guest.person, guest.name, guest.testimony);
            tardisVisit.DoctorArrived += RegisterDoctor;
            if (tardisVisit.Doctor != null)
                RegisterDoctor(tardisVisit.Doctor);

            var speech = new List<DialogueLine>(victoryDialogue)
            {
                new(Patrick, "Поздравляю, Ксюша. Отличная партия. А теперь послушайте все! Кто-то в этой комнате знает, куда исчез Курита. Похититель среди нас. И не сомневайтесь, я его найду!"),
                new(Patrick, "Ксюша, тебе нужно мне помочь. Поговори со всеми гостями. Узнай, может они видели, что кто-то себя странно вел?")
            };
            player.TryShowDialogue(speech.ToArray());
        }

        private void RegisterDoctor(Interactable person) =>
            RegisterWitness(person, Doctor, "Все что я знаю это то, что ТАРДИС зафиксировала здесь временную аномалию. Ты должна пристально приглядеться к каждому участнику турнира. Кто угодно может быть причиной этой аномалии.");

        private void RegisterWitness(Interactable person, string name, string testimony)
        {
            if (witnesses.ContainsKey(person))
                return;
            person.SetDialogueLines(new[] { new DialogueLine(name, testimony) });
            Action<PlayerInteraction> onHeard = _ => heard.Add(person);
            person.DialogueFinished += onHeard;
            witnesses.Add(person, onHeard);
        }

        public override void Interact(PlayerInteraction player)
        {
            if (!ready || resolving || player.IsBusy)
                return;

            if (heard.Count < WitnessCount)
            {
                string reminder = tardisVisit.Doctor == null
                    ? "Не забудь открыть ТАРДИС на веранде и выслушать её гостя."
                    : "Выслушай тех, с кем ещё не говорила, и возвращайся.";
                player.TryShowDialogue(new[] { new DialogueLine(Patrick, $"Поговорили с {heard.Count} из {WitnessCount}. {reminder}") });
                return;
            }

            var suspects = new string[guests.Length + 2];
            for (int i = 0; i < guests.Length; i++)
                suspects[i] = guests[i].name;
            suspects[guests.Length] = Doctor;
            suspects[guests.Length + 1] = Patrick;
            player.TryShowDialogueWithChoices(Question, suspects, 0, choice => Accuse(player, choice));
        }

        private void Accuse(PlayerInteraction player, int choice)
        {
            resolving = true;
            actor = player;
            actor.BeginActivity();
            StartCoroutine(Resolve(choice));
        }

        private IEnumerator Resolve(int choice)
        {
            bool choseArbenina = choice < guests.Length && guests[choice].person == arbenina;
            string reply = choice < guests.Length ? guests[choice].alibi
                : choice == guests.Length
                    ? "Доктор прилетел уже после похищения. Его мы видели, когда он вышел из ТАРДИС при Ксюше."
                    : "Я конечно мог бы похитеть Куриту. Если бы знал, как он вообще выглядит.. ";
            var dialogue = new List<DialogueLine>
            {
                new(Patrick, choseArbenina
                    ? "Это было очевидно. Она так старалась не попасться, что сама обратила на себя внимание."
                    : reply + " А вот Арбенина кое-что скрывает.")
            };
            dialogue.AddRange(Explanation);
            yield return ShowDialogue(dialogue.ToArray());
            yield return Escape();
            yield return ShowDialogue(AfterEscape);
            yield return BringTeapot();
            yield return ShowDialogue(FairyDialogue);
            fairy.Intensify();
            yield return new WaitForSecondsRealtime(1.1f);
            if (!LocationTransition.Load(nextLocation, 2f))
            {
                fairy.gameObject.SetActive(false);
                actor.EndActivity();
                actor = null;
            }
        }

        private IEnumerator BringTeapot()
        {
            Transform mamma = moominmamma.transform;
            yield return cameraFollow.PanTo(actor.transform, mamma, .9f);
            Vector3 scale = mamma.localScale;
            mamma.localScale = new Vector3(Mathf.Abs(scale.x), scale.y, scale.z);
            moominmamma.sprite = mammaCarry;
            yield return new WaitForSeconds(.25f);

            float walkTime = 0f;
            foreach (Vector2 point in teapotRoute)
            {
                Vector3 destination = new(point.x, point.y, mamma.position.z);
                Vector3 leg = destination - mamma.position;
                Sprite[] steps = Mathf.Abs(leg.x) > Mathf.Abs(leg.y) ? mammaWalkRight : mammaWalkDown;
                while (mamma.position != destination)
                {
                    mamma.position = Vector3.MoveTowards(mamma.position, destination, 3.4f * Time.deltaTime);
                    moominmamma.sprite = steps[(int)(walkTime * 6f) % steps.Length];
                    walkTime += Time.deltaTime;
                    yield return null;
                }
            }

            Physics2D.SyncTransforms();
            moominmamma.sprite = mammaCarry;
            yield return ShowDialogue(MammaCallsFairy);
            for (int i = 0; i < mammaOpenTeapot.Length - 1; i++)
            {
                moominmamma.sprite = mammaOpenTeapot[i];
                yield return new WaitForSeconds(.2f);
            }
            moominmamma.sprite = mammaOpenTeapot[^1];
            fairy.Begin(mamma.TransformPoint(teapotOpening));
            yield return new WaitForSeconds(.42f);
        }

        private IEnumerator Escape()
        {
            Transform runner = arbenina.transform;
            Transform ship = tardisVisit.transform;
            arbenina.enabled = false;
            foreach (Collider2D collider in runner.GetComponents<Collider2D>())
                collider.enabled = false;

            yield return cameraFollow.PanTo(actor.transform, runner, .35f);
            foreach (Vector2 point in escapeRoute)
                yield return RunTo(runner, point);

            var depth = runner.GetComponent<TopDownDepthSort>();
            SpriteRenderer tardis = tardisVisit.GetComponent<SpriteRenderer>();
            depth.OrderOverride = tardis.sortingOrder + 1;
            yield return RunTo(runner, ship.position + Vector3.up * .13f);
            runner.gameObject.SetActive(false);

            Color color = tardis.color;
            const float vanishSeconds = .7f;
            for (float elapsed = 0f; elapsed < vanishSeconds; elapsed += Time.unscaledDeltaTime)
            {
                float alpha = (1f - elapsed / vanishSeconds) * (.7f + .3f * Mathf.Cos(elapsed * 32f));
                tardis.color = new Color(color.r, color.g, color.b, alpha);
                yield return null;
            }
            ship.gameObject.SetActive(false);
            yield return cameraFollow.PanTo(ship, actor.transform, .85f);
        }

        private static IEnumerator RunTo(Transform runner, Vector2 point)
        {
            Vector3 destination = new(point.x, point.y, runner.position.z);
            while (runner.position != destination)
            {
                runner.position = Vector3.MoveTowards(runner.position, destination, 4.8f * Time.deltaTime);
                yield return null;
            }
        }

        private IEnumerator ShowDialogue(DialogueLine[] lines)
        {
            bool done = false;
            if (actor.TryShowDialogue(lines, () => done = true))
                yield return new WaitUntil(() => done);
        }

        private void OnDestroy()
        {
            if (tardisVisit != null)
                tardisVisit.DoctorArrived -= RegisterDoctor;
            foreach (var (person, handler) in witnesses)
                if (person != null)
                    person.DialogueFinished -= handler;
        }
    }
}
