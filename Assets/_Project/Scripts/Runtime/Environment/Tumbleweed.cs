using UnityEngine;

namespace SlabsSaloon.Environment
{
    /// <summary>
    /// Rolls and bounces across a lane in the wind, then respawns at the start of the lane.
    /// The lane is an axis-aligned box: travel happens along +Z, lateral spread along X.
    /// </summary>
    public class Tumbleweed : MonoBehaviour
    {
        public float radius = 0.45f;
        public float groundY;
        public Vector2 laneX = new Vector2(15f, 40f);
        public Vector2 laneZ = new Vector2(-80f, 80f);
        public Vector2 speedRange = new Vector2(1.8f, 4.2f);

        float _speed;
        float _bouncePhase;
        float _bounceFreq;
        float _bounceHeight;
        float _wobbleSeed;
        float _x;

        void Start()
        {
            // Spread the initial positions so they don't all start together.
            Respawn(Random.Range(laneZ.x, laneZ.y));
        }

        void Respawn(float z)
        {
            _speed = Random.Range(speedRange.x, speedRange.y);
            _bounceFreq = Random.Range(0.6f, 1.2f);
            _bounceHeight = Random.Range(0.15f, 0.55f);
            _bouncePhase = Random.value * 10f;
            _wobbleSeed = Random.value * 100f;
            _x = Random.Range(laneX.x, laneX.y);
            transform.position = new Vector3(_x, groundY + radius, z);
        }

        void Update()
        {
            float dt = Time.deltaTime;
            Vector3 p = transform.position;

            // Gusts: speed varies slowly over time.
            float gust = 0.6f + Mathf.PerlinNoise(Time.time * 0.25f, _wobbleSeed) * 0.8f;
            float v = _speed * gust;
            p.z += v * dt;
            _x += (Mathf.PerlinNoise(_wobbleSeed, Time.time * 0.3f) - 0.5f) * dt * 1.2f;
            p.x = _x;

            _bouncePhase += dt * _bounceFreq * gust;
            float bounce = Mathf.Abs(Mathf.Sin(_bouncePhase * Mathf.PI)) * _bounceHeight;
            p.y = groundY + radius + bounce;

            transform.position = p;
            transform.Rotate(Vector3.right, v / Mathf.Max(0.05f, radius) * Mathf.Rad2Deg * dt, Space.World);

            if (p.z > laneZ.y) Respawn(laneZ.x);
        }
    }
}
