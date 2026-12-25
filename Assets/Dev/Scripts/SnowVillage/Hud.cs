using System;
using System.Collections.Generic;
using MoreMountains.Feedbacks;
using UnityEngine;
using UnityEngine.UI;

namespace SnowVillage
{
    /// <summary>화면 표시 전부. 모양과 위치는 씬의 HUD 캔버스에서 바꾸고, 여기서는 값만 채운다.</summary>
    public class Hud : MonoBehaviour
    {
        class Pop { public Text text; public Vector3 pos; public float t; }
        [Header("제목")]
        public GameObject title; public Text titleYear, titleName; public Image[] titleStars; public GameObject titleLock; public Button titlePrev, titleNext, titleStart; public Text titleStartText;
        [Header("플레이")]
        public GameObject play; public Text goal, size, warn, combo, arrowDist, bossName, shakeHint; public Image[] slots, slotIcons, bells; public RectTransform goalPanel, arrow, gauge, frostFill, comboRoot, comboBar; public Image gaugeFill, gaugeGlow, coldOverlay; public GameObject bossRoot, frostRoot;
        public Text goalHow, whisper, spaceWhat;
        [Header("컷신")]
        public RectTransform storyRoot, barTop, barBottom; public Text storyText, storyHint;
        [Header("알림")]
        public RectTransform banner; public Text bannerText; public Text floatTemplate;
        [Header("카드")]
        public RectTransform card; public Text cardTitle, cardBody, cardNote; public Button[] cardButtons; public Text[] cardLabels; public GameObject resultRow; public Image[] resultStars; public Text[] resultLabels;
        [Header("설정")]
        public RectTransform settings; public Button titleSettings, cardSettings, settingsClose, langKo, langEn; public Slider musicSlider, sfxSlider; public Text musicValue, sfxValue;
        [Header("선물 고르기")]
        public RectTransform perkRoot; public Button[] perkButtons; public Image[] perkIcons; public Text[] perkNames, perkTexts; public Sprite[] perkSprites;
        [Header("그림")]
        public Sprite medalOn, medalOff, starOn, starOff, bellOn, bellOff; public Image fade;

        readonly List<Pop> pops = new List<Pop>();
        readonly MMSpringFloat cardSpring = new MMSpringFloat { Damping = .55f, Frequency = 3.2f }, sizeSpring = new MMSpringFloat { Damping = .4f, Frequency = 5f }, comboSpring = new MMSpringFloat { Damping = .35f, Frequency = 6f }, gaugeSpring = new MMSpringFloat { Damping = .3f, Frequency = 5f };
        float fadeTo, warnTime, shownSize = .5f, bannerTime, energy, charge, lastEnergy; bool cold, canBig; float cardAt; int lastCombo; Action primary; int[] slotState = { -1, -1, -1 };
        readonly List<(Text text, string ko)> labels = new List<(Text, string)>();
        static readonly Color Dim = new Color(1, 1, 1, .28f);

        public bool CardOpen => card.gameObject.activeSelf || perkRoot.gameObject.activeSelf;
        public static string Cm(float radius) => Mathf.RoundToInt(radius * 200f) + "cm";

        public void Begin()
        {
            foreach (var t in GetComponentsInChildren<Text>(true)) if (Loc.Has(t.text)) labels.Add((t, t.text));
            storyRoot.gameObject.SetActive(false); settings.gameObject.SetActive(false); titleSettings.onClick.AddListener(() => ShowSettings(true)); cardSettings.onClick.AddListener(() => ShowSettings(true)); settingsClose.onClick.AddListener(() => ShowSettings(false));
            langKo.onClick.AddListener(() => Language(false)); langEn.onClick.AddListener(() => Language(true));
            musicSlider.SetValueWithoutNotify(Sfx.MusicLevel); sfxSlider.SetValueWithoutNotify(Sfx.SfxLevel);
            musicSlider.onValueChanged.AddListener(v => { Sfx.SetMusicLevel(v); Levels(); }); sfxSlider.onValueChanged.AddListener(v => { Sfx.SetSfxLevel(v); Levels(); if (Time.unscaledTime > nextTest) { nextTest = Time.unscaledTime + .15f; Sfx.Play("pop"); } }); Levels();
            Loc.Changed += Relabel; Relabel();
            foreach (var s in new[] { cardSpring, sizeSpring, comboSpring, gaugeSpring }) s.MoveToInstant(1f);
            floatTemplate.gameObject.SetActive(false); card.gameObject.SetActive(false); perkRoot.gameObject.SetActive(false); banner.gameObject.SetActive(false); play.SetActive(false); comboRoot.gameObject.SetActive(false); fade.gameObject.SetActive(true);
            titlePrev.onClick.AddListener(() => Game.I.TitleMove(-1)); titleNext.onClick.AddListener(() => Game.I.TitleMove(1)); titleStart.onClick.AddListener(() => Game.I.TitleStart());
        }

