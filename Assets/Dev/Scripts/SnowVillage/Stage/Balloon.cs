using UnityEngine;

namespace SnowVillage
{
    /// <summary>기억을 매단 열기구. 크게 흔들면 눈이 쌓여 잠깐 내려앉는다.</summary>
    public class Balloon : StagePart
    {
        public Item cargo; public float height = 9f, drift = 17f, speed = .16f, sinkTime = 6.5f; public Vector3 center; public Transform rope;
        float sink, a, y; Vector3 cargoOffset;
        public override void Init(StageMap m, Snowball b) { base.Init(m, b); y = height; if (cargo) cargoOffset = cargo.transform.position - transform.position; }
        public override void OnShake(bool big, Vector3 dir, Vector3 from) { if (big) { sink = sinkTime; if (cargo && !cargo.Absorbed) Game.I.Hud.Float("눈이 쌓여 가라앉는다!", transform.position, Palette.Gold, 42); } }
        public override void Tick(float dt)
        {
            sink -= dt; bool held = cargo && !cargo.Absorbed && !cargo.Flying && !map.Banked[Mathf.Max(0, cargo.fragment)];
            y = Mathf.MoveTowards(y, sink > 0f ? 1.6f : height, dt * (sink > 0f ? 6f : 2.2f));
            if (sink <= 0f) a += speed * dt;
            transform.position = center + new Vector3(Mathf.Cos(a) * drift, y + Mathf.Sin(Time.time * 1.3f) * .3f, Mathf.Sin(a * 1.7f) * drift * .7f);
            if (held && cargo.transform.IsChildOf(transform)) return;
            if (rope && rope.gameObject.activeSelf && !held) rope.gameObject.SetActive(false);
        }
    }
}
