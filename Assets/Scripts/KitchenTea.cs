using System.Collections;
using UnityEngine;

namespace PupsGame
{
    [RequireComponent(typeof(SpriteRenderer))]
    public sealed class KitchenTea : MonoBehaviour
    {
        [SerializeField] private Sprite xushaHolding;
        [SerializeField] private Sprite xushaSipping;
        [SerializeField] private Sprite kuritaHolding;
        [SerializeField] private Sprite kuritaSipping;
        [SerializeField] private Vector2 xushaSeat = new(0.76f, 0.27f);
        [SerializeField] private Vector2 kuritaSeat = new(0.76f, 0.59f);
        [SerializeField] private DialogueLine[] teaDialogue;
        [SerializeField] private DialogueLine[] afterTeaDialogue;

        private const float ApproachSpeed = 2.8f;
        private const float SitSeconds = 0.38f;

        private ApartmentInteractable kurita;
        private PlayerInteraction guest;
        private NpcDirectionalAnimation kuritaAnimation;
        private SpriteRenderer xushaRenderer;
        private SpriteRenderer kuritaRenderer;
        private Rigidbody2D guestBody;
        private Vector3 guestEntry;
        private Vector3 kuritaEntry;
        private Sprite guestStanding;
        private Sprite kuritaStanding;
        private int kuritaStandingOrder;
        private bool guestWasSimulated;
        private bool kuritaAnimationWasEnabled;
        private Coroutine sipping;
        private bool teaCompleted;

        internal bool IsCompleted => teaCompleted;

        internal void EnableFor(ApartmentInteractable character)
        {
            if (kurita != null)
                kurita.DialogueFinished -= StartTea;

            kurita = character;
            if (kurita != null && !teaCompleted)
                kurita.DialogueFinished += StartTea;
        }

        private void StartTea(PlayerInteraction player)
        {
            if (guest != null || !isActiveAndEnabled || kurita == null || xushaHolding == null ||
                xushaSipping == null || kuritaHolding == null || kuritaSipping == null)
                return;

            guest = player;
            guestBody = player.GetComponent<Rigidbody2D>();
            xushaRenderer = player.GetComponent<SpriteRenderer>();
            kuritaRenderer = kurita.GetComponent<SpriteRenderer>();
            kuritaAnimation = kurita.GetComponent<NpcDirectionalAnimation>();
            guestEntry = player.transform.position;
            kuritaEntry = kurita.transform.position;
            guestStanding = xushaRenderer.sprite;
            kuritaStanding = kuritaRenderer.sprite;
            kuritaStandingOrder = kuritaRenderer.sortingOrder;
            guestWasSimulated = guestBody.simulated;

            player.BeginActivity();
            player.SetActivityExit("встать", FinishTea);
            guestBody.simulated = false;
            if (kuritaAnimation != null)
                kuritaAnimationWasEnabled = kuritaAnimation.enabled;

            Bounds sofa = GetComponent<SpriteRenderer>().bounds;
            sipping = StartCoroutine(ApproachAndSip(sofa));
        }

        private IEnumerator ApproachAndSip(Bounds sofa)
        {
            float aisleX = Mathf.Lerp(sofa.min.x, sofa.max.x, 0.60f);
            Vector3 kuritaPlace = SeatPosition(sofa, kuritaSeat, kuritaEntry.z);
            Vector3 xushaPlace = SeatPosition(sofa, xushaSeat, guestEntry.z);
            var movement = guest.GetComponent<ApartmentMovement>();

            yield return WalkTo(kurita.transform, new Vector3(aisleX, sofa.min.y - 0.1f, kuritaEntry.z));
            Vector3 kuritaApproach = new Vector3(aisleX, kuritaPlace.y - 0.33f, kuritaEntry.z);
            yield return WalkTo(kurita.transform, kuritaApproach);
            if (kuritaAnimation != null)
                kuritaAnimation.enabled = false;
            int seatOrderOffset = kuritaPlace.y < xushaPlace.y ? 2 : -1;
            kuritaRenderer.sortingOrder = xushaRenderer.sortingOrder + seatOrderOffset;
            yield return Sit(kuritaRenderer, kuritaPlace, kuritaHolding);

            yield return WalkTo(guest.transform, new Vector3(aisleX, sofa.min.y - 0.1f, guestEntry.z), movement);
            yield return WalkTo(guest.transform, new Vector3(aisleX, xushaPlace.y - 0.33f, guestEntry.z), movement);
            yield return Sit(xushaRenderer, xushaPlace, xushaHolding);
            guest.SetActivityExit("встать", CompleteTea);
            guest.TryShowDialogue(teaDialogue, CompleteTea);
            yield return SipTea();
        }