        /// <summary>언어를 바꾸면 고정된 글을 다시 쓴다.</summary>
        void Relabel() { foreach (var (t, ko) in labels) t.text = Loc.T(ko); Pick(langKo, !Loc.English); Pick(langEn, Loc.English); Game.I.OnLanguage(); }

        // ---------- 설정 ----------
        float nextTest; readonly MMSpringFloat settingsSpring = new MMSpringFloat { Damping = .6f, Frequency = 3.4f };
        public bool SettingsOpen => settings.gameObject.activeSelf;
        public void ShowSettings(bool on) { if (SettingsOpen == on) return; Sfx.Play("click"); settings.gameObject.SetActive(on); if (on) { settingsSpring.MoveToInstant(.8f); settingsSpring.MoveTo(1f); } else PlayerPrefs.Save(); }
        void Language(bool english) { if (Loc.English == english) return; Sfx.Play("click"); Loc.Set(english); }
        void Levels() { musicValue.text = Mathf.RoundToInt(Sfx.MusicLevel * 100f) + "%"; sfxValue.text = Mathf.RoundToInt(Sfx.SfxLevel * 100f) + "%"; }
        static void Pick(Button b, bool on) { b.targetGraphic.color = on ? Color.white : new Color(1, 1, 1, .32f); }
        /// <summary>멈춤 카드에만 설정 단추를 보여 준다.</summary>
        public void CardSettings(bool on) => cardSettings.gameObject.SetActive(on);

        // ---------- 컷신 ----------
        bool storyOn; string line = ""; float typed; const float Bar = 128f;
        public bool Typing => storyOn && typed < line.Length;
        public void ShowStory(bool on) { storyOn = on; line = ""; typed = 0; storyText.text = ""; if (on) storyRoot.gameObject.SetActive(true); }
        /// <summary>큰따옴표로 시작하는 말은 유리 너머의 목소리라 금빛으로 쓴다.</summary>
        public void Say(string ko) { line = Loc.T(ko); typed = 0; storyText.color = ko.Length > 0 && ko[0] == '"' ? Palette.Gold : Palette.Cream; }
        public void FinishLine() => typed = line.Length;
        void StoryTick(float dt)
        {
            if (!storyRoot.gameObject.activeSelf) return; float h = Mathf.MoveTowards(barTop.sizeDelta.y, storyOn ? Bar : 0f, dt * 420f); barTop.sizeDelta = barBottom.sizeDelta = new Vector2(0, h);
            if (!storyOn && h <= 0f) { storyRoot.gameObject.SetActive(false); return; }
            typed = Mathf.Min(line.Length, typed + dt * (Loc.English ? 44f : 24f)); storyText.text = line.Substring(0, Mathf.FloorToInt(typed)); var c = storyHint.color; c.a = Mathf.MoveTowards(c.a, storyOn ? .6f : 0f, dt * 2f); storyHint.color = c;
        }

        // ---------- 제목 ----------
        public void ShowTitle(bool on) => title.SetActive(on);
        public void SetTitle(string year, string name, int stars, bool locked, bool prev, bool next)
        {
            titleYear.text = Loc.T(year); titleName.text = Loc.T(name); titleLock.SetActive(locked); titlePrev.gameObject.SetActive(prev); titleNext.gameObject.SetActive(next); titleStartText.text = Loc.T(locked ? "잠겨 있어요" : "흔들어 깨우기");
            for (int i = 0; i < 3; i++) { titleStars[i].gameObject.SetActive(!locked); titleStars[i].sprite = (stars & (1 << i)) != 0 ? starOn : starOff; }
        }

