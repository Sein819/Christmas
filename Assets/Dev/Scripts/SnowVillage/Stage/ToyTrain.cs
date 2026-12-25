using UnityEngine;

namespace SnowVillage
{
    /// <summary>트리 둘레를 도는 장난감 기차. 치이면 튕겨 나간다. 크게 흔들면 탈선하고, 충분히 크면 통째로 삼킨다.</summary>
    public class ToyTrain : StagePart
    {
        public Item[] cars; public float trackRadius = 27f, speed = 9f, spacing = 3.6f, derailTime = 9f; public Item cargo; public ParticleSystem smoke;
        float angle, derailed; Vector3 cargoLocal;

        public override void Init(StageMap m, Snowball b) { base.Init(m, b); if (cargo) cargoLocal = cargo.transform.localPosition; Pose(); }
        Vector3 At(float a) => new Vector3(Mathf.Sin(a), 0, Mathf.Cos(a)) * trackRadius;
        void Pose()
        {
            for (int i = 0; i < cars.Length; i++)
            {
                var c = cars[i]; if (!c || c.Absorbed) continue;
                float a = angle - i * spacing / trackRadius;
                c.transform.SetPositionAndRotation(At(a) + Vector3.up * (.05f + Mathf.Abs(Mathf.Sin(Time.time * 9f + i)) * .05f), Quaternion.Euler(0, a * Mathf.Rad2Deg + 90f, 0));
            }
        }
        public override void OnShake(bool big, Vector3 dir, Vector3 from)
        {
            if (!big || derailed > 0f) return;
            derailed = derailTime; Sfx.Play("bonk", .7f); if (smoke) smoke.Stop();
            for (int i = 0; i < cars.Length; i++) if (cars[i] && !cars[i].Absorbed)
                { var t = cars[i].transform; t.rotation *= Quaternion.Euler(0, Random.Range(-35f, 35f), Random.Range(0, 2) == 0 ? 78f : -78f); t.position += Vector3.up * .5f; }
            if (cargo && !cargo.Absorbed && !cargo.Locked && cargo.transform.IsChildOf(transform))
            { cargo.transform.SetParent(map.contents, true); cargo.canToss = true; cargo.Toss(-At(angle).normalized * 3f + Vector3.up * 8f); }
            Game.I.Hud.Float("칙칙… 덜컹! 탈선!", At(angle) + Vector3.up * 4f, Palette.Gold, 44);
        }
        public override void Tick(float dt)
        {
            bool any = false; foreach (var c in cars) if (c && !c.Absorbed) any = true;
            if (!any) { Sfx.Loop("train_loop", 0); return; }
            if (derailed > 0f) { derailed -= dt; Sfx.Loop("train_loop", 0); if (derailed <= 0f) { Sfx.Play("whistle"); if (smoke) smoke.Play(); } return; }
            angle += speed / trackRadius * dt; Pose();
            float near = 99f;
            foreach (var c in cars)
            {
                if (!c || c.Absorbed) continue;
                var d = ball.Pos - (c.transform.position + Vector3.up); near = Mathf.Min(near, d.magnitude);
                if (d.magnitude < ball.Radius + 1.15f && ball.Radius < c.need)
                { d.y = 0; ball.Hit(.86f, (d.normalized + c.transform.forward * .8f) * 11f + Vector3.up * 6f, 4, "빠앙!"); if (!ball.Safe) Sfx.Play("whistle"); }
            }
            Sfx.Loop("train_loop", Mathf.Clamp01(1f - near / 26f) * .5f);
        }
    }
}
