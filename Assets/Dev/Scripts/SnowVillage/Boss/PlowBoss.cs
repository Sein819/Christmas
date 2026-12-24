using UnityEngine;

namespace SnowVillage
{
    /// <summary>태엽 제설차. 돌진을 잇달아 하고, 화가 나면 눈덩이를 뿜는다. 돌진 중에 크게 흔들면 뒤집힌다.</summary>
    public class PlowBoss : Boss
    {
        public enum Mode { Enter, Chase, Aim, Charge, Spit, Stun }
        public Transform key; public GameObject eyesCalm, eyesAngry; public ParticleSystem smoke;
        public Mode State { get; private set; } = Mode.Enter;
        int chain; bool hitDone, flipped, open;
        public override bool Open => State == Mode.Stun && open;

        public override void Enter(int hp, float r) { base.Enter(hp, r); timer = 1.6f; Eyes(false); }
        void Eyes(bool angry) { eyesAngry.SetActive(angry); eyesCalm.SetActive(!angry); }
        public void Go(Mode m, float t) { State = m; timer = t; Eyes(m == Mode.Aim || m == Mode.Charge || m == Mode.Spit); if (m != Mode.Stun) flipped = false; }
        protected override void AfterHit() { chain = 0; Go(Mode.Chase, 2f); }

        public override void OnShake(bool big, Vector3 dir, Vector3 from)
        {
            if (Dead || !big || State == Mode.Stun || State == Mode.Enter) return;
            bool good = State == Mode.Aim || State == Mode.Charge || State == Mode.Spit;
            Go(Mode.Stun, good ? 2.8f : .9f); flipped = open = good; wobble.Bump(200f);
            Game.I.Hud.Float(good ? "뒤집혔다! 지금 들이받아요!" : "휘청! 눈이 빨갈 때 흔들면 뒤집혀요", transform.position + Vector3.up * scale * 2.5f, Palette.Gold, 42);
        }
        protected override void Think(float dt)
        {
            body.localRotation = Quaternion.Slerp(body.localRotation, Quaternion.Euler(0, 0, (flipped ? 180f : 0f) + wobble.CurrentValue), dt * 9f);
            body.localPosition = Vector3.Lerp(body.localPosition, Vector3.up * (flipped ? 1.7f * scale : Mathf.Abs(Mathf.Sin(Time.time * 18f)) * .05f * scale), dt * 9f);
            key.Rotate(0, 0, (State == Mode.Charge ? 900f : State == Mode.Stun ? 0f : 160f) * dt, Space.Self);
            var to = ToBall; float dist = to.magnitude; timer -= dt;
            switch (State)
            {
                case Mode.Enter: if (timer <= 0) Go(Mode.Chase, 1.6f); break;
                case Mode.Chase:
                    Turn(to, 140f, dt); Forward(5f + scale + Rage * 3f, dt);
                    if (timer <= 0) { if (Rage > .3f && Random.value < .45f) { Go(Mode.Spit, 1.5f); hitDone = false; Sfx.Play("horn", 1.3f); } else { chain = 1 + Mathf.CeilToInt(Rage * 2.4f); Go(Mode.Aim, .85f); Sfx.Play("horn"); } }
                    break;
                case Mode.Aim:
                    Turn(to + ball.Velocity * .25f, 300f, dt); body.localPosition += Random.insideUnitSphere * .06f * scale;
                    if (timer <= 0) { Go(Mode.Charge, 1.5f); hitDone = false; Sfx.Play("dash", .5f); }
                    break;
                case Mode.Charge:
                    Bulldoze();
                    if (Forward(18f + scale * 4f + Rage * 5f, dt) || timer <= 0)
                    {
                        Game.I.Kick(.8f); Sfx.Play("bonk", .5f); wobble.Bump(120f);
                        if (--chain > 0) Go(Mode.Aim, .55f); else { Go(Mode.Stun, 1.5f); open = true; }
                    }
                    break;
                case Mode.Spit:
                    Turn(to, 200f, dt);
                    if (!hitDone && timer < .8f) { hitDone = true; for (int i = 0; i < 5; i++) { var o = Random.insideUnitCircle * 6f * Mathf.Min(1, i); Lob(ball.Flat + ball.Velocity * .5f + new Vector3(o.x, 0, o.y), false, scale * .5f); } }
                    if (timer <= 0) Go(Mode.Chase, 1.2f);
                    break;
                case Mode.Stun: if (timer <= 0) Go(Mode.Chase, 1.1f); break;
            }
            if (dist > ball.Radius + scale * 1.15f || ball.Pos.y > ball.Radius + scale * 1.9f) return;
            if (State == Mode.Charge && !hitDone) { if (ball.Hit(.8f, (transform.forward + to.normalized) * 9f + Vector3.up * 7f, 5, "으악, 눈이 깎였다!")) hitDone = true; }
            else if (State == Mode.Chase) ball.Launch(to.normalized * 7f + Vector3.up * 2f);
        }
        protected override void Leave() { if (smoke) smoke.Stop(); }
    }
}
