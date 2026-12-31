using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace EightGravities
{
    /// <summary>One line for each world. A press on a line travels there.</summary>
    public sealed class FlightLog : MonoBehaviour
    {
        [Serializable]
        public sealed class Row
        {
            public Button button;
            public Image back, dot;
            public TextMeshProUGUI name, gravity, height, time;
        }

        [SerializeField] internal Mission mission;
        [SerializeField] internal Row[] rows;
        [SerializeField] internal TextMeshProUGUI foot;

        void Awake()
        {
            for (int i = 0; i < rows.Length; i++) { int world = i; rows[i].button.onClick.AddListener(() => mission.Travel(world)); }
        }

        void OnEnable() { mission.LogChanged += Write; mission.PushChanged += Write; mission.Arrived += Write; Write(); }
        void OnDisable() { mission.LogChanged -= Write; mission.PushChanged -= Write; mission.Arrived -= Write; }

        void Write()
        {
            for (int i = 0; i < rows.Length; i++)
            {
                var row = rows[i];
                bool here = i == mission.World, known = mission.Measured(i);
                var jump = mission.JumpOn(i);
                row.back.color = here ? Palette.Line : Palette.Dusk;
                row.dot.color = Worlds.Get(i).Accent.Alpha(known || here ? 1f : 0.45f);
                row.name.color = known || here ? Palette.Cream : Palette.Muted;
                row.gravity.text = known ? $"{jump.Gravity:0.00}" : "–";
                row.height.text = known ? $"{jump.Peak:0.00}" : "–";
                row.time.text = known ? $"{jump.Duration:0.00}" : "–";
                foreach (var cell in new[] { row.gravity, row.height, row.time }) cell.color = known ? Palette.Cream : Palette.Muted;
            }
            foot.text = $"{mission.MeasuredCount} of 8 worlds. All with a push-off of <nobr><color=#FF7B61>{mission.Push:0.0} m/s</color></nobr>.";
        }
    }
}
