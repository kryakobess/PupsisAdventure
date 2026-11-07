using System.Collections;
using UnityEngine;

namespace PupsGame
{
    public sealed class TardisArrivalEvent : MonoBehaviour
    {
        [SerializeField] private GameObject tardisPrefab;
        [SerializeField] private Sprite tardisOpen;
        [SerializeField] private GameObject doctorPrefab;
        [SerializeField] private Transform livingRoom;
        [SerializeField] private Vector2 tardisPosition;
        [SerializeField] private Vector2 doctorDoorOffset = new(0.25f, 0.12f);
        [SerializeField] private Vector2 doctorStopOffset = new(0.25f, -1.02f);
        [SerializeField] private Vector2[] livingRoomRoute;
        [SerializeField] private DialogueLine[] kuritaDialogue;
        [SerializeField] private DialogueLine[] doctorDialogue;
        [SerializeField] private DialogueLine[] doctorFollowUpDialogue;
        [SerializeField] private ApartmentEpilogue epilogue;
        [SerializeField] private ApartmentBackgroundMusic backgroundMusic;
        [SerializeField] private AudioClip arrivalMusic;

        private const float RunSpeed = 4.2f;
        private const float FlickerBuildSeconds = 6f;
        private const float SettleSeconds = 0.65f;
        private const float DoorFadeSeconds = 0.5f;
        private const float DepartureSeconds = 3.5f;
        private static readonly string[] DepartureChoices = { "Согласиться", "Подождать" };
        private ApartmentInteractable kurita;
        private KitchenTea kitchenTea;
        private bool started;
        private bool departing;
        private PlayerInteraction cutscenePlayer;
        private SpriteRenderer tardisRenderer;
        private Sprite closedTardis;
        private GameObject doctor;

        public bool CanStart => isActiveAndEnabled && tardisPrefab != null && kurita != null &&
            kitchenTea != null && kitchenTea.IsCompleted && !started;

        internal void EnableFor(ApartmentInteractable character, KitchenTea tea)
        {
            kurita = character;
            kitchenTea = tea;
        }

        public void StartArrival()
        {
            if (!CanStart)
                return;

            started = true;
            kitchenTea.EnableFor(null);
            kurita.enabled = false;
            if (backgroundMusic != null)
                backgroundMusic.PlayTrack(arrivalMusic);
            StartCoroutine(Arrive());
        }

        private IEnumerator Arrive()
        {
            foreach (Vector2 point in livingRoomRoute)
            {
                Vector3 destination = new Vector3(point.x, point.y, kurita.transform.position.z);
                while (kurita.transform.position != destination)
                {
                    kurita.transform.position = Vector3.MoveTowards(kurita.transform.position, destination,
                        RunSpeed * Time.deltaTime);
                    yield return null;
                }
            }
            if (kurita.TryGetComponent(out NpcDirectionalAnimation animation))
                animation.FaceRight();

            GameObject tardis = Instantiate(tardisPrefab, tardisPosition, Quaternion.identity, livingRoom);
            tardis.name = "TARDIS";
            var sprite = tardis.GetComponent<SpriteRenderer>();
            tardisRenderer = sprite;
            closedTardis = sprite.sprite;
            Color original = sprite.color;
            sprite.color = new Color(original.r, original.g, original.b, 0f);
            var sparks = CreateSparks(sprite);
            kurita.SetDialogueLines(kuritaDialogue);
            kurita.DialogueFinished += ConfirmArrival;
            kurita.enabled = true;

            for (float elapsed = 0f; cutscenePlayer == null; elapsed += Time.deltaTime)
            {
                float progress = Mathf.Clamp01(elapsed / FlickerBuildSeconds);
                float pulse = 0.48f + 0.36f * Mathf.Cos(elapsed * 2f * Mathf.PI);
                float alpha = Mathf.SmoothStep(0f, original.a, progress) * pulse;
                sprite.color = new Color(original.r, original.g, original.b, alpha);
                yield return null;
            }
            sparks.Stop(false, ParticleSystemStopBehavior.StopEmitting);
            Destroy(sparks.gameObject, SettleSeconds);
            Color flickerColor = sprite.color;
            for (float elapsed = 0f; elapsed < SettleSeconds; elapsed += Time.deltaTime)
            {
                sprite.color = Color.Lerp(flickerColor, original, Mathf.SmoothStep(0f, 1f, elapsed / SettleSeconds));
                yield return null;
            }
            sprite.color = original;
            yield return OpenDoorAndExit(sprite);
            if (!cutscenePlayer.TryShowDialogue(doctorDialogue, EndDoctorDialogue))
                EndDoctorDialogue();
        }

