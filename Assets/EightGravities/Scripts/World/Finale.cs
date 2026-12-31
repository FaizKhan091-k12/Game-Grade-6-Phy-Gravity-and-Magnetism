using System;
using UnityEngine;

namespace EightGravities
{
    /// <summary>The end of the journey: eight astronauts, eight gravities, the same push-off at the same moment.</summary>
    public sealed class Finale : MonoBehaviour
    {
        [SerializeField] internal Mission mission;
        [SerializeField] internal Astronaut[] jumpers;
        [SerializeField] internal Transform[] stands;

        readonly Leap[] leaps = new Leap[Worlds.Count];

        public Leap LeapOf(int i) => leaps[i];
        public bool Running { get; private set; }

        /// <summary>True after everybody has landed at least once since the arrival.</summary>
        public bool Done { get; private set; }

        public event Action Began, TookOff, Finished;

        /// <summary>Somebody landed: the index of the world.</summary>
        public event Action<int> Landed;

        void Awake()
        {
            for (int i = 0; i < leaps.Length; i++)
            {
                int world = i;
                leaps[i] = new Leap();
                leaps[i].Landed += () => Landed?.Invoke(world);
                jumpers[i].Leap = leaps[i];
            }
            leaps[0].TookOff += () => TookOff?.Invoke();
        }

        void OnEnable() { mission.Arrived += Clear; Clear(); }
        void OnDisable() { mission.Arrived -= Clear; }

        void Clear() { Running = Done = false; foreach (var leap in leaps) leap?.Stop(); }

        public void JumpTogether()
        {
            if (mission.Place != Place.Finale || mission.Travelling || Running) return;
            Running = true;
            Done = false;
            for (int i = 0; i < leaps.Length; i++) { leaps[i].Stop(); leaps[i].Begin(mission.JumpOn(i)); }
            Began?.Invoke();
        }

        void Update()
        {
            float step = Time.deltaTime * mission.Pace;
            bool busy = false;
            for (int i = 0; i < leaps.Length; i++)
            {
                leaps[i].Advance(step);
                jumpers[i].Pace = mission.Pace;
                busy |= leaps[i].Busy;
            }
            if (!Running || busy) return;
            Running = false;
            Done = true;
            Finished?.Invoke();
        }
    }
}
