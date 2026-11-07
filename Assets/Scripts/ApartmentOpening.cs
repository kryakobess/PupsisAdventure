using System.Collections;
using UnityEngine;

namespace PupsGame
{
    public sealed class ApartmentOpening : MonoBehaviour
    {
        [SerializeField] private PlayerInteraction player;
        [SerializeField] private BedInteraction bed;
        [SerializeField] private GameObject kuritaPrefab;
        [SerializeField] private KitchenTea kitchenTea;
        [SerializeField] private BalconyTardisEvent balconyEvent;
        [SerializeField] private Vector2 kuritaStart;
        [SerializeField] private Vector2 wakePosition;
        [SerializeField] private DialogueLine[] openingDialogue;
        [SerializeField] private Vector2[] kitchenRoute;
        [SerializeField, Min(0.1f)] private float runSpeed = 4.2f;

        private Transform kurita;

        private void Start()
        {
            if (player == null || bed == null || kuritaPrefab == null ||
                !bed.StartAsleep(player, wakePosition))
                return;

            kurita = Instantiate(kuritaPrefab, kuritaStart, Quaternion.identity).transform;
            kurita.name = "Kurita";

            if (!player.TryShowDialogue(openingDialogue, FinishOpening))
                FinishOpening();
        }

        private void FinishOpening()
        {
            bed.AllowWake();
            StartCoroutine(RunToKitchen());
        }

        private IEnumerator RunToKitchen()
        {
            foreach (Vector2 point in kitchenRoute)
            {
                Vector3 destination = new Vector3(point.x, point.y, kurita.position.z);
                while (kurita.position != destination)
                {
                    kurita.position = Vector3.MoveTowards(kurita.position, destination, runSpeed * Time.deltaTime);
                    yield return null;
                }
            }
            if (kurita.TryGetComponent(out NpcDirectionalAnimation animation))
                animation.FaceRight();
            if (kitchenTea != null)
                kitchenTea.EnableFor(kurita.GetComponent<ApartmentInteractable>());
            if (balconyEvent != null)
                balconyEvent.EnableFor(kurita.GetComponent<ApartmentInteractable>(), kitchenTea);
        }
    }
}
