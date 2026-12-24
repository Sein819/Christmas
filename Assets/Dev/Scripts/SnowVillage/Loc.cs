using System;
using System.Collections.Generic;
using System.Text;
using UnityEngine;

namespace SnowVillage
{
    /// <summary>
    /// 한국어와 영어. 코드와 씬에는 한국어로 쓰고, 영어는 Assets/Dev/Localization/Texts.csv에서 찾는다.
    /// 표에 없는 글은 한국어 그대로 나온다.
    /// </summary>
    public static class Loc
    {
        const string Key = "SnowVillage.Lang";
        static readonly Dictionary<string, string> en = new Dictionary<string, string>();
        public static bool English { get; private set; }
        public static event Action Changed;

        public static void Load(TextAsset csv)
        {
            Changed = null; en.Clear(); English = PlayerPrefs.GetString(Key, Application.systemLanguage == SystemLanguage.Korean ? "ko" : "en") == "en"; if (!csv) return;
            var row = new List<string>(); var cell = new StringBuilder(); bool quoted = false; string s = csv.text;
            for (int i = 0; i <= s.Length; i++)
            {
                char c = i < s.Length ? s[i] : '\n';
                if (quoted) { if (c == '"') { if (i + 1 < s.Length && s[i + 1] == '"') { cell.Append('"'); i++; } else quoted = false; } else cell.Append(c); continue; }
                if (c == '"') quoted = true;
                else if (c == ',' || c == '\n') { row.Add(cell.ToString().Replace("\\n", "\n")); cell.Clear(); if (c == '\n') { if (row.Count > 1 && row[1] != "") en[row[0]] = row[1]; row.Clear(); } }
                else if (c != '\r' && c != '\uFEFF') cell.Append(c);
            }
        }
        public static void Set(bool english) { English = english; PlayerPrefs.SetString(Key, english ? "en" : "ko"); Changed?.Invoke(); }
        /// <summary>지금 언어로 바꾼 글.</summary>
        public static string T(string ko) => English && ko != null && en.TryGetValue(ko, out var t) ? t : ko;
        /// <summary>{0} 자리에 값을 넣은 글.</summary>
        public static string F(string ko, params object[] a) => string.Format(T(ko), a);
        public static bool Has(string ko) => en.ContainsKey(ko);
    }
}