        private void ConfirmArrival(PlayerInteraction player)
        {
            kurita.DialogueFinished -= ConfirmArrival;
            kurita.enabled = false;
            cutscenePlayer = player;
            player.BeginActivity();
        }

        private IEnumerator OpenDoorAndExit(SpriteRenderer tardis)
        {
            if (tardisOpen != null)
                yield return TransitionDoor(tardis, tardisOpen);
            if (doctorPrefab == null)
                yield break;

            yield return new WaitForSeconds(0.18f);
            Vector3 door = tardis.transform.TransformPoint(doctorDoorOffset);
            Vector3 stop = tardis.transform.TransformPoint(doctorStopOffset);
            doctor = Instantiate(doctorPrefab, door, Quaternion.identity, livingRoom);
            doctor.name = "Doctor";
            var appearance = doctor.GetComponent<SpriteRenderer>();
            Color original = appearance.color;
            const float exitSeconds = 0.95f;
            for (float elapsed = 0f; elapsed < exitSeconds; elapsed += Time.deltaTime)
            {
                doctor.transform.position = Vector3.Lerp(door, stop, elapsed / exitSeconds);
                float alpha = Mathf.SmoothStep(0f, original.a, Mathf.Clamp01(elapsed / 0.3f));
                appearance.color = new Color(original.r, original.g, original.b, alpha);
                yield return null;
            }
            doctor.transform.position = stop;
            appearance.color = original;
            EnableDoctorDialogue(doctor);
        }

        private IEnumerator TransitionDoor(SpriteRenderer tardis, Sprite nextSprite)
        {
            var overlay = new GameObject("Door transition").AddComponent<SpriteRenderer>();
            overlay.transform.SetParent(tardis.transform, false);
            overlay.sprite = nextSprite;
            overlay.sharedMaterial = tardis.sharedMaterial;
            overlay.sortingLayerID = tardis.sortingLayerID;
            overlay.sortingOrder = tardis.sortingOrder + 1;
            overlay.flipX = tardis.flipX;
            overlay.flipY = tardis.flipY;
            Color color = tardis.color;

            for (float elapsed = 0f; elapsed < DoorFadeSeconds; elapsed += Time.deltaTime)
            {
                color.a = Mathf.SmoothStep(0f, tardis.color.a, elapsed / DoorFadeSeconds);
                overlay.color = color;
                yield return null;
            }

            tardis.sprite = nextSprite;
            overlay.enabled = false;
            Destroy(overlay.gameObject);
        }

        private void EnableDoctorDialogue(GameObject doctor)
        {
            if (!System.Array.Exists(doctorFollowUpDialogue ?? System.Array.Empty<DialogueLine>(),
                    line => !string.IsNullOrWhiteSpace(line.Text)))
                return;

            if (!doctor.TryGetComponent<Collider2D>(out _))
            {
                var area = doctor.AddComponent<BoxCollider2D>();
                area.isTrigger = true;
                area.offset = new Vector2(0f, 0.16f);
                area.size = new Vector2(0.5f, 0.32f);
            }
            if (!doctor.TryGetComponent(out ApartmentInteractable dialogue))
                dialogue = doctor.AddComponent<ApartmentInteractable>();
            dialogue.SetDialogueLines(doctorFollowUpDialogue, "поговорить");
            dialogue.SetDialogueChoices(DepartureChoices, 1, ChooseDeparture);
        }

        private void ChooseDeparture(PlayerInteraction player, int choice)
        {
            if (choice != 0 || departing || tardisRenderer == null || doctor == null || kurita == null)
                return;

            departing = true;
            player.BeginActivity();
            player.GetComponent<Rigidbody2D>().simulated = false;
            doctor.GetComponent<ApartmentInteractable>().enabled = false;
            StartCoroutine(Depart(player));
        }

