using UnityEngine;

namespace SnowVillage
{
    /// <summary>난로 대왕. 열기로 녹이고 불덩이를 던진다. 흔들어서 눈으로 불을 꺼야 들이받을 수 있다.</summary>
    public class StoveBoss : Boss
    {
        public Transform heat; public GameObject fire, ash; public Transform footL, footR; public ParticleSystem steam;
        public float Heat { get; private set; } = 1f;
        float cold, shoot = 2.5f, walk, enter = 1.6f, slam = 7f;
        public override bool Open => cold > 0f;
        float Range => (5.2f + Rage * 1.8f + scale) * Mathf.Clamp01(Heat);

        public override void Enter(int hp, float r) { base.Enter(hp, r); Look(); }
        void Look() { bool on = cold <= 0f; if (fire.activeSelf != on) { fire.SetActive(on); ash.SetActive(!on); } }
        protected override void AfterHit() { cold = 0f; Heat = 1f; shoot = 1.2f; Look(); Sfx.Play("roar"); }

        public override void OnShake(bool big, Vector3 dir, Vector3 from)
        {
            if (Dead || cold > 0f || enter > 0f) return;
            if (!big && (from - transform.position).magnitude > 15f) return;
            Heat -= big ? .7f : .3f; Sfx.Play("sizzle"); if (steam) steam.Play();
            foreach (var p in map.GetComponentsInChildren<Puddle>()) if (big) p.PutOut();
            if (Heat <= .05f) { Heat = 0; cold = 4.6f; Look(); Game.I.Hud.Float("불이 꺼졌다! 지금이에요!", transform.position + Vector3.up * scale * 3f, Palette.Gold, 46); }
            else Game.I.Hud.Float("치이익! 불이 약해졌어요", transform.position + Vector3.up * scale * 3f, Palette.Cream, 34);
        }
        protected override void Think(float dt)
        {
            enter -= dt; var to = ToBall; float s = scale;
            float h = Range * 2f; heat.localScale = Vector3.MoveTowards(heat.localScale, new Vector3(h, 1f, h), dt * 16f);
            if (cold > 0f)
            {
                cold -= dt; body.localRotation = Quaternion.Euler(Mathf.Sin(Time.time * 26f) * 4f, 0, wobble.CurrentValue * .3f);
                if (cold <= 0f) { Heat = 1f; Look(); Sfx.Play("roar"); }
                return;
            }
            if (enter > 0f) return;
            Heat = Mathf.Min(1f, Heat + dt * .035f); walk += dt * (4f + Rage * 3f);
            Turn(to, 120f, dt); if (to.magnitude > s) Forward(2.6f + Rage * 2.6f, dt); Bulldoze();
            footL.localPosition = new Vector3(-.4f, .12f + Mathf.Max(0, Mathf.Sin(walk)) * .35f, 0); footR.localPosition = new Vector3(.4f, .12f + Mathf.Max(0, -Mathf.Sin(walk)) * .35f, 0);
            body.localRotation = Quaternion.Euler(0, 0, Mathf.Sin(walk) * 6f + wobble.CurrentValue * .3f);
            if (to.magnitude < Range) { ball.Melt(.2f, dt); Game.I.Hud.Warn("뜨거워요! 떨어지거나 흔들어서 불을 꺼요"); }
            if (to.magnitude < ball.Radius + s * 1.05f) ball.Hit(.85f, to.normalized * 13f + Vector3.up * 6f, 4, "앗 뜨거!");
            if ((shoot -= dt) < 0f)
            {
                int n = 2 + Mathf.RoundToInt(Rage * 3f); shoot = 3f - Rage; Sfx.Play("fire");
                for (int i = 0; i < n; i++) { var o = Random.insideUnitCircle * (i == 0 ? 0f : 7f); Lob(ball.Flat + ball.Velocity * .8f + new Vector3(o.x, 0, o.y), true, s * .5f); }
            }
            if ((slam -= dt) < 0f)
            {
                slam = 8f - Rage * 2f; Sfx.Play("roar");
                for (int i = 0; i < 8; i++) Lob(transform.position + Quaternion.Euler(0, i * 45f, 0) * Vector3.forward * (6f + s * 2f), true, s * .42f);
            }
        }
        protected override void Leave() { heat.gameObject.SetActive(false); }
    }
}
