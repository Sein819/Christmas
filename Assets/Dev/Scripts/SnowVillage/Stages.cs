using UnityEngine;

namespace SnowVillage
{
    public enum Gimmick { None, IceLake, HotLamps }

    public class StageInfo
    {
        public string title, intro, rule, outro;
        public string[] memories;
        public Gimmick gimmick;
        public float radius;
        public int houses, trees, people, seed, bossHp;
        public Color sky, sun, ambient, aurora;
    }

    /// <summary>스노우볼(스테이지)의 글과 수치. 새 스노우볼은 여기에 추가한다.</summary>
    public static class Stages
    {
        static Color C(string h) { ColorUtility.TryParseHtmlString(h, out var c); return c; }
        public static readonly StageInfo[] All =
        {
            new StageInfo {
                title = "일곱 살의 첫 선물",
                intro = "할머니 방 선반에는 스노우볼이 가득해요.\n하나하나에 어느 해의 크리스마스가 담겨 있죠.\n\n그런데 할머니의 기억이 흐려지면서\n스노우볼 속 마을이 얼어붙고 있어요.\n\n작은 눈덩이가 되어, 흩어진 기억을 품어다\n광장의 트리로 데려다주세요.",
                rule = "작은 것부터 품으면 점점 커져요.\nSpace로 스노우볼을 흔들면 지붕 위 물건이 떨어지고,\n도망치는 순록도 넘어져요.",
                outro = "\"맞아, 그해엔 장갑이 빨간색이었지.\n그날 밤 마당에 작은 눈사람도 하나 만들었단다.\n이름도 지어줬는데… 뭐였더라.\"",
                memories = new[] { "빨간 장갑", "태엽 오르골", "나무 썰매" },
                gimmick = Gimmick.None, radius = 48, houses = 7, trees = 20, people = 10, seed = 7, bossHp = 3,
                sky = C("#1D2B52"), sun = C("#FFE3BE"), ambient = C("#6A80B8"), aurora = C("#46E0A8") },
            new StageInfo {
                title = "열두 살의 얼음 호수",
                intro = "두 번째 스노우볼에는 꽁꽁 언 호수가 있어요.\n\n열두 살의 할머니는 여기서 처음으로\n혼자 스케이트를 탔대요.\n넘어질 때마다 누군가 손을 잡아줬다는데,\n그게 누구였는지 기억나지 않는대요.",
                rule = "얼음 위에서는 미끄러워요.\n금이 간 얼음은 오래 머물면 깨져요. 빠르게 지나가세요!",
                outro = "\"손을 잡아준 게 누구였더라.\n장갑도 안 꼈는데 손이 참 차가웠어.\n그래도 하나도 안 무서웠지.\"",
                memories = new[] { "스케이트 한 짝", "별 모양 단추", "젖은 목도리" },
                gimmick = Gimmick.IceLake, radius = 54, houses = 7, trees = 24, people = 10, seed = 12, bossHp = 4,
                sky = C("#1C4460"), sun = C("#E4F1FF"), ambient = C("#7FAFC8"), aurora = C("#5AD8FF") },
            new StageInfo {
                title = "스무 살, 도시의 밤",
                intro = "세 번째 스노우볼은 불빛이 가득한 도시예요.\n\n스무 살의 할머니는 고향을 떠나\n처음으로 혼자 크리스마스를 보냈어요.\n창밖에는 눈이 왔고,\n누군가 창문을 똑똑 두드렸대요.",
                rule = "주황색 난로 불빛 안에서는 눈이 녹아요.\n흔들면 난로가 잠깐 꺼져요.",
                outro = "\"창문을 열었더니 아무도 없고\n창틀에 작은 눈덩이 하나가 있었어.\n…얘, 혹시 너였니?\"",
                memories = new[] { "첫 월급봉투", "낡은 전차표", "반쪽 사진" },
                gimmick = Gimmick.HotLamps, radius = 54, houses = 11, trees = 12, people = 16, seed = 20, bossHp = 5,
                sky = C("#1A1838"), sun = C("#C9CCFF"), ambient = C("#6B5F9C"), aurora = C("#FF7AB8") },
        };
    }
}