        private IEnumerator WalkTo(Transform character, Vector3 destination, ApartmentMovement movement = null)
        {
            Vector3 start = character.position;
            Vector3 heading = destination - start;
            float duration = heading.magnitude / ApproachSpeed;
            for (float elapsed = 0f; elapsed < duration; elapsed += Time.deltaTime)
            {
                float progress = Mathf.SmoothStep(0f, 1f, elapsed / duration);
                character.position = Vector3.Lerp(start, destination, progress);
                if (movement != null)
                    xushaRenderer.sprite = movement.GetWalkPose(heading, elapsed);
                yield return null;
            }
            character.position = destination;
        }

        private static IEnumerator Sit(SpriteRenderer character, Vector3 destination, Sprite seatedPose)
        {
            Vector3 start = character.transform.position;
            character.sprite = seatedPose;
            for (float elapsed = 0f; elapsed < SitSeconds; elapsed += Time.deltaTime)
            {
                float progress = Mathf.SmoothStep(0f, 1f, elapsed / SitSeconds);
                character.transform.position = Vector3.Lerp(start, destination, progress);
                yield return null;
            }
            character.transform.position = destination;
        }

        private static Vector3 SeatPosition(Bounds sofa, Vector2 seat, float z)
        {
            return new Vector3(Mathf.Lerp(sofa.min.x, sofa.max.x, seat.x),
                Mathf.Lerp(sofa.min.y, sofa.max.y, seat.y), z);
        }

        private IEnumerator SipTea()
        {
            var hold = new WaitForSeconds(1.1f);
            var sip = new WaitForSeconds(0.65f);
            while (true)
            {
                xushaRenderer.sprite = xushaHolding;
                kuritaRenderer.sprite = kuritaHolding;
                yield return hold;
                xushaRenderer.sprite = xushaSipping;
                yield return sip;
                xushaRenderer.sprite = xushaHolding;
                yield return hold;
                kuritaRenderer.sprite = kuritaSipping;
                yield return sip;
            }
        }

        private void CompleteTea()
        {
            teaCompleted = true;
            if (kurita != null)
            {
                kurita.DialogueFinished -= StartTea;
                kurita.SetDialogueLines(afterTeaDialogue);
            }
            FinishTea();
        }

        private void FinishTea()
        {
            if (sipping != null)
            {
                StopCoroutine(sipping);
                sipping = null;
            }
            if (guest == null)
                return;

            if (kurita != null)
            {
                kurita.transform.position = kuritaEntry;
                kuritaRenderer.sprite = kuritaStanding;
                kuritaRenderer.sortingOrder = kuritaStandingOrder;
                if (kuritaAnimation != null)
                {
                    kuritaAnimation.enabled = kuritaAnimationWasEnabled;
                    kuritaAnimation.FaceRight();
                }
            }
            guest.transform.position = guestEntry;
            guestBody.position = guestEntry;
            guestBody.simulated = guestWasSimulated;
            xushaRenderer.sprite = guestStanding;
            guest.EndActivity();
            guest = null;
        }

        private void OnDisable()
        {
            FinishTea();
            if (kurita != null)
                kurita.DialogueFinished -= StartTea;
        }
    }
}