        // ---------- 플레이 ----------
        public void ShowPlay(bool on) { play.SetActive(on); if (!on) { whisperTime = 0; whisper.text = ""; } if (!on) { banner.gameObject.SetActive(false); SetCold(false); } }
        public void SetGoal(string s, string how = null)
        {
            goal.text = Loc.T(s); goalPanel.gameObject.SetActive(!string.IsNullOrEmpty(s)); bool more = !string.IsNullOrEmpty(how); goalHow.text = more ? Loc.T(how) : "";
            goalPanel.sizeDelta = new Vector2(goalPanel.sizeDelta.x, more ? 178f : 104f); goal.rectTransform.offsetMin = new Vector2(28, more ? 82 : 10);
        }
        public void SetSlots(int[] state, Sprite[] icons)
        {
            for (int i = 0; i < 3; i++)
            {
                slots[i].gameObject.SetActive(true); goalPanel.anchoredPosition = new Vector2(34, -134); slots[i].sprite = state[i] == 0 ? medalOff : medalOn; slotIcons[i].sprite = icons[i]; slotIcons[i].color = state[i] == 0 ? Dim : Color.white;
                slots[i].color = state[i] == 1 ? new Color(1f, .86f, .62f) : Color.white; slotState[i] = state[i];
            }
        }
        public void HideSlots() { foreach (var s in slots) s.gameObject.SetActive(false); goalPanel.anchoredPosition = new Vector2(34, -34); }
        public void SetEnergy(float v, float c, bool big) { energy = v; charge = c; canBig = big; if (Mathf.FloorToInt(v * 3f + .001f) > Mathf.FloorToInt(lastEnergy * 3f + .001f)) gaugeSpring.Bump(4f); lastEnergy = v; }
        /// <summary>플레이 도중 들려오는 할머니의 목소리.</summary>
        public void Whisper(string ko) { whisper.text = Loc.T(ko); whisperTime = 5.5f; Sfx.Play("sting", .5f, .25f, 0f); }
        float whisperTime;
        /// <summary>Space 키 옆에 적는 말.</summary>
        public void SetSpace(string ko) => spaceWhat.text = Loc.T(ko);
        public void ShowFrost(bool on) => frostRoot.SetActive(on);
        public void SetFrost(float v) { frostFill.anchorMax = new Vector2(Mathf.Clamp01(v), 1f); frostFill.offsetMax = Vector2.zero; }
        public void SetCold(bool on) => cold = on;
        public void SetCombo(int n, float left)
        {
            bool on = n > 1; if (comboRoot.gameObject.activeSelf != on) comboRoot.gameObject.SetActive(on);
            if (n > lastCombo) comboSpring.Bump(7f); lastCombo = n; if (!on) return;
            combo.text = Loc.F("{0}연속", n) + "  x" + Game.I.ComboBoost.ToString("0.0"); comboBar.anchorMax = new Vector2(Mathf.Clamp01(left), 1f); comboBar.offsetMax = Vector2.zero;
        }
        public void SetBoss(string name, int hp, int max)
        {
            bool on = name != null; if (bossRoot.activeSelf != on) bossRoot.SetActive(on); if (frostRoot.activeSelf == on) frostRoot.SetActive(!on); if (!on) return;
            bossName.text = Loc.T(name); for (int i = 0; i < bells.Length; i++) { bells[i].gameObject.SetActive(i < max); bells[i].sprite = i < hp ? bellOn : bellOff; }
        }
        public void Warn(string s) { warn.text = Loc.T(s); warnTime = .3f; }
        public void PopSize() => sizeSpring.Bump(2.5f);
        public void Banner(string s) { bannerText.text = Loc.T(s); banner.gameObject.SetActive(true); bannerTime = 2.6f; }
        public void Fade(float to) => fadeTo = to;
        public void FadeInstant(float v) { fadeTo = v; SetFade(v); }
        void SetFade(float v) { var c = fade.color; c.a = v; fade.color = c; fade.enabled = v > .004f; }
        public void Float(string s, Vector3 world, Color c, int fs)
        {
            if (pops.Count > 14) { Destroy(pops[0].text.gameObject); pops.RemoveAt(0); }
            foreach (var o in pops) if ((o.pos - world).sqrMagnitude < 2f && o.t < .5f) world += Vector3.up * 1.2f;
            var t = Instantiate(floatTemplate, floatTemplate.transform.parent); t.gameObject.SetActive(true); t.transform.SetAsFirstSibling(); t.text = Loc.T(s); t.color = c; t.fontSize = fs;
            pops.Add(new Pop { text = t, pos = world });
        }

