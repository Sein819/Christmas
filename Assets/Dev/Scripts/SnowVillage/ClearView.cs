using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace SnowVillage
{
    /// <summary>카메라와 눈덩이 사이를 가리는 건물과 나무를 잠깐 투명하게 한다(그림자는 남긴다).</summary>
    public class ClearView : MonoBehaviour
    {
        public Game game;
        readonly RaycastHit[] hits = new RaycastHit[24]; readonly Collider[] near = new Collider[16];
        readonly Dictionary<Transform, Renderer[]> hidden = new Dictionary<Transform, Renderer[]>(); readonly HashSet<Transform> now = new HashSet<Transform>(); readonly List<Transform> gone = new List<Transform>();

        void LateUpdate()
        {
            now.Clear();
            if (game.WorldLive && game.Cam)
            {
                var from = game.Ball.Pos + Vector3.up * game.Ball.Radius * .4f; var to = game.Cam.transform.position; var d = to - from;
                int n = Physics.SphereCastNonAlloc(from, .7f, d.normalized, hits, d.magnitude); for (int i = 0; i < n; i++) Consider(hits[i].collider);
                n = Physics.OverlapSphereNonAlloc(to, 1.2f, near); for (int i = 0; i < n; i++) Consider(near[i]);
            }
            foreach (var t in now) if (!hidden.ContainsKey(t)) { var r = t.GetComponentsInChildren<Renderer>(); hidden[t] = r; Set(r, ShadowCastingMode.ShadowsOnly); }
            gone.Clear(); foreach (var k in hidden) if (!k.Key || !now.Contains(k.Key)) gone.Add(k.Key);
            foreach (var t in gone) { Set(hidden[t], ShadowCastingMode.On); hidden.Remove(t); }
        }
        void Consider(Collider c)
        {
            if (!c || c.attachedRigidbody == game.Ball.rb) return;
            if (game.Room) { if (c.transform.parent == game.Room.props) now.Add(c.transform); return; }
            var it = c.GetComponentInParent<Item>(); if (it ? it.need > 1f && !it.Absorbed && it.fragment < 0 : c.GetComponentInParent<BigTree>()) now.Add(it ? it.transform : c.transform);
        }
        static void Set(Renderer[] list, ShadowCastingMode m) { foreach (var r in list) if (r && r is MeshRenderer) r.shadowCastingMode = m; }
    }
}
