using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace SnowVillage
{
    /// <summary>
    /// 난로 대왕. 들이받아서는 꿈쩍도 하지 않는다. 입을 벌리고 숨을 들이마실 때, 그동안 품은 것을 꾹 겨눠 던져 먹이면 체한다.
    /// 무거울수록 크게 체해서 먹은 것을 도로 뱉어 내고, 입을 다물었을 때 던진 것은 튕겨 나온다. 흔들어 띄운 물건도 함께 빨려 들어간다.
    /// </summary>
    public class StoveBoss : Boss
    {
        public enum Mode { Enter, Walk, Gape, Inhale, Choke }
        public Transform heat, footL, footR, mouth; public GameObject fire, ash; public ParticleSystem steam;
        public Mode State { get; private set; } = Mode.Enter;
        public override bool Open => false;
        public override float FrostFloor => 20f;
        public bool Hungry => State == Mode.Inhale || State == Mode.Gape;
        readonly List<Item> belly = new List<Item>(); float shoot = 1.5f, walk, eaten, puff, ting, chill;
        public Vector3 Mouth => transform.position + transform.forward * scale * 1.05f + Vector3.up * scale * 1f;
        float Range => (3.8f + Rage * 2.4f + scale) * (chill > 0f ? .4f : 1f);
        /// <summary>흔들면 열기가 잠깐 움츠러든다.</summary>
        public override void OnShake(bool big, Vector3 dir, Vector3 at) { if (Dead) return; chill = Mathf.Max(chill, big ? 4f : 1.4f); steam.Play(); }

        public override void Enter(int hp, float r) { base.Enter(hp, r); scale = Mathf.Clamp(scale, 2.2f, 3.8f); body.localScale = Vector3.one * scale; Go(Mode.Enter, 1.4f); }
        void Go(Mode m, float t) { State = m; timer = t; bool gape = m == Mode.Gape || m == Mode.Inhale; mouth.gameObject.SetActive(gape); bool lit = m != Mode.Choke; fire.SetActive(lit); ash.SetActive(!lit); if (m == Mode.Gape) eaten = 0f; }

        protected override void Think(float dt)
        {
            timer -= dt; ting -= dt; chill -= dt; var to = ToBall; float s = scale, h = Range * 2f * (State == Mode.Choke ? .1f : 1f); heat.localScale = Vector3.MoveTowards(heat.localScale, new Vector3(h, 1f, h), dt * 16f);
            mouth.localScale = Vector3.one * Mathf.MoveTowards(mouth.localScale.x, State == Mode.Inhale ? 1.25f + .12f * Mathf.Sin(Time.time * 18f) : .7f, dt * 4f);
            foreach (var it in map.Items) if (it && it.Thrown && !it.Absorbed && it.Flying && (it.transform.position - Mouth).magnitude < s * 1.5f + it.need * .5f) if (!Hungry) Bounce(it);
            if (State != Mode.Choke && State != Mode.Enter)
            {
                if (to.magnitude < heat.localScale.x * .5f) { ball.Melt(.12f, dt); Game.I.Hud.Warn("뜨거워요! 떨어져서 던져요"); }
                if (to.magnitude < ball.Radius + s * 1.05f) ball.Hit(.85f, to.normalized * 13f + Vector3.up * 6f, 3, "앗 뜨거!");
            }
            switch (State)
            {
                case Mode.Enter: if (timer <= 0) Go(Mode.Walk, 3f); break;
                case Mode.Walk:
                    walk += dt * (5f + Rage * 4f); Turn(to, 110f, dt); if (to.magnitude > s * 2f + ball.Radius) Forward(3.8f + Rage * 4f, dt); Bulldoze();
                    footL.localPosition = new Vector3(-.4f, .12f + Mathf.Max(0, Mathf.Sin(walk)) * .35f, 0); footR.localPosition = new Vector3(.4f, .12f + Mathf.Max(0, -Mathf.Sin(walk)) * .35f, 0); body.localRotation = Quaternion.Euler(0, 0, Mathf.Sin(walk) * 6f + wobble.CurrentValue * .3f);
                    if ((shoot -= dt) < 0f) { int n = 3 + Mathf.RoundToInt(Rage * 4f); shoot = 2.1f - Rage; Sfx.Play("fire"); for (int i = 0; i < n; i++) { var o = Random.insideUnitCircle * (i == 0 ? 0f : 7f); Lob(ball.Flat + ball.Velocity * .8f + new Vector3(o.x, 0, o.y), true, s * .45f); } }
                    if (timer <= 0f) { Go(Mode.Gape, .8f); Sfx.Play("roar", 1.2f); Game.I.Hud.Float("입을 벌린다! 지금 던져 넣어요!", transform.position + Vector3.up * s * 3.6f, Palette.Gold, 46); }
                    break;
                case Mode.Gape: Turn(to, 160f, dt); body.localRotation = Quaternion.Euler(-14f, 0, 0); Suck(dt, to); if (State == Mode.Gape && timer <= 0f) Go(Mode.Inhale, 3.3f - Rage * .7f); break;
                case Mode.Inhale: Turn(to, 60f, dt); if (Rage >= .5f && (shoot -= dt) < 0f) { shoot = .9f; Sfx.Play("fire", 1.2f, .6f); for (int i = 0; i < 2; i++) { var o = Random.insideUnitCircle * 5f; Lob(ball.Flat + ball.Velocity * .6f + new Vector3(o.x, 0, o.y), true, s * .4f); } }   // 반쯤 지치면 삼키면서도 불똥을 튀긴다
                    body.localRotation = Quaternion.Euler(12f + Mathf.Sin(Time.time * 30f) * 2f, 0, 0); Suck(dt, to); if (State == Mode.Inhale && timer <= 0f) Finish(); break;
                case Mode.Choke:
                    body.localRotation = Quaternion.Euler(Mathf.Sin(Time.time * 26f) * 9f, 0, wobble.CurrentValue * .3f); if ((puff -= dt) < 0f) { puff = .5f; Sfx.Play("sizzle", 1.3f, .5f); steam.Play(); }
                    if (timer <= 0f) { Go(Mode.Walk, 6.2f - Rage * 1.6f); Sfx.Play("roar"); }
                    break;
            }
        }
        void Suck(float dt, Vector3 to)
        {
            Sfx.Loop("frost_loop", .6f); var m = Mouth; var ep = new ParticleSystem.EmitParams(); for (int i = 0; i < 3; i++) { var p = m + Quaternion.Euler(Random.Range(-28f, 28f), Random.Range(-38f, 38f), 0) * transform.forward * Random.Range(5f, 14f); p.y = Mathf.Max(.3f, p.y); ep.position = p; ep.velocity = (m - p) * 1.7f; ep.startLifetime = .55f; ep.startSize = .22f; Game.I.snowBurst.Emit(ep, 1); }
            for (int i = map.Items.Count - 1; i >= 0; i--)
            {
                var it = map.Items[i]; if (!it || it.Absorbed || it.Locked || it.fragment >= 0 || it.Living || !it.gameObject.activeInHierarchy || it.consumed) continue; var d = m - it.transform.position; float dist = d.magnitude; bool fly = it.Flying;
                if (dist > (it.Thrown ? 15f : fly ? 20f : 13f) || !fly && (it.rooted || !it.canToss || it.need > .8f)) continue; if (!it.Thrown && Vector3.Dot(-d.normalized, transform.forward) < .3f) continue;
                it.Pull(m, it.Thrown ? 60f : 34f, dt); if (dist < scale * .9f + it.need * .5f) { Swallow(it); if (!Hungry) return; }
            }
            if (to.magnitude < 13f && !ball.Dashing) ball.rb.AddForce(-to.normalized * (13f - to.magnitude) * 1.6f, ForceMode.Acceleration);
        }
        void Swallow(Item it)
        {
            it.Absorb(); it.gameObject.SetActive(false); belly.Add(it); float w = it.need >= 2.2f ? 1.4f : it.need >= 1.2f ? 1f : it.need >= .5f ? .4f : .1f; eaten += w; Sfx.Play("pop", .5f, .6f); wobble.Bump(120f); Game.I.Burst(Mouth, 12, false);
            if (w >= 1f) { Game.I.Hud.Float(w > 1f ? "건물이 목에 걸렸다!" : "꿀꺽! 켁!", Mouth + Vector3.up * scale * 2f, Palette.Gold, 48); Game.I.Kick(.8f); }
            if (eaten >= 4.2f) Finish();
        }
        void Finish()
        {
            Sfx.Loop("frost_loop", 0f); int n = eaten >= 4.2f ? 2 : eaten >= .95f ? 1 : 0; var gm = Game.I;
            if (n < 1) { Go(Mode.Walk, 5f - Rage * 1.4f); shoot = .3f; gm.Hud.Float(eaten > 0f ? "더 무거운 걸 먹여요!" : "꺼억!", transform.position + Vector3.up * scale * 3.4f, Palette.Cream, 40); Sfx.Play("roar"); for (int i = 0; i < 6; i++) Lob(transform.position + Quaternion.Euler(0, i * 60f, 0) * Vector3.forward * (6f + scale * 2f), true, scale * .4f); return; }
            Hp = Mathf.Max(0, Hp - n); gm.Fx.BossHit.PlayFeedbacks(); gm.Kick(1.5f); Sfx.Play("hit"); gm.Confetti(transform.position + Vector3.up * scale * 2f, 50); gm.AddEnergy(.4f); wobble.Bump(300f);
            if (Hp <= 0) { gm.Hud.Float("다 토해 냈다!", transform.position + Vector3.up * scale * 3f, Palette.Gold, 54); StartCoroutine(Spit()); Defeat(-transform.forward); return; }
            gm.Hud.Float(Loc.F("체했다! 앞으로 {0}번", Hp), transform.position + Vector3.up * scale * 3f, Palette.Gold, 50); StartCoroutine(Spit()); Go(Mode.Choke, 2.6f);
        }
        /// <summary>먹은 것을 하늘로 뱉어 낸다. 떠 있을 때 다시 낚아챌 수 있다.</summary>
        IEnumerator Spit()
        {
            yield return null; var from = transform.position + Vector3.up * scale * 2.4f;
            foreach (var it in belly) if (it) { it.gameObject.SetActive(true); it.transform.position = from; var o = Random.insideUnitCircle.normalized * Random.Range(5f, 10f); it.Drop(new Vector3(o.x, Random.Range(12f, 17f), o.y)); }
            belly.Clear();
        }
        void Bounce(Item it)
        { it.Thrown = false; it.Toss((it.transform.position - transform.position).normalized * 9f + Vector3.up * 8f); if (ting > 0f) return; ting = .6f; Sfx.Play("bonk", 1.3f); Game.I.Hud.Float("팅! 입을 벌렸을 때 던져요", Mouth + Vector3.up * scale * 2f, Palette.Cream, 38); }
        protected override void Leave() { heat.gameObject.SetActive(false); mouth.gameObject.SetActive(false); Sfx.Loop("frost_loop", 0f); }
    }
}
