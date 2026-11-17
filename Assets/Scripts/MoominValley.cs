using System.Collections;
using UnityEngine;

namespace PupsGame
{
    public sealed class MoominValley : MonoBehaviour
    {
        [SerializeField] private PlayerInteraction player;
        [SerializeField] private TopDownCameraFollow cameraFollow;
        [SerializeField] private SpriteRenderer valleyFloor, houseFloor;
        [SerializeField] private Transform alice, scooter, entrance, interiorEntrance;
        [SerializeField] private GameObject scooterRiders, snowfall;
        [SerializeField] private Collider2D scooterCollider;
        [SerializeField] private DialogueLine[] arrivalDialogue =
        {
            new("Ксюша", "Как тихо... И всё вокруг в снегу. Где мы?"),
            new("Алиса", "В Муми-долине. Видишь синий дом за рекой? Там живут мои знакомые."),
            new("Ксюша", "У них горит свет. Может, они помогут нам?"),
            new("Алиса", "Давай узнаем. Перейди через мост и иди по тропинке. Я пока оставлю мотоцикл здесь.")
        };

        private TopDownMovement movement;
        private Rigidbody2D body;
        private SpriteRenderer heroine;
        private bool changingRoom;

        private IEnumerator Start()
        {
            movement = player.GetComponent<TopDownMovement>();
            body = player.GetComponent<Rigidbody2D>();
            heroine = player.GetComponent<SpriteRenderer>();
            player.BeginActivity();
            body.simulated = false;
            heroine.enabled = false;
            alice.gameObject.SetActive(false);
            scooterCollider.enabled = false;
            scooterRiders.SetActive(true);
            cameraFollow.SetTarget(scooter);

            while (LocationTransition.IsActive)
                yield return null;

            Vector2 origin = scooter.position;
            Vector2 parked = new(-9f, -10f);
            const float arrivalSeconds = 3f;
            for (float elapsed = 0f; elapsed < arrivalSeconds; elapsed += Time.deltaTime)
            {
                float progress = elapsed / arrivalSeconds;
                float eased = 1f - Mathf.Pow(1f - progress, 2f);
                scooter.position = Vector2.Lerp(origin, parked, eased);
                yield return null;
            }
            scooter.position = parked;
            yield return new WaitForSeconds(.3f);

            scooterRiders.SetActive(false);
            player.transform.position = parked + new Vector2(-.53f, .30f);
            alice.position = parked + new Vector2(.18f, .30f);
            heroine.enabled = true;
            alice.gameObject.SetActive(true);
            Coroutine aliceDismount = StartCoroutine(Walk(alice, parked + new Vector2(1.45f, -.65f), 1.3f));
            yield return Walk(player.transform, parked + new Vector2(-.55f, -1f), 1.3f);
            yield return aliceDismount;

            body.position = player.transform.position;
            body.simulated = true;
            scooterCollider.enabled = true;
            cameraFollow.SetTarget(player.transform);
            movement.SetFacing(Vector2.up);
            alice.GetComponent<NpcDirectionalAnimation>().FaceLeft();
            bool finished = false;
            if (player.TryShowDialogue(arrivalDialogue, () => finished = true))
                yield return new WaitUntil(() => finished);
            player.EndActivity();
        }

        internal void ChangeRoom(bool indoors)
        {
            if (!changingRoom && !player.IsBusy)
                StartCoroutine(Travel(indoors));
        }

        private IEnumerator Travel(bool indoors)
        {
            changingRoom = true;
            player.BeginActivity();
            yield return Fade(0f, 1f);
            Transform destination = indoors ? interiorEntrance : entrance;
            body.position = destination.position;
            body.transform.position = destination.position;
            Physics2D.SyncTransforms();
            movement.SetFacing(indoors ? Vector2.up : Vector2.down);
            cameraFollow.SetPlayArea(indoors ? houseFloor : valleyFloor);
            snowfall.SetActive(!indoors);
            yield return null;
            yield return Fade(1f, 0f);
            player.EndActivity();
            changingRoom = false;
        }

        private IEnumerator Fade(float from, float to)
        {
            const float seconds = .4f;
            for (float elapsed = 0f; elapsed < seconds; elapsed += Time.unscaledDeltaTime)
            {
                player.SetActivityScreen(Mathf.SmoothStep(from, to, elapsed / seconds));
                yield return null;
            }
            player.SetActivityScreen(to);
        }

        private IEnumerator Walk(Transform actor, Vector2 destination, float speed)
        {
            Vector2 origin = actor.position;
            Vector2 heading = destination - origin;
            float duration = heading.magnitude / speed;
            bool isHeroine = actor == player.transform;
            for (float elapsed = 0f; elapsed < duration; elapsed += Time.deltaTime)
            {
                float progress = Mathf.SmoothStep(0f, 1f, elapsed / duration);
                actor.position = Vector2.Lerp(origin, destination, progress);
                if (isHeroine)
                    heroine.sprite = movement.GetWalkPose(heading, elapsed);
                yield return null;
            }
            actor.position = destination;
            if (isHeroine)
                movement.SetFacing(heading);
        }
    }
}
