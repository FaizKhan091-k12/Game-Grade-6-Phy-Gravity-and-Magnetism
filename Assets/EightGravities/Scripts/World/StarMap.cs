using UnityEngine;

namespace EightGravities
{
    /// <summary>The eight planets on their orbits. Sizes and distances are drawn so that everything can be seen and pressed.</summary>
    public sealed class StarMap : MonoBehaviour
    {
        [SerializeField] internal Mission mission;
        [SerializeField] internal Transform[] planets, balls;
        [SerializeField] internal float[] radii;
        [SerializeField] internal Renderer[] orbits;

        static readonly int Ink = Shader.PropertyToID("_Ink");

        readonly float[] sizes = new float[Worlds.Count];
        MaterialPropertyBlock block;

        public int Hovered { get; set; } = -1;
        public Vector3 PlaceOf(int i) => planets[i].position;
        public float RadiusOf(int i) => radii[i];

        void Awake() { block = new MaterialPropertyBlock(); for (int i = 0; i < sizes.Length; i++) sizes[i] = 1f; }
        void OnDisable() => Hovered = -1;

        /// <summary>The planet at a place on the screen, or -1. Small planets get a target that a finger can hit.</summary>
        public int Hit(Vector2 screen, Camera cam)
        {
            int best = -1;
            float closest = float.MaxValue, unit = Screen.height / 1080f;
            for (int i = 0; i < planets.Length; i++)
            {
                Vector3 at = cam.WorldToScreenPoint(planets[i].position), edge = cam.WorldToScreenPoint(planets[i].position + cam.transform.right * radii[i]);
                float reach = Mathf.Max(Mathf.Abs(edge.x - at.x) * 1.12f, 52f * unit), away = Vector2.Distance(at, screen) / reach;
                if (at.z <= 0f || away > 1f || away >= closest) continue;
                closest = away;
                best = i;
            }
            return best;
        }

        void Update()
        {
            for (int i = 0; i < planets.Length; i++)
            {
                bool lit = i == Hovered || i == mission.Chosen;
                sizes[i] = Mathf.Lerp(sizes[i], lit ? 1.14f : 1f, 1f - Mathf.Exp(-10f * Time.deltaTime));
                planets[i].localScale = Vector3.one * sizes[i];
                balls[i].Rotate(0f, -(6f + 3f * (i % 3)) * Time.deltaTime, 0f, Space.Self);
                orbits[i].GetPropertyBlock(block);
                block.SetVector(Ink, ((Color)(lit ? Worlds.Get(i).Accent.Alpha(0.95f) : Palette.Muted.Alpha(mission.Measured(i) ? 0.5f : 0.24f))).linear);
                orbits[i].SetPropertyBlock(block);
            }
        }
    }
}
