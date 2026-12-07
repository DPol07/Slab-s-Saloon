using UnityEngine;

namespace SlabsSaloon.Environment
{
    /// <summary>Gentle noise-driven flicker for candles, lanterns and oil lamps.</summary>
    [RequireComponent(typeof(Light))]
    public class LightFlicker : MonoBehaviour
    {
        [Range(0f, 0.6f)] public float amount = 0.12f;
        public float speed = 5f;

        Light _light;
        float _baseIntensity;
        float _seed;

        void Awake()
        {
            _light = GetComponent<Light>();
            _baseIntensity = _light.intensity;
            _seed = Random.value * 100f;
        }

        void Update()
        {
            float n = Mathf.PerlinNoise(Time.time * speed, _seed) - 0.5f;
            float slow = Mathf.PerlinNoise(Time.time * speed * 0.15f, _seed + 7.3f) - 0.5f;
            _light.intensity = _baseIntensity * (1f + (n * 1.4f + slow * 0.6f) * amount);
        }
    }
}
