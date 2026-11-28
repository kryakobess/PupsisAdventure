using UnityEngine;

namespace PupsGame
{
    internal sealed class ConcertSound
    {
        private const int Rate = 22050;
        private readonly AudioSource source;
        private readonly AudioSource music;
        private readonly AudioClip[] songs;
        private readonly AudioClip shot;
        private readonly AudioClip hurt;
        private readonly AudioClip fracture;

        internal ConcertSound(GameObject host, AudioClip soundtrack)
        {
            source = host.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.spatialBlend = 0f;
            if (soundtrack != null)
            {
                music = host.AddComponent<AudioSource>();
                music.playOnAwake = false;
                music.spatialBlend = 0f;
                music.clip = soundtrack;
                music.loop = true;
                music.volume = .24f;
            }
            songs = new[]
            {
                Compose("Вираж", new[]{ 62, 65, 70, 74, 70, 65, 62 }, .115f),
                Compose("Аккорд", new[]{ 45, 52, 57, 60, 64, 57 }, .17f),
                Compose("Свет", new[]{ 76, 76, 78, 76, 74 }, .155f),
                Compose("Софиты", new[]{ 74, 70, 69, 65, 62, 58, 55 }, .095f),
                Compose("Ритм", new[]{ 52, 59, 52, 64, 55, 62, 55 }, .106f)
            };
            shot = Compose("Искра", new[]{ 86, 79 }, .041f);
            hurt = Compose("Урон", new[]{ 44, 39 }, .072f);
            fracture = Compose("Разлом", new[]{ 72, 66, 58, 51, 44 }, .09f);
        }

        internal void StartMusic() => music?.Play();
        internal void StopMusic() => music?.Stop();

        internal void PlayAttack(int index) => source.PlayOneShot(songs[index], .48f);
        internal void Shot() => source.PlayOneShot(shot, .29f);
        internal void Hurt() => source.PlayOneShot(hurt, .38f);
        internal void BreakShield() => source.PlayOneShot(fracture, .54f);

        private static AudioClip Compose(string label, int[] notes, float beat)
        {
            int length = Mathf.CeilToInt((notes.Length + 1) * Rate * beat);
            var wave = new float[length];
            for (int note = 0; note < notes.Length; note++)
            {
                float frequency = 440f * Mathf.Pow(2f, (notes[note] - 69) / 12f);
                int offset = Mathf.RoundToInt(note * Rate * beat);
                for (int j = 0; j < Rate * beat * 1.85f && offset + j < length; j++)
                {
                    float seconds = j / (float)Rate;
                    float envelope = Mathf.Min(1f, seconds / .008f) * Mathf.Exp(-seconds / (.43f * beat));
                    float angle = seconds * frequency * Mathf.PI * 2f;
                    wave[offset + j] += .24f * envelope * (Mathf.Sin(angle) + .24f * Mathf.Sin(angle * 2f) +
                        .09f * Mathf.Sin(angle * 3.011f));
                }
            }
            AudioClip clip = AudioClip.Create(label, length, 1, Rate, false);
            clip.SetData(wave, 0);
            return clip;
        }

        internal void Dispose()
        {
            foreach (AudioClip song in songs)
                Object.Destroy(song);
            Object.Destroy(shot);
            Object.Destroy(hurt);
            Object.Destroy(fracture);
        }
    }
}

