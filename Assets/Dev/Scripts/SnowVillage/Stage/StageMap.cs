using System.Collections.Generic;
using UnityEngine;

namespace SnowVillage
{
    /// <summary>
    /// 씬에 놓인 스노우볼 하나. 플레이할 때는 이 원본을 복제해서 쓰므로
    /// 에디터에서 집이나 나무를 옮기고, 지우고, 프리팹을 더 놓으면 그대로 게임에 반영된다.
    /// </summary>
    public class StageMap : MonoBehaviour
    {
        public StageInfo info = new StageInfo();
        public float radius = 50f;
        [Header("연결")]
        public Transform contents, shell, spawn;
        [Tooltip("소원을 부탁하는 등불지기")] public Transform keeper;
        public BigTree tree;
        public Frost frost;
        public SnowTracks tracks;
        public Item[] fragments = new Item[3];
        public GameObject[] pillars = new GameObject[3];
        [Tooltip("마지막 빈 스노우볼에서만 쓴다. 이야기가 끝나면 나타난다")] public GameObject keepsake;
        [Header("호수 (반지름 0이면 없음)")]
        public Vector3 lakeCenter; public float lakeRadius;

        public readonly List<Item> Items = new List<Item>();
        public readonly List<Imp> Imps = new List<Imp>();
        public bool[] Banked { get; } = new bool[3];
        public bool[] Awake_ { get; } = new bool[3];
        readonly List<Walker> walkers = new List<Walker>(); readonly List<StagePart> parts = new List<StagePart>();
        readonly SnowTracks.Pen bossPen = new SnowTracks.Pen(); readonly GameObject[] ices = new GameObject[3]; House[] houses; Snowball ball; float impTimer;

        public void Begin(Snowball b)
        {
            ball = b; Items.Clear(); parts.Clear(); walkers.Clear();
            foreach (var it in contents.GetComponentsInChildren<Item>(true)) { it.Init(this); Items.Add(it); }
            foreach (var w in contents.GetComponentsInChildren<Walker>(true)) { w.Init(this); walkers.Add(w); }
            foreach (var p in GetComponentsInChildren<StagePart>(true)) Add(p);
            impTimer = info.impEvery;
            for (int i = 0; i < 3; i++)
            {   // 기억은 처음부터 얼음에 싸인 채 제자리에 있다. 눈더미 속의 것만 숨어 있다.
                var f = fragments[i]; Awake_[i] = false; f.Locked = true;
                if (!f.casing) { ices[i] = Instantiate(Game.I.assets.iceShell, f.transform); ices[i].transform.localPosition = Vector3.up * .55f; ices[i].transform.localScale = Vector3.one / Mathf.Max(.2f, f.transform.localScale.x) * .95f; }
            }
            foreach (var m in contents.GetComponentsInChildren<Mound>()) if (m.content) m.content.gameObject.SetActive(false);
        }
        /// <summary>소원이 이루어져 기억 조각이 깨어난다.</summary>
        public void Wake(int i)
        {
            Awake_[i] = true; var f = fragments[i]; f.Locked = false; if (ices[i]) Destroy(ices[i]); Game.I.Burst(f.transform.position + Vector3.up * .5f, 40, true); Sfx.Play("shatter", .8f);
            foreach (var m in contents.GetComponentsInChildren<Mound>()) if (m.content == fragments[i] && !m.Gone) return;   // 아직 눈더미 속
            f.gameObject.SetActive(true);
        }
        public void Add(StagePart p) { parts.Add(p); p.Init(this, ball); }
        public void Remove(StagePart p) => parts.Remove(p);

        /// <summary>0 = 얼어붙은 마을, 1 = 되찾은 크리스마스.</summary>
        public void SetWarmth(float t)
        {
            if (!tree) { if (keepsake) keepsake.SetActive(t >= 1f); return; }   // 비어 있는 네 번째 스노우볼
            if (houses == null) houses = GetComponentsInChildren<House>(true);
            t = Mathf.Lerp(.32f, 1f, t);   // 잊힌 마을에도 불빛 몇 개는 남아 있다
            tree.SetLit(t);
            int on = Mathf.RoundToInt(houses.Length * Mathf.Clamp01(t));
            for (int i = 0; i < houses.Length; i++) houses[i].SetLit(i < on);
        }

        public bool OnIce(Vector3 p) { if (lakeRadius <= 0) return false; p.y = 0; return (p - lakeCenter).sqrMagnitude < lakeRadius * lakeRadius; }

        public Item Spawn(GameObject prefab, Vector3 pos, Vector3 velocity)
        {
            var it = Instantiate(prefab, pos, Quaternion.Euler(0, Random.value * 360f, 0), contents).GetComponent<Item>();
            it.Init(this); Items.Add(it); it.Toss(velocity); it.GrowIn(); return it;
        }

