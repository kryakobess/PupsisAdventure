using System.Collections;
using System.Collections.Generic;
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
            new("Алиса", "Оставим мотоцикл здесь. Веди к мостику, я пойду за тобой.")
        };

        private const float FollowDistance = 1.3f;
        private const float ResumeFollowDistance = 1.5f;
        private readonly ContactFilter2D solids = new() { useTriggers = false };
        private readonly List<Vector2> route = new();
        private readonly List<Collider2D> overlaps = new();
        private readonly List<RaycastHit2D> hits = new();
        private TopDownMovement movement;
        private Rigidbody2D body;
        private Rigidbody2D aliceBody;
        private SpriteRenderer heroine;
        private Collider2D playerFootprint;
        private BoxCollider2D aliceFootprint;
        private Vector2 footprintOffset, footprintSize;
        private ForestAngelPath navigation;
        private float nextSearch;
        private bool changingRoom;
        private bool aliceIsInside;
        private bool aliceFollowing;

        private IEnumerator Start()
        {
            movement = player.GetComponent<TopDownMovement>();
            body = player.GetComponent<Rigidbody2D>();
            heroine = player.GetComponent<SpriteRenderer>();
            playerFootprint = player.GetComponent<Collider2D>();
            aliceFootprint = alice.GetComponent<BoxCollider2D>();
            aliceBody = alice.GetComponent<Rigidbody2D>();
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
            footprintOffset = alice.TransformVector(aliceFootprint.offset);
            footprintSize = Vector2.Scale(aliceFootprint.size, alice.lossyScale);
            aliceBody.position = alice.position;
            aliceBody.interpolation = RigidbodyInterpolation2D.Interpolate;
            navigation = new ForestAngelPath(valleyFloor.bounds, CanRoute);
            player.EndActivity();
        }

        private void FixedUpdate()
        {
            if (navigation == null)
                return;

            if (changingRoom || player.IsBusy)
            {
                aliceFollowing = false;
                return;
            }

            Vector2 origin = aliceBody.position;
            Vector2 target = body.position;
            float distance = Vector2.Distance(origin, target);
            aliceFollowing = distance > (aliceFollowing ? FollowDistance + .01f : ResumeFollowDistance);
            if (!aliceFollowing)
                return;

            Vector2 destination = Vector2.MoveTowards(target, origin, FollowDistance);
            if (!CanRoute(origin, destination))
            {
                if (Time.fixedTime >= nextSearch)
                {
                    nextSearch = Time.fixedTime + .3f;
                    navigation.Find(origin, target, route);
                }

                int waypoint = route.FindIndex(point => (point - origin).sqrMagnitude > .000001f && CanRoute(origin, point));
                if (waypoint < 0)
                    return;
                destination = route[waypoint];
            }

            float step = Mathf.Min(distance - FollowDistance, (movement.Speed + .4f) * Time.fixedDeltaTime);
            Vector2 next = Vector2.MoveTowards(origin, destination, step);
            if (CanTravel(origin, next, avoidPlayer: true))
                aliceBody.MovePosition(next);
        }

        private bool CanRoute(Vector2 from, Vector2 to) => CanTravel(from, to, avoidPlayer: false);

        private bool CanTravel(Vector2 from, Vector2 to, bool avoidPlayer)
        {
            Vector2 center = from + footprintOffset;
            if (from == to)
            {
                Physics2D.OverlapBox(center, footprintSize, 0f, solids, overlaps);
                foreach (Collider2D collider in overlaps)
                    if (IsObstacle(collider, avoidPlayer))
                        return false;
                return true;
            }

            Vector2 delta = to - from;
            Physics2D.BoxCast(center, footprintSize, 0f, delta.normalized, solids, hits, delta.magnitude);
            foreach (RaycastHit2D hit in hits)
                if (IsObstacle(hit.collider, avoidPlayer))
                    return false;
            return true;
        }

        private bool IsObstacle(Collider2D collider, bool avoidPlayer) =>
            collider != aliceFootprint && (avoidPlayer || collider != playerFootprint);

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
            if (indoors && !aliceIsInside)
            {
                navigation = null;
                route.Clear();
                alice.SetParent(interiorEntrance.parent);
                aliceBody.interpolation = RigidbodyInterpolation2D.None;
                alice.position = interiorEntrance.position + new Vector3(1.45f, .45f);
                aliceBody.position = alice.position;
                alice.GetComponent<NpcDirectionalAnimation>().FaceDown();
                alice.GetComponent<Interactable>().SetDialogueLines(new DialogueLine[]
                {
                    new("Алиса", "Я побуду здесь. Осмотрись, Ксюша. Кажется, в гостиной уже собрались на шахматный турнир.")
                });
                aliceIsInside = true;
            }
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
