using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace PupsGame
{
    public sealed class ForestCrashEffects : MonoBehaviour
    {
        [SerializeField] private Sprite smoke;
        [SerializeField] private Light2D glow;

        private readonly SpriteRenderer[] puffs = new SpriteRenderer[8];
        private readonly SpriteRenderer[] sparks = new SpriteRenderer[11];

        private void Awake()
        {
            for (int i = 0; i < puffs.Length; i++)
                puffs[i] = Particle("Smoke Puff");
            for (int i = 0; i < sparks.Length; i++)
                sparks[i] = Particle("Spark");
        }

        private SpriteRenderer Particle(string label)
        {
            var particle = new GameObject(label).AddComponent<SpriteRenderer>();
            particle.transform.SetParent(transform, false);
            particle.sprite = smoke;
            particle.sortingOrder = 12000;
            return particle;
        }

        private void Update()
        {
            float time = Time.time;
            for (int i = 0; i < puffs.Length; i++)
            {
                float phase = Mathf.Repeat(time * .36f + (float)i / puffs.Length, 1);
                var particle = puffs[i];
                particle.transform.localScale = Vector3.one * Mathf.Lerp(.7f, 3.1f, phase);
                particle.transform.localPosition = new Vector3(phase * 1.05f + Mathf.Sin(i*4f)*phase*.4f, phase*2.4f);
                particle.color = new Color(.34f,.38f,.43f,.36f*Mathf.Sin(phase*Mathf.PI));
            }
            float burst = Mathf.Repeat(time, 1.15f) * 2.3f;
            glow.intensity = .2f + .85f * Mathf.Exp(-burst*14) * Mathf.Abs(Mathf.Sin(time*91f));
            for (int i = 0; i < sparks.Length; i++)
            {
                var particle = sparks[i];
                particle.enabled = burst < 1;
                if (!particle.enabled)
                    continue;
                float spread = Mathf.Sin(i * 3.2f);
                particle.transform.localScale = Vector3.one * (.14f + .14f * Mathf.Abs(spread));
                particle.transform.localPosition = new Vector3(spread * burst * 1.5f,
                    burst * (1 + Mathf.Cos(i * 7f) * .75f) - burst * burst * 1.6f);
                particle.color = new Color(1,.72f + .23f * Mathf.Abs(spread),.25f,1 - burst);
            }
        }
    }
}

