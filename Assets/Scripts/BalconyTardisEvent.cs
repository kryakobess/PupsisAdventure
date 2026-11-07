using System.Collections;
using UnityEngine;

namespace PupsGame
{
    public sealed class BalconyTardisEvent : ApartmentInteractable
    {
        [SerializeField] private GameObject tardisPrefab;
        [SerializeField] private Sprite tardisOpen;
        [SerializeField] private GameObject doctorPrefab;
        [SerializeField] private Transform livingRoom;
        [SerializeField] private Vector2 tardisPosition;
        [SerializeField] private Vector2 doctorDoorOffset = new(0.25f, 0.12f);
        [SerializeField] private Vector2 doctorStopOffset = new(0.25f, -1.02f);
        [SerializeField] private Vector2[] livingRoomRoute;
        [SerializeField] private DialogueLine[] windowDialogue;
        [SerializeField] private DialogueLine[] kuritaDialogue;
        [SerializeField] private DialogueLine[] doctorDialogue;

        private const float RunSpeed = 4.2f;
        private const float FlickerBuildSeconds = 6f;
        private ApartmentInteractable kurita;
        private KitchenTea kitchenTea;
        private bool started;
        private PlayerInteraction cutscenePlayer;

        private bool CanLook => kurita != null && kitchenTea != null && kitchenTea.IsCompleted && !started;

        public override string Prompt => CanLook ? base.Prompt : null;

        internal void EnableFor(ApartmentInteractable character, KitchenTea tea)
        {
            kurita = character;
            kitchenTea = tea;
        }

        public override void Interact(PlayerInteraction player)
        {
            if (CanLook && tardisPrefab != null)
                player.TryShowDialogue(windowDialogue, StartArrival, completeOnSkip: false);
        }

        private void StartArrival()
        {
            started = true;
            if (kitchenTea != null)
                kitchenTea.EnableFor(null);
            kurita.enabled = false;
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
            sprite.color = original;
            sparks.Stop(false, ParticleSystemStopBehavior.StopEmittingAndClear);
            Destroy(sparks.gameObject);
            yield return OpenDoorAndExit(sprite);
            if (!cutscenePlayer.TryShowDialogue(doctorDialogue, EndDoctorDialogue))
                EndDoctorDialogue();
        }

        private void ConfirmArrival(PlayerInteraction player)
        {
            kurita.DialogueFinished -= ConfirmArrival;
            cutscenePlayer = player;
            player.BeginActivity();
        }

        private IEnumerator OpenDoorAndExit(SpriteRenderer tardis)
        {
            if (tardisOpen != null)
                tardis.sprite = tardisOpen;
            if (doctorPrefab == null)
                yield break;

            yield return new WaitForSeconds(0.35f);
            Vector3 door = tardis.transform.TransformPoint(doctorDoorOffset);
            Vector3 stop = tardis.transform.TransformPoint(doctorStopOffset);
            GameObject doctor = Instantiate(doctorPrefab, door, Quaternion.identity, livingRoom);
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
