using System;
using System.Collections;
using UnityEngine;

namespace PupsGame
{
    public sealed class TardisCutscenes : MonoBehaviour
    {
        [Serializable]
        private sealed class CrewMember
        {
            public GameObject prefab;
            public float entryOffset;
            public Vector2 station;
            public Vector2 consoleStation;
            public DialogueLine[] beforeSignals;
            public DialogueLine[] afterPiano;
            public DialogueLine[] afterLanding;
            public DialogueLine[] afterStranger;
            public DialogueLine[] afterImpact;

            public DialogueLine[] LinesFor(int restoredCount) => restoredCount switch
            {
                1 => afterPiano,
                2 => afterLanding,
                3 => afterStranger,
                _ => beforeSignals
            };
        }

        [SerializeField] private PlayerInteraction player;
        [SerializeField] private TardisPowerPanel powerPanel;
        [SerializeField] private TardisTemporalConsole temporalConsole;
        [SerializeField] private Vector2 doorway;
        [SerializeField, Min(0.1f)] private float walkSpeed = 2.4f;
        [SerializeField, Min(0.1f)] private float alarmRunSpeed = 4.8f;
        [SerializeField] private CrewMember kurita;
        [SerializeField] private CrewMember doctor;
        [SerializeField] private DialogueLine[] openingDialogue;

        private Interactable kuritaInteraction;
        private Interactable doctorInteraction;

        private IEnumerator Start()
        {
            if (player == null || powerPanel == null || temporalConsole == null ||
                kurita?.prefab == null || doctor?.prefab == null)
            {
                if (powerPanel != null)
                    powerPanel.enabled = true;
                yield break;
            }

            Vector3 playerStation = player.transform.position;
            TopDownMovement movement = player.GetComponent<TopDownMovement>();
            player.BeginActivity();
            player.transform.position = doorway;
            movement.SetFacing(Vector2.up);
            if (LocationTransition.IsActive)
                yield return new WaitWhile(() => LocationTransition.IsActive);

            yield return Walk(player.transform, playerStation, walkSpeed, movement);
            movement.SetFacing(Vector2.up);

            kuritaInteraction = Spawn(kurita);
            Coroutine kuritaWalk = StartCoroutine(WalkCrew(kuritaInteraction.transform, kurita.station));
            yield return new WaitForSeconds(0.28f);
            doctorInteraction = Spawn(doctor);
            yield return WalkCrew(doctorInteraction.transform, doctor.station);
            yield return kuritaWalk;

            kuritaInteraction.GetComponent<NpcDirectionalAnimation>().FaceRight();
            doctorInteraction.GetComponent<NpcDirectionalAnimation>().FaceLeft();
            if (!player.TryShowDialogue(openingDialogue, FinishOpening))
                FinishOpening();
        }

        private Interactable Spawn(CrewMember member)
        {
            Vector2 entry = doorway + Vector2.right * member.entryOffset;
            GameObject actor = Instantiate(member.prefab, entry, Quaternion.identity, transform);
            actor.name = member.prefab.name;
            actor.AddComponent<TopDownDepthSort>();
            if (!actor.TryGetComponent<Collider2D>(out _))
            {
                BoxCollider2D area = actor.AddComponent<BoxCollider2D>();
                area.isTrigger = true;
                area.offset = new Vector2(0f, 0.16f);
                area.size = new Vector2(0.5f, 0.32f);
            }

            if (!actor.TryGetComponent(out Interactable interaction))
                interaction = actor.AddComponent<Interactable>();
            interaction.enabled = false;
            return interaction;
        }

        private IEnumerator WalkCrew(Transform actor, Vector2 station)
        {
            // Step clear of the narrow door frame before turning toward the station.
            yield return Walk(actor, actor.position + Vector3.up * 0.2f, walkSpeed);
            yield return Walk(actor, station, walkSpeed);
        }

        private IEnumerator Walk(Transform actor, Vector3 destination, float speed, TopDownMovement movement = null)
        {
            SpriteRenderer appearance = movement != null ? actor.GetComponent<SpriteRenderer>() : null;
            float elapsed = 0f;
            while (actor.position != destination)
            {
                Vector2 heading = destination - actor.position;
                actor.position = Vector3.MoveTowards(actor.position, destination, speed * Time.deltaTime);
                if (appearance != null)
                    appearance.sprite = movement.GetWalkPose(heading, elapsed);
                elapsed += Time.deltaTime;
                yield return null;
            }
        }

        private void FinishOpening()
        {
            UpdateCrewDialogue(0);
            kuritaInteraction.enabled = true;
            doctorInteraction.enabled = true;
            temporalConsole.SignalRestored += UpdateCrewDialogue;
            powerPanel.enabled = true;
            player.EndActivity();
        }

        private void UpdateCrewDialogue(int restoredCount)
        {
            kuritaInteraction.SetDialogueLines(kurita.LinesFor(restoredCount), "поговорить с Куритой");
            doctorInteraction.SetDialogueLines(doctor.LinesFor(restoredCount), "поговорить с Доктором");
        }

        internal IEnumerator SendCrewToConsoles()
        {
            if (powerPanel != null)
                powerPanel.HandOffToCrew();
            if (kuritaInteraction == null || doctorInteraction == null)
                yield break;

            Coroutine kuritaRun = StartCoroutine(Walk(kuritaInteraction.transform, kurita.consoleStation, alarmRunSpeed));
            yield return Walk(doctorInteraction.transform, doctor.consoleStation, alarmRunSpeed);
            yield return kuritaRun;

            kuritaInteraction.GetComponent<NpcDirectionalAnimation>().FaceLeft();
            doctorInteraction.GetComponent<NpcDirectionalAnimation>().FaceRight();
            kuritaInteraction.SetDialogueLines(kurita.afterImpact);
            doctorInteraction.SetDialogueLines(doctor.afterImpact);
        }

        private void OnDestroy()
        {
            if (temporalConsole != null)
                temporalConsole.SignalRestored -= UpdateCrewDialogue;
        }
    }
}
