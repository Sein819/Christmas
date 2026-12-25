using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace SnowVillage.EditorTools
{
    /// <summary>재질, 메시, 프리팹을 프로젝트 파일로 저장하는 도우미.</summary>
    public static class Kit
    {
        public const string Dev = "Assets/Dev/", MatDir = Dev + "Materials/Village/", ModelDir = Dev + "Models/Village/", PrefabDir = Dev + "Prefabs/", TexDir = Dev + "Sprites/Village/";
        static readonly Dictionary<string, Material> mats = new Dictionary<string, Material>();
        public static Material Village, Snow, Silver, Trim, GlassOut, GlassIn, Ice, IceCube, Beam, Heat, Warning, Shadow, FrostGround, FrostWall, PSnow, PGold, PIce, PSmoke, PFire, Fire, Aim, Tracks, Halo, Ghost;

        public static void Folder(string path)
        {
            path = path.TrimEnd('/'); if (AssetDatabase.IsValidFolder(path)) return;
            var parent = Path.GetDirectoryName(path).Replace('\\', '/'); Folder(parent); AssetDatabase.CreateFolder(parent, Path.GetFileName(path));
        }
        public static void Begin() { mats.Clear(); foreach (var d in new[] { MatDir, ModelDir, PrefabDir, TexDir }) Folder(d); }

        public static Texture2D SaveTexture(Texture2D t, string path, bool point, bool clampMip = false, int max = 2048)
        {
            File.WriteAllBytes(path, t.EncodeToPNG()); Object.DestroyImmediate(t); AssetDatabase.ImportAsset(path);
            var im = (TextureImporter)AssetImporter.GetAtPath(path); im.textureType = TextureImporterType.Default; im.mipmapEnabled = !point; im.filterMode = point ? FilterMode.Point : FilterMode.Trilinear; im.wrapMode = TextureWrapMode.Clamp; im.anisoLevel = point ? 1 : 8; im.maxTextureSize = max;
            im.textureCompression = point ? TextureImporterCompression.Uncompressed : TextureImporterCompression.CompressedHQ; im.SaveAndReimport(); return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }
        static Material Save(Material m, string name)
        {
            m.name = name; string p = MatDir + name + ".mat"; var old = AssetDatabase.LoadAssetAtPath<Material>(p);
            if (old) { old.shader = m.shader; old.CopyPropertiesFromMaterial(m); old.shaderKeywords = m.shaderKeywords; old.renderQueue = m.renderQueue; EditorUtility.SetDirty(old); return old; }
            AssetDatabase.CreateAsset(m, p); return m;
        }
        public static Material Lit(string name, Color c, float smooth, float metal = 0, Texture2D tex = null, Texture2D emi = null, float power = 0, float alpha = 1, bool reflect = false)
        {
            if (mats.TryGetValue(name, out var got) && got) return got;
            var m = new Material(Shader.Find("Universal Render Pipeline/Lit")); c.a = alpha; m.SetColor("_BaseColor", c); m.SetFloat("_Smoothness", smooth); m.SetFloat("_Metallic", metal); m.enableInstancing = true;
            if (tex) m.SetTexture("_BaseMap", tex);
            if (power > 0) { m.EnableKeyword("_EMISSION"); m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive; /* None이면 URP가 재질을 다시 검사할 때 발광을 꺼 버린다 */ m.SetColor("_EmissionColor", (emi ? Color.white : c) * power); if (emi) m.SetTexture("_EmissionMap", emi); }
            if (!reflect) { m.SetFloat("_EnvironmentReflections", 0); m.EnableKeyword("_ENVIRONMENTREFLECTIONS_OFF"); }
            if (alpha < 1)
            {
                m.SetFloat("_Surface", 1); m.SetFloat("_Blend", 0); m.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha); m.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha); m.SetFloat("_SrcBlendAlpha", 1); m.SetFloat("_DstBlendAlpha", 10); m.SetFloat("_ZWrite", 0);
                m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT"); m.SetOverrideTag("RenderType", "Transparent"); m.renderQueue = 3000; m.SetShaderPassEnabled("DepthOnly", false); m.SetShaderPassEnabled("SHADOWCASTER", false);
            }
            return mats[name] = Save(m, name);
        }
        public static Material Custom(string name, string shader, System.Action<Material> set) { var m = new Material(Shader.Find(shader)); set(m); return mats[name] = Save(m, name); }

        public static void Materials()
        {
            var a = new Texture2D(32, 4, TextureFormat.RGBA32, false); var e = new Texture2D(32, 4, TextureFormat.RGBA32, false);
            for (int x = 0; x < 32; x++) for (int y = 0; y < 4; y++) { bool ok = x < Palette.Count; var c = ok ? Palette.Of((Sw)x) : Color.white; a.SetPixel(x, y, c); e.SetPixel(x, y, ok && Palette.Glows((Sw)x) ? c : Color.black); }
            var pt = SaveTexture(a, TexDir + "Palette.png", true); var et = SaveTexture(e, TexDir + "PaletteGlow.png", true);
            Village = Lit("M_Village", Color.white, .22f, 0, pt, et, 2.4f); Snow = Lit("M_Snow", Palette.Snow, .3f);
            Silver = Lit("M_Silver", new Color(.86f, .89f, .94f), .86f, 1, reflect: true); Trim = Lit("M_Gold", new Color(1f, .78f, .36f), .8f, 1, reflect: true);
            Ice = Lit("M_LakeIce", new Color(.42f, .68f, .84f), .9f, .15f, reflect: true); IceCube = Lit("M_IceCube", new Color(.62f, .88f, 1f), .92f, 0, alpha: .42f, reflect: true);
            Beam = Lit("M_Beam", Palette.Gold, .1f, power: 1.9f, alpha: .34f); Shadow = Lit("M_FishShadow", new Color(.05f, .12f, .25f), .1f, alpha: .62f); Fire = Lit("M_Fire", new Color(1f, .5f, .16f), .1f, power: 2.6f);
            Tracks = Custom("M_TrackStamp", "SnowVillage/Track Stamp", m => { });
            PSnow = Lit("M_FxSnow", Palette.Snow, .1f, power: .25f); PGold = Lit("M_FxGold", new Color(1f, .8f, .4f), .1f, power: 2.2f); PIce = Lit("M_FxIce", new Color(.6f, .9f, 1f), .8f, power: .7f); PSmoke = Lit("M_FxSmoke", new Color(.62f, .68f, .8f), .05f); PFire = Lit("M_FxFire", new Color(1f, .45f, .12f), .1f, power: 2.4f);
            GlassOut = Custom("M_GlobeGlass", "SnowVillage/Globe Glass", m => { m.SetFloat("_Cull", 2); m.SetFloat("_Rim", 2.6f); m.SetFloat("_Strength", .75f); m.SetFloat("_Window", .75f); });
            GlassIn = Custom("M_GlobeGlassInside", "SnowVillage/Globe Glass", m => { m.SetFloat("_Cull", 1); m.SetFloat("_Rim", 3.2f); m.SetFloat("_Strength", .3f); m.SetFloat("_Window", 0f); });
            FrostGround = Custom("M_FrostGround", "SnowVillage/Frost Ground", m => { });
            Material Mist(string n, string shape, float idx, Color c, float glow, float cull = 0) => Custom(n, "SnowVillage/Mist", m => { m.EnableKeyword(shape); m.SetFloat("_Shape", idx); m.SetColor("_Color", c); m.SetFloat("_Glow", glow); m.SetFloat("_Cull", cull); });
            FrostWall = Mist("M_FrostWall", "_SHAPE_WALL", 0, new Color(.66f, .9f, 1f, .75f), 1.15f); Heat = Mist("M_Heat", "_SHAPE_DISC", 1, new Color(1f, .42f, .12f, .8f), 1.5f); Halo = Custom("M_Halo", "SnowVillage/Halo", m => { m.SetColor("_Color", new Color(1f, .74f, .42f)); m.SetFloat("_Glow", .4f); }); Ghost = Custom("M_Memory", "SnowVillage/Memory", m => m.renderQueue = 3020); Warning = Mist("M_Warning", "_SHAPE_RING", 2, new Color(1f, .25f, .2f, .75f), 1.5f);
        }

        // ---------- 메시와 프리팹 ----------
        static string lib;
        public static void MeshLibrary(string name) { lib = ModelDir + name + ".asset"; AssetDatabase.DeleteAsset(lib); }
        public static Mesh Save(Sculpt s, string name)
        {
            var m = s.Bake(name); if (AssetDatabase.LoadMainAssetAtPath(lib) == null) AssetDatabase.CreateAsset(m, lib); else AssetDatabase.AddObjectToAsset(m, lib); return m;
        }
        public static GameObject Go(string name, Transform parent = null, Vector3 pos = default) { var g = new GameObject(name); if (parent) g.transform.SetParent(parent, false); g.transform.localPosition = pos; return g; }
        public static GameObject Mesh(string name, Transform parent, Mesh mesh, Material mat, Vector3 pos = default, bool shadow = true)
        {
            var g = Go(name, parent, pos); g.AddComponent<MeshFilter>().sharedMesh = mesh; var r = g.AddComponent<MeshRenderer>(); r.sharedMaterial = mat;
            if (!shadow) { r.shadowCastingMode = ShadowCastingMode.Off; r.receiveShadows = false; } return g;
        }
        public static GameObject Mesh(string name, Transform parent, Sculpt s, Material mat, Vector3 pos = default, bool shadow = true) => Mesh(name, parent, Save(s, name), mat, pos, shadow);
        public static GameObject Prefab(GameObject g, string folder)
        {
            Folder(PrefabDir + folder); var p = PrefabUtility.SaveAsPrefabAsset(g, PrefabDir + folder + "/" + g.name + ".prefab"); Object.DestroyImmediate(g); return p;
        }
        public static GameObject Place(GameObject prefab, Transform parent, Vector3 pos, float yaw)
        { var g = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent); g.transform.localPosition = pos; g.transform.localRotation = Quaternion.Euler(0, yaw, 0); return g; }

        static Mesh bead;
        public static void ResetBead() => bead = null;
        public static ParticleSystem Particles(Transform parent, string name, Material mat, float size, float life, float speed, float gravity, int max = 600)
        {
            if (!bead) bead = Save(new Sculpt().Ball(Sw.Snow, Vector3.zero, 1f, 6), "Bead");
            var g = Go(name, parent); var ps = g.AddComponent<ParticleSystem>(); ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main; main.playOnAwake = false; main.loop = true; main.startSize = new ParticleSystem.MinMaxCurve(size * .5f, size); main.startLifetime = new ParticleSystem.MinMaxCurve(life * .7f, life); main.startSpeed = new ParticleSystem.MinMaxCurve(speed * .4f, speed); main.gravityModifier = gravity; main.maxParticles = max; main.simulationSpace = ParticleSystemSimulationSpace.World;
            var em = ps.emission; em.rateOverTime = 0; var so = ps.sizeOverLifetime; so.enabled = true; so.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(new Keyframe(0, 1), new Keyframe(.7f, 1), new Keyframe(1, 0)));
            var r = g.GetComponent<ParticleSystemRenderer>(); r.renderMode = ParticleSystemRenderMode.Mesh; r.mesh = bead; r.sharedMaterial = mat; r.shadowCastingMode = ShadowCastingMode.Off; r.receiveShadows = false; return ps;
        }
        public static void Shape(ParticleSystem p, ParticleSystemShapeType t, float r, Vector3 scale, Vector3 euler) { var s = p.shape; s.shapeType = t; s.radius = r; s.scale = scale; p.transform.localRotation = Quaternion.Euler(euler); }
        public static Light Lamp(Transform parent, Vector3 pos, Color c, float range, float power) { var l = Go("Light", parent, pos).AddComponent<Light>(); l.type = LightType.Point; l.range = range; l.intensity = power; l.color = c; l.shadows = LightShadows.None; return l; }
    }
}
