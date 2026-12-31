using UnityEngine;

namespace EightGravities
{
    /// <summary>
    /// The picture that a jump draws beside the pad: height upwards, time to the right. The curve of this world grows while the
    /// astronaut flies; the curves of the other measured worlds stay as thin lines to compare.
    /// </summary>
    public sealed class Curves : MonoBehaviour
    {
        public const float Start = 1.85f, MetresPerSecond = 1.45f;
        const int Points = 64;

        [SerializeField] internal Mission mission;
        [SerializeField] internal MeshFilter[] lines;
        [SerializeField] internal MeshRenderer[] views;
        [SerializeField] internal Transform rider;
        [SerializeField] internal MeshRenderer peakLine;

        static readonly int Until = Shader.PropertyToID("_Until"), Ink = Shader.PropertyToID("_Ink"), Width = Shader.PropertyToID("_Width");

        Mesh[] meshes;
        Material[] inks;
        Material peakInk;
        float peakShown;
        bool drawn; // the curve of this world is complete

        public Vector3 PeakPlace => transform.TransformPoint(new Vector3(Start + mission.Leap.Jump.Duration * 0.5f * MetresPerSecond, mission.Leap.Jump.Peak, 0f));
        public bool PeakVisible => peakShown > 0.5f;

        public Vector3 PlaceAt(Jump jump, float time) => transform.TransformPoint(new Vector3(Start + time * MetresPerSecond, jump.HeightAt(time), 0f));

        void Awake()
        {
            meshes = new Mesh[lines.Length];
            inks = new Material[lines.Length];
            for (int i = 0; i < lines.Length; i++)
            {
                meshes[i] = new Mesh { name = Worlds.Get(i).Name + " curve" };
                lines[i].sharedMesh = meshes[i];
                inks[i] = views[i].material;
                Color accent = Worlds.Get(i).Accent;
                inks[i].SetColor(Ink, accent);
            }
            peakInk = peakLine.material;
        }

        void OnEnable()
        {
            mission.PushChanged += Forget; mission.Arrived += Forget; mission.LogChanged += Refresh; mission.JumpBegan += OnJump; mission.Landed += OnLanded; mission.Restarted += Forget;
            Forget();
        }

        void OnDisable()
        {
            mission.PushChanged -= Forget; mission.Arrived -= Forget; mission.LogChanged -= Refresh; mission.JumpBegan -= OnJump; mission.Landed -= OnLanded; mission.Restarted -= Forget;
        }

        void Forget() { drawn = false; peakShown = 0f; Refresh(); }
        void OnJump() { drawn = false; peakShown = 0f; Refresh(); }
        void OnLanded() { drawn = true; Refresh(); }

        void Refresh()
        {
            if (meshes == null) return;
            for (int i = 0; i < lines.Length; i++)
            {
                bool own = i == mission.World, show = own ? drawn || mission.Leap.Busy : mission.Measured(i);
                views[i].enabled = show;
                if (!show) continue;
                Draw(meshes[i], own && drawn ? mission.Leap.Jump : mission.JumpOn(i));
                inks[i].SetFloat(Width, own ? 9f : 3f);
                inks[i].SetFloat(Until, 1000f);
                inks[i].SetColor(Ink, Worlds.Get(i).Accent.Alpha(own ? 1f : 0.55f));
            }
        }

        static void Draw(Mesh mesh, Jump jump)
        {
            var places = new Vector3[Points * 2];
            var along = new Vector3[Points * 2];
            var uv = new Vector2[Points * 2];
            var triangles = new int[(Points - 1) * 6];
            for (int i = 0; i < Points; i++)
            {
                float t = i / (Points - 1f) * jump.Duration;
                var place = new Vector3(Start + t * MetresPerSecond, jump.HeightAt(t), 0f);
                var way = new Vector3(MetresPerSecond, jump.Speed - jump.Gravity * t, 0f).normalized;
                for (int s = 0; s < 2; s++) { places[i * 2 + s] = place; along[i * 2 + s] = way; uv[i * 2 + s] = new Vector2(s * 2 - 1, t); }
                if (i == Points - 1) break;
                int q = i * 2, k = i * 6;
                triangles[k] = q; triangles[k + 1] = q + 1; triangles[k + 2] = q + 2; triangles[k + 3] = q + 1; triangles[k + 4] = q + 3; triangles[k + 5] = q + 2;
            }
            mesh.Clear();
            mesh.vertices = places; mesh.normals = along; mesh.uv = uv; mesh.triangles = triangles;
            mesh.bounds = new Bounds(Vector3.zero, Vector3.one * 100f);
        }

        void LateUpdate()
        {
            var leap = mission.Leap;
            bool air = leap.Now == Leap.Stage.Air;
            rider.gameObject.SetActive(air || drawn && leap.Now == Leap.Stage.Land);
            if (air)
            {
                inks[mission.World].SetFloat(Until, leap.Time);
                rider.position = PlaceAt(leap.Jump, leap.Time);
            }
            else if (leap.Busy) inks[mission.World].SetFloat(Until, -1f);

            bool top = air && leap.Time >= leap.Jump.Duration * 0.5f || drawn;
            peakShown = Mathf.MoveTowards(peakShown, top ? 1f : 0f, Time.deltaTime * 5f);
            peakLine.enabled = peakShown > 0.01f;
            if (!peakLine.enabled) return;
            // A dashed line at the highest point, from the scale to the curve.
            float left = -0.75f, right = Start + leap.Jump.Duration * 0.5f * MetresPerSecond;
            peakLine.transform.localPosition = new Vector3(left, leap.Jump.Peak, 0f);
            peakLine.transform.localScale = new Vector3((right - left) * peakShown, 1f, 1f);
            peakInk.SetColor(Ink, Palette.Cream.Alpha(0.9f));
        }

        void OnDestroy()
        {
            if (meshes == null) return;
            foreach (var mesh in meshes) Destroy(mesh);
            foreach (var ink in inks) Destroy(ink);
            Destroy(peakInk);
        }
    }
}
