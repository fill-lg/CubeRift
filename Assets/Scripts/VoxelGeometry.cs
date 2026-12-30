using System.Collections.Generic;
using UnityEngine;

namespace CubeRift
{
    /// <summary>Shared flat-shaded bevelled cube used by actors and modular architecture.</summary>
    public static class VoxelGeometry
    {
        // Geometry QA needs the source meshes and their individual transforms.
        internal static readonly bool InspectSurfaces = RunSaveSystem.IsQaIsolated &&
            System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-qaSurfaces") >= 0;

        private static Mesh beveledCube;
        private static Mesh groundQuad;
        private static Mesh crystal;
        private static Material contact;
        private static Dictionary<Vector3Int, Mesh> scaledCubes = new Dictionary<Vector3Int, Mesh>();

        private static Dictionary<Vector3Int, Mesh> previousRoom = new Dictionary<Vector3Int, Mesh>();

        // Only procedural scenery and breakable props use UV-scaled meshes. Transfer
        // repeated sizes to the next room, then release unique old scenery on the GPU too.
        internal static void BeginRoom()
        {
            (previousRoom, scaledCubes) = (scaledCubes, previousRoom);
        }

        internal static void FinishRoomBuild() => ReleaseMeshes(previousRoom);

        internal static void ReleaseRooms()
        {
            ReleaseMeshes(previousRoom);
            ReleaseMeshes(scaledCubes);
            if (groundQuad != null) UnityEngine.Object.Destroy(groundQuad);
            if (crystal != null) UnityEngine.Object.Destroy(crystal);
            // On a scene reload Awake can run before end-of-frame Destroy has completed.
            // Do not hand a doomed mesh to the next room or a freshly built effect.
            if (contact != null) Object.Destroy(contact);
            contact = null;
            groundQuad = null;
            crystal = null;
        }

        // The floor is flat in all rooms. Share one small quad, with no physics or extra shadow map.
        internal static void DrawContact(Transform actor)
        {
            if (contact == null)
            {
                var shader = Resources.Load<Shader>("ActorContact");
                if (shader == null || !shader.isSupported) return;
                contact = new Material(shader);
            }
            var p = actor.position;
            if (p.y > .45f) return;
            p.y = .045f;
            float size = actor.lossyScale.x;
            var draw = new RenderParams(contact)
            {
                shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off, receiveShadows = false
            };
            Graphics.RenderMesh(draw, GroundQuad, 0,
                Matrix4x4.TRS(p, actor.rotation, new Vector3(.69f*size, 1, .49f*size)));
        }

        // The edges lie one unit from the origin. A local scale of R produces
        // a decal with the very same radius as the combat query.
        internal static Mesh GroundQuad
        {
            get
            {
                if (groundQuad != null) return groundQuad;
                groundQuad = new Mesh
                {
                    name = "GroundQuad",
                    vertices = new [] { new Vector3(-1,0,-1), new Vector3(-1,0,1),
                        new Vector3(1,0,1), new Vector3(1,0,-1) },
                    triangles = new [] { 0,1,2, 0,2,3 }
                };
                groundQuad.UploadMeshData(true);
                return groundQuad;
            }
        }

        private static void ReleaseMeshes(Dictionary<Vector3Int, Mesh> meshes)
        {
            foreach (var mesh in meshes.Values)
                if (mesh != null) UnityEngine.Object.Destroy(mesh);
            meshes.Clear();
        }

        public static Mesh Cube
        {
            get
            {
                if (beveledCube == null) beveledCube = CreateBeveledCube(0.055f);
                return beveledCube;
            }
        }

        internal static Mesh Crystal
        {
            get
            {
                if (crystal != null) return crystal;
                var points = new List<Vector3>();
                var uv = new List<Vector2>();
                var indices = new List<int>();
                // Flat faces, four chamfered corners and a single pointed crown.
                var rim = new[] { new Vector3(.3f,0,.5f), new Vector3(.5f,0,.3f) };
                Vector3 Edge(int i) => Quaternion.Euler(0,90*(i/2),0) * rim[i%2];
                for (int i=0;i<8;i++)
                {
                    Vector3 a=Edge(i), b=Edge(i+1), n=a+b;
                    Vector3 lo=Vector3.down*.31f, hi=Vector3.up*.21f;
                    Quad(points,uv,indices,a+lo,b+lo,b+hi,a+hi,n);
                    Triangle(points,uv,indices,a+hi,b+hi,Vector3.up*.5f,n+Vector3.up);
                    Triangle(points,uv,indices,a+lo,b+lo,Vector3.down*.5f,n-Vector3.up);
                }
                crystal = new Mesh { name="CubeRift_FacetedCrystal" };
                crystal.SetVertices(points);
                crystal.SetUVs(0,uv);
                crystal.SetTriangles(indices,0);
                crystal.RecalculateNormals();
                crystal.RecalculateTangents();
                return crystal;
            }
        }

