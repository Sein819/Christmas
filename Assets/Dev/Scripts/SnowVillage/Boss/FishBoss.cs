using System.Collections.Generic;
using UnityEngine;

namespace SnowVillage
{
    /// <summary>
    /// 얼음 밑 대왕 물고기. 들이받아 이기는 보스가 아니다. 호수에 뚫린 숨구멍 여섯 개를 톡 뛰어 두 번씩 내려찍어 모두 얼리면 항복한다.
    /// 물고기는 구멍 사이를 뛰어넘고, 꼬리로 얼음 파도를 일으키고, 눈만 덮인 구멍을 밑에서 두드려 뚫는다. 그 위에서 버티면 머리를 박고 구멍은 그대로 언다.
    /// 한번 언 구멍은 다시 뚫리지 않으니 막은 만큼은 언제나 남는다.
    /// </summary>
    public class FishBoss : Boss
    {
        public enum Mode { Enter, Swim, Rumble, Leap, Slap, Knock, Dizzy }
        public Transform shadow, warning, tail; public IceWave wave; public IceHole hole;
        [Tooltip("호수 가운데에서 숨구멍까지의 거리")] public float ring = 12.6f;
        public Mode State { get; private set; } = Mode.Enter;
        public readonly List<IceHole> Holes = new List<IceHole>();
        public override bool Open => false;
        public override float FrostFloor => 47f;   // 호수가 서리에 덮이지 않게
        IceHole from, to; Mode plan; int turn, waves; float t, pose, air, knock; bool hitDone, told; Vector3 center;
        int OpenCount { get { int n = 0; foreach (var h in Holes) if (!h.Plugged) n++; return n; } }

        public override void Enter(int hp, float r)
        {
            base.Enter(6, r); scale = Mathf.Min(scale, 2.5f); body.localScale = Vector3.one * scale; center = map.lakeCenter; transform.position = center; timer = 1f; Show(true); shadow.gameObject.SetActive(true); body.localPosition = Vector3.up * scale * .75f; body.localRotation = Quaternion.Euler(-38f, 0, 0); warning.gameObject.SetActive(false);
            foreach (var i in map.GetComponentsInChildren<ThinIce>()) i.gameObject.SetActive(false);
            for (int i = 0; i < 6; i++) { var h = Instantiate(hole, center + Quaternion.Euler(0, i * 60f + 30f, 0) * Vector3.forward * ring, Quaternion.Euler(0, i * 47f, 0), map.transform); h.Open(Mathf.Clamp(1.7f + r * .6f, 2.5f, 3.6f)); Holes.Add(h); Game.I.Burst(h.transform.position, 20, true); }
        }
        void Show(bool above) { body.gameObject.SetActive(above); shadow.gameObject.SetActive(!above); }
        void Go(Mode m, float time) { State = m; timer = time; Show(m == Mode.Leap || m == Mode.Slap || m == Mode.Dizzy); warning.gameObject.SetActive(m == Mode.Rumble || m == Mode.Leap); foreach (var h in Holes) h.Knocked = m == Mode.Knock && h == from; }
        void Splash() { Sfx.Play("splash", .8f); Game.I.Burst(transform.position + Vector3.up * .5f, 50, true); Game.I.Kick(.6f); }
        void Daze(float time, string say) { Splash(); Go(Mode.Dizzy, time); Game.I.Hud.Float(say, transform.position + Vector3.up * scale * 2.4f, Palette.Gold, 48); Sfx.Play("bonk", .6f); }

        public override Vector3 Focus
        {
            get
            {
                if (State == Mode.Knock && from) return from.transform.position; IceHole best = null; float d = 1e9f;
                foreach (var h in Holes) if (!h.Plugged) { float x = (h.transform.position - ball.Pos).sqrMagnitude; if (x < d) { d = x; best = h; } }
                return best ? best.transform.position : transform.position;
            }
        }
        public override void OnShake(bool big, Vector3 dir, Vector3 at) { if (!Dead && big && (State == Mode.Leap || State == Mode.Slap)) { body.localPosition = Vector3.zero; Daze(4.5f, "어질어질~"); } }

