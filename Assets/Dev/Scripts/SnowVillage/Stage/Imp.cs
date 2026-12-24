using UnityEngine;

namespace SnowVillage
{
    /// <summary>서리 요정. 쫓아와 눈을 갉아먹고 물건을 떨어뜨린다. 돌진으로 깨거나, 흔들어 띄운 뒤 낚아챈다.</summary>
    [RequireComponent(typeof(Item))]
    public class Imp : MonoBehaviour
    {
        public float speed = 5.2f; public Transform body;
        StageMap map; Snowball ball; Item item; float stun, wait = 1f, size = 1f, phase;

        public void Begin(StageMap m, Snowball b)
        {
            map = m; ball = b; item = GetComponent<Item>(); phase = Random.value * 6f;
            size = Mathf.Clamp(b.Radius * .75f, .55f, 1.7f); transform.localScale = Vector3.one * .05f;
            item.need = b.Radius * 1.5f;   // 땅에서는 못 먹고, 띄우면 먹을 수 있다
            Sfx.Play("imp", 1f, .35f);
        }
        public void Stun(float t) => stun = Mathf.Max(stun, t);

        public void Tick(float dt)
        {
            if (!item || item.Absorbed) return;
            transform.localScale = Vector3.MoveTowards(transform.localScale, Vector3.one * size, dt * 3f);
            item.need = Mathf.Max(item.need, ball.Radius * 1.3f); if (item.need * Item.CatchBonus > ball.Radius) item.need = ball.Radius * 1.5f;
            var to = ball.Pos - transform.position; float d3 = to.magnitude; to.y = 0;
            if (ball.Dashing && d3 < ball.Radius + size * .9f) { Shatter(); return; }
            if (item.Flying) return;
            if (stun > 0f) { stun -= dt; body.localRotation = Quaternion.Euler(0, 0, Mathf.Sin(Time.time * 30f) * 12f); return; }
            wait -= dt;
            float hop = Mathf.Abs(Mathf.Sin(Time.time * 6f + phase));
            var p = transform.position; if (wait <= 0f) p += to.normalized * (speed + ball.Radius) * hop * dt * 1.3f;
            foreach (var o in map.Imps) if (o && o != this) { var s = p - o.transform.position; s.y = 0; if (s.magnitude < size * 1.4f) p += s.normalized * dt * 3f; }
            p.y = hop * .7f * size; transform.position = p;
            if (to.sqrMagnitude > .1f) transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(to), dt * 8f);
            body.localRotation = Quaternion.Euler(-hop * 14f, 0, 0);
            if (wait <= 0f && d3 < ball.Radius + size * .75f)
            {
                wait = 1.6f;
                if (ball.Hit(.9f, ball.Velocity * .4f + to.normalized * 4f + Vector3.up * 3f, 2, "야금!")) { Sfx.Play("imp", .8f); }
                item.Toss(-to.normalized * 6f + Vector3.up * 5f); stun = .6f;
            }
        }

        public void Shatter()
        {
            Game.I.Burst(transform.position + Vector3.up * size * .5f, 26, true); Sfx.Play("shatter");
            Game.I.AddEnergy(.14f); Game.I.OnImpBroken(); Game.I.Hud.Float("쨍그랑!", transform.position + Vector3.up * 1.5f, Palette.Ice, 34); Game.I.Kick(.3f);
            Destroy(gameObject);
        }
    }
}
