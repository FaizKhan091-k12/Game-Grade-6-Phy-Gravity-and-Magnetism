using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace EightGravities
{
    /// <summary>
    /// Fits whatever matters now into the part of the screen that the panels leave free: the jumper and the curve, the eight
    /// planets or the picked one, or all eight jumpers. The player can turn and zoom.
    /// </summary>
    [RequireComponent(typeof(Camera))]
    [DefaultExecutionOrder(20)]
    public sealed class Cameraman : MonoBehaviour
    {
        [SerializeField] internal Mission mission;
        [SerializeField] internal Hud hud;
        [SerializeField] internal StarMap map;

        [Header("Yaw and pitch at the start")]
        [SerializeField] internal Vector2 worldTurn = new Vector2(9f, 3f);
        [SerializeField] internal Vector2 titleTurn = new Vector2(-31f, 2.5f);
        [SerializeField] internal Vector2 finaleTurn = new Vector2(0f, 6f);

        [Header("Limits")]
        [SerializeField] internal Vector2 yawLimit = new Vector2(-58f, 58f);
        [SerializeField] internal Vector2 pitchLimit = new Vector2(0.5f, 42f);
        [SerializeField] internal Vector2 zoomLimit = new Vector2(0.45f, 1.5f);

        readonly List<Vector3> points = new List<Vector3>();
        Camera cam;
        UniversalRenderPipelineAsset pipeline;
        float shadowDistance;
        Vector2 turn, turnNow, turnSpeed, lensNow, lensSpeed;
        Vector3 focusNow, focusSpeed;
        float zoom = 1f, distanceNow, distanceSpeed, smooth = 0.5f, shake;
        bool jump = true; // the next frame goes to the new place at once

        public Camera Camera => cam != null ? cam : cam = GetComponent<Camera>();

        void Awake()
        {
            cam = GetComponent<Camera>();
            pipeline = GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset;
            if (pipeline != null) shadowDistance = pipeline.shadowDistance;
            turn = titleTurn;
        }

        void OnEnable() { mission.Arrived += OnArrived; mission.ChosenChanged += OnChosen; mission.Landed += OnLanded; }

        void OnDisable()
        {
            mission.Arrived -= OnArrived; mission.ChosenChanged -= OnChosen; mission.Landed -= OnLanded;
            if (pipeline != null) pipeline.shadowDistance = shadowDistance; // the asset must not keep a value from play mode
        }

        void OnArrived()
        {
            turn = mission.Place == Place.World ? worldTurn : mission.Place == Place.Finale ? finaleTurn : Vector2.zero;
            zoom = 1f;
            jump = true;
        }

        void OnChosen() { smooth = 0.42f; zoom = 1f; }

        // Strong gravity does not land harder (the speed is the same everywhere), so the knock is the same too.
        void OnLanded() { if (mission.Place == Place.World) shake = 0.05f; }

        /// <summary>Turns the view by a drag measured in screen heights.</summary>
        public void Orbit(Vector2 drag)
        {
            smooth = 0.1f;
            bool flat = mission.Place == Place.Map; // the map is a chart, it only tilts a little
            Vector2 yaw = flat ? new Vector2(-16f, 16f) : mission.Place == Place.Finale ? new Vector2(-34f, 34f) : yawLimit, pitch = flat ? new Vector2(-12f, 12f) : pitchLimit;
            turn.x = Mathf.Clamp(turn.x + drag.x * 110f, yaw.x, yaw.y);
            turn.y = Mathf.Clamp(turn.y - drag.y * 70f, pitch.x, pitch.y);
        }

        public void Zoom(float factor)
        {
            smooth = 0.14f;
            zoom = Mathf.Clamp(zoom * factor, zoomLimit.x, zoomLimit.y);
        }

        // ------------------------------------------------------------------ framing

        /// <summary>Everything that has to be in the picture. Returns the share of the free area to leave empty.</summary>
        float CollectPoints()
        {
            points.Clear();
            switch (mission.Place)
            {
                case Place.Title:
                    Box(-0.9f, 0.9f, -0.15f, 2.75f, -0.5f, 0.5f);
                    return 1.02f;
                case Place.World:
                    float highest = mission.Leap.Now == Leap.Stage.Rest ? 0f : mission.Leap.Jump.Peak;
                    // The width is the same on every world, so that the curves can be compared.
                    Box(-2.05f, Curves.Start + mission.JumpOn(0).Duration * Curves.MetresPerSecond + 0.45f, -0.30f, Mathf.Max(2.62f, highest + 1.95f), -0.3f, 0.3f);
                    return 1.03f;
                case Place.Finale:
                    Box(-9.35f, 9.35f, -0.9f, 6.0f, -0.6f, 0.6f);
                    return 1.02f;
                default:
                    int i = mission.Chosen;
                    if (i < 0) { Box(-7.9f, 13.6f, -4.1f, 4.1f, 0f, 0f); return 1f; }
                    Vector3 at = map.PlaceOf(i);
                    float r = map.RadiusOf(i) * (i == 5 ? 2.9f : 2.1f);
                    Box(at.x - r, at.x + r, at.y - r, at.y + r, at.z, at.z);
                    return 1f;
            }
        }

        void Box(float x0, float x1, float y0, float y1, float z0, float z1)
        {
            for (int i = 0; i < 8; i++) points.Add(new Vector3((i & 1) == 0 ? x0 : x1, (i & 2) == 0 ? y0 : y1, (i & 4) == 0 ? z0 : z1));
        }

        /// <summary>Finds focus and distance so that all points lie inside the free part of the screen.</summary>
        void Fit(Quaternion rotation, Rect area, float margin, out Vector3 focus, out float distance)
        {
            Vector3 right = rotation * Vector3.right, up = rotation * Vector3.up, forward = rotation * Vector3.forward;
            float tanY = Mathf.Tan(cam.fieldOfView * 0.5f * Mathf.Deg2Rad), tanX = tanY * cam.aspect;
            float halfX = area.width / margin, halfY = area.height / margin; // the screen reaches from -1 to 1
            Vector2 centre = area.center * 2f - Vector2.one;

            focus = Vector3.zero;
            foreach (var p in points) focus += p / points.Count;
            distance = 10f;
            for (int step = 0; step < 14; step++)
            {
                float minX = float.MaxValue, maxX = float.MinValue, minY = float.MaxValue, maxY = float.MinValue;
                foreach (var p in points)
                {
                    Vector3 to = p - focus;
                    float depth = Mathf.Max(distance + Vector3.Dot(forward, to), distance * 0.2f);
                    float x = (Vector3.Dot(right, to) + centre.x * tanX * distance) / (depth * tanX) - centre.x;
                    float y = (Vector3.Dot(up, to) + centre.y * tanY * distance) / (depth * tanY) - centre.y;
                    minX = Mathf.Min(minX, x); maxX = Mathf.Max(maxX, x);
                    minY = Mathf.Min(minY, y); maxY = Mathf.Max(maxY, y);
                }
                focus += right * ((minX + maxX) * 0.5f * tanX * distance) + up * ((minY + maxY) * 0.5f * tanY * distance);
                distance *= Mathf.Clamp(Mathf.Max((maxX - minX) * 0.5f / halfX, (maxY - minY) * 0.5f / halfY), 0.4f, 2.5f);
            }
        }

        /// <summary>The jumper beside the words of the title screen.</summary>
        static readonly Rect TitleArea = new Rect(0.50f, 0.10f, 0.46f, 0.82f);

        void LateUpdate()
        {
            bool title = mission.Place == Place.Title;
            Vector2 wanted = turn;
            if (title) wanted.x += Mathf.Sin(Time.time * 0.17f) * 7f;

            Rect area = title ? TitleArea : hud.FreeArea;
            float margin = CollectPoints();
            Fit(Quaternion.Euler(wanted.y, wanted.x, 0f), area, margin, out var focus, out float distance);
            Vector2 lens = area.center * 2f - Vector2.one;
            distance *= zoom;

            // A strong jump may leave the picture at the top, so the view follows quickly.
            float follow = mission.Place == Place.World && mission.Leap.Busy ? 0.22f : smooth;
            if (jump)
            {
                jump = false;
                (turnNow, focusNow, distanceNow, lensNow) = (wanted, focus, Mathf.Log(distance * (title ? 1f : 1.16f)), lens);
                turnSpeed = lensSpeed = Vector2.zero; focusSpeed = Vector3.zero; distanceSpeed = 0f;
                smooth = 0.5f;
            }
            turnNow = Vector2.SmoothDamp(turnNow, wanted, ref turnSpeed, smooth);
            focusNow = Vector3.SmoothDamp(focusNow, focus, ref focusSpeed, follow);
            distanceNow = Mathf.SmoothDamp(distanceNow, Mathf.Log(distance), ref distanceSpeed, follow);
            lensNow = Vector2.SmoothDamp(lensNow, lens, ref lensSpeed, smooth);
            shake = Mathf.MoveTowards(shake, 0f, Time.deltaTime * 0.16f);
            PlaceCamera(Mathf.Exp(distanceNow));
        }

        void PlaceCamera(float distance)
        {
            Quaternion rotation = Quaternion.Euler(turnNow.y, turnNow.x, 0f);
            float tanY = Mathf.Tan(cam.fieldOfView * 0.5f * Mathf.Deg2Rad), tanX = tanY * cam.aspect;
            Vector3 position = focusNow - rotation * new Vector3(lensNow.x * tanX * distance, lensNow.y * tanY * distance, distance);
            position += Random.insideUnitSphere * (shake * distance * 0.04f);
            if (mission.Place != Place.Map) position.y = Mathf.Max(position.y, 0.42f);
            transform.SetPositionAndRotation(position, rotation);
            if (pipeline != null) pipeline.shadowDistance = Mathf.Clamp(distance + 14f, 18f, 60f);
        }
    }
}
