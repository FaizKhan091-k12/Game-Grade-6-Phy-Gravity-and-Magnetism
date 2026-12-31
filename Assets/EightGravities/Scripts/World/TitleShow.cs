using UnityEngine;

namespace EightGravities
{
    /// <summary>
    /// The opening picture: one jump after the other, and at the highest point of each the world is exchanged. The astronaut
    /// takes off from one planet and lands on the next.
    /// </summary>
    public sealed class TitleShow : MonoBehaviour
    {
        [SerializeField] internal Mission mission;
        [SerializeField] internal Surroundings surroundings;
        [SerializeField] internal int[] order = { 3, 5, 2, 7, 0, 1, 6, 4 };

        const float Rest = 1.5f;

        int index;
        float waited;
        bool swapped;

        public int World => order[index];

        void Update()
        {
            if (mission.Place != Place.Title || mission.Travelling) return;
            var leap = mission.Leap;
            if (!leap.Busy)
            {
                waited += Time.deltaTime;
                if (waited < Rest || leap.Now == Leap.Stage.Land) return;
                waited = 0f;
                swapped = false;
                // Strong gravity needs a stronger push, otherwise there would be no jump to look at.
                float gravity = Worlds.Get(World).Gravity;
                leap.Begin(new Jump(Mathf.Sqrt(2f * gravity * 0.95f), gravity));
            }
            else if (!swapped && leap.Now == Leap.Stage.Air && leap.Time >= leap.Jump.Duration * 0.5f)
            {
                swapped = true;
                index = (index + 1) % order.Length;
                surroundings.ShowWorld(World);
                leap.SwapAtTheTop(Worlds.Get(World).Gravity);
            }
        }
    }
}
