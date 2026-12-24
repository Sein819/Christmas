using MoreMountains.Feedbacks;
using UnityEngine;

namespace SnowVillage
{
    /// <summary>망각의 제설차. 돌진을 피하거나 흔들어 뒤집은 뒤 들이받는다.</summary>
    public class Boss : MonoBehaviour
    {
        public enum Mode { Enter, Chase, Aim, Charge, Stun, Dead }
        public Mode State { get; private set; } = Mode.Enter;
        public int Hp { get; private set; } = 3;
        float timer = 1.6f, scale = 2f;
        bool hitDone;
        Transform body;
        Renderer lampL, lampR;
        ParticleSystem smoke;
        readonly MMSpringFloat wobble = new MMSpringFloat { Damping = .3f, Frequency = 4f };

        public void Build(float ballRadius, int hp)
        {
            Hp = hp;
            scale = Mathf.Clamp(ballRadius * 1.05f, 1.6f, 3.6f);
            body = new GameObject("Body").transform; body.SetParent(transform, false);
            body.localScale = Vector3.one * scale;
            Material o = Kit.Mat(Palette.Orange), s = Kit.Mat(Palette.Steel), k = Kit.Mat(Palette.Ink);
            Kit.Part(body, Kit.Cube, o, new Vector3(0, .75f, -.2f), new Vector3(1.3f, .7f, 1.9f));
            Kit.Part(body, Kit.Cube, o, new Vector3(0, 1.35f, -.45f), new Vector3(1.1f, .7f, .9f));
            Kit.Part(body, Kit.Cube, Kit.Mat(Palette.Ice), new Vector3(0, 1.4f, .02f), new Vector3(.9f, .4f, .05f));
            Kit.Part(body, Kit.Cube, s, new Vector3(0, .5f, 1.05f), new Vector3(2f, .9f, .16f), new Vector3(-15, 0, 0));
            Kit.Part(body, Kit.Cube, Kit.Mat(Palette.Gold), new Vector3(0, .5f, 1.15f), new Vector3(2.02f, .16f, .16f), new Vector3(-15, 0, 0));
            for (int i = 0; i < 4; i++)
                Kit.Part(body, Kit.Cyl, k, new Vector3(i % 2 == 0 ? -.65f : .65f, .35f, i < 2 ? .5f : -.8f), new Vector3(.7f, .14f, .7f), new Vector3(0, 0, 90));
            Kit.Part(body, Kit.Cyl, s, new Vector3(.4f, 1.9f, -.7f), new Vector3(.16f, .3f, .16f));
            lampL = Kit.Part(body, Kit.Ball, Kit.Glow(Palette.Gold), new Vector3(-.35f, 1.02f, .76f), new Vector3(.3f, .2f, .12f), new Vector3(0, 0, -20)).GetComponent<Renderer>();
            lampR = Kit.Part(body, Kit.Ball, Kit.Glow(Palette.Gold), new Vector3(.35f, 1.02f, .76f), new Vector3(.3f, .2f, .12f), new Vector3(0, 0, 20)).GetComponent<Renderer>();
            smoke = Kit.Particles(transform, "Smoke", k, .5f, 1.2f, 2f, -.2f);
            smoke.transform.localPosition = new Vector3(.4f, 2.2f, -.7f) * scale;
            smoke.transform.localRotation = Quaternion.Euler(-90, 0, 0);
            smoke.Play();
            var em = smoke.emission; em.rateOverTime = 12;
            wobble.MoveToInstant(0f);
        }

        void Go(Mode m, float t)
        {
            State = m; timer = t;
            var mat = m == Mode.Aim || m == Mode.Charge ? Kit.Glow(Palette.Red, 4f) : m == Mode.Stun ? Kit.Mat(Palette.Ink) : Kit.Glow(Palette.Gold);
            lampL.sharedMaterial = lampR.sharedMaterial = mat;
        }

        public bool TryFlip()
        {
            if (State != Mode.Aim && State != Mode.Charge) return false;
            Go(Mode.Stun, 3.6f); wobble.Bump(200f);
            Game.I.Hud.Float("뒤집혔다! 지금 들이받아요!", transform.position + Vector3.up * scale * 2.5f, Palette.Gold, 44);
            return true;
        }

