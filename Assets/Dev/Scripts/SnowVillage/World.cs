using System.Collections.Generic;
using UnityEngine;

namespace SnowVillage
{
    /// <summary>스노우볼 하나의 지형, 마을, 장치를 코드로 만든다.</summary>
    public class World
    {
        public class Patch { public Vector3 pos; public float r, stress, open; public Renderer rend; }
        public class Heater { public Vector3 pos; public float r, off; public GameObject glow; public Item post; }

        public readonly Transform Root;
        public readonly StageInfo Info;
        public float Radius => Info.radius;
        public readonly List<Patch> Patches = new List<Patch>();
        public readonly List<Heater> Heaters = new List<Heater>();
        public readonly Item[] Fragments = new Item[3];
        public Vector3 LakeCenter; public float LakeRadius;
        public readonly Vector3 Start = new Vector3(0, .6f, -15f);

        readonly List<Vector4> used = new List<Vector4>();
        readonly List<Renderer> treeLights = new List<Renderer>();
        Light treeLight;
        class Home { public List<Renderer> glass = new List<Renderer>(), bulbs = new List<Renderer>(); public Light light; public ParticleSystem smoke; public bool lit = true; }
        readonly List<Home> homes = new List<Home>();
        readonly List<GameObject> pillars = new List<GameObject>();

        public World(StageInfo info)
        {
            Info = info;
            Root = new GameObject("World").transform;
            Random.InitState(info.seed);
            Ground(); BigTree();
            used.Add(new Vector4(0, 0, 9f)); used.Add(new Vector4(Start.x, Start.z, 5f));
            if (info.gimmick == Gimmick.IceLake) Lake();

            var houses = new List<Item>();
            Color[] walls = { Palette.Cream, Palette.Brick, Palette.Blue, Palette.Red, Palette.Pine };
            for (int i = 0; i < info.houses; i++)
                if (Spot(4.6f, 14f, Radius - 7f, true, out var p)) houses.Add(House(p, walls[i % walls.Length]));

            if (info.gimmick == Gimmick.HotLamps)
                for (int i = 0; i < 9; i++) if (Spot(3f, 13f, Radius - 7f, true, out var p)) Stove(p);

            for (int i = 0; i < 6; i++) if (Spot(1.2f, 10f, Radius - 6f, true, out var p)) StreetLamp(p, i < 4);
            for (int i = 0; i < info.trees; i++) if (Spot(1.8f, 12f, Radius - 3f, true, out var p)) Pine(p, Random.Range(.8f, 1.5f));
            for (int i = 0; i < 9; i++) if (Spot(1.2f, 9f, Radius - 4f, false, out var p)) Snowman(p);
            for (int i = 0; i < 7; i++) if (Spot(1.4f, 9f, Radius - 4f, true, out var p)) Bench(p);
            for (int i = 0; i < info.people; i++) if (Spot(1f, 9f, Radius - 6f, false, out var p)) Person(p);
            for (int i = 0; i < 34; i++) if (Spot(.6f, 6f, Radius - 3f, false, out var p)) Gift(p);
            for (int i = 0; i < 60; i++) if (Spot(.35f, 5f, Radius - 3f, false, out var p)) Candy(p);

            // 첫 10초: 출발하자마자 품을 것들이 길처럼 이어진다.
            for (int i = 0; i < 18; i++)
            {
                float a = (200f + i * 10f) * Mathf.Deg2Rad, d = 11.5f + Mathf.Sin(i * .9f) * 1.6f;
                Candy(new Vector3(Mathf.Cos(a) * d, 0, Mathf.Sin(a) * d));
            }
            for (int i = 0; i < 5; i++) if (Spot(.6f, 11f, 22f, true, out var p)) Gift(p);

            MakeFragments(houses);
            foreach (var it in Item.All) it.SetHome();
        }

        public bool OnIce(Vector3 p)
        {
            if (LakeRadius <= 0) return false;
            p.y = 0; return (p - LakeCenter).magnitude < LakeRadius;
        }

