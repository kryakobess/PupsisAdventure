using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace PupsGame
{
    [RequireComponent(typeof(Light2D))]
    public sealed class CampfireLight : MonoBehaviour
    {
        private Light2D flameLight;
        private float baseIntensity;

        private void Awake()
        {
            flameLight = GetComponent<Light2D>();
            baseIntensity = flameLight.intensity;
        }

        private void Update()
        {
            float flicker = Mathf.PerlinNoise(Time.time * 7f, 0.5f);
            flameLight.intensity = baseIntensity * Mathf.Lerp(0.82f, 1.12f, flicker);
        }
    }
}