        private IEnumerator Depart(PlayerInteraction player)
        {
            Transform tardis = tardisRenderer.transform;
            Vector3 step = tardis.TransformPoint(doctorStopOffset);
            Vector3 door = tardis.TransformPoint(doctorDoorOffset);

            yield return WalkTo(doctor.transform, door);
            doctor.SetActive(false);
            yield return WalkTo(kurita.transform, step);
            yield return WalkTo(kurita.transform, door);
            kurita.gameObject.SetActive(false);

            var movement = player.GetComponent<ApartmentMovement>();
            yield return WalkTo(player.transform, step, movement);
            yield return WalkTo(player.transform, door, movement);
            player.GetComponent<SpriteRenderer>().enabled = false;

            yield return TransitionDoor(tardisRenderer, closedTardis);
            CreateSparks(tardisRenderer);
            Color original = tardisRenderer.color;
            for (float elapsed = 0f; elapsed < DepartureSeconds; elapsed += Time.deltaTime)
            {
                float fade = 1f - Mathf.SmoothStep(0f, 1f, elapsed / DepartureSeconds);
                float pulse = 0.6f + 0.4f * Mathf.Cos(elapsed * 2f * Mathf.PI);
                tardisRenderer.color = new Color(original.r, original.g, original.b, original.a * fade * pulse);
                yield return null;
            }

            Destroy(tardis.gameObject);
            if (epilogue != null)
                epilogue.Begin(player);
        }

        private static IEnumerator WalkTo(Transform character, Vector3 destination, ApartmentMovement movement = null)
        {
            Vector2 heading = destination - character.position;
            SpriteRenderer appearance = movement != null ? character.GetComponent<SpriteRenderer>() : null;
            float elapsed = 0f;
            while (character.position != destination)
            {
                character.position = Vector3.MoveTowards(character.position, destination, 2.4f * Time.deltaTime);
                if (appearance != null)
                    appearance.sprite = movement.GetWalkPose(heading, elapsed);
                elapsed += Time.deltaTime;
                yield return null;
            }
        }

        private void EndDoctorDialogue()
        {
            if (cutscenePlayer != null)
                cutscenePlayer.EndActivity();
            cutscenePlayer = null;
        }

        private void OnDestroy()
        {
            if (kurita != null)
                kurita.DialogueFinished -= ConfirmArrival;
            EndDoctorDialogue();
        }

        private static ParticleSystem CreateSparks(SpriteRenderer tardis)
        {
            var sparkObject = new GameObject("TARDIS yellow sparks");
            sparkObject.transform.SetParent(tardis.transform, false);
            Bounds bounds = tardis.sprite.bounds;
            sparkObject.transform.localPosition = bounds.center;
            var sparks = sparkObject.AddComponent<ParticleSystem>();
            sparks.Stop(false, ParticleSystemStopBehavior.StopEmittingAndClear);

            var main = sparks.main;
            main.playOnAwake = false;
            main.loop = true;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.2f, 0.65f);
            main.startSpeed = 0f;
            main.startSize = new ParticleSystem.MinMaxCurve(0.035f, 0.075f);
            main.startColor = new ParticleSystem.MinMaxGradient(new Color(1f, 0.67f, 0.1f), new Color(1f, 1f, 0.6f));
            main.maxParticles = 48;

            var emission = sparks.emission;
            emission.rateOverTime = 28f;
            var shape = sparks.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(bounds.size.x * 0.8f, bounds.size.y * 0.8f, 0f);
            var velocity = sparks.velocityOverLifetime;
            velocity.enabled = true;
            velocity.x = new ParticleSystem.MinMaxCurve(-0.8f, 0.8f);
            velocity.y = new ParticleSystem.MinMaxCurve(-0.35f, 1.1f);
            velocity.z = new ParticleSystem.MinMaxCurve(0f, 0f);

            var renderer = sparks.GetComponent<ParticleSystemRenderer>();
            renderer.sharedMaterial = tardis.sharedMaterial;
            renderer.sortingLayerID = tardis.sortingLayerID;
            renderer.sortingOrder = tardis.sortingOrder + 1;
            sparks.Play();
            return sparks;
        }
    }
}
