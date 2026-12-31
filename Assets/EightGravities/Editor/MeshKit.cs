using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace EightGravities.EditorTools
{
    /// <summary>Models the equipment: turned parts, rounded boxes and tubes. All meshes land in one asset file.</summary>
    static class MeshKit
    {
        static string path;
        static readonly Dictionary<string, Mesh> cache = new Dictionary<string, Mesh>();

        public static void Begin(string assetPath)
        {
            path = assetPath;
            cache.Clear();
            AssetDatabase.DeleteAsset(path);
        }

        static Mesh Store(string name, List<Vector3> v, List<Vector3> n, List<Vector2> uv, List<int> t)
        {
            var mesh = new Mesh { name = name };
            mesh.SetVertices(v);
            mesh.SetNormals(n);
            mesh.SetUVs(0, uv);
            mesh.SetTriangles(t, 0);
            mesh.RecalculateTangents();
            mesh.RecalculateBounds();
            return Keep(mesh);
        }

        /// <summary>The last step: throws away what no object in the scene shows, and packs the rest. Meshes whose material has no picture lose their picture coordinates.</summary>
        public static string Finish()
        {
            var needsUv = new Dictionary<Mesh, bool>();
            foreach (var filter in Object.FindObjectsByType<MeshFilter>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (filter.sharedMesh == null || !filter.TryGetComponent<MeshRenderer>(out var renderer) || renderer.sharedMaterial == null) continue;
                var material = renderer.sharedMaterial;
                bool plain = material.shader.name.EndsWith("/Poster") && material.GetTexture("_Map") == null || material.shader.name.EndsWith("/Clouds");
                needsUv[filter.sharedMesh] = !plain || needsUv.TryGetValue(filter.sharedMesh, out bool before) && before;
            }
            int gone = 0, kept = 0;
            foreach (var part in AssetDatabase.LoadAllAssetsAtPath(path))
            {
                if (!(part is Mesh mesh)) continue;
                if (!needsUv.TryGetValue(mesh, out bool uv))
                {
                    if (AssetDatabase.IsMainAsset(mesh)) continue; // the first one carries the file
                    Object.DestroyImmediate(mesh, true);
                    gone++;
                    continue;
                }
                if (!uv) mesh.uv = null;
                MeshUtility.Optimize(mesh);
                MeshUtility.SetMeshCompression(mesh, ModelImporterMeshCompression.Low);
                EditorUtility.SetDirty(mesh);
                kept++;
            }
            cache.Clear();
            return $"{kept} meshes kept, {gone} helpers removed";
        }

        static Mesh Keep(Mesh mesh)
        {
            if (cache.Count == 0) AssetDatabase.CreateAsset(mesh, path); else AssetDatabase.AddObjectToAsset(mesh, path);
            cache[mesh.name] = mesh;
            return mesh;
        }

        /// <summary>
        /// Joins everything under a root that never moves on its own, so that hundreds of small parts become one mesh for each
        /// material. The parts in <paramref name="alone"/> stay what they are and carry what hangs on them.
        /// </summary>
        public static void Join(Transform root, HashSet<Transform> alone)
        {
            var groups = new Dictionary<(Transform carrier, Material material, ShadowCastingMode cast, bool receive), List<MeshFilter>>();
            foreach (var filter in root.GetComponentsInChildren<MeshFilter>())
            {
                var renderer = filter.GetComponent<MeshRenderer>();
                if (alone.Contains(filter.transform) || filter.GetComponents<Component>().Length > 3) continue; // more than a plain part, such as a text
                var carrier = filter.transform.parent;
                while (carrier != root && !alone.Contains(carrier)) carrier = carrier.parent;
                var key = (carrier, renderer.sharedMaterial, renderer.shadowCastingMode, renderer.receiveShadows);
                if (!groups.TryGetValue(key, out var list)) groups[key] = list = new List<MeshFilter>();
                list.Add(filter);
            }
            foreach (var (key, list) in groups)
            {
                if (list.Count < 2) continue;
                string name = $"{key.carrier.name}, {key.material.name}";
                for (int i = 2; cache.ContainsKey(name); i++) name = $"{key.carrier.name} {i}, {key.material.name}";
                int vertices = 0;
                foreach (var f in list) vertices += f.sharedMesh.vertexCount;
                var mesh = new Mesh { name = name, indexFormat = vertices < 65000 ? IndexFormat.UInt16 : IndexFormat.UInt32 };
                var place = key.carrier.worldToLocalMatrix;
                mesh.CombineMeshes(list.ConvertAll(f => new CombineInstance { mesh = f.sharedMesh, transform = place * f.transform.localToWorldMatrix }).ToArray());
                if (!key.material.HasTexture("_BumpMap") || key.material.GetTexture("_BumpMap") == null) mesh.tangents = null;
                MeshUtility.Optimize(mesh);

                var go = new GameObject("All " + key.material.name);
                go.transform.SetParent(key.carrier, false);
                go.AddComponent<MeshFilter>().sharedMesh = Keep(mesh);
                var renderer = go.AddComponent<MeshRenderer>();
                renderer.sharedMaterial = key.material;
                renderer.shadowCastingMode = key.cast;
                renderer.receiveShadows = key.receive;
                renderer.lightProbeUsage = LightProbeUsage.Off;
                foreach (var filter in list)
                {
                    var part = filter.gameObject;
                    Object.DestroyImmediate(part.GetComponent<MeshRenderer>());
                    Object.DestroyImmediate(filter);
                    // Groups that are empty now go as well.
                    for (var t = part.transform; t != root && t.childCount == 0 && !alone.Contains(t) && t.GetComponents<Component>().Length == 1;)
                    {
                        var parent = t.parent;
                        Object.DestroyImmediate(t.gameObject);
                        t = parent;
                    }
                }
            }
        }

        /// <summary>Turns a profile (radius, height) around the Y axis. Bends below 40° are shaded smooth, sharper ones stay crisp.</summary>
        public static Mesh Lathe(string name, int segments, params Vector2[] profile)
        {
            if (cache.TryGetValue(name, out var known)) return known;
            var v = new List<Vector3>(); var n = new List<Vector3>(); var uv = new List<Vector2>(); var t = new List<int>();
            float total = 0f, run = 0f;
            for (int i = 1; i < profile.Length; i++) total += Vector2.Distance(profile[i], profile[i - 1]);
            Vector2 Normal(int i) { Vector2 d = (profile[i + 1] - profile[i]).normalized; return new Vector2(d.y, -d.x); }
            for (int i = 0; i < profile.Length - 1; i++)
            {
                Vector2 own = Normal(i);
                Vector2 a = i > 0 && Vector2.Angle(own, Normal(i - 1)) < 40f ? (own + Normal(i - 1)).normalized : own;
                Vector2 b = i < profile.Length - 2 && Vector2.Angle(own, Normal(i + 1)) < 40f ? (own + Normal(i + 1)).normalized : own;
                float length = Vector2.Distance(profile[i], profile[i + 1]);
                int start = v.Count;
                for (int s = 0; s <= segments; s++)
                {
                    float angle = s * Mathf.PI * 2f / segments;
                    float c = Mathf.Sin(angle), z = Mathf.Cos(angle); // the seam points away from the viewer
                    v.Add(new Vector3(profile[i].x * c, profile[i].y, profile[i].x * z));
                    v.Add(new Vector3(profile[i + 1].x * c, profile[i + 1].y, profile[i + 1].x * z));
                    n.Add(new Vector3(a.x * c, a.y, a.x * z));
                    n.Add(new Vector3(b.x * c, b.y, b.x * z));
                    float u = 1f - s / (float)segments;
                    uv.Add(new Vector2(u, run / total));
                    uv.Add(new Vector2(u, (run + length) / total));
                    if (s == segments) continue;
                    int q = start + s * 2;
                    t.Add(q); t.Add(q + 2); t.Add(q + 1);
                    t.Add(q + 1); t.Add(q + 2); t.Add(q + 3);
                }
                run += length;
            }
            return Store(name, v, n, uv, FixWinding(v, n, t));
        }

        public static Mesh RoundedBox(Vector3 size, float radius, float uvScale = 0.25f, int steps = 3)
        {
            string name = $"Box {size.x:0.###}x{size.y:0.###}x{size.z:0.###} r{radius:0.###}";
            if (cache.TryGetValue(name, out var known)) return known;
            var v = new List<Vector3>(); var n = new List<Vector3>(); var uv = new List<Vector2>(); var t = new List<int>();
            Vector3 half = size * 0.5f, inner = half - Vector3.one * radius;
            for (int axis = 0; axis < 3; axis++)
                for (int sign = -1; sign <= 1; sign += 2)
                {
                    int a = (axis + 1) % 3, b = (axis + 2) % 3;
                    float[] la = Lines(half[a], radius, steps), lb = Lines(half[b], radius, steps);
                    int start = v.Count;
                    foreach (float y in lb)
                        foreach (float x in la)
                        {
                            Vector3 p = Vector3.zero;
                            p[axis] = half[axis] * sign; p[a] = x; p[b] = y;
                            Vector3 core = new Vector3(Mathf.Clamp(p.x, -inner.x, inner.x), Mathf.Clamp(p.y, -inner.y, inner.y), Mathf.Clamp(p.z, -inner.z, inner.z));
                            Vector3 normal = (p - core).normalized;
                            v.Add(core + normal * radius);
                            n.Add(normal);
                            uv.Add((axis == 1 ? new Vector2(p.x, p.z) : axis == 0 ? new Vector2(p.z, p.y) : new Vector2(p.x, p.y)) * uvScale);
                        }
                    for (int j = 0; j < lb.Length - 1; j++)
                        for (int i = 0; i < la.Length - 1; i++)
                        {
                            int q = start + j * la.Length + i;
                            t.Add(q); t.Add(q + 1); t.Add(q + la.Length);
                            t.Add(q + 1); t.Add(q + la.Length + 1); t.Add(q + la.Length);
                        }
                }
            return Store(name, v, n, uv, FixWinding(v, n, t));
        }

        static float[] Lines(float half, float radius, int steps)
        {
            var list = new List<float>();
            for (int i = 0; i <= steps; i++) list.Add(-half + radius * (1f - Mathf.Cos(i * Mathf.PI * 0.5f / steps)) * 1f);
            for (int i = steps; i >= 0; i--) list.Add(half - radius * (1f - Mathf.Cos(i * Mathf.PI * 0.5f / steps)));
            return list.ToArray();
        }

        public static Mesh Tube(string name, IList<Vector3> path, float radius, int sides = 10, bool closed = false)
        {
            if (cache.TryGetValue(name, out var known)) return known;
            var v = new List<Vector3>(); var n = new List<Vector3>(); var uv = new List<Vector2>(); var t = new List<int>();
            int count = path.Count, rings = closed ? count + 1 : count;
            Vector3 side = Vector3.zero;
            for (int i = 0; i < rings; i++)
            {
                Vector3 before = closed ? path[(i - 1 + count) % count] : path[Mathf.Max(i - 1, 0)];
                Vector3 after = closed ? path[(i + 1) % count] : path[Mathf.Min(i + 1, count - 1)];
                Vector3 forward = (after - before).normalized;
                if (i == 0) side = Vector3.Cross(forward, Mathf.Abs(forward.y) > 0.9f ? Vector3.right : Vector3.up);
                side = Vector3.ProjectOnPlane(side, forward).normalized;
                Vector3 up = Vector3.Cross(forward, side);
                for (int k = 0; k <= sides; k++)
                {
                    float a = k * Mathf.PI * 2f / sides;
                    Vector3 normal = side * Mathf.Cos(a) + up * Mathf.Sin(a);
                    v.Add(path[i % count] + normal * radius);
                    n.Add(normal);
                    uv.Add(new Vector2(k / (float)sides, i * 0.2f));
                    if (k == sides || i == rings - 1) continue;
                    int q = i * (sides + 1) + k;
                    t.Add(q); t.Add(q + 1); t.Add(q + sides + 1);
                    t.Add(q + 1); t.Add(q + sides + 2); t.Add(q + sides + 1);
                }
            }
            return Store(name, v, n, uv, FixWinding(v, n, t));
        }

        /// <summary>Flat picture that faces the viewer (−Z), one unit wide and high.</summary>
        public static Mesh Quad()
        {
            if (cache.TryGetValue("Quad", out var known)) return known;
            var v = new List<Vector3> { new Vector3(-.5f, -.5f), new Vector3(.5f, -.5f), new Vector3(-.5f, .5f), new Vector3(.5f, .5f) };
            var n = new List<Vector3> { Vector3.back, Vector3.back, Vector3.back, Vector3.back };
            var uv = new List<Vector2> { Vector2.zero, Vector2.right, Vector2.up, Vector2.one };
            return Store("Quad", v, n, uv, new List<int> { 0, 2, 1, 1, 2, 3 });
        }

        /// <summary>A flat strip bent around the origin, seen from the front (−Z). The picture runs from the first angle to the second.</summary>
        public static Mesh Arc(string name, float inner, float outer, float from, float to, float thickness, int segments, Vector2 uvRange)
        {
            if (cache.TryGetValue(name, out var known)) return known;
            var v = new List<Vector3>(); var n = new List<Vector3>(); var uv = new List<Vector2>(); var t = new List<int>();
            void Strip(System.Func<int, (Vector3 a, Vector3 b, Vector3 normal, float va, float vb)> at)
            {
                int start = v.Count;
                for (int i = 0; i <= segments; i++)
                {
                    var (a, b, normal, va, vb) = at(i);
                    float u = Mathf.Lerp(uvRange.x, uvRange.y, i / (float)segments);
                    v.Add(a); v.Add(b); n.Add(normal); n.Add(normal); uv.Add(new Vector2(u, va)); uv.Add(new Vector2(u, vb));
                    if (i == segments) continue;
                    int q = start + i * 2;
                    t.Add(q); t.Add(q + 1); t.Add(q + 2); t.Add(q + 1); t.Add(q + 3); t.Add(q + 2);
                }
            }
            Vector3 Direction(int i) { float a = Mathf.Lerp(from, to, i / (float)segments) * Mathf.Deg2Rad; return new Vector3(Mathf.Cos(a), Mathf.Sin(a)); }
            Vector3 back = Vector3.forward * thickness;
            Strip(i => (Direction(i) * inner, Direction(i) * outer, Vector3.back, 0f, 1f));
            Strip(i => (Direction(i) * inner + back, Direction(i) * outer + back, Vector3.forward, .99f, .985f));
            Strip(i => (Direction(i) * outer, Direction(i) * outer + back, Direction(i), .99f, .985f));
            Strip(i => (Direction(i) * inner, Direction(i) * inner + back, -Direction(i), .99f, .985f));
            return Store(name, v, n, uv, FixWinding(v, n, t));
        }

        /// <summary>A surface over a grid with smooth normals.</summary>
        public static Mesh Surface(string name, int columns, int rows, System.Func<float, float, Vector3> at, Vector3? front = null)
        {
            if (cache.TryGetValue(name, out var known)) return known;
            Vector3 side = front ?? Vector3.up;
            var v = new List<Vector3>(); var n = new List<Vector3>(); var uv = new List<Vector2>(); var t = new List<int>();
            for (int j = 0; j <= rows; j++)
                for (int i = 0; i <= columns; i++)
                {
                    float a = i / (float)columns, b = j / (float)rows;
                    v.Add(at(a, b));
                    Vector3 du = at(Mathf.Min(1f, a + .5f / columns), b) - at(Mathf.Max(0f, a - .5f / columns), b), dv = at(a, Mathf.Min(1f, b + .5f / rows)) - at(a, Mathf.Max(0f, b - .5f / rows));
                    Vector3 normal = Vector3.Cross(dv, du).normalized;
                    n.Add(Vector3.Dot(normal, side) < 0f ? -normal : normal);
                    uv.Add(new Vector2(a, b));
                    if (i == columns || j == rows) continue;
                    int q = j * (columns + 1) + i;
                    t.Add(q); t.Add(q + 1); t.Add(q + columns + 1);
                    t.Add(q + 1); t.Add(q + columns + 2); t.Add(q + columns + 1);
                }
            return Store(name, v, n, uv, FixWinding(v, n, t));
        }

        /// <summary>Many copies of small parts in one mesh.</summary>
        public static Mesh Many(string name, Mesh part, IList<Matrix4x4> places)
        {
            if (cache.TryGetValue(name, out var known)) return known;
            var mesh = new Mesh { name = name };
            var parts = new CombineInstance[places.Count];
            for (int i = 0; i < parts.Length; i++) parts[i] = new CombineInstance { mesh = part, transform = places[i] };
            if (part.vertexCount * places.Count > 65000) mesh.indexFormat = IndexFormat.UInt32;
            mesh.CombineMeshes(parts, true, true);
            mesh.RecalculateBounds();
            return Keep(mesh);
        }

        /// <summary>A crumpled stone with flat faces, about one unit across, resting on its origin.</summary>
        public static Mesh Rock(string name, int seed, float rough = .32f, float flat = .75f, int detail = 1)
        {
            if (cache.TryGetValue(name, out var known)) return known;
            float g = (1f + Mathf.Sqrt(5f)) / 2f;
            var corners = new List<Vector3> { new Vector3(-1, g, 0), new Vector3(1, g, 0), new Vector3(-1, -g, 0), new Vector3(1, -g, 0), new Vector3(0, -1, g), new Vector3(0, 1, g), new Vector3(0, -1, -g), new Vector3(0, 1, -g), new Vector3(g, 0, -1), new Vector3(g, 0, 1), new Vector3(-g, 0, -1), new Vector3(-g, 0, 1) };
            var faces = new List<int> { 0,11,5, 0,5,1, 0,1,7, 0,7,10, 0,10,11, 1,5,9, 5,11,4, 11,10,2, 10,7,6, 7,1,8, 3,9,4, 3,4,2, 3,2,6, 3,6,8, 3,8,9, 4,9,5, 2,4,11, 6,2,10, 8,6,7, 9,8,1 };
            for (int d = 0; d < detail; d++)
            {
                var finer = new List<int>();
                for (int i = 0; i < faces.Count; i += 3)
                {
                    int a = faces[i], b = faces[i + 1], c = faces[i + 2], n = corners.Count;
                    corners.Add(corners[a].normalized + corners[b].normalized); corners.Add(corners[b].normalized + corners[c].normalized); corners.Add(corners[c].normalized + corners[a].normalized);
                    finer.AddRange(new[] { a, n, n + 2, n, b, n + 1, n + 2, n + 1, c, n, n + 1, n + 2 });
                }
                faces = finer;
            }
            Vector3 Crumple(Vector3 p)
            {
                p = p.normalized;
                float n = Mathf.PerlinNoise(p.x * 1.6f + seed * 7.3f + 50f, p.y * 1.6f + p.z * 1.3f + seed * 3.1f + 50f) + .5f * Mathf.PerlinNoise(p.z * 3.4f + seed + 80f, p.x * 3.4f - p.y * 2.7f + 80f);
                p *= .5f * (1f - rough + rough * 1.5f * n);
                p.y = Mathf.Max(p.y * flat, -.16f) + .14f;
                return p;
            }
            var v = new List<Vector3>(); var ns = new List<Vector3>(); var uv = new List<Vector2>(); var t = new List<int>();
            for (int i = 0; i < faces.Count; i += 3)
            {
                Vector3 a = Crumple(corners[faces[i]]), b = Crumple(corners[faces[i + 1]]), c = Crumple(corners[faces[i + 2]]);
                Vector3 normal = Vector3.Cross(b - a, c - a).normalized;
                if (normal == Vector3.zero) continue;
                if (Vector3.Dot(normal, (a + b + c) / 3f - Vector3.up * .1f) < 0f) normal = -normal;
                foreach (var p in new[] { a, b, c }) { t.Add(v.Count); v.Add(p); ns.Add(normal); uv.Add(Vector2.zero); }
            }
            return Store(name, v, ns, uv, FixWinding(v, ns, t));
        }

        /// <summary>A line for the thread shader. The shader gives it its width on the screen.</summary>
        public static Mesh Line(string name, IList<Vector3> path, bool closed = false)
        {
            if (cache.TryGetValue(name, out var known)) return known;
            var v = new List<Vector3>(); var n = new List<Vector3>(); var uv = new List<Vector2>(); var t = new List<int>();
            int count = path.Count, last = closed ? count : count - 1;
            float length = 0f;
            for (int i = 0; i <= last; i++)
            {
                Vector3 here = path[i % count], before = closed ? path[(i - 1 + count) % count] : path[Mathf.Max(0, i - 1)], after = closed ? path[(i + 1) % count] : path[Mathf.Min(count - 1, i + 1)];
                if (i > 0) length += Vector3.Distance(here, path[(i - 1) % count]);
                for (int s = -1; s <= 1; s += 2) { v.Add(here); n.Add((after - before).normalized); uv.Add(new Vector2(s, length)); }
                if (i == last) break;
                int q = i * 2;
                t.AddRange(new[] { q, q + 1, q + 2, q + 1, q + 3, q + 2 });
            }
            var mesh = new Mesh { name = name };
            mesh.SetVertices(v); mesh.SetNormals(n); mesh.SetUVs(0, uv); mesh.SetTriangles(t, 0);
            mesh.RecalculateBounds();
            var bounds = mesh.bounds; bounds.Expand(.5f); mesh.bounds = bounds;
            return Keep(mesh);
        }

        /// <summary>A flat ring around the Y axis; uv.x runs from the inner to the outer edge.</summary>
        public static Mesh Disc(string name, float inner, float outer, int segments, int rings = 1) =>
            Surface(name, rings, segments, (a, b) => { float r = Mathf.Lerp(inner, outer, a), w = b * Mathf.PI * 2f; return new Vector3(Mathf.Sin(w) * r, 0f, Mathf.Cos(w) * r); });

        // Every triangle is turned to agree with its normals, so the generators do not have to care.
        static List<int> FixWinding(List<Vector3> v, List<Vector3> n, List<int> t)
        {
            var result = new List<int>(t.Count);
            for (int i = 0; i < t.Count; i += 3)
            {
                int a = t[i], b = t[i + 1], c = t[i + 2];
                Vector3 face = Vector3.Cross(v[b] - v[a], v[c] - v[a]);
                if (face.sqrMagnitude < 1e-14f) continue;
                if (Vector3.Dot(face, n[a] + n[b] + n[c]) < 0f) (b, c) = (c, b);
                result.Add(a); result.Add(b); result.Add(c);
            }
            return result;
        }
    }
}
