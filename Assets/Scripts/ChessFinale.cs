using System.Collections;
using UnityEngine;

namespace PupsGame
{
    public sealed class ChessFinale : MonoBehaviour
    {
        [SerializeField] private TopDownCameraFollow cameraFollow;
        [SerializeField] private SpriteRenderer staircase;
        [SerializeField] private NpcDirectionalAnimation patrick;
        [SerializeField] private AudioClip victoryLoop;
        [SerializeField] private AudioClip patrickMusic;
        [SerializeField] private SceneBackgroundMusic backgroundMusic;
        [SerializeField] private Vector2 stairFoot;
        [SerializeField] private Vector2[] livingRoomRoute;

        private static readonly DialogueLine[] ArrivalDialogue =
        {
            new("Патрик Джейн", "Я слышал аплодисменты даже наверху. Кто выиграл?"),
            new("Муми-папа", "Ксюша выиграла два матча. В финале она сыграет со мной."),
            new("Малышка Мю", "Ха! А вот и Санта спустился! Надеюсь ты положил мне в носок пистолет, который я просила у тебя в письме!"),
            new("Патрик Джейн", "Пистолет это слишком опасная игрушка для такой малышки как ты. Я спустился налить еще чая, но теперь мне интересно, кто выиграет в финале.")
        };

        private AudioSource music;
        private PlayerInteraction actor;

        internal void Begin(PlayerInteraction player, DialogueLine[] victoryDialogue)
        {
            if (!player.TryShowDialogue(victoryDialogue, OnVictoryDialogueClosed))
                return;

            actor = player;
            if (victoryLoop != null)
            {
                music = gameObject.AddComponent<AudioSource>();
                music.playOnAwake = false;
                music.clip = victoryLoop;
                music.loop = true;
                music.volume = .4f;
                music.Play();
                if (backgroundMusic != null)
                    backgroundMusic.PauseWhilePlaying(music);
            }
        }

        private void OnVictoryDialogueClosed()
        {
            if (music != null)
            {
                music.Stop();
                if (patrickMusic != null)
                {
                    music.clip = patrickMusic;
                    music.Play();
                }
            }
            if (actor == null || patrick == null || staircase == null || cameraFollow == null)
            {
                if (music != null)
                    music.Stop();
                actor = null;
                return;
            }

            actor.BeginActivity();
            StartCoroutine(PlayEntrance());
        }

        private IEnumerator PlayEntrance()
        {
            Transform guest = patrick.transform;
            TopDownDepthSort depth = patrick.GetComponent<TopDownDepthSort>();
            depth.OrderOverride = staircase.sortingOrder + 1;
            guest.gameObject.SetActive(true);
            patrick.FaceDown();
            yield return cameraFollow.PanTo(actor.transform, guest, 1.1f);

            yield return WalkTo(guest, stairFoot, .95f);
            depth.OrderOverride = null;
            foreach (Vector2 point in livingRoomRoute)
                yield return WalkTo(guest, point, 1.35f);

            patrick.FaceDown();
            bool finished = false;
            if (actor.TryShowDialogue(ArrivalDialogue, () => finished = true))
                yield return new WaitUntil(() => finished);

            const float fadeSeconds = 1.5f;
            if (music != null)
                StartCoroutine(FadeOutMusic(fadeSeconds));
            yield return cameraFollow.PanTo(guest, actor.transform, fadeSeconds);
            actor.EndActivity();
            actor = null;
        }

        private IEnumerator FadeOutMusic(float seconds)
        {
            float volume = music.volume;
            for (float elapsed = 0f; elapsed < seconds; elapsed += Time.unscaledDeltaTime)
            {
                music.volume = Mathf.Lerp(volume, 0f, elapsed / seconds);
                yield return null;
            }
            music.Stop();
        }

        private static IEnumerator WalkTo(Transform guest, Vector2 point, float speed)
        {
            Vector3 destination = new(point.x, point.y, guest.position.z);
            while (guest.position != destination)
            {
                guest.position = Vector3.MoveTowards(guest.position, destination, speed * Time.deltaTime);
                yield return null;
            }
        }

        private void OnDisable()
        {
            StopAllCoroutines();
            if (music != null)
                music.Stop();
            if (actor != null)
            {
                if (cameraFollow != null)
                    cameraFollow.SetTarget(actor.transform);
                actor.EndActivity();
                actor = null;
            }
        }
    }
}
