using UnityEngine;

namespace SnowVillage
{
    /// <summary>금 간 얼음. 무거울수록 빨리 깨지고, 빠지면 크게 깎이고 물건을 잃는다. 크게 흔들면 다시 언다.</summary>
    public class ThinIce : StagePart
    {
        public float size = 3.4f, breakTime = .85f, openTime = 14f; public GameObject whole, broken;
        float stress, open; bool crossing;
        /// <summary>돌진으로 한 번 건넌 얼음.</summary>
        public bool Crossed { get; private set; }
        public override void Init(StageMap m, Snowball b) { base.Init(m, b); Show(); }
        void Show() { whole.SetActive(open <= 0f); broken.SetActive(open > 0f); }
        public override void OnShake(bool big, Vector3 dir, Vector3 from) { if (big) { open = 0; stress = 0; Show(); } }
        public override void Tick(float dt)
        {
            bool on = FlatDistance(transform.position) < size && ball.Grounded;
            if (open > 0f)
            {
                crossing = false;
                open -= dt; if (open <= 0f) { stress = 0; Show(); return; }
                if (on && FlatDistance(transform.position) < size * .85f)
                {
                    var d = ball.Flat - transform.position; if (d.sqrMagnitude < .1f) d = Vector3.forward;
                    var shore = (transform.position - map.lakeCenter); shore.y = 0;
                    if (ball.Hit(.74f, shore.normalized * 12f + Vector3.up * 10f, 6, "풍덩!")) { Sfx.Play("splash"); Game.I.Burst(transform.position + Vector3.up, 50, true); }
                }
                return;
            }
            stress = on ? stress + dt * (.45f + ball.Radius * .85f) : Mathf.Max(0f, stress - dt * .35f);
            if (on && ball.Dashing) crossing = true;
            if (!on) { whole.transform.localPosition = Vector3.zero; if (crossing) { crossing = false; if (!Crossed && Game.I.WishFor(WishKind.Cross)) { Crossed = true; Sfx.Play("sting", 1.4f, .5f); Game.I.Burst(transform.position + Vector3.up * .3f, 40, true); Game.I.OnIceCrossed(); } } }
            if (on) { Game.I.Hud.Warn("얼음에 금이 가요! 돌진(Shift)으로 지나가요"); whole.transform.localPosition = Random.insideUnitSphere * .05f * stress; if (Random.value < dt * 5f) Sfx.Play("crack", 1.5f, .3f); }
            if (stress > breakTime) { open = openTime; Show(); Sfx.Play("crack"); Game.I.Kick(.5f); }
        }
    }
}
