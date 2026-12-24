using UnityEngine;

namespace SnowVillage
{
    /// <summary>얼음 밑 대왕 물고기. 그림자로 쫓아와 발밑에서 솟구친다. 공중에 떴을 때 흔들면 기절한다.</summary>
    public class FishBoss : Boss
    {
        public enum Mode { Enter, Swim, Rumble, Leap, Flop, Stun }
        public Transform shadow, warning; public Transform tail;
        public Mode State { get; private set; } = Mode.Enter;
        int leaps; Vector3 a, b; float t; bool hitDone;
        public override bool Open => State == Mode.Stun || State == Mode.Flop;

        public override void Enter(int hp, float r) { base.Enter(hp, r); timer = 1.2f; body.gameObject.SetActive(false); warning.gameObject.SetActive(false); }
        void Go(Mode m, float time)
        {
            State = m; timer = time; bool above = m == Mode.Leap || m == Mode.Flop || m == Mode.Stun;
            body.gameObject.SetActive(above); shadow.gameObject.SetActive(!above); warning.gameObject.SetActive(m == Mode.Rumble);
        }
        protected override void AfterHit() { leaps = 0; Splash(); Go(Mode.Swim, 1.2f); }
        void Splash() { Sfx.Play("splash", .8f); Game.I.Burst(transform.position + Vector3.up * .5f, 50, true); Game.I.Kick(.7f); }

        public override void OnShake(bool big, Vector3 dir, Vector3 from)
        {
            if (Dead) return;
            if (State == Mode.Leap && (big || (from - body.position).magnitude < 14f))
            { t = Mathf.Max(t, .7f); stunNext = big ? 3.8f : 1.7f; Game.I.Hud.Float("어질어질~", body.position + Vector3.up * scale, Palette.Gold, 46); }
            else if (big && State == Mode.Rumble) { timer = .05f; stunNext = 3.4f; }
        }
        float stunNext;

        protected override void Think(float dt)
        {
            timer -= dt; var to = ToBall; float s = scale;
            shadow.localScale = new Vector3(s * 1.5f, 1f, s * 2.6f);
            if (tail) tail.localRotation = Quaternion.Euler(0, Mathf.Sin(Time.time * (State == Mode.Stun ? 22f : 10f)) * 28f, 0);
            switch (State)
            {
                case Mode.Enter: if (timer <= 0) Go(Mode.Swim, 1.5f); break;
                case Mode.Swim:
                    Turn(to + ball.Velocity * .5f, 220f, dt); Forward(Mathf.Min(8f + Rage * 6f + s, to.magnitude * 3f + 2f), dt);
                    if (timer <= 0 && (to.magnitude < 5f || timer < -2.5f)) { Go(Mode.Rumble, .75f - Rage * .2f); Sfx.Play("crack", .6f); }
                    break;
                case Mode.Rumble:
                    float k = 1f + .08f * Mathf.Sin(Time.time * 40f); warning.localScale = new Vector3(s * 4.2f * k, 1f, s * 4.2f * k);
                    if (timer > 0) break;
                    Splash(); leaps++; hitDone = false; t = 0; a = transform.position; b = a + Vector3.ClampMagnitude(to + ball.Velocity * .9f, 13f); b.y = 0; b = Vector3.ClampMagnitude(b, map.radius - s * 2f);
                    Go(Mode.Leap, 9f); if ((ball.Flat - a).magnitude < s * 2.1f + ball.Radius * .5f) ball.Hit(.8f, to.normalized * 8f + Vector3.up * 12f, 5, "발밑이다!");
                    break;
                case Mode.Leap:
                    t += dt / 1.25f; var p = Vector3.Lerp(a, b, t); float h = Mathf.Sin(Mathf.Clamp01(t) * Mathf.PI) * (5f + s * 1.6f);
                    transform.position = p; body.localPosition = Vector3.up * (h + s * .6f); body.localRotation = Quaternion.Euler(Mathf.Lerp(-60f, 60f, t), 0, 0);
                    if ((b - a).sqrMagnitude > .2f) transform.rotation = Quaternion.LookRotation(b - a);
                    warning.gameObject.SetActive(true); warning.position = b + Vector3.up * .08f; warning.localScale = new Vector3(s * 3.4f, 1f, s * 3.4f);
                    if (t < 1f) break;
                    warning.gameObject.SetActive(false); warning.localPosition = Vector3.up * .08f; Splash();
                    if (!hitDone && ToBall.magnitude < s * 1.7f + ball.Radius) { hitDone = true; ball.Hit(.82f, ToBall.normalized * 11f + Vector3.up * 7f, 4, "철퍼덕!"); }
                    if (stunNext > 0f) { Go(Mode.Stun, stunNext); stunNext = 0; leaps = 0; }
                    else if (leaps >= 3 + Mathf.RoundToInt(Rage * 2f)) { leaps = 0; Go(Mode.Flop, 2f); Game.I.Hud.Float("지쳤다! 들이받아요!", transform.position + Vector3.up * s * 2f, Palette.Gold, 42); }
                    else Go(Mode.Swim, Rage > .5f ? .25f : .8f);
                    break;
                case Mode.Flop:
                case Mode.Stun:
                    body.localPosition = Vector3.up * (s * .55f + Mathf.Abs(Mathf.Sin(Time.time * 9f)) * s * .35f); body.localRotation = Quaternion.Euler(0, wobble.CurrentValue, 84f + Mathf.Sin(Time.time * 18f) * 10f);
                    if (timer <= 0) { Splash(); Go(Mode.Swim, 1f); }
                    break;
            }
        }
        protected override void Leave() { shadow.gameObject.SetActive(false); warning.gameObject.SetActive(false); }
    }
}
