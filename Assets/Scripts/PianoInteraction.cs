using System.Collections;
using UnityEngine;

namespace PupsGame
{
    [RequireComponent(typeof(SpriteRenderer))]
    public sealed class PianoInteraction : Interactable
    {
        [SerializeField] private AudioClip melody;
        [SerializeField] private SceneBackgroundMusic backgroundMusic;
        [SerializeField] private Sprite[] playingPoses;
        [SerializeField] private Vector2 seat = new(0.18f, 0.43f);

        private const float ReplayDelay = 5f;
        private const float PoseSeconds = 0.22f;
        private const float ApproachSeconds = 0.55f;
        private const float SitSeconds = 0.28f;
        private const float SeatDrop = 0.14f;
        private AudioSource pianoAudio;
        private PlayerInteraction pianist;
        private Rigidbody2D body;
        private SpriteRenderer heroine;
        private Sprite standingPose;
        private Vector3 entryPosition;
        private bool wasSimulated;
        private Coroutine performance;

        private void Awake()
        {
            pianoAudio = gameObject.AddComponent<AudioSource>();
            pianoAudio.playOnAwake = false;
            pianoAudio.loop = false;
            pianoAudio.spatialBlend = 0f;
            pianoAudio.clip = melody;
        }

        public override void Interact(PlayerInteraction player)
        {
            if (pianist != null || melody == null || playingPoses == null ||
                playingPoses.Length == 0 || System.Array.Exists(playingPoses, pose => pose == null))
                return;

            pianist = player;
            body = player.GetComponent<Rigidbody2D>();
            heroine = player.GetComponent<SpriteRenderer>();
            standingPose = heroine.sprite;
            entryPosition = player.transform.position;
            wasSimulated = body.simulated;

            player.BeginActivity();
            player.SetActivityExit("перестать", StopPlaying);
            if (backgroundMusic != null)
                backgroundMusic.SetPianoPlaying(true);
            body.simulated = false;
            Bounds desk = GetComponent<SpriteRenderer>().bounds;
            Vector3 seatedPosition = new Vector3(
                Mathf.Lerp(desk.min.x, desk.max.x, seat.x),
                Mathf.Lerp(desk.min.y, desk.max.y, seat.y),
                entryPosition.z);

            performance = StartCoroutine(SitAndPlay(seatedPosition));
        }

        private IEnumerator SitAndPlay(Vector3 seatedPosition)
        {
            var movement = pianist.GetComponent<TopDownMovement>();
            Vector3 raisedSeat = seatedPosition + Vector3.up * SeatDrop;
            Vector2 heading = raisedSeat - entryPosition;
            if (heading.sqrMagnitude > 0.01f)
            {
                for (float elapsed = 0f; elapsed < ApproachSeconds; elapsed += Time.deltaTime)
                {
                    float progress = Mathf.SmoothStep(0f, 1f, elapsed / ApproachSeconds);
                    pianist.transform.position = Vector3.Lerp(entryPosition, raisedSeat, progress);
                    heroine.sprite = movement.GetWalkPose(heading, elapsed);
                    yield return null;
                }
            }

            heroine.sprite = playingPoses[0];
            for (float elapsed = 0f; elapsed < SitSeconds; elapsed += Time.deltaTime)
            {
                float progress = Mathf.SmoothStep(0f, 1f, elapsed / SitSeconds);
                pianist.transform.position = Vector3.Lerp(raisedSeat, seatedPosition, progress);
                yield return null;
            }

            pianist.transform.position = seatedPosition;
            yield return PlayMelody();
        }

        private IEnumerator PlayMelody()
        {
            var delay = new WaitForSeconds(ReplayDelay);
            while (true)
            {
                heroine.sprite = playingPoses[0];
                pianoAudio.Play();
                yield return null;
                while (pianoAudio.isPlaying || AudioListener.pause)
                {
                    int frame = Mathf.FloorToInt(pianoAudio.time / PoseSeconds) % playingPoses.Length;
                    heroine.sprite = playingPoses[frame];
                    yield return null;
                }
                heroine.sprite = playingPoses[0];
                yield return delay;
            }
        }

        protected override void OnDisable()
        {
            base.OnDisable();
            StopPlaying();
        }

        private void StopPlaying()
        {
            if (performance != null)
            {
                StopCoroutine(performance);
                performance = null;
            }
            if (pianoAudio != null)
                pianoAudio.Stop();

            if (pianist == null)
                return;

            if (backgroundMusic != null)
                backgroundMusic.SetPianoPlaying(false);
            pianist.transform.position = entryPosition;
            body.position = entryPosition;
            body.simulated = wasSimulated;
            heroine.sprite = standingPose;
            pianist.EndActivity();
            pianist = null;
        }
    }
}
