using UnityEngine;

namespace SnowVillage
{
    /// <summary>눈더미. 크게 흔들어야 눈이 날아가고 속에 묻힌 것이 나온다.</summary>
    public class Mound : StagePart
    {
        public Item content; public GameObject[] surprise; public Collider col; public Renderer rend; bool gone; public bool Gone => gone;
        public override void Init(StageMap m, Snowball b) { base.Init(m, b); }
        public override void OnShake(bool big, Vector3 dir, Vector3 from)
        {
            if (gone || !big) return;
            gone = true; col.enabled = false; rend.enabled = false; Game.I.Burst(transform.position + Vector3.up, 60, false);
            if (content && !map.Awake_[content.fragment]) { content.transform.position = transform.position; }
            else if (content) { content.gameObject.SetActive(true); content.Toss(Vector3.up * 9f - transform.position.normalized * 2f); Game.I.Hud.Float("찾았다!", transform.position + Vector3.up * 3f, Palette.Gold, 48); Sfx.Play("sting"); }
            else foreach (var s in surprise) map.Spawn(s, transform.position + Vector3.up, new Vector3(Random.Range(-3f, 3f), Random.Range(7f, 11f), Random.Range(-3f, 3f)));
        }
    }
}