        bool Spot(float r, float min, float max, bool avoidLake, out Vector3 pos)
        {
            for (int i = 0; i < 60; i++)
            {
                float a = Random.value * Mathf.PI * 2, d = Mathf.Sqrt(Mathf.Lerp(min * min, max * max, Random.value));
                pos = new Vector3(Mathf.Cos(a) * d, 0, Mathf.Sin(a) * d);
                if (avoidLake && LakeRadius > 0 && (pos - LakeCenter).magnitude < LakeRadius + r) continue;
                bool ok = true;
                foreach (var u in used) if (new Vector2(u.x - pos.x, u.y - pos.z).magnitude < u.z + r) { ok = false; break; }
                if (!ok) continue;
                used.Add(new Vector4(pos.x, pos.z, r));
                return true;
            }
            pos = Vector3.zero; return false;
        }

        Item Make(string name, Vector3 pos, float need, Vector3 center, Vector3 size, string cry, float yaw = -1)
        {
            var g = new GameObject(name);
            g.transform.SetParent(Root, false);
            g.transform.SetPositionAndRotation(pos, Quaternion.Euler(0, yaw < 0 ? Random.value * 360f : yaw, 0));
            var c = g.AddComponent<BoxCollider>(); c.center = center; c.size = size;
            var it = g.AddComponent<Item>();
            it.need = need; it.cry = cry; it.col = c;
            return it;
        }