        // ---------- 카드 ----------
        public void Card(string head, string body, params (string label, Action act)[] b) { resultRow.SetActive(false); cardNote.text = ""; cardBody.rectTransform.anchoredPosition = new Vector2(0, 10); Open(head, body, b); }
        public void Result(string head, string body, int stars, string[] names, string note, params (string label, Action act)[] b)
        {
            resultRow.SetActive(true); cardNote.text = note; cardBody.rectTransform.anchoredPosition = new Vector2(0, 92);
            for (int i = 0; i < 3; i++) { bool on = (stars & (1 << i)) != 0; resultStars[i].sprite = on ? starOn : starOff; resultLabels[i].text = Loc.T(names[i]); }
            Open(head, body, b);
        }
        void Open(string head, string body, (string label, Action act)[] b)
        {
            CardSettings(false); cardTitle.text = Loc.T(head); cardBody.text = Loc.T(body); primary = b[0].act; cardAt = Time.unscaledTime; float w = b.Length == 1 ? 380 : b.Length == 2 ? 330 : 256;
            for (int i = 0; i < cardButtons.Length; i++)
            {
                bool on = i < b.Length; cardButtons[i].gameObject.SetActive(on); if (!on) continue;
                var r = (RectTransform)cardButtons[i].transform; r.sizeDelta = new Vector2(w, 96); r.anchoredPosition = new Vector2((i - (b.Length - 1) * .5f) * (w + 16f), r.anchoredPosition.y);
                cardLabels[i].text = Loc.T(b[i].label); cardLabels[i].resizeTextMaxSize = b.Length > 2 ? 30 : 36; var act = b[i].act; cardButtons[i].onClick.RemoveAllListeners(); cardButtons[i].onClick.AddListener(() => { Sfx.Play("click"); act(); });
            }
            perkRoot.gameObject.SetActive(false); card.gameObject.SetActive(true); cardSpring.MoveToInstant(.75f); cardSpring.MoveTo(1f); Sfx.Play("click", .8f, .4f);
        }
        public void ChoosePerk(List<Perk> list, Action<Perk> done)
        {
            HideCard(); perkRoot.gameObject.SetActive(true); cardSpring.MoveToInstant(.75f); cardSpring.MoveTo(1f); primary = null;
            for (int i = 0; i < perkButtons.Length; i++)
            {
                bool on = i < list.Count; perkButtons[i].gameObject.SetActive(on); if (!on) continue; var p = list[i];
                perkIcons[i].sprite = perkSprites[(int)p]; perkNames[i].text = Loc.T(Perks.Names[(int)p]); perkTexts[i].text = Loc.T(Perks.Texts[(int)p]); perkButtons[i].onClick.RemoveAllListeners(); perkButtons[i].onClick.AddListener(() => { perkRoot.gameObject.SetActive(false); done(p); });
            }
        }
        public void HideCard() { card.gameObject.SetActive(false); perkRoot.gameObject.SetActive(false); primary = null; }
        /// <summary>컷신을 넘기려고 연타한 Space가 막 열린 카드까지 눌러 버리지 않도록 잠깐 기다린다.</summary>
        public bool CardReady => Time.unscaledTime - cardAt > .6f;
        public void PressPrimary() { if (card.gameObject.activeSelf && primary != null) { Sfx.Play("click"); primary(); } }

