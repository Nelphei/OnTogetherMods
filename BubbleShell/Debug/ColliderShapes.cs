using System.Collections.Generic;
using UnityEngine;

namespace BubbleShell
{
    // Draws colliders as lines: boxes, balls and pills as they are, meshes by their edges (only the ones
    // where the surface bends, so a flat wall is a rectangle and not a pile of triangles).
    internal static class ColliderShapes
    {
        // Meshes with more triangles than this are drawn as a box around them.
        private const int MaxTriangles = 4000;

        // Each mesh's edges, as pairs of points in its own space. Null for one drawn as a box.
        private static readonly Dictionary<Mesh, Vector3[]> Edges = new Dictionary<Mesh, Vector3[]>();

        public static void Forget() => Edges.Clear();

        public static void Add(LineMesh lines, Collider collider, Color32 color)
        {
            Transform t = collider.transform;
            switch (collider)
            {
                case BoxCollider box:
                    lines.Box(t.localToWorldMatrix, box.center, box.size, color);
                    break;
                case SphereCollider ball:
                {
                    Vector3 scale = Abs(t.lossyScale);
                    Vector3 centre = t.TransformPoint(ball.center);
                    float r = ball.radius * Mathf.Max(scale.x, scale.y, scale.z);
                    lines.Circle(centre, Vector3.right * r, Vector3.up * r, color);
                    lines.Circle(centre, Vector3.forward * r, Vector3.up * r, color);
                    lines.Circle(centre, Vector3.right * r, Vector3.forward * r, color);
                    break;
                }
                case CapsuleCollider pill:
                {
                    Vector3 scale = Abs(t.lossyScale);
                    Vector3 along;
                    float length;
                    float width;
                    if (pill.direction == 0)
                    {
                        along = Vector3.right;
                        length = scale.x;
                        width = Mathf.Max(scale.y, scale.z);
                    }
                    else if (pill.direction == 1)
                    {
                        along = Vector3.up;
                        length = scale.y;
                        width = Mathf.Max(scale.x, scale.z);
                    }
                    else
                    {
                        along = Vector3.forward;
                        length = scale.z;
                        width = Mathf.Max(scale.x, scale.y);
                    }
                    Pill(lines, t.TransformPoint(pill.center), t.TransformDirection(along), pill.height * length, pill.radius * width, color);
                    break;
                }
                case CharacterController body:
                {
                    // A player's: always upright.
                    Vector3 scale = Abs(t.lossyScale);
                    Pill(lines, t.TransformPoint(body.center), Vector3.up, body.height * scale.y,
                        body.radius * Mathf.Max(scale.x, scale.z), color);
                    break;
                }
                case MeshCollider mesh when mesh.sharedMesh != null:
                {
                    Vector3[] edges = EdgesOf(mesh.sharedMesh);
                    Matrix4x4 place = t.localToWorldMatrix;
                    if (edges == null)
                    {
                        lines.Box(place, mesh.sharedMesh.bounds.center, mesh.sharedMesh.bounds.size, color);
                        break;
                    }
                    for (int i = 0; i + 1 < edges.Length; i += 2)
                    {
                        lines.Line(place.MultiplyPoint3x4(edges[i]), place.MultiplyPoint3x4(edges[i + 1]), color);
                    }
                    break;
                }
                default:
                    lines.Box(Matrix4x4.identity, collider.bounds.center, collider.bounds.size, color);
                    break;
            }
        }

        private static void Pill(LineMesh lines, Vector3 centre, Vector3 along, float height, float radius, Color32 color)
        {
            Vector3 half = along.normalized * Mathf.Max(0f, height * 0.5f - radius);
            lines.Capsule(centre - half, centre + half, radius, color);
        }

        private static Vector3 Abs(Vector3 v) => new Vector3(Mathf.Abs(v.x), Mathf.Abs(v.y), Mathf.Abs(v.z));

        // ---- Mesh edges ----

        private struct Edge
        {
            public Vector3 A;
            public Vector3 B;
            public Vector3 Normal;
            public bool Flat;   // the triangles on both sides of it lie flat against each other
        }

        private static Vector3[] EdgesOf(Mesh mesh)
        {
            if (Edges.TryGetValue(mesh, out Vector3[] known))
            {
                return known;
            }
            Vector3[] result = null;
            // Most games' meshes can't be read back from the graphics card; those get a box.
            if (mesh.isReadable)
            {
                int[] triangles = mesh.triangles;
                if (triangles.Length > 0 && triangles.Length <= MaxTriangles * 3)
                {
                    result = Outline(mesh.vertices, triangles);
                }
            }
            Edges[mesh] = result;
            return result;
        }

        private static Vector3[] Outline(Vector3[] points, int[] triangles)
        {
            // The same corner can be in the mesh several times (once for each face), so go by place.
            var ids = new Dictionary<Vector3Int, int>();
            var corner = new int[points.Length];
            for (int i = 0; i < points.Length; i++)
            {
                Vector3Int place = Vector3Int.RoundToInt(points[i] * 1000f);
                if (!ids.TryGetValue(place, out int id))
                {
                    id = ids.Count;
                    ids[place] = id;
                }
                corner[i] = id;
            }

            var edges = new Dictionary<(int, int), Edge>();
            for (int i = 0; i + 2 < triangles.Length; i += 3)
            {
                Vector3 a = points[triangles[i]];
                Vector3 normal = Vector3.Cross(points[triangles[i + 1]] - a, points[triangles[i + 2]] - a).normalized;
                for (int side = 0; side < 3; side++)
                {
                    int from = triangles[i + side];
                    int to = triangles[i + (side + 1) % 3];
                    var key = (Mathf.Min(corner[from], corner[to]), Mathf.Max(corner[from], corner[to]));
                    if (key.Item1 == key.Item2)
                    {
                        continue;
                    }
                    if (edges.TryGetValue(key, out Edge edge))
                    {
                        edge.Flat = Mathf.Abs(Vector3.Dot(edge.Normal, normal)) > 0.995f;
                        edges[key] = edge;
                    }
                    else
                    {
                        edges[key] = new Edge { A = points[from], B = points[to], Normal = normal };
                    }
                }
            }

            var kept = new List<Vector3>();
            foreach (Edge edge in edges.Values)
            {
                if (!edge.Flat)
                {
                    kept.Add(edge.A);
                    kept.Add(edge.B);
                }
            }
            return kept.ToArray();
        }
    }
}
