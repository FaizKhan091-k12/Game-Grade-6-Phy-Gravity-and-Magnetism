using UnityEngine;

namespace EightGravities
{
    /// <summary>What is known about one planet. Numbers: NASA planetary fact sheets, gravity at the surface or at the cloud tops.</summary>
    public sealed class World
    {
        public string Name, Day, Distance, Warmth, Width, Note;
        public float Gravity;
        public Color Accent;

        /// <summary>False for the gas planets, where the jump happens on a floating platform.</summary>
        public bool Ground = true;
    }

    public static class Worlds
    {
        public const int Count = 8, Earth = 2;

        static readonly World[] all =
        {
            new World { Name = "Mercury", Gravity = 3.70f, Accent = Palette.Hex("#EBCDA6"), Distance = "58 million km", Day = "176 Earth days", Warmth = "167 °C", Width = "4,879 km",
                Note = "There is no air here, so there is no wind and no sound." },
            new World { Name = "Venus", Gravity = 8.87f, Accent = Palette.Hex("#FFB347"), Distance = "108 million km", Day = "117 Earth days", Warmth = "464 °C", Width = "12,104 km",
                Note = "The hottest planet of all. Lead would melt on this ground." },
            new World { Name = "Earth", Gravity = 9.81f, Accent = Palette.Hex("#6CC4FF"), Distance = "150 million km", Day = "24 hours", Warmth = "15 °C", Width = "12,756 km",
                Note = "Home. This is the jump you know from every day." },
            new World { Name = "Mars", Gravity = 3.71f, Accent = Palette.Hex("#FF8A5C"), Distance = "228 million km", Day = "24.7 hours", Warmth = "−65 °C", Width = "6,792 km",
                Note = "Mars is much wider than Mercury, yet the gravity is almost the same." },
            new World { Name = "Jupiter", Gravity = 24.79f, Accent = Palette.Hex("#F7B48A"), Distance = "779 million km", Day = "9.9 hours", Warmth = "−110 °C", Width = "142,984 km", Ground = false,
                Note = "The strongest gravity of the eight. There is no ground, so you stand on a floating platform." },
            new World { Name = "Saturn", Gravity = 10.44f, Accent = Palette.Hex("#F9DC8C"), Distance = "1,432 million km", Day = "10.7 hours", Warmth = "−140 °C", Width = "120,536 km", Ground = false,
                Note = "Nine times as wide as Earth, but so light for its size that the gravity feels like home." },
            new World { Name = "Uranus", Gravity = 8.87f, Accent = Palette.Hex("#8EEBE6"), Distance = "2,867 million km", Day = "17.2 hours", Warmth = "−195 °C", Width = "51,118 km", Ground = false,
                Note = "This planet rolls around the Sun on its side. Its gravity is the same as on Venus." },
            new World { Name = "Neptune", Gravity = 11.15f, Accent = Palette.Hex("#8FA9FF"), Distance = "4,515 million km", Day = "16.1 hours", Warmth = "−200 °C", Width = "49,528 km", Ground = false,
                Note = "The windiest planet. Its storms reach 2,000 km/h." }
        };

        public static World Get(int index) => all[index];

        /// <summary>"2.6 × as high as on Earth", or the same for a smaller number.</summary>
        public static string AgainstEarth(int index)
        {
            float times = all[Earth].Gravity / all[index].Gravity;
            return index == Earth ? "Compare the other worlds with this jump." : times >= 1.05f ? $"That is {times:0.0} times as high as on Earth." : times > 0.92f ? "That is almost the same as on Earth." : $"On Earth it would be {1f / times:0.0} times as high.";
        }
    }
}
