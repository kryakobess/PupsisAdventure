using UnityEngine;

namespace PupsGame
{
    public sealed class SceneBackgroundMusic : MonoBehaviour
    {
        [SerializeField] private AudioClip track;
        [SerializeField, Range(0f, 1f)] private float volume = 0.28f;
        [SerializeField] private bool loop = true;

        private const float FadeOutSeconds = 0.25f;
        private const float FadeInSeconds = 0.8f;
        private AudioSource source;
        private bool pianoPlaying;

        private void Awake()
        {
            source = gameObject.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.loop = loop;
            source.spatialBlend = 0f;
            source.clip = track;
            source.volume = volume;
        }

        private void OnEnable()
        {
            if (source.clip != null)
                source.Play();
        }

        private void Update()
        {
            float target = pianoPlaying ? 0f : volume;
            float fadeSeconds = pianoPlaying ? FadeOutSeconds : FadeInSeconds;
            source.volume = Mathf.MoveTowards(source.volume, target, Time.unscaledDeltaTime * volume / fadeSeconds);
        }

        internal void SetPianoPlaying(bool playing)
        {
            pianoPlaying = playing;
        }

        internal void PlayTrack(AudioClip nextTrack)
        {
            if (nextTrack == null || source.clip == nextTrack)
                return;

            source.Stop();
            source.clip = nextTrack;
            source.volume = 0f;
            if (isActiveAndEnabled)
                source.Play();
        }

        internal void RestartTrack()
        {
            if (!isActiveAndEnabled || source == null || source.clip == null)
                return;

            source.Stop();
            source.Play();
        }

        internal void RestoreTrack() => PlayTrack(track);

        private void OnDisable()
        {
            source.Stop();
        }
    }
}
