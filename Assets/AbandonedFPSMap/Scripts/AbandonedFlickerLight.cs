using UnityEngine;

namespace AbandonedFPSMap
{
    [RequireComponent(typeof(Light))]
    public class AbandonedFlickerLight : MonoBehaviour
    {
        public float baseIntensity = 45f;
        public float minMultiplier = 0.35f;
        public float maxMultiplier = 1.15f;
        public float speed = 7.5f;
        public float randomSeed = 1.37f;

        private Light _light;

        private void Awake()
        {
            _light = GetComponent<Light>();
            if (baseIntensity <= 0f && _light != null)
            {
                baseIntensity = _light.intensity;
            }
        }

        private void Update()
        {
            if (_light == null) return;
            float n = Mathf.PerlinNoise(Time.time * speed, randomSeed);
            float dip = (n < 0.22f) ? minMultiplier : Mathf.Lerp(0.82f, maxMultiplier, n);
            _light.intensity = baseIntensity * dip;
        }
    }
}
