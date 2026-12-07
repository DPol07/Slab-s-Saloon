using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace SlabsSaloon.EditorTools
{
    /// <summary>
    /// Generates the procedural textures, materials and meshes used by the saloon.
    /// Textures and materials are only created when missing, so hand-tuned materials survive a rebuild
    /// (unless <see cref="ForceRegenerate"/> is set). Meshes are always regenerated.
    /// </summary>
    public static class SaloonAssets
    {
        public const string Root = "Assets/_Project";
        public const string TexDir = Root + "/Art/Textures/Generated";
        public const string MatDir = Root + "/Art/Materials";
        public const string MeshDir = Root + "/Art/Meshes/Generated";
        public const string SettingsDir = Root + "/Settings";

        public static bool ForceRegenerate;

        static readonly Dictionary<string, Material> Cache = new Dictionary<string, Material>();
        static readonly Dictionary<string, Mesh> MeshCache = new Dictionary<string, Mesh>();

        public static void Reset()
        {
            Cache.Clear();
            MeshCache.Clear();
        }

        public static void EnsureFolders()
        {
            foreach (var dir in new[] { TexDir, MatDir, MeshDir, SettingsDir, Root + "/Scenes" })
            {
                EnsureFolder(dir);
            }
        }

        public static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            string parent = Path.GetDirectoryName(path)?.Replace('\\', '/');
            string leaf = Path.GetFileName(path);
            if (!string.IsNullOrEmpty(parent) && !AssetDatabase.IsValidFolder(parent)) EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, leaf);
        }

        // ------------------------------------------------------------------ Meshes

        public static Mesh SaveMesh(Mesh mesh)
        {
            if (MeshCache.TryGetValue(mesh.name, out var cached)) return cached;
            string path = $"{MeshDir}/{mesh.name}.asset";
            var existing = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (existing != null)
            {
                EditorUtility.CopySerialized(mesh, existing);
                mesh = existing;
            }
            else
            {
                AssetDatabase.CreateAsset(mesh, path);
            }
            MeshCache[mesh.name] = mesh;
            return mesh;
        }

        public static Mesh Lathe(string name, Vector2[] profile, int segments = 24)
        {
            if (MeshCache.TryGetValue(name, out var m)) return m;
            return SaveMesh(ProcMesh.Lathe(name, profile, segments));
        }

        public static Mesh Torus(string name, float major, float minor, int segU = 48, int segV = 12)
        {
            if (MeshCache.TryGetValue(name, out var m)) return m;
            return SaveMesh(ProcMesh.Torus(name, major, minor, segU, segV));
        }

        // ------------------------------------------------------------------ Materials

        static Shader LitShader => Shader.Find("Universal Render Pipeline/Lit");

        public static Material Get(string name) => Cache.TryGetValue(name, out var m) ? m : null;

        /// <summary>Create (or load) an opaque URP Lit material.</summary>
        public static Material Lit(string name, Color color, float smoothness = 0.3f, float metallic = 0f,
            Texture2D tex = null, Vector2? tiling = null, Color? emission = null)
        {
            if (Cache.TryGetValue(name, out var cached)) return cached;
            string path = $"{MatDir}/{name}.mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat != null && !ForceRegenerate)
            {
                Cache[name] = mat;
                return mat;
            }

            bool isNew = mat == null;
            if (isNew) mat = new Material(LitShader);
            mat.shader = LitShader;
            mat.name = name;
            mat.SetColor("_BaseColor", color);
            mat.SetFloat("_Smoothness", smoothness);
            mat.SetFloat("_Metallic", metallic);
            if (tex != null)
            {
                mat.SetTexture("_BaseMap", tex);
                mat.SetTextureScale("_BaseMap", tiling ?? Vector2.one);
            }
            if (emission.HasValue)
            {
                mat.EnableKeyword("_EMISSION");
                mat.SetColor("_EmissionColor", emission.Value);
                mat.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
            }
            if (isNew) AssetDatabase.CreateAsset(mat, path);
            else EditorUtility.SetDirty(mat);
            Cache[name] = mat;
            return mat;
        }

        /// <summary>Create (or load) a transparent URP Lit material, e.g. glass and bottles.</summary>
        public static Material Transparent(string name, Color color, float smoothness = 0.95f, Color? emission = null)
        {
            if (Cache.TryGetValue(name, out var cached)) return cached;
            string path = $"{MatDir}/{name}.mat";
            var existing = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (existing != null && !ForceRegenerate)
            {
                Cache[name] = existing;
                return existing;
            }

            bool isNew = existing == null;
            var mat = existing != null ? existing : new Material(LitShader);
            mat.shader = LitShader;
            mat.name = name;
            mat.SetColor("_BaseColor", color);
            mat.SetFloat("_Smoothness", smoothness);
            mat.SetFloat("_Metallic", 0f);
            mat.SetFloat("_Surface", 1f);
            mat.SetFloat("_Blend", 0f);
            mat.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
            mat.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
            mat.SetFloat("_SrcBlendAlpha", (float)BlendMode.One);
            mat.SetFloat("_DstBlendAlpha", (float)BlendMode.OneMinusSrcAlpha);
            mat.SetFloat("_ZWrite", 0f);
            mat.SetOverrideTag("RenderType", "Transparent");
            mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            mat.renderQueue = (int)RenderQueue.Transparent;
            mat.SetShaderPassEnabled("DepthOnly", false);
            mat.SetShaderPassEnabled("ShadowCaster", false);
            if (emission.HasValue)
            {
                mat.EnableKeyword("_EMISSION");
                mat.SetColor("_EmissionColor", emission.Value);
            }
            if (isNew) AssetDatabase.CreateAsset(mat, path);
            else EditorUtility.SetDirty(mat);
            Cache[name] = mat;
            return mat;
        }

        public static Material Particle(string name, Texture2D tex, Color color)
        {
            if (Cache.TryGetValue(name, out var cached)) return cached;
            string path = $"{MatDir}/{name}.mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat != null && !ForceRegenerate)
            {
                Cache[name] = mat;
                return mat;
            }
            bool isNew = mat == null;
            var shader = Shader.Find("Universal Render Pipeline/Particles/Unlit");
            if (isNew) mat = new Material(shader);
            mat.shader = shader;
            mat.SetTexture("_BaseMap", tex);
            mat.SetColor("_BaseColor", color);
            mat.SetFloat("_Surface", 1f);
            mat.SetFloat("_Blend", 2f); // additive
            mat.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
            mat.SetFloat("_DstBlend", (float)BlendMode.One);
            mat.SetFloat("_ZWrite", 0f);
            mat.SetOverrideTag("RenderType", "Transparent");
            mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            mat.EnableKeyword("_BLENDMODE_ADD");
            mat.renderQueue = (int)RenderQueue.Transparent;
            if (isNew) AssetDatabase.CreateAsset(mat, path);
            else EditorUtility.SetDirty(mat);
            Cache[name] = mat;
            return mat;
        }

        // ------------------------------------------------------------------ Textures

        public static Texture2D Texture(string name, int size, Func<float, float, Color> pixel, bool linearAlpha = false)
        {
            string path = $"{TexDir}/{name}.png";
            var existing = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            if (existing != null && !ForceRegenerate) return existing;

            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            var pixels = new Color[size * size];
            for (int y = 0; y < size; y++)
            {
                float v = (y + 0.5f) / size;
                for (int x = 0; x < size; x++)
                {
                    float u = (x + 0.5f) / size;
                    pixels[y * size + x] = pixel(u, v);
                }
            }
            tex.SetPixels(pixels);
            tex.Apply();
            File.WriteAllBytes(path, tex.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(tex);

            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
            if (AssetImporter.GetAtPath(path) is TextureImporter importer)
            {
                importer.wrapMode = TextureWrapMode.Repeat;
                importer.anisoLevel = 4;
                importer.mipmapEnabled = true;
                importer.alphaIsTransparency = linearAlpha;
                importer.textureCompression = TextureImporterCompression.CompressedHQ;
                importer.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        // --- noise helpers (tileable on the unit square for integer frequencies)

        static float Noise(float x, float y) => Mathf.PerlinNoise(x + 37.1f, y + 91.7f);

        /// <summary>Tileable fractal noise on [0,1]^2 with the given base frequency (integer for seamless tiling).</summary>
        public static float TileFbm(float u, float v, int freqU, int freqV, int octaves = 4, float seed = 0f)
        {
            float sum = 0f, amp = 0.5f, norm = 0f;
            int fu = freqU, fv = freqV;
            for (int o = 0; o < octaves; o++)
            {
                sum += amp * TileNoise(u, v, fu, fv, seed + o * 17.3f);
                norm += amp;
                amp *= 0.5f;
                fu *= 2; fv *= 2;
            }
            return sum / norm;
        }

        static float TileNoise(float u, float v, int fu, int fv, float seed)
        {
            // Blend four offset samples so the result wraps at u=1, v=1.
            float x = u * fu, y = v * fv;
            float a = Noise(x + seed, y);
            float b = Noise(x - fu + seed, y);
            float c = Noise(x + seed, y - fv);
            float d = Noise(x - fu + seed, y - fv);
            float ab = Mathf.Lerp(a, b, u);
            float cd = Mathf.Lerp(c, d, u);
            float r = Mathf.Lerp(ab, cd, v);
            // Lerping noises reduces contrast in the middle; re-expand a bit.
            return Mathf.Clamp01((r - 0.5f) * 1.35f + 0.5f);
        }

        static float Hash(int n)
        {
            n = (n << 13) ^ n;
            return 1f - ((n * (n * n * 15731 + 789221) + 1376312589) & 0x7fffffff) / 1073741824f * 0.5f;
        }

        static float Hash01(int n) => Mathf.Repeat(Hash(n * 7919 + 13), 1f);

        /// <summary>Shader-style smoothstep(edge0, edge1, x). Note: Mathf.SmoothStep is an interpolation, not this.</summary>
        static float Smooth(float e0, float e1, float x)
        {
            float t = Mathf.Clamp01((x - e0) / (e1 - e0));
            return t * t * (3f - 2f * t);
        }

        static Color Gray(float g) => new Color(g, g, g, 1f);

        // --- concrete textures

        public static Texture2D WoodGrain() => Texture("T_WoodGrain", 512, (u, v) =>
        {
            float n = TileFbm(u, v, 3, 1, 4);
            float rings = Mathf.Sin((u * 18f + n * 3.5f) * Mathf.PI * 2f) * 0.5f + 0.5f;
            float fine = TileFbm(u, v, 64, 4, 2, 5f);
            float g = 0.62f + rings * 0.22f + fine * 0.2f;
            return Gray(Mathf.Clamp01(g));
        });

        public static Texture2D FloorPlanks() => Texture("T_FloorPlanks", 1024, (u, v) =>
        {
            const int planks = 8;
            float pu = u * planks;
            int plank = Mathf.FloorToInt(pu);
            float local = pu - plank;
            float jointV = Hash01(plank * 3 + 1);
            float dv = Mathf.Abs(Mathf.Repeat(v - jointV + 0.5f, 1f) - 0.5f);

            float n = TileFbm(u, v, 8, 2, 4, plank * 3.1f);
            float grain = Mathf.Sin((local * 6f + n * 4f + plank * 1.7f) * Mathf.PI * 2f) * 0.5f + 0.5f;
            float fine = TileFbm(u, v, 128, 8, 2, 9f);
            float tint = 0.78f + Hash01(plank * 11 + 5) * 0.3f;
            float g = (0.55f + grain * 0.18f + fine * 0.22f) * tint;

            float gap = Smooth(0f, 0.035f, Mathf.Min(local, 1f - local));
            float joint = Smooth(0f, 0.004f, dv);
            g *= Mathf.Lerp(0.25f, 1f, gap * joint);

            // A few nail heads near plank ends.
            float nailV = Mathf.Abs(Mathf.Repeat(v - jointV - 0.012f + 0.5f, 1f) - 0.5f);
            float nail = Mathf.Min(Mathf.Abs(local - 0.25f), Mathf.Abs(local - 0.75f));
            if (nailV < 0.004f && nail < 0.03f) g *= 0.35f;
            return Gray(Mathf.Clamp01(g));
        });

        public static Texture2D Felt() => Texture("T_Felt", 512, (u, v) =>
        {
            float n = TileFbm(u, v, 32, 32, 3);
            float coarse = TileFbm(u, v, 4, 4, 3, 3f);
            return Gray(0.82f + n * 0.12f + coarse * 0.08f);
        });

        public static Texture2D Sand() => Texture("T_Sand", 512, (u, v) =>
        {
            float n = TileFbm(u, v, 4, 4, 5);
            float ripple = Mathf.Sin((v * 10f + n * 2.2f) * Mathf.PI * 2f) * 0.5f + 0.5f;
            float grit = TileFbm(u, v, 128, 128, 1, 4f);
            return Gray(0.72f + n * 0.18f + ripple * 0.06f + grit * 0.08f);
        });

        public static Texture2D Plaster() => Texture("T_Plaster", 512, (u, v) =>
        {
            float n = TileFbm(u, v, 6, 6, 5);
            return Gray(0.8f + n * 0.2f);
        });

        public static Texture2D Wallpaper() => Texture("T_Wallpaper", 512, (u, v) =>
        {
            var baseCol = new Color(0.36f, 0.13f, 0.1f);
            var gold = new Color(0.78f, 0.56f, 0.25f);
            const int cols = 4;
            float cu = u * cols;
            float lu = cu - Mathf.Floor(cu);
            Color c = baseCol;

            // Pin stripes
            float stripe = Mathf.Min(lu, 1f - lu);
            if (stripe < 0.03f) c = Color.Lerp(gold, baseCol, stripe / 0.03f * 0.6f);
            float stripe2 = Mathf.Abs(lu - 0.5f);
            if (stripe2 < 0.008f) c = Color.Lerp(c, gold * 0.8f, 0.6f);

            // Diamond motif between the stripes
            float lv = v * 8f - Mathf.Floor(v * 8f);
            float du = Mathf.Abs(lu - 0.25f) * 2f, du2 = Mathf.Abs(lu - 0.75f) * 2f;
            float dv = Mathf.Abs(lv - 0.5f);
            float alt = Mathf.Abs(Mathf.Repeat(v * 8f + 0.5f, 2f) - 1f) < 0.5f ? 1f : 0f;
            float diamond = Mathf.Min(du, du2) * 1.3f + dv;
            if (diamond < 0.18f) c = Color.Lerp(c, gold * (0.75f + alt * 0.15f), 0.55f * (1f - diamond / 0.18f) + 0.25f);

            // Ageing
            float age = TileFbm(u, v, 3, 3, 4);
            c *= 0.78f + age * 0.3f;
            c.a = 1f;
            return c;
        });

        public static Texture2D Rug() => Texture("T_Rug", 1024, (u, v) =>
        {
            float x = u * 2f - 1f, y = v * 2f - 1f;
            float r = Mathf.Sqrt(x * x + y * y);
            float ang = Mathf.Atan2(y, x);
            var red = new Color(0.42f, 0.11f, 0.08f);
            var navy = new Color(0.08f, 0.1f, 0.2f);
            var gold = new Color(0.8f, 0.6f, 0.3f);
            var cream = new Color(0.85f, 0.76f, 0.58f);
            Color c = red;

            if (r > 0.93f) c = navy;
            else if (r > 0.88f) c = gold;
            else if (r > 0.78f)
            {
                float wave = Mathf.Sin(ang * 24f) * 0.025f;
                c = Mathf.Abs(r - 0.83f + wave) < 0.018f ? cream : navy;
            }
            else if (r > 0.75f) c = gold;
            else
            {
                // Central medallion: rotated square/star
                float star = Mathf.Abs(x) + Mathf.Abs(y);
                float star2 = Mathf.Max(Mathf.Abs(x), Mathf.Abs(y));
                if (star < 0.42f) c = navy;
                if (star < 0.36f) c = gold;
                if (star < 0.3f) c = red * 1.1f;
                if (star2 < 0.14f) c = cream;
                if (star2 < 0.08f) c = navy;
                // petals
                float petal = Mathf.Abs(Mathf.Sin(ang * 4f)) * 0.12f + 0.5f;
                if (Mathf.Abs(r - petal) < 0.02f) c = gold;
            }
            float wear = TileFbm(u, v, 8, 8, 4);
            float weave = (Mathf.Sin(u * 600f) * Mathf.Sin(v * 600f)) * 0.03f;
            c *= 0.75f + wear * 0.35f + weave;
            c.a = 1f;
            return c;
        });

        public static Texture2D Poster() => Texture("T_WantedPoster", 256, (u, v) =>
        {
            var paper = new Color(0.86f, 0.76f, 0.56f);
            var ink = new Color(0.16f, 0.1f, 0.06f);
            float n = TileFbm(u, v, 4, 4, 4);
            Color c = paper * (0.82f + n * 0.25f);
            // Burnt edges
            float edge = Mathf.Min(Mathf.Min(u, 1f - u), Mathf.Min(v, 1f - v));
            c *= Mathf.Lerp(0.55f, 1f, Smooth(0f, 0.08f, edge + (n - 0.5f) * 0.04f));
            // Title bar ("WANTED")
            if (v > 0.8f && v < 0.92f && u > 0.12f && u < 0.88f)
            {
                float letter = Mathf.Repeat(u * 6.5f, 1f);
                if (letter > 0.18f && letter < 0.82f) c = Color.Lerp(c, ink, 0.9f);
            }
            // Portrait frame + silhouette
            if (v > 0.38f && v < 0.76f && u > 0.22f && u < 0.78f)
            {
                bool border = v < 0.4f || v > 0.74f || u < 0.24f || u > 0.76f;
                if (border) c = Color.Lerp(c, ink, 0.85f);
                else
                {
                    float hx = (u - 0.5f) / 0.13f, hy = (v - 0.6f) / 0.15f;
                    bool head = hx * hx + hy * hy < 1f;
                    float hat = Mathf.Abs(u - 0.5f);
                    bool brim = v > 0.67f && v < 0.69f && hat < 0.22f;
                    bool crown = v > 0.68f && v < 0.73f && hat < 0.11f;
                    bool shoulders = v < 0.47f && Mathf.Abs(u - 0.5f) < 0.24f - (v - 0.4f);
                    if (head || brim || crown || shoulders) c = Color.Lerp(c, ink, 0.75f);
                }
            }
            // Text lines ("$500 REWARD", small print)
            if (v > 0.24f && v < 0.32f && u > 0.2f && u < 0.8f && Mathf.Repeat(u * 12f, 1f) > 0.25f) c = Color.Lerp(c, ink, 0.85f);
            for (int i = 0; i < 3; i++)
            {
                float ly = 0.08f + i * 0.045f;
                if (v > ly && v < ly + 0.018f && u > 0.15f && u < 0.85f - i * 0.1f && Mathf.Repeat(u * 30f, 1f) > 0.3f) c = Color.Lerp(c, ink, 0.6f);
            }
            c.a = 1f;
            return c;
        });

        public static Texture2D Painting() => Texture("T_DesertPainting", 256, (u, v) =>
        {
            var skyTop = new Color(0.22f, 0.3f, 0.45f);
            var skyLow = new Color(0.95f, 0.55f, 0.25f);
            var mesa = new Color(0.45f, 0.18f, 0.1f);
            var ground = new Color(0.7f, 0.48f, 0.26f);
            Color c = Color.Lerp(skyLow, skyTop, Smooth(0.35f, 1f, v));
            float sun = Vector2.Distance(new Vector2(u, v), new Vector2(0.7f, 0.48f));
            if (sun < 0.07f) c = new Color(1f, 0.85f, 0.55f);
            else c += new Color(0.3f, 0.15f, 0.05f) * Mathf.Clamp01(0.25f - sun) * 2f;
            float h = 0.38f + Mathf.Max(0f, Mathf.PerlinNoise(u * 3f, 2.3f) - 0.45f) * 0.6f;
            if (u > 0.08f && u < 0.32f) h = Mathf.Max(h, 0.55f - Mathf.Abs(u - 0.2f) * 0.3f);
            if (v < h) c = Color.Lerp(mesa, mesa * 0.6f, (h - v) * 3f);
            if (v < 0.3f) c = Color.Lerp(ground * 0.7f, ground, v / 0.3f);
            // Brush noise
            c *= 0.88f + Mathf.PerlinNoise(u * 40f, v * 40f) * 0.2f;
            c.a = 1f;
            return c;
        });

        public static Texture2D SoftDot() => Texture("T_SoftDot", 64, (u, v) =>
        {
            float d = Vector2.Distance(new Vector2(u, v), new Vector2(0.5f, 0.5f)) * 2f;
            float a = Mathf.Clamp01(1f - d);
            a = a * a;
            return new Color(1f, 1f, 1f, a);
        }, true);
    }
}
