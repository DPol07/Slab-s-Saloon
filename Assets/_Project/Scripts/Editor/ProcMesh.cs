using System.Collections.Generic;
using UnityEngine;

namespace SlabsSaloon.EditorTools
{
    /// <summary>Small procedural mesh helpers (lathe/revolve and torus) used by the saloon builder.</summary>
    public static class ProcMesh
    {
        /// <summary>
        /// Revolves a profile (x = radius, y = height) around the Y axis, bottom to top.
        /// Repeat a point to create a hard edge. Start/end with radius 0 to close the shape.
        /// </summary>
        public static Mesh Lathe(string name, IList<Vector2> profile, int segments = 24)
        {
            int rings = profile.Count;
            int cols = segments + 1;
            var verts = new Vector3[rings * cols];
            var uvs = new Vector2[rings * cols];

            var acc = new float[rings];
            float total = 0f;
            for (int i = 1; i < rings; i++)
            {
                total += Vector2.Distance(profile[i], profile[i - 1]);
                acc[i] = total;
            }
            total = Mathf.Max(total, 0.0001f);

            for (int r = 0; r < rings; r++)
            {
                for (int s = 0; s < cols; s++)
                {
                    float a = s / (float)segments * Mathf.PI * 2f;
                    float rad = profile[r].x;
                    verts[r * cols + s] = new Vector3(Mathf.Cos(a) * rad, profile[r].y, Mathf.Sin(a) * rad);
                    uvs[r * cols + s] = new Vector2(s / (float)segments, acc[r] / total);
                }
            }

            var tris = new List<int>((rings - 1) * segments * 6);
            for (int r = 0; r < rings - 1; r++)
            {
                if (profile[r] == profile[r + 1]) continue; // hard-edge duplicate: no faces between
                for (int s = 0; s < segments; s++)
                {
                    int a = r * cols + s;
                    int b = a + 1;
                    int c = a + cols;
                    int d = c + 1;
                    tris.Add(a); tris.Add(c); tris.Add(b);
                    tris.Add(b); tris.Add(c); tris.Add(d);
                }
            }

            var mesh = new Mesh { name = name };
            mesh.vertices = verts;
            mesh.uv = uvs;
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateTangents();
            mesh.RecalculateBounds();
            return mesh;
        }

        public static Mesh Torus(string name, float majorRadius, float minorRadius, int segU = 48, int segV = 12)
        {
            int cols = segV + 1;
            var verts = new Vector3[(segU + 1) * cols];
            var normals = new Vector3[verts.Length];
            var uvs = new Vector2[verts.Length];
            for (int i = 0; i <= segU; i++)
            {
                float u = i / (float)segU * Mathf.PI * 2f;
                for (int j = 0; j <= segV; j++)
                {
                    float v = j / (float)segV * Mathf.PI * 2f;
                    var n = new Vector3(Mathf.Cos(v) * Mathf.Cos(u), Mathf.Sin(v), Mathf.Cos(v) * Mathf.Sin(u));
                    var centre = new Vector3(Mathf.Cos(u) * majorRadius, 0f, Mathf.Sin(u) * majorRadius);
                    verts[i * cols + j] = centre + n * minorRadius;
                    normals[i * cols + j] = n;
                    uvs[i * cols + j] = new Vector2(i / (float)segU * 4f, j / (float)segV);
                }
            }

            var tris = new List<int>(segU * segV * 6);
            for (int i = 0; i < segU; i++)
            {
                for (int j = 0; j < segV; j++)
                {
                    int a = i * cols + j;
                    int b = a + cols; // next u
                    int c = a + 1;    // next v
                    int d = b + 1;
                    tris.Add(a); tris.Add(c); tris.Add(b);
                    tris.Add(b); tris.Add(c); tris.Add(d);
                }
            }

            var mesh = new Mesh { name = name };
            mesh.vertices = verts;
            mesh.normals = normals;
            mesh.uv = uvs;
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateTangents();
            mesh.RecalculateBounds();
            return mesh;
        }
    }
}