        void Update()
        {
            var gm = Game.I; float dt = Time.deltaTime;
            if (dt <= 0f || State == Mode.Dead) return;
            wobble.UpdateSpringValue(dt);
            float flip = State == Mode.Stun ? 180f : 0f;
            var target = Quaternion.Euler(0, 0, flip + wobble.CurrentValue);
            body.localRotation = Quaternion.Slerp(body.localRotation, target, dt * 9f);
            float lift = State == Mode.Stun ? 1.7f * scale : Mathf.Abs(Mathf.Sin(Time.time * 18f)) * .05f * scale;
            body.localPosition = Vector3.Lerp(body.localPosition, Vector3.up * lift, dt * 9f);
            if (!gm.WorldLive) return;

            var ball = gm.Ball;
            var to = ball.transform.position - transform.position; to.y = 0;
            float dist = to.magnitude;
            timer -= dt;
            switch (State)
            {
                case Mode.Enter:
                    if (timer <= 0) Go(Mode.Chase, 2.2f);
                    break;
                case Mode.Chase:
                    Turn(to, 130f, dt); Forward(4.5f + scale, dt);
                    if (timer <= 0) { Go(Mode.Aim, .95f); Sfx.Play("horn"); }
                    break;
                case Mode.Aim:
                    Turn(to, 260f, dt);
                    body.localPosition += Random.insideUnitSphere * .06f * scale;
                    if (timer <= 0) { Go(Mode.Charge, 1.7f); hitDone = false; Sfx.Play("dash", .5f); }
                    break;
                case Mode.Charge:
                    if (Forward(17f + scale * 4f, dt) || timer <= 0)
                    { Go(Mode.Stun, 2.4f); gm.Kick(.8f); Sfx.Play("bonk", .5f); wobble.Bump(120f); }
                    break;
                case Mode.Stun:
                    if (timer <= 0) Go(Mode.Chase, 1.8f);
                    break;
            }

            if (State != Mode.Stun)
                foreach (var it in Item.All)
                    if (!it.absorbed && !it.Flying && it.fragment < 0 && it.need < 4f && (it.transform.position - transform.position).sqrMagnitude < scale * scale * 3f)
                        it.Toss((it.transform.position - transform.position).normalized * 6f + Vector3.up * 8f);

            if (dist > ball.Radius + scale * 1.15f || ball.transform.position.y > ball.Radius + scale * 2f) return;
            var push = to.normalized;
            if (State == Mode.Stun)
            {
                if (ball.Speed > 4f && Vector3.Dot(ball.Velocity, push) < 0f) TakeHit(push);
            }
            else if (State == Mode.Charge && !hitDone)
            {
                hitDone = true;
                gm.Kick(1.2f); gm.Fx.Hurt.PlayFeedbacks(); Sfx.Play("bonk", .6f);
                gm.Hud.Float("으악, 눈이 깎였다!", ball.transform.position + Vector3.up * ball.Radius, Palette.Gold, 44);
                if (!ball.Damage(.84f, (transform.forward + push) * 9f + Vector3.up * 7f)) gm.BallShattered();
            }
            else if (State == Mode.Chase) ball.Launch(push * 7f + Vector3.up * 2f);
        }

        void TakeHit(Vector3 push)
        {
            var gm = Game.I;
            Hp--;
            gm.Fx.BossHit.PlayFeedbacks();
            gm.Kick(1.4f); Sfx.Play("hit");
            gm.Confetti(transform.position + Vector3.up * scale, 40);
            gm.Ball.Launch(push * 12f + Vector3.up * 5f);
            if (Hp > 0)
            {
                gm.Hud.Float("쾅! 앞으로 " + Hp + "번", transform.position + Vector3.up * scale * 2f, Palette.Gold, 48);
                Go(Mode.Chase, 1.6f);
                wobble.Bump(300f);
                return;
            }
            State = Mode.Dead;
            gm.BossDefeated();
            StartCoroutine(FlyAway(-push));
        }

        System.Collections.IEnumerator FlyAway(Vector3 dir)
        {
            var v = dir * 22f + Vector3.up * 26f;
            for (float t = 0; t < 3f; t += Time.deltaTime)
            {
                transform.position += v * Time.deltaTime; v += Vector3.down * 9f * Time.deltaTime;
                transform.Rotate(500f * Time.deltaTime, 300f * Time.deltaTime, 0);
                transform.localScale = Vector3.one * Mathf.Clamp01(1f - t / 3f);
                yield return null;
            }
            Destroy(gameObject);
        }

        void Turn(Vector3 to, float deg, float dt)
        {
            if (to.sqrMagnitude > .1f) transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(to), deg * dt);
        }
        /// <summary>벽에 부딪히면 true.</summary>
        bool Forward(float speed, float dt)
        {
            var p = transform.position + transform.forward * (speed * dt); p.y = 0;
            float max = Game.I.World.Radius - scale * 1.3f;
            bool wall = p.magnitude > max;
            transform.position = wall ? p.normalized * max : p;
            return wall;
        }
    }
}
