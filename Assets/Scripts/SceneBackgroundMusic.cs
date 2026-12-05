using UnityEngine;

namespace PupsGame
{
    public sealed class SceneBackgroundMusic : MonoBehaviour
    {
        [SerializeField] private AudioClip track;
        [SerializeField] private AudioClip intro;
        [SerializeField, Range(0f, 1f)] private float volume = 0.28f;
        [SerializeField] private bool loop = true;

        private const float FadeOutSeconds = 0.25f;
        private const float FadeInSeconds = 0.8f;
        private AudioSource source;
        private AudioSource foreground;
        private bool pausedForForeground;
        private bool pianoPlaying;
        private float trackVolume;

        private void Awake()
        {
            source = gameObject.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.loop = loop;
            source.spatialBlend = 0f;
            source.clip = track;
            trackVolume = volume;
            source.volume = volume;
        }

        private void OnEnable()
        {
            if (intro != null && intro != track)
            {
                source.clip = intro;
                source.loop = false;
            }
            if (source.clip != null)
                source.Play();
        }

        private void Update()
        {
            if (AudioListener.pause)
                return;

            if (pausedForForeground)
            {
                if (foreground != null && foreground.isPlaying)
                    return;

                foreground = null;
                pausedForForeground = false;
                source.UnPause();
            }

            if (intro != null && source.clip == intro && intro != track && !source.isPlaying)
            {
                source.clip = track;
                source.loop = loop;
                if (source.clip != null)
                    source.Play();
            }

            float target = pianoPlaying ? 0f : trackVolume;
            float fadeSeconds = pianoPlaying ? FadeOutSeconds : FadeInSeconds;
            float fadeVolume = Mathf.Max(source.volume, trackVolume);
            source.volume = Mathf.MoveTowards(source.volume, target, Time.deltaTime * fadeVolume / fadeSeconds);
        }

        internal void SetPianoPlaying(bool playing)
        {
            pianoPlaying = playing;
        }

        internal void PauseWhilePlaying(AudioSource other)
        {
            if (other == null || !other.isPlaying || !isActiveAndEnabled)
                return;

            foreground = other;
            pausedForForeground = true;
            source.Pause();
        }

        internal void PlayTrack(AudioClip nextTrack, float? volumeOverride = null)
        {
            if (nextTrack == null)
                return;

            trackVolume = volumeOverride.HasValue ? Mathf.Clamp01(volumeOverride.Value) : volume;
            if (source.clip == nextTrack)
                return;

            source.Stop();
            source.clip = nextTrack;
            source.loop = loop && nextTrack != intro;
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
            foreground = null;
            pausedForForeground = false;
            source.Stop();
        }
    }
}
