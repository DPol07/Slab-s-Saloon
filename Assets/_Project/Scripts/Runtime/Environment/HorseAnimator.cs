using UnityEngine;

namespace SlabsSaloon.Environment
{
    /// <summary>
    /// Procedural animation for the simple primitive horses outside the saloon.
    /// Tethered horses idle (graze, swish tail, shift weight); free horses wander around a home point.
    /// </summary>
    public class HorseAnimator : MonoBehaviour
    {
        public enum Mode { Tethered, Wander }

        public Mode mode = Mode.Tethered;

        [Header("Rig")]
        public Transform neck;
        public Transform tail;
        public Transform[] legs = new Transform[4]; // FL, FR, BL, BR

        [Header("Wander")]
        public Vector3 home;
        public float wanderRadius = 12f;
        public float walkSpeed = 1.1f;
        public float turnSpeed = 60f;

        Quaternion _neckBase;
        Quaternion _tailBase;
        float _seed;
        float _grazeAmount;
        float _grazeTarget;
        float _nextGrazeChange;
        Vector3 _target;
        float _pauseUntil;
        float _gaitPhase;
        float _gaitBlend;

        void Awake()
        {
            _seed = Random.value * 100f;
            if (neck != null) _neckBase = neck.localRotation;
            if (tail != null) _tailBase = tail.localRotation;
            if (home == Vector3.zero) home = transform.position;
            _target = transform.position;
            _pauseUntil = Time.time + Random.Range(1f, 5f);
        }

        void Update()
        {
            float t = Time.time;
            float dt = Time.deltaTime;

            bool walking = false;
            if (mode == Mode.Wander) walking = UpdateWander(dt);

            // Gait
            _gaitBlend = Mathf.MoveTowards(_gaitBlend, walking ? 1f : 0f, dt * 2f);
            _gaitPhase += dt * walkSpeed * 3.2f;
            for (int i = 0; i < legs.Length; i++)
            {
                if (legs[i] == null) continue;
                bool diagonalA = i == 0 || i == 3;
                float swing = Mathf.Sin(_gaitPhase + (diagonalA ? 0f : Mathf.PI)) * 24f * _gaitBlend;
                legs[i].localRotation = Quaternion.Euler(swing, 0f, 0f);
            }

            // Head: tethered and pausing horses graze now and then.
            if (t > _nextGrazeChange)
            {
                _grazeTarget = (!walking && Random.value < 0.55f) ? 1f : 0f;
                _nextGrazeChange = t + Random.Range(3f, 9f);
            }
            if (walking) _grazeTarget = 0f;
            _grazeAmount = Mathf.MoveTowards(_grazeAmount, _grazeTarget, dt * 0.5f);
            float eased = Mathf.SmoothStep(0f, 1f, _grazeAmount);

            if (neck != null)
            {
                float bob = Mathf.Sin(t * 1.3f + _seed) * 2.5f + (walking ? Mathf.Sin(_gaitPhase * 2f) * 3f : 0f);
                float chew = eased * Mathf.Sin(t * 6f + _seed) * 1.5f;
                float look = (Mathf.PerlinNoise(t * 0.2f, _seed) - 0.5f) * 30f * (1f - eased);
                neck.localRotation = _neckBase * Quaternion.Euler(eased * 75f + bob + chew, look, 0f);
            }

            if (tail != null)
            {
                float swish = Mathf.Sin(t * 2.1f + _seed) * 12f + (Mathf.PerlinNoise(t * 0.7f, _seed + 3f) - 0.5f) * 30f;
                tail.localRotation = _tailBase * Quaternion.Euler(0f, 0f, swish);
            }
        }

        bool UpdateWander(float dt)
        {
            Vector3 pos = transform.position;
            Vector3 to = _target - pos;
            to.y = 0f;

            if (Time.time < _pauseUntil) return false;

            if (to.magnitude < 0.4f)
            {
                Vector2 r = Random.insideUnitCircle * wanderRadius;
                _target = new Vector3(home.x + r.x, pos.y, home.z + r.y);
                _pauseUntil = Time.time + Random.Range(4f, 12f);
                return false;
            }

            Quaternion want = Quaternion.LookRotation(to.normalized, Vector3.up);
            transform.rotation = Quaternion.RotateTowards(transform.rotation, want, turnSpeed * dt);
            float facing = Vector3.Dot(transform.forward, to.normalized);
            if (facing > 0.5f) transform.position = pos + transform.forward * walkSpeed * dt * facing;
            return true;
        }
    }
}
