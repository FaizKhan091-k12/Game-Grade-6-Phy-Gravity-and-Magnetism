using UnityEngine;

namespace EightGravities
{
    /// <summary>
    /// The only place where interface colours are defined.
    /// Style: a printed space poster of the 1970s. Night-blue panels, cream letters, yellow for "press here";
    /// every world brings its own colour, see <see cref="Worlds"/>.
    /// </summary>
    public static class Palette
    {
        public static readonly Color Night = Hex("#17132B");
        public static readonly Color Dusk = Hex("#2C2548");
        public static readonly Color Line = Hex("#473E6B");
        public static readonly Color Cream = Hex("#FFF8EA");
        public static readonly Color Muted = Hex("#C3BAD9");
        public static readonly Color Sun = Hex("#FFD23F");
        public static readonly Color Leaf = Hex("#7BE0A3");
        public static readonly Color Coral = Hex("#FF7B61");

        public static Color Alpha(this Color c, float a) => new Color(c.r, c.g, c.b, a);
        public static Color Glow(this Color c, float intensity) => new Color(c.r * intensity, c.g * intensity, c.b * intensity, c.a);
        public static Color Hex(string hex) => ColorUtility.TryParseHtmlString(hex, out var c) ? c : Color.magenta;
    }
}
