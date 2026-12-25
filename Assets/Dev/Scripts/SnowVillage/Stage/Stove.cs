using UnityEngine;

namespace SnowVillage
{
    /// <summary>숨 쉬듯 커졌다 작아지는 난로 열기. 안에 있으면 빠르게 녹고 물건이 떨어진다.</summary>
    public class Stove : StagePart
    {
        public float minRange = 4f, maxRange = 6.6f, period = 4.5f, meltPerSecond = .11f; public Transform heat; public GameObject fire; public Item post; public ParticleSystem steam;
        float off, phase, drop;
        public override void Init(StageMap m, Snowball b) { base.Init(m, b); phase = Random.value * period; }
        public override void OnShake(bool big, Vector3 dir, Vector3 from)
        {
            float t = big ? 6.5f : (transform.position - from).magnitude < 10f ? 2.2f : 0f;
            if (t > off) { off = t; if (steam) steam.Play(); if (!big || Random.value < .3f) Sfx.Play("sizzle", 1f, .4f); }
        }
        public override void Tick(float dt)
        {
            off -= dt; bool on = off <= 0f && !(post && (post.Absorbed || post.Flying));
            if (fire.activeSelf != on) fire.SetActive(on);
            float r = on ? Mathf.Lerp(minRange, maxRange, .5f + .5f * Mathf.Sin((Time.time + phase) * Mathf.PI * 2f / period)) : .01f;
            float s = Mathf.MoveTowards(heat.localScale.x, r * 2f, dt * 14f); heat.localScale = new Vector3(s, heat.localScale.y, s);
            if (!on || FlatDistance(transform.position) > s * .5f) { drop = .5f; return; }
            ball.Melt(meltPerSecond, dt); Game.I.Hud.Warn("녹고 있어요! 흔들면 불이 꺼져요");
            if ((drop -= dt) < 0f) { drop = .6f; ball.Spill(1, false); Sfx.Play("sizzle", 1.2f, .35f); }
        }
    }
}
