using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace SlabsSaloon.EditorTools
{
    /// <summary>Tiny scene-construction helpers: primitives with sensible defaults.</summary>
    public static class BuildKit
    {
        public static GameObject Group(string name, Transform parent, Vector3 localPos = default, Vector3 euler = default)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localEulerAngles = euler;
            return go;
        }

        static GameObject Prim(PrimitiveType type, string name, Transform parent, Vector3 pos, Vector3 scale,
            Material mat, Vector3 euler, bool collider)
        {
            var go = GameObject.CreatePrimitive(type);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localEulerAngles = euler;
            go.transform.localScale = scale;
            if (mat != null) go.GetComponent<MeshRenderer>().sharedMaterial = mat;
            if (!collider) Object.DestroyImmediate(go.GetComponent<Collider>());
            return go;
        }

        /// <summary>Box by centre and full size.</summary>
        public static GameObject Box(string name, Transform parent, Vector3 pos, Vector3 size, Material mat,
            Vector3 euler = default, bool collider = true)
            => Prim(PrimitiveType.Cube, name, parent, pos, size, mat, euler, collider);

        /// <summary>Cylinder by centre, diameter and height.</summary>
        public static GameObject Cyl(string name, Transform parent, Vector3 pos, float diameter, float height, Material mat,
            Vector3 euler = default, bool collider = false)
        {
            var go = Prim(PrimitiveType.Cylinder, name, parent, pos, new Vector3(diameter, height * 0.5f, diameter), mat, euler, false);
            if (collider)
            {
                var mc = go.AddComponent<MeshCollider>();
                mc.convex = true;
            }
            return go;
        }

        /// <summary>Quad (0-1 UVs) for textured flats such as posters and paintings. Front faces local -Z.</summary>
        public static GameObject Quad(string name, Transform parent, Vector3 pos, Vector2 size, Material mat, Vector3 euler = default)
            => Prim(PrimitiveType.Quad, name, parent, pos, new Vector3(size.x, size.y, 1f), mat, euler, false);

        public static GameObject Sphere(string name, Transform parent, Vector3 pos, Vector3 size, Material mat,
            Vector3 euler = default, bool collider = false)
            => Prim(PrimitiveType.Sphere, name, parent, pos, size, mat, euler, collider);

        public static GameObject Capsule(string name, Transform parent, Vector3 pos, Vector3 scale, Material mat,
            Vector3 euler = default, bool collider = false)
            => Prim(PrimitiveType.Capsule, name, parent, pos, scale, mat, euler, collider);

        public static GameObject MeshObj(string name, Transform parent, Mesh mesh, Material mat, Vector3 pos,
            Vector3 euler = default, Vector3? scale = null, bool collider = false)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localEulerAngles = euler;
            go.transform.localScale = scale ?? Vector3.one;
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            go.AddComponent<MeshRenderer>().sharedMaterial = mat;
            if (collider)
            {
                var mc = go.AddComponent<MeshCollider>();
                mc.sharedMesh = mesh;
                mc.convex = true;
            }
            return go;
        }

        /// <summary>
        /// Box whose UVs are measured in metres (so textures keep a constant scale across differently sized pieces).
        /// <paramref name="uvOffset"/> shifts the UVs so adjacent pieces line up.
        /// </summary>
        public static GameObject WBox(string name, Transform parent, Vector3 pos, Vector3 size, Material mat,
            Vector3 euler = default, bool collider = true, Vector3? uvOffset = null)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localEulerAngles = euler;
            go.AddComponent<MeshFilter>().sharedMesh = BoxMesh(size, uvOffset ?? pos);
            go.AddComponent<MeshRenderer>().sharedMaterial = mat;
            if (collider) go.AddComponent<BoxCollider>().size = size;
            return go;
        }

        static Mesh BoxMesh(Vector3 size, Vector3 uvOffset)
        {
            var h = size * 0.5f;
            var verts = new Vector3[24];
            var normals = new Vector3[24];
            var uvs = new Vector2[24];
            var tris = new int[36];
            var faces = new[]
            {
                (n: Vector3.right, b: Vector3.up), (n: Vector3.left, b: Vector3.up),
                (n: Vector3.forward, b: Vector3.up), (n: Vector3.back, b: Vector3.up),
                (n: Vector3.up, b: Vector3.forward), (n: Vector3.down, b: Vector3.forward),
            };
            for (int f = 0; f < 6; f++)
            {
                var n = faces[f].n;
                var b = faces[f].b;
                var a = Vector3.Cross(n, b);
                var c = Vector3.Scale(n, h);
                var ea = Vector3.Scale(a, h);
                var eb = Vector3.Scale(b, h);
                var corners = new[] { c - ea - eb, c + ea - eb, c + ea + eb, c - ea + eb };
                for (int i = 0; i < 4; i++)
                {
                    int vi = f * 4 + i;
                    verts[vi] = corners[i];
                    normals[vi] = n;
                    var w = corners[i] + uvOffset;
                    uvs[vi] = new Vector2(Vector3.Dot(w, a), Vector3.Dot(w, b));
                }
                int t = f * 6, v0 = f * 4;
                tris[t] = v0; tris[t + 1] = v0 + 3; tris[t + 2] = v0 + 2;
                tris[t + 3] = v0; tris[t + 4] = v0 + 2; tris[t + 5] = v0 + 1;
            }
            var mesh = new Mesh { name = $"Box_{size.x:0.##}x{size.y:0.##}x{size.z:0.##}" };
            mesh.vertices = verts;
            mesh.normals = normals;
            mesh.uv = uvs;
            mesh.triangles = tris;
            mesh.RecalculateTangents();
            mesh.RecalculateBounds();
            return mesh;
        }

        public static Light PointLight(string name, Transform parent, Vector3 pos, Color color, float intensity, float range,
            bool shadows = false)
        {
            var go = Group(name, parent, pos);
            var l = go.AddComponent<Light>();
            l.type = LightType.Point;
            l.color = color;
            l.intensity = intensity;
            l.range = range;
            l.shadows = shadows ? LightShadows.Soft : LightShadows.None;
            return l;
        }

        public static void NoShadows(GameObject go)
        {
            foreach (var r in go.GetComponentsInChildren<Renderer>())
                r.shadowCastingMode = ShadowCastingMode.Off;
        }

        public static void MarkStatic(GameObject root)
        {
            const StaticEditorFlags flags = StaticEditorFlags.BatchingStatic | StaticEditorFlags.ContributeGI |
                                            StaticEditorFlags.ReflectionProbeStatic | StaticEditorFlags.OccluderStatic |
                                            StaticEditorFlags.OccludeeStatic;
            foreach (var t in root.GetComponentsInChildren<Transform>(true))
            {
                // Animated objects and lights stay dynamic.
                if (t.GetComponentInParent<SlabsSaloon.Environment.GentleSway>() != null) continue;
                if (t.GetComponentInParent<SlabsSaloon.Environment.HorseAnimator>() != null) continue;
                if (t.GetComponentInParent<SlabsSaloon.Environment.Tumbleweed>() != null) continue;
                if (t.GetComponent<Light>() != null || t.GetComponent<ParticleSystem>() != null) continue;
                GameObjectUtility.SetStaticEditorFlags(t.gameObject, flags);
            }
        }
    }
}
