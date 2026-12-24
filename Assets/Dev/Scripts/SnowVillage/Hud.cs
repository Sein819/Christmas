using System;
using System.Collections.Generic;
using MoreMountains.Feedbacks;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace SnowVillage
{
    /// <summary>화면 표시 전부. 글꼴은 Windows 기본 한글 글꼴을 쓴다.</summary>
    public class Hud : MonoBehaviour
    {
        class Pop { public Text text; public Vector3 pos; public float t; }

        Font font;
        RectTransform canvas, play, card, cardButtons, arrow, shakeFill, slots;
        Text goal, size, warn, cardTitle, cardBody, shakeLabel, arrowDist, bossHp;
        readonly Text[] slot = new Text[3];
        readonly List<Pop> pops = new List<Pop>();
        readonly MMSpringFloat cardSpring = new MMSpringFloat { Damping = .6f, Frequency = 3.5f };
        readonly MMSpringFloat sizeSpring = new MMSpringFloat { Damping = .4f, Frequency = 5f };
        Image fade; float fadeTo, warnTime, shownSize;
        Action primary;
        public bool CardOpen => card.gameObject.activeSelf;

        public static string Cm(float radius) => Mathf.RoundToInt(radius * 200f) + "cm";

        public void Build()
        {
            font = Font.CreateDynamicFontFromOSFont(new[] { "Malgun Gothic", "맑은 고딕", "Apple SD Gothic Neo", "Noto Sans CJK KR", "Arial" }, 40);
            var c = gameObject.AddComponent<Canvas>(); c.renderMode = RenderMode.ScreenSpaceOverlay;
            var s = gameObject.AddComponent<CanvasScaler>(); s.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize; s.referenceResolution = new Vector2(1920, 1080); s.matchWidthOrHeight = .5f;
            gameObject.AddComponent<GraphicRaycaster>();
            canvas = (RectTransform)transform;
            var es = new GameObject("EventSystem"); es.transform.SetParent(transform.parent, false);
            es.AddComponent<EventSystem>(); es.AddComponent<InputSystemUIInputModule>();

            play = Rect("Play", canvas, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            Panel(play, "GoalBack", new Vector2(0, 1), new Vector2(40, -36), new Vector2(660, 190), new Vector2(0, 1));
            goal = Label(play, "", 32, Palette.Cream, TextAnchor.UpperLeft, new Vector2(0, 1), new Vector2(66, -54), new Vector2(610, 90), new Vector2(0, 1));
            for (int i = 0; i < 3; i++)
                slot[i] = Label(play, "", 26, Palette.SnowShade, TextAnchor.MiddleLeft, new Vector2(0, 1), new Vector2(66 + i * 205, -168), new Vector2(205, 40), new Vector2(0, 1));
            size = Label(play, "", 64, Palette.Snow, TextAnchor.UpperRight, new Vector2(1, 1), new Vector2(-50, -36), new Vector2(500, 90), new Vector2(1, 1));
            bossHp = Label(play, "", 40, Palette.Orange, TextAnchor.UpperCenter, new Vector2(.5f, 1), new Vector2(0, -40), new Vector2(800, 60), new Vector2(.5f, 1));
            warn = Label(play, "", 38, Palette.Orange, TextAnchor.MiddleCenter, new Vector2(.5f, 0), new Vector2(0, 230), new Vector2(1200, 60), new Vector2(.5f, 0));
            var back = Panel(play, "ShakeBack", new Vector2(.5f, 0), new Vector2(0, 90), new Vector2(420, 26), new Vector2(.5f, 0));
            shakeFill = Rect("Fill", back, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero); shakeFill.gameObject.AddComponent<Image>().color = Palette.Gold;
            shakeLabel = Label(play, "", 26, Palette.Cream, TextAnchor.MiddleCenter, new Vector2(.5f, 0), new Vector2(0, 126), new Vector2(700, 40), new Vector2(.5f, 0));
            Label(play, "WASD 구르기   Space 흔들기   Shift 돌진   Esc 일시정지", 22, Palette.SnowShade, TextAnchor.MiddleCenter, new Vector2(.5f, 0), new Vector2(0, 44), new Vector2(1000, 34), new Vector2(.5f, 0));
            var arrowText = Label(play, "▲", 58, Palette.Gold, TextAnchor.MiddleCenter, Vector2.one * .5f, Vector2.zero, new Vector2(80, 80), Vector2.one * .5f);
            arrow = arrowText.rectTransform;
            arrowDist = Label(play, "", 24, Palette.Cream, TextAnchor.MiddleCenter, Vector2.one * .5f, Vector2.zero, new Vector2(120, 34), Vector2.one * .5f);

            card = Panel(canvas, "Card", Vector2.one * .5f, Vector2.zero, new Vector2(980, 760), Vector2.one * .5f);
            card.GetComponent<Image>().raycastTarget = true;
            cardTitle = Label(card, "", 56, Palette.Gold, TextAnchor.MiddleCenter, new Vector2(.5f, 1), new Vector2(0, -50), new Vector2(900, 90), new Vector2(.5f, 1));
            cardBody = Label(card, "", 31, Palette.Snow, TextAnchor.MiddleCenter, new Vector2(.5f, 1), new Vector2(0, -150), new Vector2(880, 430), new Vector2(.5f, 1));
            cardButtons = Rect("Buttons", card, new Vector2(0, 0), new Vector2(1, 0), new Vector2(0, 34), new Vector2(0, 34 + 110));
            card.gameObject.SetActive(false);

            var f = Rect("Fade", canvas, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            fade = f.gameObject.AddComponent<Image>(); fade.color = Palette.Ink; fade.raycastTarget = false;
            sizeSpring.MoveToInstant(1); play.gameObject.SetActive(false);
        }

        RectTransform Rect(string name, Transform parent, Vector2 min, Vector2 max, Vector2 offMin, Vector2 offMax)
        {
            var r = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            r.SetParent(parent, false); r.anchorMin = min; r.anchorMax = max; r.offsetMin = offMin; r.offsetMax = offMax;
            return r;
        }
        RectTransform Panel(Transform parent, string name, Vector2 anchor, Vector2 pos, Vector2 sizeDelta, Vector2 pivot)
        {
            var r = Rect(name, parent, anchor, anchor, Vector2.zero, Vector2.zero);
            r.pivot = pivot; r.sizeDelta = sizeDelta; r.anchoredPosition = pos;
            var im = r.gameObject.AddComponent<Image>(); var c = Palette.Ink; c.a = .78f; im.color = c; im.raycastTarget = false;
            return r;
        }
        Text Label(Transform parent, string s, int fs, Color c, TextAnchor a, Vector2 anchor, Vector2 pos, Vector2 sizeDelta, Vector2 pivot)
        {
            var r = Rect("Text", parent, anchor, anchor, Vector2.zero, Vector2.zero);
            r.pivot = pivot; r.sizeDelta = sizeDelta; r.anchoredPosition = pos;
            var t = r.gameObject.AddComponent<Text>();
            t.font = font; t.fontSize = fs; t.color = c; t.alignment = a; t.text = s; t.raycastTarget = false;
            t.horizontalOverflow = HorizontalWrapMode.Wrap; t.verticalOverflow = VerticalWrapMode.Overflow; t.lineSpacing = 1.12f;
            var sh = r.gameObject.AddComponent<Shadow>(); sh.effectColor = Palette.Ink; sh.effectDistance = new Vector2(2, -2);
            return t;
        }

        public void ShowPlay(bool on) => play.gameObject.SetActive(on);
        public void SetGoal(string s) => goal.text = s;
        public void SetBoss(string s) => bossHp.text = s;
        public void SetSlots(string[] names, World w)
        {
            for (int i = 0; i < 3; i++)
            {
                bool got = w.Fragments[i].absorbed;
                slot[i].gameObject.SetActive(true); slot[i].text = (got ? "● " : "○ ") + names[i]; slot[i].color = got ? Palette.Gold : Palette.SnowShade;
            }
        }
        public void HideSlots() { foreach (var s in slot) s.gameObject.SetActive(false); }
        /// <summary>제목 화면에서는 스노우볼이 보이도록 카드를 옆으로 비킨다.</summary>
        public void CardSide(bool side)
        {
            card.anchoredPosition = new Vector2(side ? -430f : 0f, 0f);
            var im = card.GetComponent<Image>(); var c = im.color; c.a = side ? 0f : .86f; im.color = c;
        }
        public void Warn(string s) { warn.text = s; warnTime = .25f; }
        public void PopSize() => sizeSpring.Bump(2.5f);
        public void Fade(float to) => fadeTo = to;
        public void FadeInstant(float v) { fadeTo = v; SetFade(v); }
        void SetFade(float v) { var c = fade.color; c.a = v; fade.color = c; fade.enabled = v > .004f; }

        public void Float(string s, Vector3 world, Color c, int fs)
        {
            if (pops.Count > 14) { Destroy(pops[0].text.gameObject); pops.RemoveAt(0); }
            var t = Label(canvas, s, fs, c, TextAnchor.MiddleCenter, Vector2.zero, Vector2.zero, new Vector2(700, 60), Vector2.one * .5f);
            t.transform.SetSiblingIndex(0);
            pops.Add(new Pop { text = t, pos = world });
        }

        public void Card(string title, string body, params (string label, Action act)[] buttons)
        {
            cardTitle.text = title; cardBody.text = body;
            for (int i = cardButtons.childCount - 1; i >= 0; i--) Destroy(cardButtons.GetChild(i).gameObject);
            float w = Mathf.Min(420f, 900f / buttons.Length - 20f);
            for (int i = 0; i < buttons.Length; i++)
            {
                var act = buttons[i].act;
                var r = Panel(cardButtons, "Button", new Vector2(.5f, .5f), new Vector2((i - (buttons.Length - 1) * .5f) * (w + 20f), 0), new Vector2(w, 88), Vector2.one * .5f);
                var im = r.GetComponent<Image>(); im.color = i == 0 ? Palette.Gold : Palette.SnowShade; im.raycastTarget = true;
                var b = r.gameObject.AddComponent<Button>(); b.targetGraphic = im;
                b.onClick.AddListener(() => { Sfx.Play("click"); act(); });
                var l = Label(r, buttons[i].label, buttons.Length > 2 ? 26 : 32, Palette.Ink, TextAnchor.MiddleCenter, Vector2.one * .5f, Vector2.zero, new Vector2(w - 16, 84), Vector2.one * .5f);
                l.GetComponent<Shadow>().enabled = false;
            }
            primary = buttons[0].act;
            card.gameObject.SetActive(true);
            cardSpring.MoveToInstant(.8f); cardSpring.MoveTo(1f);
        }
        public void HideCard() { card.gameObject.SetActive(false); primary = null; }
        public void PressPrimary() { if (CardOpen && primary != null) { Sfx.Play("click"); primary(); } }

        void Update()
        {
            var gm = Game.I; float dt = Mathf.Min(.05f, Time.unscaledDeltaTime);
            if (gm == null || fade == null || dt <= 0f) return;
            SetFade(Mathf.MoveTowards(fade.color.a, fadeTo, dt / .35f));
            if (CardOpen) { cardSpring.UpdateSpringValue(dt); card.localScale = Vector3.one * cardSpring.CurrentValue; }
            var cam = gm.Cam;
            for (int i = pops.Count - 1; i >= 0; i--)
            {
                var p = pops[i]; p.t += Time.deltaTime;
                if (p.t > 1.3f) { Destroy(p.text.gameObject); pops.RemoveAt(i); continue; }
                var sp = cam.WorldToScreenPoint(p.pos + Vector3.up * p.t * 1.6f);
                p.text.enabled = sp.z > 0; p.text.rectTransform.position = new Vector3(sp.x, sp.y, 0);
                p.text.transform.localScale = Vector3.one * Mathf.Min(1f, p.t * 7f + .3f);
                var c = p.text.color; c.a = Mathf.Clamp01((1.3f - p.t) * 2.5f); p.text.color = c;
            }
            if (!play.gameObject.activeSelf || !gm.Ball) return;
            sizeSpring.UpdateSpringValue(dt);
            shownSize = Mathf.Lerp(shownSize, gm.Ball.Radius, dt * 8f);
            size.text = Cm(shownSize); size.transform.localScale = Vector3.one * Mathf.Clamp(sizeSpring.CurrentValue, .8f, 1.4f);
            warnTime -= dt; if (warnTime <= 0) warn.text = "";
            shakeFill.anchorMax = new Vector2(gm.ShakeCharge, 1); shakeFill.offsetMax = Vector2.zero;
            shakeLabel.text = gm.ShakeCharge >= 1 ? "Space: 스노우볼 흔들기!" : "흔들기 충전 중";

            bool has = gm.Target(out var target);
            arrow.gameObject.SetActive(has); arrowDist.gameObject.SetActive(has);
            if (!has) return;
            var to = target - gm.Ball.transform.position; to.y = 0;
            float a = Vector3.SignedAngle(gm.CameraForward, to, Vector3.up) * Mathf.Deg2Rad;
            if (to.magnitude < 5f) { arrow.gameObject.SetActive(false); arrowDist.gameObject.SetActive(false); return; }
            var dir = new Vector2(Mathf.Sin(a) * 520f, Mathf.Cos(a) * 330f);
            arrow.anchoredPosition = dir; arrow.localRotation = Quaternion.Euler(0, 0, -a * Mathf.Rad2Deg);
            arrowDist.rectTransform.anchoredPosition = dir * .86f; arrowDist.text = Mathf.RoundToInt(to.magnitude) + "m";
        }
    }
}
