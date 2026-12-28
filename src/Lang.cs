using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection;

namespace Auxel
{
    /// Tłumaczenia. Kluczem jest polski tekst z kodu. Angielski i chiński leżą w jezyki/jezyki.tsv, każdy następny język
    /// w osobnym pliku jezyki/<kod>.tsv (polski, tłumaczenie). Czego w nim nie ma, pokazuje się po angielsku.
    public static class L
    {
        public static readonly string[] Codes = { "en", "zh", "pl", "de", "es", "ja" };
        static readonly string[] names = { "\U0001F1EC\U0001F1E7  English", "\U0001F1E8\U0001F1F3  中文", "\U0001F1F5\U0001F1F1  Polski", "\U0001F1E9\U0001F1EA  Deutsch", "\U0001F1EA\U0001F1F8  Español", "\U0001F1EF\U0001F1F5  日本語" };
        static readonly CultureInfo[] cultures = { Make("en-GB"), Make("zh-CN"), Make("pl-PL"), Make("de-DE"), Make("es-ES"), Make("ja-JP") };
        static readonly string[] days = { "d MMMM", "M'月'd'日'", "d MMMM", "d'.' MMMM", "d 'de' MMMM", "M'月'd'日'" };
        static readonly Dictionary<string, string>[] table = Load();
        static volatile int at;

        public static string Code { get { return Codes[at]; } }
        public static string Name(string code) { return names[Math.Max(0, Array.IndexOf(Codes, code))]; }
        public static CultureInfo Culture { get { return cultures[at]; } }
        /// Język Windows, a gdy Auxel go nie zna, angielski.
        public static string FromWindows() { try { return Match(CultureInfo.CurrentUICulture.TwoLetterISOLanguageName); } catch { return "en"; } }
        public static string Match(string two) { return Offered.Contains(two) ? two : "en"; }
        public static void Set(string code) { at = Math.Max(0, Array.IndexOf(Codes, code)); }
        /// Języki do wyboru w oknie. Nowy pojawia się sam, gdy ma przetłumaczone prawie wszystko.
        public static IEnumerable<string> Offered { get { return Codes.Where((c, i) => c == "pl" || table[i].Count >= table[0].Count * .97); } }
        /// Pismo chińskie albo japońskie, więc okno potrzebuje czcionki Windows.
        public static bool Cjk { get { return at == 1 || at == 5; } }
        public static bool Japanese { get { return at == 5; } }
        public static string T(string pl)
        {
            int i = at; string s; return pl == null || i == 2 ? pl : table[i].TryGetValue(pl, out s) || table[0].TryGetValue(pl, out s) ? s : pl;
        }
        /// Data w szyku danego języka.
        public static string Date(DateTime d, bool day, bool date)
        {
            var c = Culture; string w = d.ToString("dddd", c), m = d.ToString(days[at], c);
            return !date ? w : !day ? m : Cjk ? m + " " + w : w + ", " + m;
        }

        // ustawienia regionalne użytkownika (własny separator itp.) nie zmieniają wyglądu ekranu
        static CultureInfo Make(string n) { try { return new CultureInfo(n, false); } catch { return CultureInfo.InvariantCulture; } }
        static void Read(string file, Action<string[]> row)
        {
            try
            {
                using (var r = Assembly.GetExecutingAssembly().GetManifestResourceStream(file)) { if (r == null) return; using (var s = new StreamReader(r)) { string l; while ((l = s.ReadLine()) != null) row(l.Replace("\\n", "\n").Split('\t')); } }
            }
            catch (Exception e) { Log.Add(e); }
        }
        static Dictionary<string, string>[] Load()
        {
            var r = Codes.Select(c => new Dictionary<string, string>()).ToArray(); Read("jezyki.tsv", p => { if (p.Length == 3) { r[0][p[0]] = p[1]; r[1][p[0]] = p[2]; } });
            for (int i = 3; i < Codes.Length; i++) { var t = r[i]; Read(Codes[i] + ".tsv", p => { if (p.Length == 2 && p[1] != "" && r[0].ContainsKey(p[0])) t[p[0]] = p[1]; }); } return r;
        }
    }
}
