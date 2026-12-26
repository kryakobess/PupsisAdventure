using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace PupsGame
{
    public sealed class LocationTransition : MonoBehaviour
    {
        private const float FadeOutSeconds = 5f;
        private const float BlackScreenSeconds = 1f;
        private const float FadeInSeconds = 0.65f;
        private static LocationTransition current;
        private float opacity;
        private Texture2D openingImage;
        private float openingZoom = 1f;

        internal static bool IsActive => current != null;

        public static bool Load(string sceneName) => Load(sceneName, FadeOutSeconds);

        internal static bool Advance(string sceneName, float fadeOutSeconds = FadeOutSeconds) =>
            Load(sceneName, fadeOutSeconds, saveCheckpoint: true);

        internal static bool Load(string sceneName, float fadeOutSeconds,
            Texture2D openingImage = null, float openingSeconds = 0f, AudioClip openingSound = null,
            bool saveCheckpoint = false, GameDifficulty? difficulty = null)
        {
            if (current != null)
                return false;

            if (string.IsNullOrWhiteSpace(sceneName) || !Application.CanStreamedLevelBeLoaded(sceneName))
            {
                Debug.LogError($"Location '{sceneName}' is missing from the build scene list.");
                return false;
            }

            current = new GameObject("Location Transition").AddComponent<LocationTransition>();
            current.openingImage = openingImage;
            DontDestroyOnLoad(current.gameObject);
            current.StartCoroutine(current.ChangeScene(sceneName, fadeOutSeconds, openingSeconds, openingSound,
                saveCheckpoint, difficulty));
            return true;
        }

        private IEnumerator ChangeScene(string sceneName, float fadeOutSeconds, float openingSeconds, AudioClip openingSound,
            bool saveCheckpoint, GameDifficulty? difficulty)
        {
            if (openingImage != null)
            {
                if (openingSound != null)
                {
                    AudioSource audio = gameObject.AddComponent<AudioSource>();
                    audio.playOnAwake = false;
                    audio.spatialBlend = 0f;
                    audio.PlayOneShot(openingSound);
                }

                for (float elapsed = 0f; elapsed < openingSeconds; elapsed += Time.unscaledDeltaTime)
                {
                    openingZoom = Mathf.Lerp(1f, 1.14f, Mathf.Clamp01(elapsed / .2f));
                    yield return null;
                }
            }
            yield return Fade(0f, 1f, fadeOutSeconds);
            openingImage = null;
            if (saveCheckpoint)
                GameProgress.Save(sceneName, difficulty);
            AsyncOperation loading = SceneManager.LoadSceneAsync(sceneName, LoadSceneMode.Single);
            yield return new WaitForSecondsRealtime(BlackScreenSeconds);
            yield return loading;
            yield return null;
            yield return Fade(1f, 0f, FadeInSeconds);
            Destroy(gameObject);
        }

        private IEnumerator Fade(float from, float to, float duration)
        {
            for (float elapsed = 0f; elapsed < duration; elapsed += Time.unscaledDeltaTime)
            {
                opacity = Mathf.SmoothStep(from, to, elapsed / duration);
                yield return null;
            }
            opacity = to;
        }

        private void OnGUI()
        {
            if (Event.current.type != EventType.Repaint || (opacity <= 0f && openingImage == null))
                return;

            int depth = GUI.depth;
            Color color = GUI.color;
            GUI.depth = -1000;
            Rect screen = new Rect(0f, 0f, Screen.width, Screen.height);
            if (openingImage != null)
            {
                GUI.color = Color.white;
                Vector2 size = screen.size * openingZoom;
                GUI.DrawTexture(new Rect(screen.center - size * .5f, size), openingImage, ScaleMode.ScaleAndCrop);
            }
            GUI.color = new Color(0f, 0f, 0f, opacity);
            GUI.DrawTexture(screen, Texture2D.whiteTexture);
            GUI.color = color;
            GUI.depth = depth;
        }
    }
}