        public void Tick(float dt)
        {
            frost.Tick(dt, ball);
            foreach (var w in walkers) if (w && w.isActiveAndEnabled) w.Tick(ball, dt);
            for (int i = parts.Count - 1; i >= 0; i--) if (parts[i] && parts[i].isActiveAndEnabled) parts[i].Tick(dt);
            var boss = Game.I.Boss; if (tracks && boss && !(boss is FishBoss)) tracks.Draw(bossPen, boss.transform.position, boss.body.localScale.x * .62f, .85f, !boss.Dead && boss.transform.position.y < .3f);
            for (int i = Imps.Count - 1; i >= 0; i--) if (!Imps[i]) Imps.RemoveAt(i); else Imps[i].Tick(dt);

            if ((impTimer -= dt) < 0f && Imps.Count < info.impMax)
            {
                impTimer = info.impEvery * Random.Range(.7f, 1.2f);
                var d = ball.Flat.sqrMagnitude > 1f ? ball.Flat.normalized : Vector3.forward;
                var p = Quaternion.Euler(0, Random.Range(-50f, 50f), 0) * d * Mathf.Min(frost.Radius - 1f, radius - 2f);
                if ((p - ball.Flat).magnitude > 6f) SpawnImp(p);
            }
            for (int i = 0; i < 3; i++)
            {
                var f = fragments[i]; bool show = f && !f.Absorbed && !f.Locked && !Banked[i] && f.gameObject.activeInHierarchy;
                if (pillars[i].activeSelf != show) pillars[i].SetActive(show);
                if (show) pillars[i].transform.position = new Vector3(f.transform.position.x, 0, f.transform.position.z);
            }
        }

        /// <summary>아직 마을에 남아 있는 kind의 수.</summary>
        public int Stock(string kind) { int n = 0; foreach (var it in Items) if (it && !it.Absorbed && it.fragment < 0 && it.kind == kind && it.gameObject.activeInHierarchy) n++; return n; }
        /// <summary>눈덩이가 품은 kind를 n개까지 제자리로 돌려보낸다. 서리 안쪽이고 눈덩이에서 먼 것부터.</summary>
        public int Regrow(string kind, int n)
        {
            var list = ball.Held.FindAll(x => x && x.fragment < 0 && x.kind == kind && (x.HomePos - ball.Flat).magnitude > ball.Radius + x.need * 1.6f + 2f); float Rank(Item x) => (x.HomePos - ball.Flat).magnitude - (frost.Covers(x.HomePos) ? 200f : 0f); list.Sort((a, b) => Rank(b).CompareTo(Rank(a)));
            int back = 0; foreach (var it in list) { if (back >= n) break; ball.Release(it); it.Return(); back++; } return back;
        }

        public void SpawnImp(Vector3 p)
        {
            var g = Instantiate(Game.I.assets.imp, p, Quaternion.identity, contents);
            var it = g.GetComponent<Item>(); it.Init(this); Items.Add(it);
            var imp = g.GetComponent<Imp>(); imp.Begin(this, ball); Imps.Add(imp);
        }

        /// <summary>크게 흔들기: 온 마을의 물건이 dir 방향으로 떠오른다.</summary>
        public void BigShake(Vector3 dir)
        {
            foreach (var it in Items)
            {
                if (!it || it.Absorbed || !it.canToss || !it.gameObject.activeInHierarchy || it.need > 50f) continue;
                if (it.Locked && (!it.support || !it.support.Lifts(ball.Radius) || !it.support.rooted)) continue;
                if (it.rooted && !it.Lifts(ball.Radius)) continue;
                var v = Random.insideUnitSphere * 2.5f + dir * Random.Range(4f, 7f) + Vector3.up * Random.Range(9f, 13f) * (it.rooted ? .85f : 1f);
                if (it.support) v = -Flat(it.support.transform.position).normalized * 7f + Vector3.up * 5f;
                it.Toss(v);
            }
            foreach (var i in Imps) if (i) i.Stun(3.5f);
            for (int i = parts.Count - 1; i >= 0; i--) if (parts[i]) parts[i].OnShake(true, dir, ball.Pos);
            frost.Push(2.8f); if (tracks) tracks.Refill(.45f);
        }

        /// <summary>톡 치기: 눈덩이 주변만 튀어 오른다.</summary>
        public void Tap(float range)
        {
            foreach (var it in Items)
            {
                if (!it || it.Absorbed || !it.canToss || it.rooted || it.support || !it.gameObject.activeInHierarchy || it.need > 1.6f) continue;
                var d = it.transform.position - ball.Pos; d.y = 0;
                if (d.magnitude < range) it.Toss(-d.normalized * 2f + Vector3.up * Random.Range(5.5f, 7.5f));
            }
            foreach (var i in Imps) if (i && (i.transform.position - ball.Pos).magnitude < range) i.Stun(2.2f);
            for (int i = parts.Count - 1; i >= 0; i--) if (parts[i]) parts[i].OnShake(false, Vector3.zero, ball.Pos);
        }
        static Vector3 Flat(Vector3 v) { v.y = 0; return v; }
    }
}
