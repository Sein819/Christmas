using System;
using UnityEngine;

namespace SnowVillage
{
    public enum WishKind { Collect, Catch, Combo, Imps, Size, Cross }

    /// <summary>들어주면 기억 조각 하나가 깨어나는 마을의 소원.</summary>
    [Serializable]
    public class Wish
    {
        public string text; public WishKind kind;
        [Tooltip("등불지기가 부탁하는 말")] public string ask;
        [Tooltip("어떻게 하는지 알려주는 짧은 설명")] public string how;
        [Tooltip("Collect일 때 모을 물건의 종류 (Item의 kind와 같은 글자)")] public string item;
        [Tooltip("개수. Size일 때는 cm")] public int count = 5;
    }

    /// <summary>스노우볼 하나의 글과 난이도. 씬의 스노우볼을 고르면 인스펙터에서 바로 고칠 수 있다.</summary>
    [Serializable]
    public class StageInfo
    {
        public string title;
        public string year;
        [Tooltip("시작 컷신 대사. 큰따옴표로 시작하면 유리 너머의 목소리")] public string[] introLines;
        [TextArea(3, 8)] public string rule;
        [Tooltip("끝 컷신 대사")] public string[] outroLines;
        public string[] memories = new string[3];
        [Tooltip("각 기억을 어떻게 얻는지 알려주는 짧은 힌트")] public string[] hints = new string[3];
        [Tooltip("순서대로 들어주면 기억이 하나씩 깨어난다")] public Wish[] wishes = { new Wish(), new Wish(), new Wish() };
        public Sprite[] icons = new Sprite[3];

        [Header("난이도")]
        [Tooltip("서리가 1초에 다가오는 거리(m)")] public float frostSpeed = .25f;
        public int impMax = 3;
        public float impEvery = 12f;
        public int bossHp = 3;

        [Header("보스")]
        public string bossName;
        [TextArea(2, 4)] public string bossHint;
        public GameObject bossPrefab;

        [Header("분위기")]
        public string music = "music_1";
        public Color sky, sun, ambient, aurora;
    }
}
