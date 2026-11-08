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

        internal static bool IsActive => current != null;

        public static bool Load(string sceneName)
        {
            if (current != null)
                return false;

            if (string.IsNullOrWhiteSpace(sceneName) || !Application.CanStreamedLevelBeLoaded(sceneName))
            {
                Debug.LogError($"Location '{sceneName}' is missing from the build scene list.");
                return false;
            }

            current = new GameObject("Location Transition").AddComponent<LocationTransition>();
            DontDestroyOnLoad(current.gameObject);
            current.StartCoroutine(current.ChangeScene(sceneName));
            return true;
        }

        private IEnumerator ChangeScene(string sceneName)
        {
            yield return Fade(0f, 1f, FadeOutSeconds);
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
            if (Event.current.type != EventType.Repaint || opacity <= 0f)
                return;

            int depth = GUI.depth;
            Color color = GUI.color;
            GUI.depth = -1000;
            GUI.color = new Color(0f, 0f, 0f, opacity);
            GUI.DrawTexture(new Rect(0f, 0f, Screen.width, Screen.height), Texture2D.whiteTexture);
            GUI.color = color;
            GUI.depth = depth;
        }
    }
}
