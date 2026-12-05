using System;
using System.Collections.Generic;
using UnityEngine;

namespace Akim.Core
{
    public enum Language { Turkish = 0, English = 1 }

    /// <summary>
    /// YERELLEŞTİRME. Kaynak dil Türkçe; Türkçe metnin KENDİSİ anahtardır.
    /// İngilizce karşılıklar Resources/loc_en.txt dosyasında (sekmeyle ayrılmış
    /// "türkçe \t english" satırları). Çevirisi olmayan metin Türkçe kalır —
    /// hiçbir şey kırılmaz, sadece eksik çeviri görünür. Eksikleri bulmak için:
    /// python tools/loc_extract.py
    ///
    /// Biçimli metinlerde {0},{1} kullanılır: Loc.F("SEVİYE {0}", level).
    /// </summary>
    public static class Loc
    {
        public static Language Current { get; private set; } = Language.Turkish;
        public static bool IsEnglish => Current == Language.English;

        /// <summary>Dil değişince sahnedeki LocalizedText'ler kendini yeniler.</summary>
        public static event Action Changed;

        static Dictionary<string, string> en;
        static bool initialized;

        /// <summary>Kayıttaki tercih ("tr"/"en"); boşsa telefonun dili.</summary>
        public static void Init(string saved)
        {
            initialized = true;
            if (saved == "en") Current = Language.English;
            else if (saved == "tr") Current = Language.Turkish;
            else Current = Application.systemLanguage == SystemLanguage.Turkish ? Language.Turkish : Language.English;
        }

        public static void Set(Language language)
        {
            initialized = true;
            if (Current == language) return;
            Current = language;
            Changed?.Invoke();
        }

        public static string Code => IsEnglish ? "en" : "tr";

        static void EnsureInit()
        {
            if (!initialized) Init("");
        }

        static void Load()
        {
            if (en != null) return;
            en = new Dictionary<string, string>(1024);
            var asset = Resources.Load<TextAsset>("loc_en");
            if (asset == null) return;
            foreach (var raw in asset.text.Split('\n'))
            {
                var line = raw.TrimEnd('\r');
                if (line.Length == 0 || line[0] == '#') continue;
                int tab = line.IndexOf('\t');
                if (tab <= 0) continue;
                string key = Unescape(line.Substring(0, tab));
                string val = Unescape(line.Substring(tab + 1));
                en[key] = val;
            }
        }

        static string Unescape(string s) => s.Replace("\\n", "\n");

        /// <summary>Türkçe metni seçili dile çevirir.</summary>
        public static string T(string tr)
        {
            EnsureInit();
            if (!IsEnglish || string.IsNullOrEmpty(tr)) return tr;
            return English(tr);
        }

        /// <summary>Seçili dilden bağımsız İngilizce karşılık (yoksa metnin kendisi).</summary>
        public static string English(string tr)
        {
            if (string.IsNullOrEmpty(tr)) return tr;
            Load();
            if (en.TryGetValue(tr, out var v)) return v;

            // baştaki/sondaki boşlukları koruyarak dene ("YENİ  " gibi)
            string trimmed = tr.Trim();
            if (trimmed.Length != tr.Length && en.TryGetValue(trimmed, out v))
                return tr.Substring(0, tr.IndexOf(trimmed[0])) + v + tr.Substring(tr.LastIndexOf(trimmed[trimmed.Length - 1]) + 1);

            // çok satırlı açıklamalar satır satır
            if (tr.IndexOf('\n') >= 0)
            {
                var lines = tr.Split('\n');
                for (int i = 0; i < lines.Length; i++) lines[i] = English(lines[i]);
                return string.Join("\n", lines);
            }
            return tr;
        }

        public static string F(string trFormat, params object[] args) => string.Format(T(trFormat), args);

        /// <summary>Yüzde: Türkçede "+%12", İngilizcede "+12%".</summary>
        public static string Pct(float value, string format = "0.#")
            => IsEnglish ? $"+{value.ToString(format)}%" : $"+%{value.ToString(format)}";

        /// <summary>Büyük harf: Türkçede i->İ, İngilizcede i->I.</summary>
        public static string Upper(string s)
        {
            if (string.IsNullOrEmpty(s)) return s;
            return IsEnglish ? s.ToUpperInvariant() : Akim.Utils.Tr.Upper(s);
        }
    }
}
