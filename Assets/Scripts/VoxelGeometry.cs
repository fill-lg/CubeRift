using System.Collections.Generic;
using UnityEngine;

namespace CubeRift
{
    /// <summary>Shared flat-shaded bevelled cube used by actors and modular architecture.</summary>
    public static class VoxelGeometry
    {
        private static Mesh beveledCube;

        public static Mesh Cube
        {
            get
            {
                if (beveledCube == null) beveledCube = CreateBeveledCube(0.055f);
                return beveledCube;
            }
        }

        public static void EnhanceActors(Transform root)
        {
            if (root == null) return;
            foreach (MeshFilter filter in root.GetComponentsInChildren<MeshFilter>(true))
                if (filter.sharedMesh != null && filter.sharedMesh.name == "Cube") filter.sharedMesh = Cube;
        }

        private static Mesh CreateBeveledCube(float bevel)
        {
            List<Vector3> vertices = new List<Vector3>();
            List<int> triangles = new List<int>();
            Vector3[] axes = { Vector3.right, Vector3.up, Vector3.forward };

            for (int axis = 0; axis < 3; axis++)
            for (int sign = -1; sign <= 1; sign += 2)
            {
                Vector3 normal = axes[axis] * sign;
                Vector3 u = axes[(axis + 1) % 3] * (0.5f - bevel);
                Vector3 v = axes[(axis + 2) % 3] * (0.5f - bevel);
                Vector3 center = normal * 0.5f;
                Quad(vertices, triangles, center - u - v, center + u - v, center + u + v, center - u + v, normal);
            }

            for (int a = 0; a < 3; a++)
            for (int b = a + 1; b < 3; b++)
            {
                int c = 3 - a - b;
                for (int sa = -1; sa <= 1; sa += 2)
                for (int sb = -1; sb <= 1; sb += 2)
                {
                    Vector3 p0 = axes[a] * (sa * 0.5f) + axes[b] * (sb * (0.5f - bevel)) + axes[c] * -(0.5f - bevel);
                    Vector3 p1 = axes[a] * (sa * (0.5f - bevel)) + axes[b] * (sb * 0.5f) + axes[c] * -(0.5f - bevel);
                    Vector3 p2 = p1 + axes[c] * (1f - bevel * 2f);
                    Vector3 p3 = p0 + axes[c] * (1f - bevel * 2f);
                    Quad(vertices, triangles, p0, p1, p2, p3, (axes[a] * sa + axes[b] * sb).normalized);
                }
            }

            for (int sx = -1; sx <= 1; sx += 2)
            for (int sy = -1; sy <= 1; sy += 2)
            for (int sz = -1; sz <= 1; sz += 2)
            {
                Vector3 a = new Vector3(sx * 0.5f, sy * (0.5f - bevel), sz * (0.5f - bevel));
                Vector3 b = new Vector3(sx * (0.5f - bevel), sy * 0.5f, sz * (0.5f - bevel));
                Vector3 c = new Vector3(sx * (0.5f - bevel), sy * (0.5f - bevel), sz * 0.5f);
                Triangle(vertices, triangles, a, b, c, new Vector3(sx, sy, sz).normalized);
            }

            Mesh mesh = new Mesh { name = "CubeRift_BeveledVoxel" };
            mesh.SetVertices(vertices);
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        private static void Quad(List<Vector3> vertices, List<int> triangles,
            Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 normal)
        {
            int start = vertices.Count;
            vertices.Add(a); vertices.Add(b); vertices.Add(c); vertices.Add(d);
            bool reverse = Vector3.Dot(Vector3.Cross(b - a, c - a), normal) < 0f;
            if (!reverse)
            {
                triangles.Add(start); triangles.Add(start + 1); triangles.Add(start + 2);
                triangles.Add(start); triangles.Add(start + 2); triangles.Add(start + 3);
            }
            else
            {
                triangles.Add(start); triangles.Add(start + 2); triangles.Add(start + 1);
                triangles.Add(start); triangles.Add(start + 3); triangles.Add(start + 2);
            }
        }

        private static void Triangle(List<Vector3> vertices, List<int> triangles,
            Vector3 a, Vector3 b, Vector3 c, Vector3 normal)
        {
            int start = vertices.Count;
            vertices.Add(a); vertices.Add(b); vertices.Add(c);
            if (Vector3.Dot(Vector3.Cross(b - a, c - a), normal) >= 0f)
            {
                triangles.Add(start); triangles.Add(start + 1); triangles.Add(start + 2);
            }
            else
            {
                triangles.Add(start); triangles.Add(start + 2); triangles.Add(start + 1);
            }
        }
    }
}