        void Ground()
        {
            var g = new GameObject("Ground"); g.transform.SetParent(Root, false);
            var b = g.AddComponent<BoxCollider>(); b.center = Vector3.down * 2; b.size = new Vector3(Radius * 3, 4, Radius * 3);
            Kit.Part(g.transform, Kit.Cyl, Kit.Mat(Palette.Snow), Vector3.down * .5f, new Vector3(Radius * 2, .5f, Radius * 2));
            // 받침대와 유리. 유리는 바깥에서만 보인다.
            Kit.Part(g.transform, Kit.Cyl, Kit.Mat(Palette.Wood), Vector3.down * 4.6f, new Vector3(Radius * 2.16f, 3.6f, Radius * 2.16f));
            Kit.Part(g.transform, Kit.Cyl, Kit.Mat(Palette.Gold), Vector3.down * 1.4f, new Vector3(Radius * 2.2f, .5f, Radius * 2.2f));
            Kit.Part(g.transform, Kit.Ball, Kit.Glass(Palette.Ice, .13f), Vector3.up * Radius * .18f, Vector3.one * Radius * 2.06f, default, false);
            for (int i = 0; i < 40; i++)
            {   // 가장자리 눈 둔덕
                float a = i / 40f * Mathf.PI * 2, s = Random.Range(4f, 8f);
                Kit.Part(g.transform, Kit.Ball, Kit.Mat(i % 3 == 0 ? Palette.SnowShade : Palette.Snow), new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)) * (Radius - .5f), new Vector3(s, s * .45f, s));
            }
        }

        void BigTree()
        {
            var g = new GameObject("BigTree"); g.transform.SetParent(Root, false);
            var c = g.AddComponent<CapsuleCollider>(); c.radius = 2.2f; c.height = 14; c.center = Vector3.up * 6;
            Kit.Part(g.transform, Kit.Cyl, Kit.Mat(Palette.Wood), Vector3.up, new Vector3(1.2f, 1.2f, 1.2f));
            for (int i = 0; i < 4; i++)
            {
                float w = 7.6f - i * 1.6f, y = 1.6f + i * 2.1f;
                Kit.Part(g.transform, Kit.Cone, Kit.Mat(i % 2 == 0 ? Palette.Pine : Palette.Green), Vector3.up * y, new Vector3(w, 3.9f, w), new Vector3(0, i * 20, 0));
                for (int k = 0; k < 10 - i * 2; k++)
                {
                    float a = (k + i * .5f) / (10 - i * 2) * Mathf.PI * 2;
                    treeLights.Add(Kit.Part(g.transform, Kit.Ball, Kit.Mat(Palette.Steel), new Vector3(Mathf.Cos(a) * w * .43f, y + .4f, Mathf.Sin(a) * w * .43f), Vector3.one * .42f).GetComponent<Renderer>());
                }
            }
            for (int i = 0; i < 2; i++)
                treeLights.Add(Kit.Part(g.transform, Kit.Cube, Kit.Mat(Palette.Steel), Vector3.up * 12.1f, Vector3.one * .95f, new Vector3(45, i * 45, 45)).GetComponent<Renderer>());
            for (int i = 0; i < 3; i++)
            {
                float a = i * 2.1f;
                Kit.Part(g.transform, Kit.Cyl, Kit.Mat(Palette.Cream), new Vector3(0, .02f + i * .012f, 0), new Vector3(15f - i * 2.4f, .02f, 15f - i * 2.4f)).GetComponent<Renderer>().sharedMaterial = Kit.Mat(i % 2 == 0 ? Palette.SnowShade : Palette.Snow);
            }
            var l = new GameObject("TreeLight").AddComponent<Light>();
            l.transform.SetParent(g.transform, false); l.transform.localPosition = new Vector3(0, 6, -6);
            l.type = LightType.Point; l.range = 34; l.intensity = 0; l.color = Palette.Gold;
            treeLight = l;
        }

        /// <summary>0~1. 기억을 모을수록, 복원될수록 트리가 밝아진다.</summary>
        public void LightTree(float t)
        {
            Color[] cs = { Palette.Red, Palette.Gold, Palette.Blue, Palette.Cream };
            int n = Mathf.RoundToInt(treeLights.Count * Mathf.Clamp01(t));
            for (int i = 0; i < treeLights.Count; i++)
                treeLights[i].sharedMaterial = i < n ? Kit.Glow(i >= treeLights.Count - 2 ? Palette.Gold : cs[i % 4], 1.1f) : Kit.Mat(Palette.Steel);
            treeLight.intensity = t * 42f;
            // 집들도 하나씩 불이 켜지고 굴뚝에 연기가 오른다.
            int on = Mathf.RoundToInt(homes.Count * Mathf.Clamp01(t * 1.3f));
            for (int i = 0; i < homes.Count; i++)
            {
                var h = homes[i]; bool lit = i < on;
                if (h.lit == lit) continue;
                h.lit = lit; h.light.enabled = lit;
                foreach (var g in h.glass) g.sharedMaterial = lit ? Kit.Glow(Palette.Gold, 1f) : Kit.Mat(Palette.Steel);
                for (int k = 0; k < h.bulbs.Count; k++) h.bulbs[k].sharedMaterial = lit ? Kit.Glow(k % 2 == 0 ? Palette.Red : Palette.Gold, 1.2f) : Kit.Mat(Palette.Steel);
                if (lit) h.smoke.Play(); else h.smoke.Stop();
            }
        }

        Item House(Vector3 p, Color wall)
        {
            float yaw = Quaternion.LookRotation(-p).eulerAngles.y, h = Random.Range(3f, 4f);
            var it = Make("House", p, 3.1f, new Vector3(0, h * .5f + .5f, 0), new Vector3(5f, h + 1f, 4.4f), "우리 집이 굴러간다!", yaw);
            it.canToss = false;
            var t = it.transform;
            Kit.Part(t, Kit.Cube, Kit.Mat(wall), new Vector3(0, h * .5f, 0), new Vector3(4.8f, h, 4.2f));
            Kit.Part(t, Kit.Roof, Kit.Mat(Palette.Snow), new Vector3(0, h, 0), new Vector3(5.8f, 2.1f, 5f));
            Kit.Part(t, Kit.Roof, Kit.Mat(Palette.Wood), new Vector3(0, h - .16f, 0), new Vector3(5.9f, 2f, 4.8f));
            Kit.Part(t, Kit.Cube, Kit.Mat(Palette.Brick), new Vector3(1.5f, h + 1.4f, -.8f), new Vector3(.7f, 1.8f, .7f));
            Kit.Part(t, Kit.Cube, Kit.Mat(Palette.Snow), new Vector3(1.5f, h + 2.35f, -.8f), new Vector3(.85f, .2f, .85f));
            Kit.Part(t, Kit.Cube, Kit.Mat(Palette.Wood), new Vector3(0, .95f, 2.12f), new Vector3(1f, 1.9f, .1f));
            Kit.Part(t, Kit.Ball, Kit.Mat(Palette.Green), new Vector3(0, 1.45f, 2.2f), new Vector3(.6f, .6f, .1f));
            Kit.Part(t, Kit.Ball, Kit.Mat(Palette.Red), new Vector3(0, 1.2f, 2.24f), new Vector3(.18f, .18f, .1f));
            var home = new Home(); homes.Add(home);
            for (int i = -1; i <= 1; i += 2)
            {
                Kit.Part(t, Kit.Cube, Kit.Mat(Palette.Wood), new Vector3(1.55f * i, 1.75f, 2.1f), new Vector3(1.1f, 1.1f, .1f));
                home.glass.Add(Kit.Part(t, Kit.Cube, Kit.Mat(Palette.Steel), new Vector3(1.55f * i, 1.75f, 2.14f), new Vector3(.9f, .9f, .08f)).GetComponent<Renderer>());
                home.glass.Add(Kit.Part(t, Kit.Cube, Kit.Mat(Palette.Steel), new Vector3(2.41f * i, 1.75f, 0), new Vector3(.06f, .9f, .9f)).GetComponent<Renderer>());
            }
            for (int i = 0; i < 7; i++)
                home.bulbs.Add(Kit.Part(t, Kit.Ball, Kit.Mat(Palette.Steel), new Vector3(-2.4f + i * .8f, h - .15f, 2.5f), Vector3.one * .2f, default, false).GetComponent<Renderer>());
            home.light = new GameObject("WindowLight").AddComponent<Light>();
            home.light.transform.SetParent(t, false); home.light.transform.localPosition = new Vector3(0, 1.7f, 4f);
            home.light.type = LightType.Point; home.light.range = 10; home.light.intensity = 16; home.light.color = Palette.Gold;
            home.smoke = Kit.Particles(t, "Smoke", Kit.Mat(Palette.SnowShade), .5f, 3.5f, 1f, -.03f);
            home.smoke.transform.localPosition = new Vector3(1.5f, h + 2.6f, -.8f); home.smoke.transform.localRotation = Quaternion.Euler(-90, 0, 0);
            var he = home.smoke.emission; he.rateOverTime = 3;
            return it;
        }

        void Pine(Vector3 p, float s)
        {
            var it = Make("Pine", p, 1.15f * s, new Vector3(0, 1.4f, 0) * s, new Vector3(1f, 2.8f, 1f) * s, "우지끈!");
            it.canToss = false;
            var t = it.transform;
            Kit.Part(t, Kit.Cyl, Kit.Mat(Palette.Wood), Vector3.up * .3f * s, new Vector3(.35f, .4f, .35f) * s);
            Kit.Part(t, Kit.Cone, Kit.Mat(Palette.Pine), Vector3.up * .5f * s, new Vector3(2.2f, 1.6f, 2.2f) * s);
            Kit.Part(t, Kit.Cone, Kit.Mat(Palette.Green), Vector3.up * 1.3f * s, new Vector3(1.7f, 1.4f, 1.7f) * s);
            Kit.Part(t, Kit.Cone, Kit.Mat(Palette.Snow), Vector3.up * 2.05f * s, new Vector3(1.1f, 1.1f, 1.1f) * s);
        }

        void StreetLamp(Vector3 p, bool light)
        {
            var it = Make("Lamp", p, 1.4f, new Vector3(0, 1.7f, 0), new Vector3(.4f, 3.4f, .4f), "깜빡!");
            it.canToss = false; var t = it.transform;
            Kit.Part(t, Kit.Cyl, Kit.Mat(Palette.Ink), Vector3.up * 1.5f, new Vector3(.16f, 1.5f, .16f));
            Kit.Part(t, Kit.Ball, Kit.Glow(Palette.Gold, 3f), Vector3.up * 3.1f, Vector3.one * .55f, default, false);
            Kit.Part(t, Kit.Cone, Kit.Mat(Palette.Snow), Vector3.up * 3.3f, new Vector3(.8f, .4f, .8f));
            if (!light) return;
            var l = new GameObject("Light").AddComponent<Light>();
            l.transform.SetParent(t, false); l.transform.localPosition = Vector3.up * 3f;
            l.type = LightType.Point; l.range = 11; l.intensity = 14; l.color = Palette.Gold;
        }

        void Stove(Vector3 p)
        {
            var it = Make("Stove", p, 1.9f, new Vector3(0, .8f, 0), new Vector3(1.1f, 1.6f, 1.1f), "치이익…");
            it.canToss = false; var t = it.transform;
            Kit.Part(t, Kit.Cyl, Kit.Mat(Palette.Ink), Vector3.up * .7f, new Vector3(1f, .7f, 1f));
            Kit.Part(t, Kit.Ball, Kit.Glow(Palette.Orange, 3f), Vector3.up * 1.45f, new Vector3(.8f, .7f, .8f), default, false);
            var disc = Kit.Part(Root, Kit.Cyl, Kit.Beam(Palette.Orange, .4f, .5f), p + Vector3.up * .05f, new Vector3(10f, .02f, 10f), default, false);
            Heaters.Add(new Heater { pos = p, r = 5f, glow = disc, post = it });
        }

        void Snowman(Vector3 p)
        {
            var it = Make("Snowman", p, .85f, new Vector3(0, .8f, 0), new Vector3(.8f, 1.6f, .8f), "안녕, 형!"); var t = it.transform;
            Kit.Part(t, Kit.Ball, Kit.Mat(Palette.Snow), Vector3.up * .4f, Vector3.one * .95f);
            Kit.Part(t, Kit.Ball, Kit.Mat(Palette.Snow), Vector3.up * 1.1f, Vector3.one * .65f);
            Kit.Part(t, Kit.Cone, Kit.Mat(Palette.Orange), new Vector3(0, 1.1f, .28f), new Vector3(.12f, .4f, .12f), new Vector3(90, 0, 0));
            for (int i = -1; i <= 1; i += 2) Kit.Part(t, Kit.Ball, Kit.Mat(Palette.Ink), new Vector3(.12f * i, 1.2f, .28f), Vector3.one * .08f);
            Kit.Part(t, Kit.Cyl, Kit.Mat(Palette.Red), Vector3.up * .83f, new Vector3(.6f, .06f, .6f));
            Kit.Part(t, Kit.Cyl, Kit.Mat(Palette.Ink), Vector3.up * 1.42f, new Vector3(.62f, .03f, .62f));
            Kit.Part(t, Kit.Cyl, Kit.Mat(Palette.Ink), Vector3.up * 1.6f, new Vector3(.4f, .2f, .4f));
        }

        void Bench(Vector3 p)
        {
            var it = Make("Bench", p, .95f, new Vector3(0, .45f, 0), new Vector3(1.8f, .9f, .7f), "삐걱"); var t = it.transform; var w = Kit.Mat(Palette.Wood);
            Kit.Part(t, Kit.Cube, w, new Vector3(0, .45f, 0), new Vector3(1.8f, .1f, .6f));
            Kit.Part(t, Kit.Cube, w, new Vector3(0, .8f, -.28f), new Vector3(1.8f, .4f, .08f), new Vector3(-10, 0, 0));
            Kit.Part(t, Kit.Cube, Kit.Mat(Palette.Snow), new Vector3(0, .53f, .05f), new Vector3(1.5f, .08f, .4f));
            for (int i = -1; i <= 1; i += 2) Kit.Part(t, Kit.Cube, Kit.Mat(Palette.Ink), new Vector3(.75f * i, .22f, 0), new Vector3(.1f, .44f, .5f));
        }

        void Person(Vector3 p)
        {
            string[] cries = { "으아악!", "어어어?!", "나 출근해야 해!", "굴러간다아아", "엄마아!", "이 눈덩이 뭐야!", "또 흔들었어?!" };
            Color[] coats = { Palette.Red, Palette.Blue, Palette.Pine, Palette.Orange, Palette.Steel };
            var it = Make("Person", p, .75f, new Vector3(0, .75f, 0), new Vector3(.6f, 1.5f, .6f), cries[Random.Range(0, cries.Length)]);
            it.walker = true; var t = it.transform; var coat = Kit.Mat(coats[Random.Range(0, coats.Length)]);
            Kit.Part(t, Kit.Cone, coat, Vector3.up * .15f, new Vector3(.85f, 1.1f, .85f));
            Kit.Part(t, Kit.Ball, Kit.Mat(Palette.Skin), Vector3.up * 1.15f, Vector3.one * .48f);
            Kit.Part(t, Kit.Cone, Kit.Mat(Palette.Red), Vector3.up * 1.27f, new Vector3(.5f, .5f, .5f), new Vector3(-12, 0, 0));
            Kit.Part(t, Kit.Ball, Kit.Mat(Palette.Snow), new Vector3(0, 1.76f, -.1f), Vector3.one * .16f);
            for (int i = -1; i <= 1; i += 2)
            {
                Kit.Part(t, Kit.Ball, Kit.Mat(Palette.Ink), new Vector3(.09f * i, 1.18f, .22f), Vector3.one * .07f);
                Kit.Part(t, Kit.Caps, coat, new Vector3(.32f * i, .75f, .08f), new Vector3(.14f, .22f, .14f), new Vector3(-25, 0, 25 * i));
                Kit.Part(t, Kit.Cube, Kit.Mat(Palette.Ink), new Vector3(.14f * i, .09f, .04f), new Vector3(.18f, .18f, .3f));
            }
        }

        void Gift(Vector3 p)
        {
            float s = Random.Range(.4f, .75f);
            var it = Make("Gift", p, s * .72f, Vector3.up * s * .5f, Vector3.one * s, ""); var t = it.transform;
            Color[] cs = { Palette.Red, Palette.Green, Palette.Blue, Palette.Cream }; int k = Random.Range(0, 4);
            var rib = Kit.Mat(k == 3 ? Palette.Red : Palette.Gold);
            Kit.Part(t, Kit.Cube, Kit.Mat(cs[k]), Vector3.up * s * .5f, Vector3.one * s);
            Kit.Part(t, Kit.Cube, rib, Vector3.up * s * .5f, new Vector3(s * .2f, s * 1.03f, s * 1.03f));
            Kit.Part(t, Kit.Cube, rib, Vector3.up * s * .5f, new Vector3(s * 1.03f, s * 1.03f, s * .2f));
            Kit.Part(t, Kit.Ball, rib, Vector3.up * s * 1.1f, new Vector3(.4f, .25f, .4f) * s);
        }

        public Item Candy(Vector3 p)
        {
            var it = Make("Candy", p, Random.Range(.22f, .3f), Vector3.up * .15f, new Vector3(.3f, .3f, .3f), ""); var t = it.transform;
            switch (Random.Range(0, 3))
            {
                case 0: Kit.Part(t, Kit.Ball, Kit.Mat(Palette.Snow), Vector3.up * .15f, Vector3.one * .34f); break;
                case 1:
                    Kit.Part(t, Kit.Ball, Kit.Mat(Palette.Red), Vector3.up * .16f, Vector3.one * .32f);
                    Kit.Part(t, Kit.Cyl, Kit.Mat(Palette.Gold), Vector3.up * .33f, new Vector3(.1f, .04f, .1f)); break;
                default:
                    for (int i = 0; i < 4; i++) Kit.Part(t, Kit.Cyl, Kit.Mat(i % 2 == 0 ? Palette.Red : Palette.Cream), Vector3.up * (.08f + i * .12f), new Vector3(.12f, .06f, .12f));
                    break;
            }
            return it;
        }

        void Lake()
        {
            LakeCenter = new Vector3(0, 0, 29); LakeRadius = 17;
            Kit.Part(Root, Kit.Cyl, Kit.Mat(Palette.Ice), LakeCenter + Vector3.up * .01f, new Vector3(LakeRadius * 2, .02f, LakeRadius * 2), default, false);
            for (int i = 0; i < 6; i++)
            {
                float a = i / 6f * Mathf.PI * 2; var p = LakeCenter + new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)) * 9.5f;
                var g = Kit.Part(Root, Kit.Cyl, Kit.Mat(Palette.SnowShade), p + Vector3.up * .035f, new Vector3(6.4f, .01f, 6.4f), default, false);
                for (int k = 0; k < 5; k++) Kit.Part(g.transform, Kit.Cube, Kit.Mat(Palette.Snow), Vector3.up * 1.2f, new Vector3(.85f, .6f, .015f), new Vector3(0, k * 36 + 10, 0), false);
                Patches.Add(new Patch { pos = p, r = 3.2f, rend = g.GetComponent<Renderer>() });
            }
        }

        void MakeFragments(List<Item> houses)
        {
            // 0: 지붕 위. 흔들어야 떨어진다.
            var h = houses.Count > 0 ? houses[Mathf.Min(1, houses.Count - 1)] : null;
            var pos = h ? new Vector3(h.transform.position.x, h.col.bounds.max.y + 1.2f, h.transform.position.z) : new Vector3(0, 0, 14);
            Fragments[0] = Fragment(0, pos, .45f, h);
            // 1: 얼음 속. 커져야 깰 수 있다.
            if (LakeRadius > 0) pos = LakeCenter; else if (!Spot(2f, 20f, Radius - 9f, true, out pos)) pos = new Vector3(0, 0, 20);
            Fragments[1] = Fragment(1, pos, 1.5f, null);
            Fragments[1].canToss = false;
            Fragments[1].casing = Kit.Part(Fragments[1].transform, Kit.Cube, Kit.Glass(Palette.Ice, .45f), Vector3.up * 1f, new Vector3(2.1f, 2.1f, 2.1f));
            var box = (BoxCollider)Fragments[1].col; box.size = Vector3.one * 2.1f; box.center = Vector3.up;
            // 2: 도망치는 순록이 갖고 있다.
            if (!Spot(1.5f, 18f, Radius - 9f, true, out pos)) pos = new Vector3(16, 0, 0);
            Fragments[2] = Fragment(2, pos, .8f, null);
            Reindeer(Fragments[2]);
        }

        Item Fragment(int i, Vector3 p, float need, Item support)
        {
            var it = Make("Memory" + i, p, need, Vector3.up * .5f, Vector3.one * .9f, Info.memories[i] + "!", 0);
            it.fragment = i; it.support = support;
            if (i != 2)
            {
                Kit.Part(it.transform, Kit.Ball, Kit.Glow(Palette.Gold, 1.7f), Vector3.up * .5f, Vector3.one * .75f, default, false);
                Kit.Part(it.transform, Kit.Cube, Kit.Glow(Palette.Orange, 1.5f), Vector3.up * .5f, Vector3.one * .62f, new Vector3(45, 0, 35), false);
            }
            var pillar = Kit.Part(Root, Kit.Cyl, Kit.Beam(Palette.Gold, .3f, .9f), p, new Vector3(.9f, 30f, .9f), default, false);
            pillars.Add(pillar);
            return it;
        }

        void Reindeer(Item it)
        {
            it.walker = true; it.walkSpeed = 3f; it.fleeSpeed = 10.5f;
            var box = (BoxCollider)it.col; box.center = Vector3.up * .9f; box.size = new Vector3(.7f, 1.7f, 1.5f);
            var t = it.transform; var w = Kit.Mat(Palette.Wood);
            Kit.Part(t, Kit.Caps, w, new Vector3(0, .95f, 0), new Vector3(.62f, .7f, .62f), new Vector3(90, 0, 0));
            Kit.Part(t, Kit.Caps, w, new Vector3(0, 1.35f, .65f), new Vector3(.28f, .35f, .28f), new Vector3(30, 0, 0));
            Kit.Part(t, Kit.Ball, w, new Vector3(0, 1.7f, .9f), new Vector3(.38f, .36f, .55f));
            Kit.Part(t, Kit.Ball, Kit.Glow(Palette.Red, 3f), new Vector3(0, 1.7f, 1.2f), Vector3.one * .2f, default, false);
            for (int i = -1; i <= 1; i += 2)
            {
                Kit.Part(t, Kit.Cyl, w, new Vector3(.2f * i, .4f, .45f), new Vector3(.12f, .4f, .12f));
                Kit.Part(t, Kit.Cyl, w, new Vector3(.2f * i, .4f, -.45f), new Vector3(.12f, .4f, .12f));
                Kit.Part(t, Kit.Cyl, Kit.Mat(Palette.Cream), new Vector3(.22f * i, 2.05f, .8f), new Vector3(.06f, .3f, .06f), new Vector3(0, 0, -28 * i));
                Kit.Part(t, Kit.Cyl, Kit.Mat(Palette.Cream), new Vector3(.38f * i, 2.15f, .8f), new Vector3(.05f, .16f, .05f), new Vector3(0, 0, -75 * i));
                Kit.Part(t, Kit.Ball, Kit.Mat(Palette.Ink), new Vector3(.17f * i, 1.78f, 1f), Vector3.one * .08f);
            }
            Kit.Part(t, Kit.Ball, Kit.Glow(Palette.Gold, 3f), new Vector3(0, 1.55f, -.2f), Vector3.one * .6f, default, false);
        }

        public void Tick(Snowball ball, float dt)
        {
            for (int i = 0; i < 3; i++)
            {
                bool on = !Fragments[i].absorbed && Game.I.Phase == Phase.Collect;
                if (pillars[i].activeSelf != on) pillars[i].SetActive(on);
                if (on) pillars[i].transform.position = Fragments[i].transform.position + Vector3.up * 30f;
            }
            foreach (var h in Heaters)
            {
                h.off -= dt;
                bool on = h.off <= 0 && !h.post.absorbed;
                if (h.glow.activeSelf != on) h.glow.SetActive(on);
                var d = ball.transform.position - h.pos; d.y = 0;
                if (on && Game.I.WorldLive && d.magnitude < h.r) { ball.Melt(ball.Radius * .09f * dt); Game.I.Hud.Warn("녹고 있어요! 흔들면 난로가 꺼져요"); }
            }
            foreach (var p in Patches)
            {
                if (p.open > 0)
                {
                    p.open -= dt;
                    if (p.open <= 0) { p.rend.sharedMaterial = Kit.Mat(Palette.SnowShade); p.stress = 0; }
                }
                var d = ball.transform.position - p.pos; d.y = 0;
                bool on = d.magnitude < p.r && ball.transform.position.y < ball.Radius + .4f && Game.I.WorldLive;
                if (p.open > 0)
                {
                    if (!on) continue;
                    var dir = LakeCenter * .35f - p.pos; dir.y = 0;
                    Game.I.Hud.Float("풍덩!", p.pos + Vector3.up * 2, Palette.Ice, 48); Sfx.Play("splash"); Game.I.Kick(.8f);
                    ball.Damage(ball.Radius > .8f ? .88f : 1f, dir.normalized * 13f + Vector3.up * 9f);
                    continue;
                }
                p.stress = on ? p.stress + dt * (.7f + ball.Radius * .5f) : Mathf.Max(0, p.stress - dt * .5f);
                if (on) Game.I.Hud.Warn("얼음이 갈라져요! 멈추지 마세요");
                if (p.stress > 1.2f) { p.open = 7f; p.rend.sharedMaterial = Kit.Mat(Palette.Night); Sfx.Play("crack"); }
            }
        }

        public void Destroy() { Item.All.Clear(); Root.gameObject.SetActive(false); Object.Destroy(Root.gameObject); }
    }
}
