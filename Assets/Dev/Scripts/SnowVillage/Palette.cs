using UnityEngine;

namespace SnowVillage
{
    /// <summary>모형에 칠하는 물감 칸. G로 시작하면 빛나는 색.</summary>
    public enum Sw
    {
        Snow, SnowShade, Ice, Night, Ink, Red, Green, Pine, Wood, WoodDark, Cream, Brick, Blue, Orange, Gold, Skin, Steel, Pink, Cocoa, Stone, Teal, Plum,
        GGold, GRed, GOrange, GCream, GBlue, GGreen
    }

    /// <summary>게임의 모든 색은 여기서만 가져온다.</summary>
    public static class Palette
    {
        static Color Hex(string h) { ColorUtility.TryParseHtmlString(h, out var c); return c; }
        static readonly string[] hex =
        {
            "#EEF4FB", "#B9CDE6", "#8CC8E8", "#18243F", "#141B33", "#D2434A", "#3B9364", "#22634A", "#9A6642", "#5E3B28", "#F6E6C8", "#B8654C", "#4F8FD9", "#F08A3C",
            "#F2BE4A", "#F4C9A5", "#66758F", "#E8A0A8", "#7A4A33", "#8C94A6", "#3E9AA0", "#7A4E86",
            "#FFC552", "#FF5A50", "#FF8A34", "#FFE9BE", "#6CC4FF", "#7CF0A8"
        };
        public static int Count => hex.Length;
        public static Color Of(Sw s) => Hex(hex[(int)s]);
        public static bool Glows(Sw s) => s >= Sw.GGold;
        public static Vector2 Uv(Sw s) => new Vector2(((int)s + .5f) / 32f, .5f);

        public static readonly Color Snow = Hex("#EEF4FB"), SnowShade = Hex("#B9CDE6"), Ice = Hex("#8CC8E8"), Ink = Hex("#141B33"),
            Red = Hex("#D2434A"), Orange = Hex("#F08A3C"), Gold = Hex("#FFD06A"), Cream = Hex("#FFF1D6"), Brown = Hex("#4A2A1C"), Wood = Hex("#9A6642");
    }
}
