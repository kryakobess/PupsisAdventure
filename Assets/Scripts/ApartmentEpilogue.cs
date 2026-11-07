using System.Collections;
using UnityEngine;

namespace PupsGame
{
    public sealed class ApartmentEpilogue : MonoBehaviour
    {
        [SerializeField] private GameObject strangerPrefab;
        [SerializeField] private TopDownCameraFollow cameraFollow;
        [SerializeField] private ApartmentBackgroundMusic backgroundMusic;
        [SerializeField] private AudioClip strangerMusic;
        [SerializeField] private Vector2 entrance;
        [SerializeField] private Vector2[] entranceRoute;
        [SerializeField] private Vector2 livingRoomStop;
        [SerializeField, Min(0.1f)] private float walkSpeed = 1.35f;
        [SerializeField] private DialogueLine[] dialogue;
        [SerializeField] private string nextScene = "Location02";

        internal void Begin(PlayerInteraction player)
        {
            if (strangerPrefab != null && cameraFollow != null)
                StartCoroutine(Play(player));
        }

        private IEnumerator Play(PlayerInteraction player)
        {
            yield return new WaitForSeconds(3f);

            Transform stranger = Instantiate(strangerPrefab, entrance, Quaternion.identity).transform;
            stranger.name = "Stranger";
            cameraFollow.SetTarget(stranger);
            if (backgroundMusic != null)
                backgroundMusic.PlayTrack(strangerMusic);

            foreach (Vector2 point in entranceRoute)
                yield return WalkTo(stranger, point);

            bool dialogueFinished = false;
            if (!player.TryShowDialogue(dialogue, () => dialogueFinished = true))
                dialogueFinished = true;

            yield return WalkTo(stranger, livingRoomStop);
            if (stranger.TryGetComponent(out NpcDirectionalAnimation animation))
                animation.FaceDown();
            yield return new WaitUntil(() => dialogueFinished);
            LocationTransition.Load(nextScene);
        }

        private IEnumerator WalkTo(Transform stranger, Vector2 point)
        {
            Vector3 destination = new Vector3(point.x, point.y, stranger.position.z);
            while (stranger.position != destination)
            {
                stranger.position = Vector3.MoveTowards(stranger.position, destination, walkSpeed * Time.deltaTime);
                yield return null;
            }
        }
    }
}
