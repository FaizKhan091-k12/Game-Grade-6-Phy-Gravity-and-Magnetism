using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace EightGravities.EditorTools
{
    /// <summary>
    /// The planet pack stores the Earth as cut-out pieces that only fit its own model. This turns them into one ordinary
    /// map, by looking at that model from every direction. Needed once; the result is Art/Planets/earth.png.
    /// </summary>
    public static class EarthMap
    {
        const string Pieces = "Assets/Planets of the Solar System 3D/Textures/Planets/Earth_4k.png";

        [MenuItem("Eight Gravities/Bake Earth Map")]
        public static string Bake()
        {
            // The model that wears this picture.
            var wearer = AssetDatabase.FindAssets("t:Prefab Earth").Concat(AssetDatabase.FindAssets("t:Model Earth")).Select(AssetDatabase.GUIDToAssetPath).Where(p => p.Contains("Planets of the Solar System")).ToArray();
            MeshFilter best = null;
            foreach (string path in wearer)
                foreach (var filter in AssetDatabase.LoadAssetAtPath<GameObject>(path).GetComponentsInChildren<MeshFilter>(true))
                {
                    var look = filter.GetComponent<MeshRenderer>();
                    bool wears = look != null && look.sharedMaterials.Any(m => m != null && m.GetTexturePropertyNames().Any(n => m.GetTexture(n) != null && AssetDatabase.GetAssetPath(m.GetTexture(n)) == Pieces));
                    if (wears && filter.sharedMesh != null && (best == null || filter.sharedMesh.vertexCount > best.sharedMesh.vertexCount)) best = filter;
                }
            if (best == null) return "no model: " + string.Join(", ", wearer);

            var from = new Texture2D(2, 2);
            from.LoadImage(File.ReadAllBytes(Pieces));
            var probe = new GameObject("Probe") { hideFlags = HideFlags.HideAndDontSave };
            probe.transform.position = Vector3.one * 5000f;
            var body = probe.AddComponent<MeshCollider>();
            body.sharedMesh = best.sharedMesh;
            Physics.SyncTransforms();
            Vector3 centre = body.bounds.center;
            float reach = body.bounds.extents.magnitude * 1.5f;
            const int w = 1024, h = 512;
            var map = new Color[w * h];
            int missed = 0;
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    float a = (1f - (x + .5f) / w) * Mathf.PI * 2f, up = ((y + .5f) / h - .5f) * Mathf.PI;
                    var dir = new Vector3(Mathf.Sin(a) * Mathf.Cos(up), Mathf.Sin(up), Mathf.Cos(a) * Mathf.Cos(up));
                    if (body.Raycast(new Ray(centre + dir * reach, -dir), out var hit, reach)) map[y * w + x] = from.GetPixelBilinear(hit.textureCoord.x, hit.textureCoord.y); else missed++;
                }
            Object.DestroyImmediate(probe);
            var picture = new Texture2D(w, h, TextureFormat.RGB24, false);
            picture.SetPixels(map);
            File.WriteAllBytes(LookKit.Root + "Art/Planets/earth.png", picture.EncodeToPNG());
            AssetDatabase.ImportAsset(LookKit.Root + "Art/Planets/earth.png");
            return best.name + " " + best.sharedMesh.name + " " + best.sharedMesh.vertexCount + " points, missed " + missed;
        }
    }
}