        public static Mesh ScaledCube(Vector3 scale)
        {
            Vector3Int key = new Vector3Int(
                Mathf.RoundToInt(Mathf.Abs(scale.x) * 50f),
                Mathf.RoundToInt(Mathf.Abs(scale.y) * 50f),
                Mathf.RoundToInt(Mathf.Abs(scale.z) * 50f));
            if (scaledCubes.TryGetValue(key, out Mesh cached) && cached != null) return cached;

            if (previousRoom.TryGetValue(key, out cached) && cached != null)
            {
                previousRoom.Remove(key);
                scaledCubes[key] = cached;
                return cached;
            }

            Mesh source = Cube;
            Vector3[] vertices = source.vertices;
            Vector3[] normals = source.normals;
            Vector2[] sourceUvs = source.uv;
            Vector2[] uvs = new Vector2[sourceUvs.Length];
            Vector3 repeats = new Vector3(key.x, key.y, key.z) / 50f;
            for (int i = 0; i < uvs.Length; i++)
            {
                Vector3 normal = normals[i];
                float x = Mathf.Abs(normal.x);
                float y = Mathf.Abs(normal.y);
                float z = Mathf.Abs(normal.z);
                Vector2 repeat = x >= y && x >= z ? new Vector2(repeats.z, repeats.y) :
                    y >= z ? new Vector2(repeats.x, repeats.z) : new Vector2(repeats.x, repeats.y);
                uvs[i] = Vector2.Scale(sourceUvs[i], repeat);
            }

            Mesh mesh = UnityEngine.Object.Instantiate(source);
            mesh.name = $"CubeRift_VoxelUV_{key.x}_{key.y}_{key.z}";
            mesh.uv = uvs;
            mesh.RecalculateTangents();
            scaledCubes[key] = mesh;
            return mesh;
        }

        // The original chest and helmet parts are authored in metres but are
        // parented to scaled body cubes. Neutralise just the cube size, keeping
        // the animated bone, global actor scale and all collision shapes intact.
        internal static Transform FitAttachments(Transform cube)
        {
            if (cube == null || cube.childCount == 0) return null;
            var pivot = cube.Find("Attachments");
            if (pivot != null) return pivot;
            Vector3 scale = cube.localScale;
            if (Mathf.Min(scale.x,scale.y,scale.z) <= 0f) return null;
            int count = cube.childCount;
            pivot = new GameObject("Attachments").transform;
            pivot.SetParent(cube,false);
            pivot.localScale = new Vector3(1f/scale.x,1f/scale.y,1f/scale.z);
            for (int i=count-1; i>=0; --i) cube.GetChild(i).SetParent(pivot,false);
            return pivot;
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
            List<Vector2> uvs = new List<Vector2>();
            List<int> triangles = new List<int>();
            Vector3[] axes = { Vector3.right, Vector3.up, Vector3.forward };

            for (int axis = 0; axis < 3; axis++)
            for (int sign = -1; sign <= 1; sign += 2)
            {
                Vector3 normal = axes[axis] * sign;
                Vector3 u = axes[(axis + 1) % 3] * (0.5f - bevel);
                Vector3 v = axes[(axis + 2) % 3] * (0.5f - bevel);
                Vector3 center = normal * 0.5f;
                Quad(vertices, uvs, triangles, center - u - v, center + u - v, center + u + v, center - u + v, normal);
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
                    Quad(vertices, uvs, triangles, p0, p1, p2, p3, (axes[a] * sa + axes[b] * sb).normalized);
                }
            }

            for (int sx = -1; sx <= 1; sx += 2)
            for (int sy = -1; sy <= 1; sy += 2)
            for (int sz = -1; sz <= 1; sz += 2)
            {
                Vector3 a = new Vector3(sx * 0.5f, sy * (0.5f - bevel), sz * (0.5f - bevel));
                Vector3 b = new Vector3(sx * (0.5f - bevel), sy * 0.5f, sz * (0.5f - bevel));
                Vector3 c = new Vector3(sx * (0.5f - bevel), sy * (0.5f - bevel), sz * 0.5f);
                Triangle(vertices, uvs, triangles, a, b, c, new Vector3(sx, sy, sz).normalized);
            }

            Mesh mesh = new Mesh { name = "CubeRift_BeveledVoxel" };
            mesh.SetVertices(vertices);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateTangents();
            mesh.RecalculateBounds();
            return mesh;
        }

        private static void AddVertex(List<Vector3> vertices, List<Vector2> uvs, Vector3 point, Vector3 normal)
        {
            const float faceSize = 0.89f;
            vertices.Add(point);
            float x = Mathf.Abs(normal.x);
            float y = Mathf.Abs(normal.y);
            float z = Mathf.Abs(normal.z);
            Vector2 projected = x >= y && x >= z ? new Vector2(point.z, point.y) :
                y >= z ? new Vector2(point.x, point.z) : new Vector2(point.x, point.y);
            uvs.Add(projected / faceSize + Vector2.one * 0.5f);
        }

        private static void Quad(List<Vector3> vertices, List<Vector2> uvs, List<int> triangles,
            Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 normal)
        {
            int start = vertices.Count;
            AddVertex(vertices, uvs, a, normal);
            AddVertex(vertices, uvs, b, normal);
            AddVertex(vertices, uvs, c, normal);
            AddVertex(vertices, uvs, d, normal);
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

        private static void Triangle(List<Vector3> vertices, List<Vector2> uvs, List<int> triangles,
            Vector3 a, Vector3 b, Vector3 c, Vector3 normal)
        {
            int start = vertices.Count;
            AddVertex(vertices, uvs, a, normal);
            AddVertex(vertices, uvs, b, normal);
            AddVertex(vertices, uvs, c, normal);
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
