using System;
using UnityEngine;

namespace EightGravities
{
    public enum Place { Title, Map, World, Finale }

    /// <summary>
    /// Owns the journey: where the astronaut is, the push-off, the guess and what has been measured.
    /// It is the single door through which input changes anything. Everything else only reads and listens.
    /// </summary>
    [DefaultExecutionOrder(-50)]
    public sealed class Mission : MonoBehaviour
    {
        public const float SlowPace = 0.25f, NormalPush = 3f, PushStep = 0.1f, RingTop = 2.5f, SpotOn = 0.03f;
        // Not up to 4: with 4 m/s the height in metres and the time in seconds are the same number on every world, which looks like a mistake.
        public static readonly Vector2 PushRange = new Vector2(2f, 3.8f);

        readonly bool[] measured = new bool[Worlds.Count];
        readonly float[] misses = new float[Worlds.Count];

        public Place Place { get; private set; } = Place.Title;
        public int World { get; private set; }

        /// <summary>The planet that is picked on the map, or -1.</summary>
        public int Chosen { get; private set; } = -1;

        public float Push { get; private set; } = NormalPush;
        public float Pace { get; private set; } = 1f;

        /// <summary>Height of the yellow ring: the guess of the player.</summary>
        public float Ring { get; private set; } = 0.5f;
        public bool Guessed { get; private set; }

        /// <summary>The jump in the current world.</summary>
        public Leap Leap { get; } = new Leap();

        /// <summary>True while the picture changes from one place to the next.</summary>
        public bool Travelling { get; private set; }
        public (Place place, int world) Next { get; private set; }

        public int MeasuredCount { get; private set; }
        public bool Complete => MeasuredCount == Worlds.Count;
        public bool Measured(int world) => measured[world];

        /// <summary>How far the last guess in this world was off, or NaN. Positive: too high.</summary>
        public float Miss(int world) => misses[world];
        public Jump JumpOn(int world) => new Jump(Push, Worlds.Get(world).Gravity);

        public event Action Departing, Arrived, ChosenChanged, PushChanged, RingChanged, PaceChanged, JumpBegan, TookOff, Landed, LogChanged, Restarted;

        void Awake()
        {
            ForgetMisses();
            Leap.TookOff += () => TookOff?.Invoke();
            Leap.Landed += OnLanded;
        }

        void ForgetMisses() { for (int i = 0; i < misses.Length; i++) misses[i] = float.NaN; }

        // ------------------------------------------------------------------ travelling

        public void Begin() { if (Place == Place.Title) Go(Place.Map, World); }
        public void OpenMap() { if (Place == Place.World || Place == Place.Finale) Go(Place.Map, World); }
        public void OpenFinale() { if (Complete) Go(Place.Finale, World); }
        public void Travel(int world) { if (Place != Place.World || world != World) Go(Place.World, world); }

        /// <summary>The next world without a measurement, in the order from the Sun; -1 when all are done.</summary>
        public int NextOpen
        {
            get
            {
                for (int i = 1; i <= Worlds.Count; i++) { int w = (World + i) % Worlds.Count; if (!measured[w]) return w; }
                return -1;
            }
        }

        void Go(Place place, int world)
        {
            if (Travelling || Leap.Busy && Place != Place.Title) return; // the astronaut of the title is always jumping
            Travelling = true;
            Next = (place, world);
            Departing?.Invoke();
        }

        /// <summary>Called by the shutter while nothing can be seen.</summary>
        internal void Arrive()
        {
            (Place, World) = Next;
            Chosen = -1;
            Guessed = false;
            Leap.Stop();
            Arrived?.Invoke();
            ChosenChanged?.Invoke();
        }

        internal void Settle() => Travelling = false;

        /// <summary>Picks a planet on the map, or lets go of it with -1.</summary>
        public void Choose(int world)
        {
            if (Place != Place.Map || Travelling || Chosen == world) return;
            Chosen = world;
            ChosenChanged?.Invoke();
        }

        // ------------------------------------------------------------------ jumping

        public void SetPush(float speed)
        {
            speed = Mathf.Clamp(Mathf.Round(speed / PushStep) * PushStep, PushRange.x, PushRange.y);
            if (Mathf.Abs(speed - Push) < 0.01f || Leap.Busy) return;
            Push = speed;
            PushChanged?.Invoke();
        }

        public void SetRing(float height)
        {
            height = Mathf.Clamp(Mathf.Round(height * 100f) / 100f, 0f, RingTop);
            if (Mathf.Approximately(height, Ring) || Leap.Busy) return;
            Ring = height;
            Guessed = true;
            RingChanged?.Invoke();
        }

        public void SetPace(bool slow)
        {
            Pace = slow ? SlowPace : 1f;
            PaceChanged?.Invoke();
        }

        public void StartJump()
        {
            if (Place != Place.World || Travelling || !Leap.Begin(JumpOn(World))) return;
            JumpBegan?.Invoke();
        }

        void OnLanded()
        {
            if (Place == Place.World) // the jumps of the title screen are only for show
            {
                misses[World] = Guessed ? Ring - Leap.Jump.Peak : float.NaN;
                if (!measured[World]) { measured[World] = true; MeasuredCount++; }
                LogChanged?.Invoke();
            }
            Landed?.Invoke();
        }

        /// <summary>A new journey: nothing measured, back on the map.</summary>
        public void Restart()
        {
            if (Place == Place.Title || Travelling) return;
            Leap.Stop();
            Array.Clear(measured, 0, measured.Length);
            ForgetMisses();
            MeasuredCount = 0;
            Push = NormalPush;
            Ring = 0.5f;
            Guessed = false;
            SetPace(false);
            PushChanged?.Invoke();
            RingChanged?.Invoke();
            LogChanged?.Invoke();
            Restarted?.Invoke();
            if (Place != Place.Map) Go(Place.Map, 0); else Choose(-1);
        }

        void Update() => Leap.Advance(Time.deltaTime * Pace);
    }
}
