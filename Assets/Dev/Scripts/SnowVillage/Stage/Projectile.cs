using UnityEngine;

namespace SnowVillage
{
    /// <summary>포물선으로 날아와 표시된 자리에 떨어진다. 불덩이면 웅덩이를 남긴다.</summary>
    public class Projectile : MonoBehaviour
    {
        public GameObject fireLook, snowLook; public Transform marker; public float blast = 2.4f;
        Vector3 from, to; float t, time; bool fire; Snowball ball;
        public void Throw(Vector3 a, Vector3 b, float flight, bool isFire, float size, Snowball target)
        {
            from = a; to = b; to.y = 0; time = flight; fire = isFire; ball = target; blast *= size;
            fireLook.SetActive(fire); snowLook.SetActive(!fire); fireLook.transform.localScale = snowLook.transform.localScale = Vector3.one * size;
            marker.SetParent(transform.parent, true); marker.position = to + Vector3.up * .07f; marker.localScale = new Vector3(blast * 2f, 1f, blast * 2f);
        }
        void Update()
        {
            t += Time.deltaTime / time; var p = Vector3.Lerp(from, to, t); p.y = Mathf.Lerp(from.y, .4f, t) + Mathf.Sin(t * Mathf.PI) * 9f; transform.position = p; transform.Rotate(300f * Time.deltaTime, 200f * Time.deltaTime, 0);
            if (t < 1f) return;
            var gm = Game.I; gm.Burst(to + Vector3.up * .4f, 24, !fire); gm.Kick(.35f); Sfx.Play(fire ? "fire" : "bonk", 1f, .5f);
            var d = ball.Pos - to; d.y = 0;
            if (gm.WorldLive && d.magnitude < blast + ball.Radius * .5f) ball.Hit(fire ? .85f : .9f, d.normalized * 9f + Vector3.up * 6f, 3, fire ? "앗 뜨거!" : "퍽!");
            if (fire && gm.WorldLive) Instantiate(gm.assets.puddle, to, Quaternion.identity, transform.parent);
            Destroy(gameObject);
        }
        void OnDestroy() { if (marker) Destroy(marker.gameObject); }
    }
}
