using UnityEngine;

namespace SnowVillage
{
    /// <summary>불덩이가 떨어진 자리에 잠깐 남는 불.</summary>
    public class Puddle : MonoBehaviour
    {
        public float life = 4.5f, size = 2.3f; float t;
        void Update()
        {
            t += Time.deltaTime; float k = Mathf.Min(1f, t * 5f) * Mathf.Clamp01((life - t) * 2f); transform.localScale = Vector3.one * k;
            var b = Game.I.Ball; var d = b.Pos - transform.position; d.y = 0;
            if (Game.I.WorldLive && k > .5f && b.Grounded && d.magnitude < size + b.Radius * .3f) { b.Melt(.2f, Time.deltaTime); Game.I.Hud.Warn("불을 밟았어요!"); }
            if (t > life) Destroy(gameObject);
        }
        public void PutOut() => t = Mathf.Max(t, life - .3f);
    }
}
