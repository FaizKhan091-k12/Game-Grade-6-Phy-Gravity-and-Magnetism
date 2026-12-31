using System;
using UnityEngine;

namespace EightGravities
{
    /// <summary>A jump straight up without air: the push-off speed and the gravity decide everything.</summary>
    public readonly struct Jump
    {
        public readonly float Speed, Gravity;

        public Jump(float speed, float gravity) { Speed = speed; Gravity = gravity; }

        /// <summary>h = v² / 2g</summary>
        public float Peak => Speed * Speed / (2f * Gravity);

        /// <summary>t = 2v / g</summary>
        public float Duration => 2f * Speed / Gravity;

        public float HeightAt(float time) => Mathf.Max(0f, Speed * time - 0.5f * Gravity * time * time);
    }

    /// <summary>
    /// The course of one jump: bend the knees, push off, fly, land. The push-off brings the hips from the lowest point to
    /// exactly the take-off speed, so nothing jerks when the boots leave the ground.
    /// </summary>
    public sealed class Leap
    {
        public enum Stage { Rest, Bend, Push, Air, Land }

        public const float BendTime = 0.45f, Depth = 0.30f, LandTime = 1.0f;

        public Stage Now { get; private set; }
        public float Time { get; private set; }
        public Jump Jump { get; private set; }

        public event Action TookOff, Landed;

        /// <summary>Boots above the ground, in metres.</summary>
        public float Height => Now == Stage.Air ? Jump.HeightAt(Time) : 0f;
        public bool Busy => Now == Stage.Bend || Now == Stage.Push || Now == Stage.Air;
        public float PushTime => 2f * Depth / Jump.Speed;

        public bool Begin(Jump jump)
        {
            if (Busy) return false;
            Jump = jump;
            Enter(Stage.Bend, 0f);
            return true;
        }

        /// <summary>At the highest point the jumper stands still for a moment, so the gravity can be exchanged there without a jerk.</summary>
        public void SwapAtTheTop(float gravity)
        {
            Jump = new Jump(Mathf.Sqrt(2f * gravity * Jump.Peak), gravity);
            Time = Jump.Speed / gravity;
        }

        public void Stop() => Enter(Stage.Rest, 0f);

        void Enter(Stage stage, float time) { Now = stage; Time = time; }

        public void Advance(float seconds)
        {
            Time += seconds;
            if (Now == Stage.Bend && Time >= BendTime) Enter(Stage.Push, Time - BendTime);
            if (Now == Stage.Push && Time >= PushTime) { Enter(Stage.Air, Time - PushTime); TookOff?.Invoke(); }
            if (Now == Stage.Air && Time >= Jump.Duration) { Enter(Stage.Land, Time - Jump.Duration); Landed?.Invoke(); }
            if (Now == Stage.Land && Time >= LandTime) Enter(Stage.Rest, 0f);
        }
    }
}
