using System.Collections;
using UnityEngine;

namespace PupsGame
{
    public sealed class ToiletInteraction : ApartmentInteractable
    {
        private const float FadeSeconds = 0.6f;
        private const float ResultSeconds = 5f;
        private const int SimulatedSecondsPerSecond = 120;

        private PlayerInteraction sitter;
        private Coroutine sequence;
        private double seatedAt;

        public override void Interact(PlayerInteraction player)
        {
            if (sitter != null)
                return;

            sitter = player;
            sitter.BeginActivity();
            sequence = StartCoroutine(Sit());
        }

        private IEnumerator Sit()
        {
            yield return Fade(0f, 1f);
            seatedAt = Time.unscaledTimeAsDouble;
            sitter.SetActivityExit("встать", StandUp);

            int displayedSeconds = -1;
            while (true)
            {
                int seconds = ElapsedSeconds();
                if (seconds != displayedSeconds)
                {
                    displayedSeconds = seconds;
                    sitter.SetActivityScreen(1f, FormatTime(seconds));
                }
                yield return null;
            }
        }

        private void StandUp()
        {
            string result = FormatTime(ElapsedSeconds());
            StopCoroutine(sequence);
            sitter.SetActivityExit(null, null);
            sitter.SetActivityScreen(1f, result);
            sequence = StartCoroutine(ReturnToRoom(result));
        }

        private IEnumerator ReturnToRoom(string result)
        {
            yield return new WaitForSecondsRealtime(ResultSeconds);
            yield return Fade(1f, 0f, result);
            sitter.EndActivity();
            sitter = null;
            sequence = null;
        }

        private IEnumerator Fade(float from, float to, string text = null)
        {
            for (float elapsed = 0f; elapsed < FadeSeconds; elapsed += Time.unscaledDeltaTime)
            {
                sitter.SetActivityScreen(Mathf.SmoothStep(from, to, elapsed / FadeSeconds), text);
                yield return null;
            }
            sitter.SetActivityScreen(to, text);
        }

        private int ElapsedSeconds()
        {
            return (int)((Time.unscaledTimeAsDouble - seatedAt) * SimulatedSecondsPerSecond);
        }

        private static string FormatTime(int seconds)
        {
            return $"прошло {seconds / 60:00}:{seconds % 60:00} часов";
        }

        protected override void OnDisable()
        {
            base.OnDisable();
            if (sequence != null)
            {
                StopCoroutine(sequence);
                sequence = null;
            }
            if (sitter != null)
                sitter.EndActivity();
            sitter = null;
        }
    }
}
