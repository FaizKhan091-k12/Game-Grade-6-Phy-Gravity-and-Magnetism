using TMPro;
using UnityEngine;

namespace EightGravities
{
    /// <summary>The line of text at the top: what to do next, and what has just been measured. It also makes the right thing beat.</summary>
    public sealed class Guide : MonoBehaviour
    {
        [SerializeField] internal Mission mission;
        [SerializeField] internal Finale finale;
        [SerializeField] internal Hud hud;
        [SerializeField] internal GuessRing ring;
        [SerializeField] internal SliderControl guess;
        [SerializeField] internal TextMeshProUGUI worldText, mapText, finaleText;

        bool jumpedHere, pushChanged;
        string shown;

        void OnEnable() { mission.Arrived += OnArrived; mission.Landed += OnLanded; mission.PushChanged += OnPush; mission.LogChanged += OnLog; }
        void OnDisable() { mission.Arrived -= OnArrived; mission.Landed -= OnLanded; mission.PushChanged -= OnPush; mission.LogChanged -= OnLog; }

        void OnArrived() { jumpedHere = pushChanged = false; }
        void OnLanded() { jumpedHere = true; pushChanged = false; }
        void OnPush() => pushChanged = jumpedHere;
        void OnLog() { if (mission.MeasuredCount == 0) jumpedHere = pushChanged = false; }

        void Update()
        {
            switch (mission.Place)
            {
                case Place.World: Write(worldText, InWorld()); break;
                case Place.Map: Write(mapText, OnMap()); break;
                case Place.Finale: Write(finaleText, InFinale()); break;
            }
            bool quiet = mission.Place == Place.World && !mission.Travelling && !mission.Leap.Busy && !hud.HelpOpen, first = mission.MeasuredCount == 0;
            ring.Highlighted = guess.Highlighted = quiet && first && !mission.Guessed && !jumpedHere;
            hud.JumpHighlighted = quiet && !jumpedHere && (!first || mission.Guessed);
            hud.NextHighlighted = quiet && jumpedHere && mission.MeasuredCount <= 2;
        }

        void Write(TextMeshProUGUI label, string text)
        {
            if (shown == text) return;
            shown = label.text = text;
        }

        string InWorld()
        {
            var world = Worlds.Get(mission.World);
            var leap = mission.Leap;
            if (leap.Busy) return $"You push off with <b>{leap.Jump.Speed:0.0} m/s</b>, the same on every world. Gravity pulls you back.";
            if (pushChanged) return $"New push-off: <b>{mission.Push:0.0} m/s</b>. The log now shows every world with this push. Press <b>JUMP</b> to see it.";
            if (jumpedHere) return $"<b>{leap.Jump.Peak:0.00} m high, {leap.Jump.Duration:0.00} s in the air.</b> {Verdict()}";
            if (mission.MeasuredCount == 0)
                return mission.Guessed ? "Now press <color=#FFD23F><b>JUMP</b></color> and see how high you really get." : "How high will you jump here? Pull the <color=#FFD23F><b>yellow ring</b></color> to your guess.";
            return world.Note + (mission.Measured(mission.World) ? "" : " Your guess?");
        }

        string Verdict()
        {
            float miss = mission.Miss(mission.World);
            if (float.IsNaN(miss)) return Worlds.AgainstEarth(mission.World);
            return Mathf.Abs(miss) <= Mission.SpotOn ? "<color=#7BE0A3><b>Your guess was spot on!</b></color>" : $"Your guess was {Mathf.Abs(miss):0.00} m too {(miss > 0f ? "high" : "low")}. {Worlds.AgainstEarth(mission.World)}";
        }

        string OnMap() => mission.Complete ? "All eight worlds are measured. Time for the finale!"
            : mission.MeasuredCount == 0 ? "Press a planet to look closer, then land there and jump." : $"{mission.MeasuredCount} of 8 worlds measured. Where to next?";

        string InFinale() => finale.Running ? "The same push-off everywhere. Watch who comes down first."
            : finale.Done ? "Jupiter came down first, Mercury last. Only the gravity was different." : $"All eight push off with <b>{mission.Push:0.0} m/s</b> at the same moment. Who will land first?";
    }
}
