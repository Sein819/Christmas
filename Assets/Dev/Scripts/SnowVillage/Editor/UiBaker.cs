using UnityEditor;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace SnowVillage.EditorTools
{
    /// <summary>HUD 캔버스를 씬에 만든다. 그림은 Assets/Dev/Sprites/UI, 글꼴은 Assets/Dev/Fonts.</summary>
    public static class UiBaker
    {
        const string Dir = "Assets/Dev/Sprites/UI/"; static Font font;
        static readonly Color Brown = Palette.Brown, Wine = new Color(.55f, .12f, .17f);
        public static Sprite S(string n) => AssetDatabase.LoadAssetAtPath<Sprite>(Dir + n + ".png");
        static Vector2 v(float x, float y) => new Vector2(x, y);

        public static void ImportSprites()
        {
            foreach (var id in AssetDatabase.FindAssets("t:Texture2D", new[] { Dir.TrimEnd('/') }))
            {
                var p = AssetDatabase.GUIDToAssetPath(id); var n = System.IO.Path.GetFileNameWithoutExtension(p); var im = (TextureImporter)AssetImporter.GetAtPath(p);
                float b = n == "panel_paper" ? 110 : n == "panel_night" ? 54 : n.StartsWith("button") ? 62 : n == "keycap" ? 24 : n == "bar_frame" ? 31 : 0;
                im.textureType = TextureImporterType.Sprite; im.spriteImportMode = SpriteImportMode.Single; im.mipmapEnabled = false; im.alphaIsTransparency = true; im.textureCompression = TextureImporterCompression.Uncompressed; im.wrapMode = TextureWrapMode.Clamp;
                im.spriteBorder = n.StartsWith("button") ? new Vector4(62, 0, 62, 0) : new Vector4(b, b, b, b); var st = new TextureImporterSettings(); im.ReadTextureSettings(st); st.spriteMeshType = SpriteMeshType.FullRect; im.SetTextureSettings(st); im.SaveAndReimport();
            }
        }

        static RectTransform R(string n, Transform p, Vector2 min, Vector2 max, Vector2 pivot, Vector2 pos, Vector2 size)
        { var r = new GameObject(n, typeof(RectTransform)).GetComponent<RectTransform>(); r.SetParent(p, false); r.anchorMin = min; r.anchorMax = max; r.pivot = pivot; r.anchoredPosition = pos; r.sizeDelta = size; return r; }
        static RectTransform At(string n, Transform p, Vector2 a, Vector2 pos, Vector2 size) => R(n, p, a, a, a, pos, size);
        static RectTransform Fill(string n, Transform p) => R(n, p, Vector2.zero, Vector2.one, v(.5f, .5f), Vector2.zero, Vector2.zero);
        static Image Img(RectTransform r, string sprite, Color c, bool sliced = false, float ppu = 1f, bool hit = false)
        { var i = r.gameObject.AddComponent<Image>(); if (sprite != null) i.sprite = S(sprite); i.color = c; i.type = sliced ? Image.Type.Sliced : Image.Type.Simple; i.pixelsPerUnitMultiplier = ppu; i.raycastTarget = hit; return i; }
        static Text Txt(RectTransform r, string s, int size, Color c, TextAnchor a, bool shadow = true, bool outline = false)
        {
            var t = r.gameObject.AddComponent<Text>(); t.font = font; t.text = s; t.fontSize = size; t.color = c; t.alignment = a; t.raycastTarget = false; t.horizontalOverflow = HorizontalWrapMode.Wrap; t.verticalOverflow = VerticalWrapMode.Overflow; t.lineSpacing = 1.02f;
            if (outline) { var o = r.gameObject.AddComponent<Outline>(); o.effectColor = new Color(.08f, .1f, .2f, .85f); o.effectDistance = v(2, -2); }
            if (shadow) { var h = r.gameObject.AddComponent<Shadow>(); h.effectColor = new Color(.06f, .08f, .18f, .6f); h.effectDistance = v(2, -3); } return t;
        }
        /// <summary>글이 길면(특히 영어) 칸에 맞게 줄인다.</summary>
        static Text Fit(Text t, int min) { t.resizeTextForBestFit = true; t.resizeTextMinSize = min; t.resizeTextMaxSize = t.fontSize; t.verticalOverflow = VerticalWrapMode.Truncate; return t; }
        static Button Btn(RectTransform r, string sprite, string label, int size, out Text text, bool sliced = true)
        {
            var im = Img(r, sprite, Color.white, sliced, 1.27f, true); var b = r.gameObject.AddComponent<Button>(); b.targetGraphic = im; var c = b.colors; c.highlightedColor = new Color(1f, .93f, .76f); c.pressedColor = new Color(.78f, .7f, .62f); c.selectedColor = Color.white; c.fadeDuration = .08f; b.colors = c; var nav = b.navigation; nav.mode = Navigation.Mode.None; b.navigation = nav;
            text = null; if (label != null) { var tr = Fill("Label", r); tr.offsetMin = v(18, 8); tr.offsetMax = v(-18, 0); text = Txt(tr, label, size, Palette.Cream, TextAnchor.MiddleCenter); } return b;
        }
        static void Ribbon(Transform p, Vector2 a, Vector2 pos, Vector2 size, string s, int fs, out Text t)
        { var r = At("Ribbon", p, a, pos, size); r.pivot = v(.5f, .5f); Img(r, "ribbon", Color.white); var tr = Fill("Text", r); tr.offsetMin = v(size.x * .1f, size.y * .2f); tr.offsetMax = v(-size.x * .1f, -size.y * .2f); t = Txt(tr, s, fs, Palette.Cream, TextAnchor.MiddleCenter); }
        static Text Key(Transform p, float x, string key, string what, float w = 52)
        { var r = At("Key_" + key, p, v(0, 0), v(x, 0), v(w, 46)); Img(r, "keycap", Color.white, true, 1.6f); var t = Fill("Text", r); t.offsetMin = v(0, 5); Txt(t, key, 21, Brown, TextAnchor.MiddleCenter, false); var l = At("What", p, v(0, 0), v(x + w + 9, 3), v(180, 42)); return Txt(l, what, 24, Palette.Cream, TextAnchor.MiddleLeft, false, true); }

        static Button Pill(RectTransform r, string label)
        { var b = Btn(r, "panel_night", label, 28, out var t); ((Image)b.targetGraphic).pixelsPerUnitMultiplier = 1.75f; t.rectTransform.offsetMin = new Vector2(12, 2); Fit(t, 18); return b; }
        /// <summary>이름, 막대, 퍼센트가 한 줄인 소리 조절.</summary>
        static Slider Level(Transform p, string name, float y, string label, out Text value)
        {
            Vector2 tl = v(0, 1), left = v(0, .5f); Fit(Txt(R(name + "Label", p, tl, tl, left, v(76, y), v(230, 60)), label, 34, Brown, TextAnchor.MiddleLeft, false), 20); value = Txt(R(name + "Value", p, tl, tl, left, v(716, y), v(110, 60)), "100%", 30, Brown, TextAnchor.MiddleRight, false);
            var r = R(name, p, tl, tl, left, v(312, y), v(386, 56)); var s = r.gameObject.AddComponent<Slider>(); Img(R("Hit", r, Vector2.zero, Vector2.one, v(.5f, .5f), Vector2.zero, Vector2.zero), null, Color.clear, hit: true);
            var bg = R("Back", r, v(0, .5f), v(1, .5f), v(.5f, .5f), Vector2.zero, v(0, 22)); Img(bg, "bar_frame", new Color(1, 1, 1, .45f), true, 2.8f); var area = R("Area", r, v(0, .5f), v(1, .5f), v(.5f, .5f), Vector2.zero, v(-44, 22));
            var fill = R("Fill", area, Vector2.zero, Vector2.one, v(.5f, .5f), Vector2.zero, v(44, 0)); Img(fill, "button_red", Color.white, true, 6f); var knobs = R("Knobs", r, Vector2.zero, Vector2.one, v(.5f, .5f), Vector2.zero, v(-44, 0)); var k = R("Knob", knobs, v(1, 0), v(1, 1), v(.5f, .5f), Vector2.zero, v(52, -4));
            s.targetGraphic = Img(k, "medal", Color.white, hit: true); s.fillRect = fill; s.handleRect = k; s.minValue = 0; s.maxValue = 1; s.value = 1; var nav = s.navigation; nav.mode = Navigation.Mode.None; s.navigation = nav; return s;
        }

        public static Hud Build(Transform parent)
        {
            font = AssetDatabase.LoadAssetAtPath<Font>("Assets/Dev/Fonts/SnowballRoundKR.ttf");
            var root = new GameObject("HUD", typeof(RectTransform)); root.transform.SetParent(parent, false); var cv = root.AddComponent<Canvas>(); cv.renderMode = RenderMode.ScreenSpaceOverlay; var sc = root.AddComponent<CanvasScaler>(); sc.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize; sc.referenceResolution = v(1920, 1080); sc.matchWidthOrHeight = .5f; root.AddComponent<GraphicRaycaster>();
            var es = new GameObject("EventSystem"); es.transform.SetParent(parent, false); es.AddComponent<EventSystem>(); es.AddComponent<InputSystemUIInputModule>();
            var h = root.AddComponent<Hud>(); var T = root.transform; Vector2 tl = v(0, 1), tr = v(1, 1), tc = v(.5f, 1), mc = v(.5f, .5f), bc = v(.5f, 0), bl = v(0, 0), br = v(1, 0);
            h.medalOn = S("medal"); h.medalOff = S("medal_off"); h.starOn = S("icon_flake"); h.starOff = S("icon_flake_off"); h.bellOn = S("icon_bell"); h.bellOff = S("icon_bell_off");

            // ---- 플레이 화면 ----
            var cold = Fill("ColdOverlay", T); h.coldOverlay = Img(cold, "frost_overlay", new Color(1, 1, 1, 0));
            var play = Fill("Play", T); h.play = play.gameObject;
            h.slots = new Image[3]; h.slotIcons = new Image[3];
            for (int i = 0; i < 3; i++) { var m = At("Memory_" + (i + 1), play, tl, v(78 + i * 98, -76), v(86, 86)); m.pivot = mc; h.slots[i] = Img(m, "medal_off", Color.white); var ic = R("Icon", m, mc, mc, mc, v(0, 1), v(58, 58)); h.slotIcons[i] = Img(ic, "icon_mem_mitten", Color.white); }
            var gp = At("Goal", play, tl, v(34, -134), v(600, 104)); h.goalPanel = gp; Img(gp, "panel_night", Color.white, true, 1.6f);
            var gt = Fill("Text", gp); gt.offsetMin = v(28, 10); gt.offsetMax = v(-24, -8); h.goal = Fit(Txt(gt, "", 30, Palette.Cream, TextAnchor.MiddleLeft, false), 18); h.goalHow = Fit(Txt(R("How", gp, v(0, 0), v(1, 0), v(.5f, 0), v(2, 14), v(-52, 66)), "", 23, Palette.Gold, TextAnchor.UpperLeft, false), 15);
            h.size = Txt(At("Size", play, tr, v(-40, -22), v(420, 84)), "100cm", 62, Palette.Cream, TextAnchor.MiddleRight, true, true);
            var fr = At("FrostBar", play, tc, v(0, -34), v(460, 50)); h.frostRoot = fr.gameObject; var fb = R("Frame", fr, mc, mc, mc, v(0, 0), v(400, 30)); Img(fb, "bar_frame", Color.white, true, 2.1f); var fm = Fill("Area", fb); fm.offsetMin = v(12, 7); fm.offsetMax = v(-12, -7); fm.localScale = new Vector3(-1, 1, 1); var ff = Fill("Fill", fm); Img(ff, "bar_ice", Color.white); h.frostFill = ff; Img(At("Tree", fr, v(0, .5f), v(-6, 0), v(58, 58)), "icon_tree", Color.white); Img(At("Frost", fr, v(1, .5f), v(0, 0), v(48, 48)), "icon_flake", Color.white);
            // 흔들기 게이지
            var gz = R("ShakeGauge", play, bc, bc, v(.5f, .1f), v(0, 74), v(136, 170)); h.gauge = gz; var gl = R("Glow", gz, mc, mc, mc, v(0, 22), v(310, 310)); h.gaugeGlow = Img(gl, "glow", new Color(1f, .85f, .45f, 0)); Img(Fill("Back", gz), "gauge_back", Color.white); h.gaugeFill = Img(Fill("Fill", gz), "gauge_fill", Color.white); h.gaugeFill.type = Image.Type.Filled; h.gaugeFill.fillMethod = Image.FillMethod.Vertical; h.gaugeFill.fillOrigin = 0; h.gaugeFill.fillAmount = .3f; Img(Fill("Frame", gz), "gauge_frame", Color.white);
            h.shakeHint = Txt(R("Hint", play, bc, bc, bc, v(0, 12), v(700, 36)), "톡 눌러 살짝 흔들기", 27, Palette.Cream, TextAnchor.MiddleCenter, false, true);
            var keys = R("Keys", play, br, br, v(0, 0), v(-520, 22), v(500, 46)); h.spaceWhat = Key(keys, 0, "Space", "흔들기", 84); Key(keys, 186, "Shift", "돌진", 74); Key(keys, 350, "Esc", "멈춤", 60);
            var cb = At("Combo", play, v(1, .5f), v(-56, 40), v(620, 120)); cb.pivot = v(1, .5f); h.comboRoot = cb; h.combo = Txt(R("Text", cb, v(0, 0), v(1, 1), mc, v(0, 14), v(0, 0)), "5", 66, Palette.Gold, TextAnchor.MiddleRight, true, true); var cf = R("Bar", cb, v(1, 0), v(1, 0), v(1, 0), v(0, 4), v(230, 18)); Img(cf, "bar_frame", Color.white, true, 3.4f); var ca = Fill("Area", cf); ca.offsetMin = v(7, 5); ca.offsetMax = v(-7, -5); h.comboBar = Fill("Fill", ca); Img(h.comboBar, null, Palette.Gold);
            h.warn = Txt(R("Warn", play, bc, bc, bc, v(0, 256), v(1300, 60)), "", 38, Palette.Orange, TextAnchor.MiddleCenter, true, true);
            h.whisper = Fit(Txt(R("Whisper", play, tc, tc, tc, v(170, -112), v(1000, 60)), "", 38, Palette.Gold, TextAnchor.MiddleCenter, true, true), 24);
            var ar = R("Arrow", play, mc, mc, mc, v(0, 300), v(66, 66)); Img(ar, "pointer", Color.white); h.arrow = ar; h.arrowDist = Txt(R("Distance", play, mc, mc, mc, v(0, 250), v(140, 36)), "20m", 25, Palette.Cream, TextAnchor.MiddleCenter, false, true);
            var bs = At("Boss", play, tc, v(0, -22), v(560, 116)); h.bossRoot = bs.gameObject; h.bossName = Txt(R("Name", bs, tl, tr, tc, v(0, 0), v(200, 54)), "-", 40, Palette.Gold, TextAnchor.MiddleCenter, true, true); h.bells = new Image[6]; var row = R("Bells", bs, bc, bc, bc, v(0, 4), v(400, 52)); var hl = row.gameObject.AddComponent<HorizontalLayoutGroup>(); hl.childAlignment = TextAnchor.MiddleCenter; hl.spacing = 6; hl.childForceExpandWidth = hl.childForceExpandHeight = false; hl.childControlWidth = hl.childControlHeight = false; for (int i = 0; i < 6; i++) h.bells[i] = Img(R("Bell_" + (i + 1), row, mc, mc, mc, Vector2.zero, v(52, 52)), "icon_bell", Color.white); bs.gameObject.SetActive(false);
            var bn = R("Banner", T, mc, mc, mc, v(0, 210), v(900, 180)); h.banner = bn; Ribbon(bn, mc, Vector2.zero, v(900, 180), "-", 54, out h.bannerText); Fit(h.bannerText, 26);
            h.floatTemplate = Txt(R("FloatText", T, bl, bl, mc, Vector2.zero, v(1100, 70)), "-", 32, Palette.Cream, TextAnchor.MiddleCenter, false, true);

            // ---- 제목 ----
            var ti = Fill("Title", T); h.title = ti.gameObject;
            var logo = Txt(R("Logo", ti, tc, tc, tc, v(0, -44), v(1500, 150)), "흔들흔들 눈마을", 116, Palette.Cream, TextAnchor.MiddleCenter, true, true); logo.GetComponent<Outline>().effectDistance = v(4, -4);
            Txt(R("Sub", ti, tc, tc, tc, v(0, -192), v(1400, 44)), "할머니의 잊힌 크리스마스를 되찾는 작은 눈덩이 이야기", 30, Palette.Cream, TextAnchor.MiddleCenter, false, true);
            var pl = R("Plaque", ti, bc, bc, bc, v(0, 122), v(660, 176)); Img(pl, "panel_paper", Color.white, true, 1.9f); h.titleYear = Txt(R("Year", pl, tl, tr, tc, v(0, -38), v(0, 34)), "-", 25, Wine, TextAnchor.MiddleCenter, false); h.titleName = Fit(Txt(R("Name", pl, tl, tr, tc, v(0, -72), v(-70, 62)), "-", 44, Brown, TextAnchor.MiddleCenter, false), 26); h.titleStars = new Image[3]; for (int i = 0; i < 3; i++) h.titleStars[i] = Img(R("Star_" + (i + 1), pl, tc, tc, mc, v((i - 1) * 76, 0), v(i == 1 ? 78 : 66, i == 1 ? 78 : 66)), "icon_flake_off", Color.white); var lk = R("Lock", pl, tc, tc, mc, v(0, 6), v(88, 88)); Img(lk, "icon_lock", Color.white); h.titleLock = lk.gameObject;
            h.titleStart = Btn(R("Start", ti, bc, bc, bc, v(0, 24), v(380, 96)), "button_red", "흔들어 깨우기", 38, out h.titleStartText);
            foreach (int d in new[] { -1, 1 }) { var b = Btn(R(d < 0 ? "Prev" : "Next", ti, bc, bc, mc, v(d * 420, 210), v(92, 92)), "medal_off", null, 0, out _, false); var ic = R("Icon", b.transform, mc, mc, mc, v(d * 3, 2), v(52, 52)); Img(ic, "pointer", Color.white); ic.localRotation = Quaternion.Euler(0, 0, d < 0 ? 90 : -90); if (d < 0) h.titlePrev = b; else h.titleNext = b; }
            h.titleSettings = Pill(At("Settings", ti, tr, v(-34, -30), v(170, 66)), "설정");

            // ---- 카드 ----
            var cd = R("Card", T, mc, mc, mc, v(0, -10), v(960, 780)); h.card = cd; Img(cd, "panel_paper", Color.white, true, 1.25f, true); h.cardTitle = Fit(Txt(R("Title", cd, tc, tc, tc, v(0, -58), v(780, 76)), "-", 56, Wine, TextAnchor.MiddleCenter, false), 30);
            h.cardBody = Fit(Txt(R("Body", cd, v(0, 0), v(1, 1), mc, v(0, 10), v(-130, -320)), "", 35, Brown, TextAnchor.MiddleCenter, false), 20); h.cardBody.lineSpacing = 1.12f; Img(R("Divider", cd, tc, tc, tc, v(0, -132), v(480, 45)), "divider", Color.white);
            h.cardButtons = new Button[3]; h.cardLabels = new Text[3]; for (int i = 0; i < 3; i++) { h.cardButtons[i] = Btn(R("Button_" + (i + 1), cd, bc, bc, bc, v((i - 1) * 270, 56), v(256, 96)), i == 0 ? "button_red" : "button_green", "-", 34, out h.cardLabels[i]); Fit(h.cardLabels[i], 20); }
            var rs = R("Result", cd, bc, bc, bc, v(0, 186), v(800, 176)); h.resultRow = rs.gameObject; h.resultStars = new Image[3]; h.resultLabels = new Text[3]; for (int i = 0; i < 3; i++) { h.resultStars[i] = Img(R("Star_" + (i + 1), rs, tc, tc, tc, v((i - 1) * 240, 0), v(92, 92)), "icon_flake", Color.white); h.resultLabels[i] = Fit(Txt(R("Label_" + (i + 1), rs, tc, tc, tc, v((i - 1) * 240, -96), v(236, 34)), "", 24, Brown, TextAnchor.MiddleCenter, false), 15); } h.cardNote = Txt(R("Note", rs, bl, br, bc, v(0, 0), v(0, 34)), "", 25, Wine, TextAnchor.MiddleCenter, false);
            h.cardSettings = Btn(At("Settings", cd, tr, v(-36, -34), v(140, 60)), "button_green", "설정", 26, out var cst); Fit(cst, 16); cst.rectTransform.offsetMin = v(12, 6); cst.rectTransform.offsetMax = v(-12, 0);
            // ---- 선물 고르기 ----
            var pr = R("Perks", T, mc, mc, mc, Vector2.zero, v(1240, 700)); h.perkRoot = pr; Txt(R("Title", pr, tc, tc, tc, v(0, -40), v(1200, 90)), "할머니의 선물을 골라요", 64, Palette.Cream, TextAnchor.MiddleCenter, true, true); h.perkButtons = new Button[3]; h.perkIcons = new Image[3]; h.perkNames = new Text[3]; h.perkTexts = new Text[3]; h.perkSprites = new[] { S("icon_perk_magnet"), S("icon_perk_thick"), S("icon_perk_glitter"), S("icon_mem_sled"), S("icon_perk_spring") };
            for (int i = 0; i < 3; i++) { var c = R("Gift_" + (i + 1), pr, bc, bc, bc, v((i - 1) * 390, 40), v(360, 470)); h.perkButtons[i] = Btn(c, "panel_paper", null, 0, out _); ((Image)h.perkButtons[i].targetGraphic).pixelsPerUnitMultiplier = 1.5f; h.perkIcons[i] = Img(R("Icon", c, tc, tc, tc, v(0, -58), v(158, 158)), "icon_perk_magnet", Color.white); h.perkNames[i] = Fit(Txt(R("Name", c, tl, tr, tc, v(0, -238), v(-50, 52)), "-", 38, Wine, TextAnchor.MiddleCenter, false), 24); h.perkTexts[i] = Txt(R("Text", c, tl, tr, tc, v(0, -304), v(-50, 120)), "-", 29, Brown, TextAnchor.UpperCenter, false); }
            // ---- 설정 ----
            var st = Fill("Settings", T); h.settings = st; Img(Fill("Dim", st), null, new Color(.06f, .08f, .18f, .55f), hit: true); var sb = R("Panel", st, mc, mc, mc, Vector2.zero, v(880, 640)); Img(sb, "panel_paper", Color.white, true, 1.25f, true);
            Txt(R("Title", sb, tc, tc, tc, v(0, -54), v(700, 76)), "설정", 56, Wine, TextAnchor.MiddleCenter, false); Img(R("Divider", sb, tc, tc, tc, v(0, -126), v(480, 45)), "divider", Color.white);
            h.musicSlider = Level(sb, "Music", -216, "배경음악", out h.musicValue); h.sfxSlider = Level(sb, "Sfx", -306, "효과음", out h.sfxValue);
            Txt(R("LanguageLabel", sb, tl, tl, v(0, .5f), v(76, -400), v(230, 60)), "언어", 34, Brown, TextAnchor.MiddleLeft, false);
            h.langKo = Btn(R("Korean", sb, tl, tl, v(0, .5f), v(312, -400), v(230, 84)), "button_green", "한국어", 32, out _); h.langEn = Btn(R("English", sb, tl, tl, v(0, .5f), v(560, -400), v(230, 84)), "button_green", "English", 32, out _);
            h.settingsClose = Btn(R("Close", sb, bc, bc, bc, v(0, 48), v(300, 96)), "button_red", "닫기", 36, out _); st.gameObject.SetActive(false);
            // ---- 컷신 ----
            var sr = Fill("Story", T); h.storyRoot = sr; h.barTop = R("BarTop", sr, tl, tr, tc, Vector2.zero, v(0, 128)); Img(h.barTop, null, new Color(.03f, .04f, .09f)); h.barBottom = R("BarBottom", sr, bl, br, bc, Vector2.zero, v(0, 128)); Img(h.barBottom, null, new Color(.03f, .04f, .09f));
            h.storyText = Fit(Txt(R("Line", sr, bc, bc, bc, v(0, 24), v(1560, 84)), "", 42, Palette.Cream, TextAnchor.MiddleCenter, true), 26); h.storyHint = Txt(R("Hint", sr, tr, tr, tr, v(-40, -46), v(600, 36)), "Space 다음   ·   Esc 건너뛰기", 24, Palette.Cream, TextAnchor.MiddleRight, false); sr.gameObject.SetActive(false);
            var fd = Fill("Fade", T); h.fade = Img(fd, null, Palette.Ink); fd.gameObject.SetActive(false);
            play.gameObject.SetActive(false); cd.gameObject.SetActive(false); pr.gameObject.SetActive(false); bn.gameObject.SetActive(false); h.floatTemplate.gameObject.SetActive(false); return h;
        }
    }
}
