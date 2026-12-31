using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace EightGravities
{
    /// <summary>Labels that belong to places in the picture: the guess, the live height, the results, the planets and the eight jumpers.</summary>
    [DefaultExecutionOrder(40)]
    public sealed class Tags : MonoBehaviour
    {
        [SerializeField] internal Mission mission;
        [SerializeField] internal Cameraman cameraman;
        [SerializeField] internal GuessRing ring;
        [SerializeField] internal Curves curves;
        [SerializeField] internal StarMap map;
        [SerializeField] internal Finale finale;
        [SerializeField] internal Hud hud;
        [SerializeField] internal CanvasGroup worldLayer, mapLayer, finaleLayer;
        [SerializeField] internal RectTransform guess, live, peak, end;
        [SerializeField] internal TextMeshProUGUI guessText, liveText, peakText, endText;
        [SerializeField] internal RectTransform[] planets, stands;
        [SerializeField] internal TextMeshProUGUI[] planetNotes, standHeights;
        [SerializeField] internal Image[] planetTicks;

        RectTransform canvas;
        readonly int[] shown = new int[Worlds.Count];
        int shownGuess = -1, shownLive = -1;

        void Awake() => canvas = (RectTransform)GetComponentInParent<Canvas>().rootCanvas.transform;
        void OnEnable() { mission.LogChanged += Write; mission.PushChanged += Write; mission.Arrived += Write; Write(); }
        void OnDisable() { mission.LogChanged -= Write; mission.PushChanged -= Write; mission.Arrived -= Write; }

        void Write()
        {
            for (int i = 0; i < Worlds.Count; i++)
            {
                bool known = mission.Measured(i);
                planetTicks[i].enabled = known;
                planetNotes[i].text = known ? $"jump {mission.JumpOn(i).Peak:0.00} m" : "";
                shown[i] = -1;
            }
        }

        bool Put(RectTransform tag, Vector3 world, Vector2 offset)
        {
            Vector3 view = cameraman.Camera.WorldToViewportPoint(world);
            Vector2 at = new Vector2((view.x - 0.5f) * canvas.rect.width, (view.y - 0.5f) * canvas.rect.height) + offset;
            tag.anchoredPosition = at;
            return view.z > 0f;
        }

        static void Fade(CanvasGroup group, bool visible) => group.alpha = Mathf.MoveTowards(group.alpha, visible ? 1f : 0f, Time.unscaledDeltaTime * 6f);

        void LateUpdate()
        {
            bool still = !mission.Travelling;
            Fade(worldLayer, mission.Place == Place.World);
            Fade(mapLayer, mission.Place == Place.Map);
            Fade(finaleLayer, mission.Place == Place.Finale);
            switch (mission.Place)
            {
                case Place.World: InWorld(); break;
                case Place.Map: OnMap(still); break;
                case Place.Finale: InFinale(); break;
            }
        }

        void InWorld()
        {
            var leap = mission.Leap;
            int cm = Mathf.RoundToInt(mission.Ring * 100f);
            if (cm != shownGuess) { shownGuess = cm; guessText.text = $"{mission.Ring:0.00} m"; }
            Put(guess, ring.Grip, new Vector2(-104f, 0f));

            bool air = leap.Now == Leap.Stage.Air;
            live.gameObject.SetActive(air);
            if (air)
            {
                int now = Mathf.RoundToInt(leap.Height * 100f);
                if (now != shownLive) { shownLive = now; liveText.text = $"{leap.Height:0.00} m"; }
                Put(live, curves.PlaceAt(leap.Jump, leap.Time), new Vector2(82f, -6f));
            }
            bool results = curves.PeakVisible && !air;
            peak.gameObject.SetActive(results);
            end.gameObject.SetActive(results);
            if (!results) return;
            peakText.text = $"{leap.Jump.Peak:0.00} m";
            endText.text = $"{leap.Jump.Duration:0.00} s";
            Put(peak, curves.PeakPlace, new Vector2(0f, 34f));
            Put(end, curves.PlaceAt(leap.Jump, leap.Jump.Duration), new Vector2(74f, 22f));
            // A long flight ends near the log; the label stays beside it.
            float edge = (hud.FreeArea.xMax - 0.5f) * canvas.rect.width - end.rect.width * 0.5f;
            if (end.anchoredPosition.x > edge) end.anchoredPosition = new Vector2(edge, end.anchoredPosition.y + 14f);
        }

        void OnMap(bool still)
        {
            for (int i = 0; i < planets.Length; i++)
            {
                // While one planet is picked, the names of the others only get in the way.
                bool show = mission.Chosen < 0;
                planets[i].gameObject.SetActive(show);
                if (show) Put(planets[i], map.PlaceOf(i) + Vector3.down * map.RadiusOf(i) * (i == 6 ? 1.95f : 1f), new Vector2(0f, i == 5 ? -66f : -40f));
            }
        }

        void InFinale()
        {
            for (int i = 0; i < stands.Length; i++)
            {
                Put(stands[i], finale.stands[i].position, new Vector2(0f, -74f));
                var leap = finale.LeapOf(i);
                bool down = leap.Now == Leap.Stage.Land || leap.Now == Leap.Stage.Rest && finale.Done || leap.Now == Leap.Stage.Rest && finale.Running;
                bool top = down || leap.Now == Leap.Stage.Air && leap.Time > leap.Jump.Duration * 0.5f;
                int cm = leap.Now == Leap.Stage.Air && !top ? Mathf.RoundToInt(leap.Height * 100f) : top ? Mathf.RoundToInt(leap.Jump.Peak * 100f) : -2;
                if (cm == shown[i]) continue;
                shown[i] = cm;
                standHeights[i].text = cm == -2 ? "– m" : $"{cm / 100f:0.00} m";
                standHeights[i].color = down ? Palette.Sun : Palette.Cream;
            }
        }
    }
}
