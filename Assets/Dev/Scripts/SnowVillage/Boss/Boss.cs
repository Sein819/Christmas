using System.Collections;
using MoreMountains.Feedbacks;
using UnityEngine;

namespace SnowVillage
{
    /// <summary>보스 공통: 체력, 틈, 들이받기 판정, 퇴장.</summary>
    public abstract class Boss : StagePart
    {
        public Transform body; public float hitSize = 1.2f;
        public int Hp { get; protected set; }
        public int MaxHp { get; private set; }
        public bool Dead { get; private set; }
        protected float scale = 2f, timer, hurtWait; protected readonly MMSpringFloat wobble = new MMSpringFloat { Damping = .3f, Frequency = 4f };
        /// <summary>지금 들이받으면 아픈가.</summary>
        public abstract bool Open { get; }
        public float Size => scale;
        /// <summary>화살표가 가리킬 곳.</summary>
        public virtual Vector3 Focus => transform.position;
        /// <summary>싸우는 동안 서리가 이보다 안으로 들어오지 않는다.</summary>
        public virtual float FrostFloor => 24f;
        protected float Rage => 1f - (float)Hp / MaxHp;

        public virtual void Enter(int hp, float ballRadius)
        {
            Hp = MaxHp = hp; scale = Mathf.Clamp(ballRadius * 1.05f, 1.6f, 4.4f); body.localScale = Vector3.one * scale; wobble.MoveToInstant(0f);
        }
        public override void Tick(float dt)
        {
            if (Dead) return;
            hurtWait -= dt; wobble.UpdateSpringValue(dt); Think(dt);
            if (Dead || !Open || hurtWait > 0f) return;
            var to = transform.position - ball.Pos; to.y = 0;
            if (to.magnitude < ball.Radius + hitSize * scale && ball.Speed > 4.5f && Vector3.Dot(ball.Velocity, to) > 0f) TakeHit(-to.normalized);
        }
        protected abstract void Think(float dt);
        protected virtual void AfterHit() { }

        public void TakeHit(Vector3 push)
        {
            var gm = Game.I; Hp--; hurtWait = .8f;
            gm.Fx.BossHit.PlayFeedbacks(); gm.Kick(1.4f); Sfx.Play("hit"); gm.Confetti(transform.position + Vector3.up * scale, 45);
            ball.Launch(push * 12f + Vector3.up * 5f); ball.Protect(.8f); wobble.Bump(300f); gm.AddEnergy(.15f);
            if (Hp > 0) { gm.Hud.Float(Hp == 1 ? "쾅! 마지막 한 방!" : Loc.F("쾅! 앞으로 {0}번", Hp), transform.position + Vector3.up * scale * 2f, Palette.Gold, 50); AfterHit(); return; }
            Defeat(-push);
        }
        protected void Defeat(Vector3 away) { if (Dead) return; Dead = true; Hp = 0; Game.I.BossDefeated(); StartCoroutine(FlyAway(away)); }
        IEnumerator FlyAway(Vector3 dir)
        {
            Leave(); var v = dir * 20f + Vector3.up * 26f;
            for (float t = 0; t < 3f; t += Time.deltaTime)
            {
                transform.position += v * Time.deltaTime; v += Vector3.down * 9f * Time.deltaTime;
                transform.Rotate(500f * Time.deltaTime, 300f * Time.deltaTime, 0); transform.localScale = Vector3.one * Mathf.Clamp01(1f - t / 3f); yield return null;
            }
            Destroy(gameObject);
        }
        /// <summary>눈덩이가 부서지면 한 칸 되찾는다.</summary>
        public virtual void Recover() => Hp = Mathf.Min(MaxHp, Hp + 1);
        protected virtual void Leave() { }
        protected Vector3 ToBall { get { var d = ball.Pos - transform.position; d.y = 0; return d; } }
        protected void Turn(Vector3 to, float deg, float dt) { if (to.sqrMagnitude > .1f) transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(to), deg * dt); }
        /// <summary>벽에 부딪히면 true.</summary>
        protected bool Forward(float speed, float dt)
        {
            var p = transform.position + transform.forward * (speed * dt); p.y = 0; float max = Mathf.Min(map.radius, map.frost.Radius + 2f) - scale * 1.3f;
            bool wall = p.magnitude > max; transform.position = wall ? p.normalized * max : p; return wall;
        }
        protected void Bulldoze()
        {
            foreach (var it in map.Items)
                if (it && it.CanGrab && !it.Flying && it.fragment < 0 && it.need < 4f && it.gameObject.activeInHierarchy && (it.transform.position - transform.position).sqrMagnitude < scale * scale * 3f)
                    it.Toss((it.transform.position - transform.position).normalized * 6f + Vector3.up * 8f);
        }
        protected void Lob(Vector3 target, bool fire, float size)
        {
            target.y = 0; target = Vector3.ClampMagnitude(target, map.radius - 2f);
            Instantiate(Game.I.assets.projectile, transform.position, Quaternion.identity, map.contents).GetComponent<Projectile>().Throw(transform.position + Vector3.up * scale * 1.8f, target, Random.Range(1.15f, 1.5f), fire, size, ball);
        }
    }
}