        /// <summary>눈덩이가 뛰었다가 내려앉은 자리를 살핀다.</summary>
        void Landing(float dt)
        {
            bool up = ball.Pos.y > ball.Radius + .5f; if (up) { air += dt; return; } bool landed = air > .22f; air = 0f;
            foreach (var h in Holes)
            {
                float d = (ball.Flat - h.transform.position).magnitude; if (h.Plugged) continue;
                if (landed && d < h.Size + ball.Radius * .3f)
                {
                    h.Plug(); hurtWait = .7f; ball.SetRadius(Mathf.Max(.7f, ball.Radius * .975f)); var gm = Game.I;
                    if (h.Plugged) Sealed(h); else { gm.Fx.Tap.PlayFeedbacks(); gm.Kick(.8f); Sfx.Play("bonk", .8f); gm.Hud.Float("푹! 한 번 더 찍어요!", h.transform.position + Vector3.up * 3f, Palette.Cream, 42); }
                    if (!Dead && h == from && (State == Mode.Rumble || State == Mode.Slap)) Daze(5f, "꽝! 머리를 박았다!");
                    return;
                }
                if (!landed && h.Level == 0 && hurtWait <= 0f && d < h.Size * .6f && ball.Hit(.8f, (center - h.transform.position).normalized * 9f + Vector3.up * 11f, 3, "풍덩! 위에서 뛰어내려야 막혀요")) { Sfx.Play("splash"); Game.I.Burst(h.transform.position + Vector3.up, 40, true); }
            }
        }
        /// <summary>구멍 하나가 꽁꽁 얼었다.</summary>
        void Sealed(IceHole h)
        {
            var gm = Game.I; Hp = OpenCount; gm.Fx.BossHit.PlayFeedbacks(); gm.Kick(1.2f); Sfx.Play("hit"); gm.AddEnergy(.25f); gm.Confetti(h.transform.position + Vector3.up, 25);
            if (Hp <= 0) { gm.Hud.Float("다 막았다! 물고기가 항복해요!", h.transform.position + Vector3.up * 4f, Palette.Gold, 54); transform.position = center; Show(true); Splash(); Defeat(Vector3.forward); return; }
            gm.Hud.Float(Loc.F("꽁꽁 얼었다! 앞으로 {0}개", Hp), h.transform.position + Vector3.up * 3f, Palette.Gold, 46);
        }
        void Through(IceHole h) { h.Break(); Game.I.Hud.Float("다시 뚫렸다!", h.transform.position + Vector3.up * 3f, Palette.Red, 42); }
        /// <summary>눈만 덮인 구멍들이 다시 뚫린다. 언 구멍은 그대로다.</summary>
        public override void Recover() { foreach (var h in Holes) if (h.Level == 1) Through(h); }
        IceHole Pick(int level, Vector3 near, IceHole not) { IceHole best = null; float d = 1e9f; foreach (var h in Holes) if (h.Level == level && h != not) { float x = (h.transform.position - near).magnitude + Random.value * 4f; if (x < d) { d = x; best = h; } } return best; }
        void Decide()
        {
            turn++; var loose = Pick(1, center * 2f - ball.Flat, null); from = Pick(0, ball.Flat, null);
            if (loose && (!from || Random.value < .55f)) { plan = Mode.Knock; from = loose; return; }
            to = Pick(0, ball.Flat + ball.Velocity, from); plan = turn % 3 == 2 || !to ? Mode.Slap : Mode.Rumble;
        }

