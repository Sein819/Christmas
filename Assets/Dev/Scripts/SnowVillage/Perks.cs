using UnityEngine;

namespace SnowVillage
{
    public enum Perk { Magnet, Thick, Glitter, Carrot, Spring }

    /// <summary>스노우볼을 되찾을 때마다 하나씩 고르는 할머니의 선물.</summary>
    public static class Perks
    {
        public static readonly string[] Names = { "자석 목도리", "두툼한 눈옷", "반짝이 가루", "당근 하나 더", "용수철 코" };
        public static readonly string[] Texts =
        {
            "가까이 있는 작은 물건이\n저절로 굴러와요", "맞거나 녹을 때\n눈이 절반만 깎여요", "흔들기에 쓰는\n눈가루가 더 많이 모여요", "목숨이 되는 당근이\n하나 늘어나요", "돌진을 거의 두 배\n자주 쓸 수 있어요"
        };
        const string Key = "SnowVillage.Perks";
        public static int Mask { get => PlayerPrefs.GetInt(Key, 0); set => PlayerPrefs.SetInt(Key, value); }
        public static bool Has(Perk p) => (Mask & (1 << (int)p)) != 0;
        public static void Give(Perk p) => Mask |= 1 << (int)p;
    }

    /// <summary>진행 기록.</summary>
    public static class Save
    {
        const string Open = "SnowVillage.Unlocked2", Stars = "SnowVillage.Stars.";
        public static int Unlocked { get => PlayerPrefs.GetInt(Open, 0); set => PlayerPrefs.SetInt(Open, value); }
        /// <summary>눈꽃 3개를 비트로 저장. 0이면 아직 못 깬 것.</summary>
        public static int GetStars(int stage) => PlayerPrefs.GetInt(Stars + stage, 0);
        public static void AddStars(int stage, int bits) => PlayerPrefs.SetInt(Stars + stage, GetStars(stage) | bits);
        public static void Clear() { PlayerPrefs.DeleteKey(Open); PlayerPrefs.DeleteKey("SnowVillage.Perks"); for (int i = 0; i < 8; i++) PlayerPrefs.DeleteKey(Stars + i); }
    }
}