        void Update()
        {
            var gm = Game.I; float dt = Mathf.Min(.05f, Time.unscaledDeltaTime); if (!gm || dt <= 0f) return;
            SetFade(Mathf.MoveTowards(fade.color.a, fadeTo, dt / .35f));
            if (SettingsOpen) { settingsSpring.UpdateSpringValue(dt); settings.GetChild(1).localScale = Vector3.one * settingsSpring.CurrentValue; }
            StoryTick(dt);
            if (CardOpen) { cardSpring.UpdateSpringValue(dt); card.localScale = perkRoot.localScale = Vector3.one * cardSpring.CurrentValue; }
            for (int i = pops.Count - 1; i >= 0; i--)
            {
                var p = pops[i]; p.t += Time.deltaTime; if (p.t > 1.4f) { Destroy(p.text.gameObject); pops.RemoveAt(i); continue; }
                var sp = gm.Cam.WorldToScreenPoint(p.pos + Vector3.up * p.t * 1.6f); p.text.enabled = sp.z > 0; p.text.rectTransform.position = new Vector3(sp.x, sp.y, 0); p.text.transform.localScale = Vector3.one * Mathf.Min(1f, p.t * 7f + .3f);
                var c = p.text.color; c.a = Mathf.Clamp01((1.4f - p.t) * 2.5f); p.text.color = c;
            }
            var co = coldOverlay.color; co.a = Mathf.MoveTowards(co.a, cold ? .95f : 0f, dt * 1.8f); coldOverlay.color = co; coldOverlay.enabled = co.a > .01f; gm.Air.Cold(cold);
            if (banner.gameObject.activeSelf) { bannerTime -= dt; float k = Mathf.Clamp01((2.6f - bannerTime) * 4f) * Mathf.Clamp01(bannerTime * 3f); banner.localScale = new Vector3(k, Mathf.Lerp(.6f, 1f, k), 1f); if (bannerTime <= 0f) banner.gameObject.SetActive(false); }
            if (!play.activeSelf) return;

            sizeSpring.UpdateSpringValue(dt); comboSpring.UpdateSpringValue(dt); gaugeSpring.UpdateSpringValue(dt);
            shownSize = Mathf.Lerp(shownSize, gm.Ball.Radius, dt * 8f); size.text = Cm(shownSize); size.transform.localScale = Vector3.one * Mathf.Clamp(sizeSpring.CurrentValue, .8f, 1.4f);
            comboRoot.localScale = Vector3.one * Mathf.Clamp(comboSpring.CurrentValue, .7f, 1.5f);
            warnTime -= dt; if (warnTime <= 0) warn.text = "";
            whisperTime -= dt; var wc = whisper.color; wc.a = Mathf.Clamp01(whisperTime * 1.2f) * Mathf.Clamp01((5.5f - whisperTime) * 2f); whisper.color = wc;
            gaugeFill.fillAmount = Mathf.MoveTowards(gaugeFill.fillAmount, .3f + energy * .64f, dt * 1.6f);
            gauge.localScale = Vector3.one * Mathf.Clamp(gaugeSpring.CurrentValue + charge * .15f, .8f, 1.4f); gauge.localRotation = Quaternion.Euler(0, 0, charge > 0f ? Mathf.Sin(Time.unscaledTime * 45f) * charge * 5f : 0f);
            var g = gaugeGlow.color; g.a = canBig ? .35f + .25f * Mathf.Sin(Time.unscaledTime * 4f) + charge * .4f : 0f; gaugeGlow.color = g;
            shakeHint.text = Loc.T(gm.Room ? (gm.Charging ? "떼면 발판 놓기   ·   우클릭이나 Shift로 취소" : "톡: 뛰기   ·   꾹: 내 눈으로 발판 놓기") : gm.Feeding ? (gm.Charging ? "떼면 던지기   ·   우클릭이나 Shift로 취소" : "꾹 눌러 겨누고, 떼서 던지기!") : gm.Charging ? (canBig ? "떼면 흔들기   ·   우클릭이나 Shift로 취소" : "우클릭이나 Shift로 취소") : canBig ? "꾹 눌러 크게 흔들기" : "톡 눌러 살짝 흔들기");
            for (int i = 0; i < 3; i++) if (slotState[i] == 1) slots[i].transform.localScale = Vector3.one * (1f + .06f * Mathf.Sin(Time.unscaledTime * 6f)); else slots[i].transform.localScale = Vector3.one;

            bool has = gm.Target(out var target); var to = target - gm.Ball.Pos; to.y = 0; has &= to.magnitude > 6f;
            if (arrow.gameObject.activeSelf != has) { arrow.gameObject.SetActive(has); arrowDist.gameObject.SetActive(has); }
            if (!has) return;
            float a = Vector3.SignedAngle(gm.CameraForward, to, Vector3.up) * Mathf.Deg2Rad; var dir = new Vector2(Mathf.Sin(a) * 500f, Mathf.Cos(a) * 300f);
            arrow.anchoredPosition = dir * (1f + .02f * Mathf.Sin(Time.unscaledTime * 7f)); arrow.localRotation = Quaternion.Euler(0, 0, -a * Mathf.Rad2Deg); arrowDist.rectTransform.anchoredPosition = dir * .86f; arrowDist.text = Mathf.RoundToInt(to.magnitude) + "m";
        }
    }
}