        protected override void Think(float dt)
        {
            Landing(dt); if (Dead) return; timer -= dt; float s = scale; shadow.localScale = new Vector3(s * 1.5f, 1f, s * 2.6f);
            if (tail) tail.localRotation = Quaternion.Euler(0, Mathf.Sin(Time.time * (State == Mode.Dizzy ? 22f : 10f)) * 28f, 0);
            switch (State)
            {
                case Mode.Enter: if (timer <= 0) { Splash(); Decide(); Go(Mode.Swim, 0f); } break;
                case Mode.Swim:
                    if (timer > 0f) break; if (!from || from.Level != (plan == Mode.Knock ? 1 : 0)) { Decide(); break; }
                    var d = from.transform.position - transform.position; d.y = 0; Turn(d, 300f, dt); transform.position += Vector3.ClampMagnitude(d, (13f + Rage * 7f) * dt);
                    if (d.magnitude > .3f) break;
                    if (plan == Mode.Knock) { knock = 0f; Go(Mode.Knock, 3.6f - Rage * .6f); if (!told) { told = true; Game.I.Hud.Float("밑에서 두드린다! 올라가서 버텨요!", from.transform.position + Vector3.up * 3f, Palette.Ice, 44); } }
                    else if (plan == Mode.Slap) { waves = Rage > .45f ? 2 : 1; pose = 0; Splash(); Go(Mode.Slap, 1.25f); Game.I.Hud.Float("꼬리를 치켜들었다! 톡 뛰어넘어요!", transform.position + Vector3.up * s * 3f, Palette.Ice, 40); }
                    else { Go(Mode.Rumble, .9f - Rage * .2f); Sfx.Play("crack", .6f); }
                    break;
                case Mode.Rumble:
                    float k = 1f + .08f * Mathf.Sin(Time.time * 40f); warning.position = from.transform.position + Vector3.up * .1f; warning.localScale = new Vector3(from.Size * 2.5f * k, 1f, from.Size * 2.5f * k);
                    if (timer > 0) break;
                    if (!to || to.Level > 0) to = Pick(0, ball.Flat, from) ?? from; Splash(); hitDone = false; t = 0f; Go(Mode.Leap, 9f);
                    if ((ball.Flat - from.transform.position).magnitude < from.Size + ball.Radius * .5f) ball.Hit(.8f, ToBall.normalized * 9f + Vector3.up * 11f, 5, "발밑이다!");
                    break;
                case Mode.Leap:
                    Vector3 a = from.transform.position, b = to.transform.position; t += dt / 1.3f; transform.position = Vector3.Lerp(a, b, t); body.localPosition = Vector3.up * (Mathf.Sin(Mathf.Clamp01(t) * Mathf.PI) * (5f + s * 1.6f) + s * .4f); body.localRotation = Quaternion.Euler(Mathf.Lerp(-60f, 60f, t), 0, 0);
                    if ((b - a).sqrMagnitude > .2f) transform.rotation = Quaternion.LookRotation(b - a); warning.position = b + Vector3.up * .1f; warning.localScale = new Vector3(to.Size * 2.3f, 1f, to.Size * 2.3f);
                    if (t < 1f) break;
                    if (!hitDone && (ball.Flat - b).magnitude < s * 1.5f + ball.Radius && ball.Pos.y < ball.Radius + 1.5f) { hitDone = true; ball.Hit(.82f, ToBall.normalized * 10f + Vector3.up * 7f, 4, "철퍼덕!"); }
                    if (to.Level > 0) { Daze(5f, "꽝! 구멍이 막혔다!"); break; }
                    Splash(); Decide(); Go(Mode.Swim, .7f - Rage * .5f); break;
                case Mode.Slap:
                    Turn(-ToBall, 260f, dt); pose = Mathf.MoveTowards(pose, timer < .16f ? 0f : 1f, dt * (timer < .16f ? 9f : 2.6f)); body.localPosition = Vector3.up * (s * (.3f + pose * .75f)); body.localRotation = Quaternion.Euler(8f + pose * 58f + (pose > .95f ? Mathf.Sin(Time.time * 34f) * 4f : 0f), 0, 0);
                    if (timer > 0f) break;
                    waves--; Game.I.Kick(1.1f); Sfx.Play("bonk", .45f); Splash(); Instantiate(wave, transform.position, Quaternion.identity, map.transform).Launch(ball, s * 1.4f, Rage > .6f ? 34f : 52f, ToBall);
                    if (waves > 0) Go(Mode.Slap, .95f); else { Decide(); Go(Mode.Swim, 1.2f); }
                    break;
                case Mode.Knock:
                    if ((knock -= dt) < 0f) { knock = .55f; Sfx.Play("bonk", .5f, .5f); Game.I.Kick(.35f); Game.I.Burst(from.transform.position + Vector3.up * .6f, 10, false); }
                    if (from.Level != 1) { Decide(); Go(Mode.Swim, .6f); break; }   // 두드리는 사이에 얼어 버렸다
                    if (timer > 0f) break;
                    bool held = (ball.Flat - from.transform.position).magnitude < from.Size + ball.Radius * .4f && ball.Pos.y < ball.Radius + 2f;
                    if (held) { from.Knocked = false; ball.Launch(Vector3.up * 7f); from.Plug(); Sealed(from); if (Dead) return; Daze(6f, "버텼다! 물고기가 머리를 박았다!"); }
                    else { Through(from); Splash(); Decide(); Go(Mode.Swim, 1f); }
                    break;
                case Mode.Dizzy:
                    body.localPosition = Vector3.up * (s * .55f + Mathf.Abs(Mathf.Sin(Time.time * 9f)) * s * .25f); body.localRotation = Quaternion.Euler(0, Time.time * 90f, 84f + Mathf.Sin(Time.time * 14f) * 10f); if (timer <= 0) { Splash(); Decide(); Go(Mode.Swim, .8f); }
                    break;
            }
        }
        protected override void Leave() { shadow.gameObject.SetActive(false); warning.gameObject.SetActive(false); foreach (var h in Holes) if (h) Destroy(h.gameObject); Holes.Clear(); foreach (var i in map.GetComponentsInChildren<ThinIce>(true)) i.gameObject.SetActive(true); }
    }
}
