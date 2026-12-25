using UnityEngine;

namespace SnowVillage
{
    /// <summary>대왕 물고기의 숨구멍. 위로 뛰어 내려찍으면 눈이 덮이고, 한 번 더 찍으면 꽁꽁 얼어 다시는 뚫리지 않는다. 물고기는 눈만 덮인 구멍을 밑에서 두드려 뚫는다.</summary>
    public class IceHole : MonoBehaviour
    {
        public GameObject water; public Transform cap;
        /// <summary>0 = 뚫림, 1 = 눈만 덮임(두드리면 뚫린다), 2 = 꽁꽁 얾(영영 막힘).</summary>
        public int Level { get; private set; }
        public bool Plugged => Level >= 2;
        public float Size { get; private set; } = 2.6f;
        /// <summary>물고기가 밑에서 두드리는 중.</summary>
        public bool Knocked { get; set; }
        float grow;
        public void Open(float size) { Size = size; transform.localScale = Vector3.one * (size / 2.6f); Level = 0; grow = 0f; Look(); }
        void Look() { water.SetActive(Level < 2); cap.gameObject.SetActive(Level > 0); }
        public void Plug() { Level = Mathf.Min(2, Level + 1); grow = 0f; Look(); Game.I.Burst(transform.position + Vector3.up * .5f, 60, false); }
        public void Break() { Level = 0; Knocked = false; Look(); Game.I.Burst(transform.position + Vector3.up * .5f, 60, true); }
        void Update()
        {
            if (Level == 0) return; grow = Mathf.MoveTowards(grow, 1f, Time.deltaTime * 5f); float k = (Level == 1 ? .72f : 1f) + (1f - grow) * .4f, tall = Level == 1 ? .45f : 1.25f;
            cap.localScale = new Vector3(k, tall * grow * (Knocked ? 1.15f + .25f * Mathf.Abs(Mathf.Sin(Time.time * 16f)) : 1f), k); cap.localPosition = Knocked ? new Vector3(Random.Range(-.08f, .08f), Mathf.Abs(Mathf.Sin(Time.time * 16f)) * .18f, Random.Range(-.08f, .08f)) : Vector3.zero;
        }
    }
}
