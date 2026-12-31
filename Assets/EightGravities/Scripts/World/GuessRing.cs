using UnityEngine;

namespace EightGravities
{
    /// <summary>The yellow ring around the jumper. The player pulls it to the height the boots will reach.</summary>
    public sealed class GuessRing : MonoBehaviour
    {
        [SerializeField] internal Mission mission;
        [SerializeField] internal Transform carriage, grip;
        [SerializeField] internal Renderer hoop;
        [SerializeField] internal float radius = 0.8f;

        static readonly int GlowId = Shader.PropertyToID("_Glow");

        float shown, speed, heat, offset;
        bool dragging;
        MaterialPropertyBlock block;

        public bool Hovered { get; set; }
        public bool Dragging => dragging;
        public Vector3 Grip => grip.position;
        public Vector3 Centre => transform.position + Vector3.up * shown;

        /// <summary>Set by the hints: the ring beats until it has been moved.</summary>
        public bool Highlighted { get; set; }

        void Awake() => block = new MaterialPropertyBlock();

        void OnEnable() { mission.RingChanged += OnRing; shown = mission.Ring; }
        void OnDisable() { mission.RingChanged -= OnRing; dragging = false; Hovered = false; }

        void OnRing() { if (dragging) shown = mission.Ring; }

        /// <summary>True on the grip, and also on the hoop itself, which is the bigger target.</summary>
        public bool Hit(Vector2 screen, Camera cam)
        {
            if (mission.Leap.Busy) return false;
            float unit = Screen.height / 1080f;
            if (Near(screen, cam, Grip, 58f * unit)) return true;
            for (int i = 0; i < 20; i++)
            {
                float a = i / 20f * Mathf.PI * 2f;
                if (Near(screen, cam, Centre + new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * radius, 24f * unit)) return true;
            }
            return false;
        }

        static bool Near(Vector2 screen, Camera cam, Vector3 place, float reach)
        {
            Vector3 at = cam.WorldToScreenPoint(place);
            return at.z > 0f && ((Vector2)at - screen).sqrMagnitude < reach * reach;
        }

        public void BeginDrag(Vector2 screen, Camera cam) { dragging = true; offset = mission.Ring - HeightAt(screen, cam); }
        public void Drag(Vector2 screen, Camera cam) => mission.SetRing(HeightAt(screen, cam) + offset);
        public void EndDrag() => dragging = false;

        /// <summary>Height above the pad of a place on the screen, on an upright plane through the jumper that faces the viewer.</summary>
        float HeightAt(Vector2 screen, Camera cam)
        {
            Vector3 facing = Vector3.ProjectOnPlane(cam.transform.forward, Vector3.up).normalized;
            var ray = cam.ScreenPointToRay(screen);
            return new Plane(facing, transform.position).Raycast(ray, out float away) ? ray.GetPoint(away).y - transform.position.y : mission.Ring;
        }

        void Update()
        {
            shown = dragging ? mission.Ring : Mathf.SmoothDamp(shown, mission.Ring, ref speed, 0.06f);
            carriage.localPosition = Vector3.up * shown;
            float wanted = dragging ? 1f : Hovered ? 0.7f : Highlighted ? 0.45f + 0.45f * Mathf.Sin(Time.time * 5f) : 0.12f;
            heat = Mathf.MoveTowards(heat, wanted, Time.deltaTime * 5f);
            block.SetVector(GlowId, Palette.Sun.linear * (heat * 0.8f));
            hoop.SetPropertyBlock(block);
            grip.localScale = Vector3.one * (1f + 0.18f * heat);
        }
    }
}
