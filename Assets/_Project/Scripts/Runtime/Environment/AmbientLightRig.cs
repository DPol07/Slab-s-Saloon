using UnityEngine;
using UnityEngine.Rendering;

namespace SlabsSaloon.Environment
{
    /// <summary>
    /// Sets the scene's ambient spherical-harmonics probe from three colours (sky / horizon / ground).
    /// Unity only regenerates the ambient probe when lighting is baked; this keeps ambient light correct
    /// in edit mode, play mode and builds without requiring a bake.
    /// </summary>
    [ExecuteAlways]
    public class AmbientLightRig : MonoBehaviour
    {
        public Color sky = new Color(0.56f, 0.48f, 0.4f);
        public Color equator = new Color(0.42f, 0.32f, 0.24f);
        public Color ground = new Color(0.17f, 0.13f, 0.1f);
        [Range(0f, 3f)] public float intensity = 1f;

        void OnEnable() => Apply();
        void OnValidate() => Apply();

        public void Apply()
        {
            var sh = new SphericalHarmonicsL2();
            // Sample a smooth sky->equator->ground gradient over the sphere and project onto SH.
            const int samples = 64;
            float weight = 4f * Mathf.PI / samples;
            for (int i = 0; i < samples; i++)
            {
                // Fibonacci sphere
                float y = 1f - (i + 0.5f) / samples * 2f;
                float r = Mathf.Sqrt(1f - y * y);
                float phi = i * 2.39996323f;
                var dir = new Vector3(Mathf.Cos(phi) * r, y, Mathf.Sin(phi) * r);
                Color c = y >= 0f ? Color.Lerp(equator, sky, y) : Color.Lerp(equator, ground, -y);
                c *= intensity;
                AddSample(ref sh, dir, c, weight);
            }
            RenderSettings.ambientMode = AmbientMode.Custom;
            RenderSettings.ambientProbe = sh;
        }

        static void AddSample(ref SphericalHarmonicsL2 sh, Vector3 d, Color c, float w)
        {
            // Real SH basis (Unity ordering) with cosine-lobe convolution folded in.
            const float k0 = 0.282095f, k1 = 0.488603f, k2 = 1.092548f, k3 = 0.315392f, k4 = 0.546274f;
            const float a0 = 1f, a1 = 2f / 3f, a2 = 0.25f; // convolution
            float[] basis =
            {
                k0 * a0,
                k1 * d.y * a1, k1 * d.z * a1, k1 * d.x * a1,
                k2 * d.x * d.y * a2, k2 * d.y * d.z * a2, k3 * (3f * d.z * d.z - 1f) * a2,
                k2 * d.x * d.z * a2, k4 * (d.x * d.x - d.y * d.y) * a2
            };
            for (int i = 0; i < 9; i++)
            {
                float b = basis[i] * w;
                sh[0, i] += c.r * b;
                sh[1, i] += c.g * b;
                sh[2, i] += c.b * b;
            }
        }
    }
}
