using UnityEngine;

namespace SnowVillage
{
    /// <summary>플레이 중 새로 만들어 내는 것들의 원본 모음. (Assets/Dev/GameAssets.asset)</summary>
    public class GameAssets : ScriptableObject
    {
        [Header("흔들면 하늘에서 떨어지는 것")]
        public GameObject[] candies;
        public GameObject[] gifts;
        [Header("위험한 것")]
        public GameObject imp;
        public GameObject projectile;
        public GameObject puddle;
        [Header("컷신과 기억")]
        public GameObject snowman;
        [Tooltip("아직 녹지 않은 기억을 감싸는 얼음")] public GameObject iceShell;
        [Header("영어 번역표 (ko, en)")]
        public TextAsset texts;
        [Header("소리")]
        public AudioClip[] clips;
    }
}
