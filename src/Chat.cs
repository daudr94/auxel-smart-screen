using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Text.RegularExpressions;

namespace Auxel
{
    public class ChatPick { [System.Xml.Serialization.XmlAttribute] public string Key = ""; [System.Xml.Serialization.XmlAttribute] public bool Off; }

    /// Komunikator z listy: po czym poznać jego powiadomienia, okno i program. Ikona pochodzi z komputera użytkownika.
    public class Chat
    {
        public string Key, Name, Hint = ""; public string[] Apps, Ids = new string[0], Sites = new string[0], Exe = new string[0]; public string Title = ""; public Color Tint; public bool Exact;

        public static readonly Chat[] All =
        {
            new Chat { Key = "messenger", Name = "Messenger", Apps = new[] { "messenger", "facebook" }, Sites = new[] { "facebook.com", "messenger.com", "fb.com" }, Title = @"^\W*(\(\d+\) )?(messenger|facebook)\b|[|–—-] (messenger|facebook)\b", Tint = Color.FromArgb(0x5B, 0x6C, 0xFF), Hint = "Messenger działa dziś przez przeglądarkę, więc włącz w niej powiadomienia dla facebook.com." },
            new Chat { Key = "whatsapp", Name = "WhatsApp", Apps = new[] { "whatsapp" }, Ids = new[] { "WhatsApp" }, Sites = new[] { "whatsapp.com" }, Exe = new[] { "WhatsApp" }, Title = @"^\W*(\(\d+\) )?whatsapp", Tint = Color.FromArgb(0x2B, 0xA8, 0x5F), Hint = "Możesz zamknąć okno WhatsAppa. Nie wybieraj tylko „Zakończ” przy zegarze, bo wtedy wiadomości nie dochodzą." },
            new Chat { Key = "telegram", Name = "Telegram", Apps = new[] { "telegram", "unigram" }, Ids = new[] { "Telegram", "Unigram" }, Sites = new[] { "telegram.org" }, Exe = new[] { "Telegram", "Unigram" }, Title = @"^\W*(\(\d+\) )?telegram", Tint = Color.FromArgb(0x35, 0x8F, 0xCF), Hint = "W Telegramie włącz systemowe powiadomienia Windows: Ustawienia, Powiadomienia i dźwięki. Własnych dymków Telegrama Auxel nie widzi." },
            new Chat { Key = "wechat", Name = "WeChat", Apps = new[] { "wechat", "weixin", "微信" }, Ids = new[] { "WeChat", "Weixin" }, Sites = new[] { "wechat.com", "wx.qq.com" }, Exe = new[] { "WeChat", "Weixin" }, Title = @"^(wechat|weixin|微信)", Tint = Color.FromArgb(0x35, 0xA8, 0x54), Hint = "Nie sprawdziliśmy tej aplikacji na żywo. Jeśli wiadomości się nie liczą, kliknij „Nie działa? Sprawdź, co widzę”." },
            new Chat { Key = "signal", Name = "Signal", Exact = true, Apps = new[] { "signal" }, Ids = new[] { "org.whispersystems.signal-desktop" }, Exe = new[] { "Signal" }, Title = @"^signal( \(\d+\))?$", Tint = Color.FromArgb(0x4B, 0x6B, 0xE0), Hint = "Nie sprawdziliśmy tej aplikacji na żywo. Jeśli wiadomości się nie liczą, kliknij „Nie działa? Sprawdź, co widzę”." },
            new Chat { Key = "line", Name = "LINE", Exact = true, Apps = new[] { "line" }, Exe = new[] { "LINE" }, Title = @"^line$", Tint = Color.FromArgb(0x32, 0xA8, 0x4C), Hint = "Nie sprawdziliśmy tej aplikacji na żywo. Jeśli wiadomości się nie liczą, kliknij „Nie działa? Sprawdź, co widzę”." },
            new Chat { Key = "teams", Name = "Teams", Apps = new[] { "microsoft teams" }, Ids = new[] { "MSTeams", "Microsoft.Teams", "com.squirrel.Teams" }, Sites = new[] { "teams.microsoft.com", "teams.live.com", "teams.cloud.microsoft" }, Exe = new[] { "ms-teams", "Teams" }, Title = @"microsoft teams", Tint = Color.FromArgb(0x5F, 0x63, 0xB8), Hint = "Teams zgłasza też spotkania i reakcje, więc liczba może być większa niż liczba wiadomości." },
            new Chat { Key = "qq", Name = "QQ", Exact = true, Apps = new[] { "qq", "腾讯qq", "tencent qq" }, Exe = new[] { "QQ" }, Title = @"^qq$", Tint = Color.FromArgb(0x2E, 0x8B, 0xE0), Hint = "Nie sprawdziliśmy tej aplikacji na żywo. Jeśli wiadomości się nie liczą, kliknij „Nie działa? Sprawdź, co widzę”." },
            new Chat { Key = "discord", Name = "Discord", Apps = new[] { "discord" }, Sites = new[] { "discord.com" }, Exe = new[] { "Discord" }, Title = @"^\W*(\(\d+\) )?\W*discord| - discord$", Tint = Color.FromArgb(0x9A, 0x55, 0xC8) },
            new Chat { Key = "slack", Name = "Slack", Apps = new[] { "slack" }, Sites = new[] { "slack.com" }, Exe = new[] { "slack" }, Title = "slack", Tint = Color.FromArgb(0x2F, 0x9E, 0x7A) }
        };
        // ---------- lista użytkownika ----------

        /// Trzy pierwsze trafiają do motywów na start, reszta to kolejność w menu.
        static readonly Dictionary<string, string> orders = new Dictionary<string, string>
        {
            { "pl", "messenger discord slack whatsapp teams telegram signal line wechat qq" }, { "en", "whatsapp telegram discord messenger teams slack signal line wechat qq" }, { "zh", "wechat qq teams line whatsapp telegram discord slack signal messenger" },
            { "de", "whatsapp telegram signal discord teams messenger slack line wechat qq" }, { "es", "whatsapp telegram discord teams slack messenger signal line wechat qq" }, { "ja", "line slack discord teams messenger whatsapp telegram signal wechat qq" }
        };
        /// Komunikatory w kolejności dla języka programu.
        public static List<Chat> Order { get { return orders[L.Code].Split(' ').Select(k => All.First(c => c.Key == k)).ToList(); } }
        static volatile List<ChatPick> mine;
        /// Lista z ustawień; null = użytkownik jej nie ruszał, więc obowiązuje kolejność dla języka.
        public static void Use(List<ChatPick> l) { mine = l == null || l.Count == 0 ? null : l.Select(x => new ChatPick { Key = x.Key, Off = x.Off }).ToList(); }
        public static List<ChatPick> List { get { var l = mine; return l != null ? l.Select(x => new ChatPick { Key = x.Key, Off = x.Off }).ToList() : Order.Take(3).Select(c => new ChatPick { Key = c.Key }).ToList(); } }
        public static List<string> On { get { return List.Where(x => !x.Off).Select(x => x.Key).ToList(); } }
        public static string[] Slots { get { return On.Take(3).ToArray(); } }
        /// Na liście: 0 nie ma, 1 włączony, 2 wyłączony. Aplikacja wpisana ręcznie nie jest z listy, więc -1.
        public static int Listed(string key) { var c = Of(key); if (c == null) return -1; var p = List.FirstOrDefault(x => x.Key == c.Key); return p == null ? 0 : p.Off ? 2 : 1; }
        /// Wyłączony w ustawieniach nie liczy się nigdzie, także w motywie, w którym wstawiono go na stałe.
        public static bool Muted(string key) { return Listed(key) == 2; }
        /// "#1", "#2" i "#3" to miejsca z listy użytkownika. Puste = na liście jest mniej komunikatorów.
        public static string Real(string key) { if (key == null || key.Length != 2 || key[0] != '#') return key ?? ""; int i = key[1] - '1'; var s = Slots; return i >= 0 && i < s.Length ? s[i] : ""; }
        public static bool Slot(string key) { return key != null && key.Length == 2 && key[0] == '#'; }

        /// Gdy na liście jest mniej niż trzy komunikatory: co znika z motywu, a co się przesuwa, żeby reszta stała na środku.
        /// Ozdoba leżąca w obrębie miejsca idzie razem z nim. null = nic do zrobienia.
        public static Dictionary<Element, Point?> Gaps(Theme t)
        {
            int n = Slots.Length; if (n >= 3) return null; var m = t.Items.Where(e => e.Kind == Kind.Notify && Slot(e.Source)).OrderBy(e => e.Source).ToList(); if (m.Count == 0 || m.All(e => e.Source[1] - '0' <= n)) return null;
            var r = new Dictionary<Element, Point?>(); var a = m.FirstOrDefault(e => e.Source == "#1"); var b = m.FirstOrDefault(e => e.Source == "#2"); bool row = m.Count == 3 && a != null && b != null && Math.Abs(a.Y - b.Y) < 6; int step = row ? b.X - a.X : 0;
            foreach (var e in m)
            {
                Point? to = e.Source[1] - '0' > n ? (Point?)null : new Point(n == 2 ? step / 2 : step, 0); r[e] = to; var box = Rectangle.Inflate(e.Rect, 8, 8);
                foreach (var x in t.Items) if (x != e && x.Kind != Kind.Notify && box.Contains(x.Rect)) r[x] = to;
            }
            return r;
        }

        /// "WhatsApp" wpisane kiedyś ręcznie to ten sam komunikator co "whatsapp" z listy.
        public static Chat Of(string key) { key = Real(key); return key == "" ? null : All.FirstOrDefault(c => string.Equals(c.Key, key, StringComparison.OrdinalIgnoreCase) || string.Equals(c.Name, key, StringComparison.OrdinalIgnoreCase)); }
        public string Shown { get { return Key == "wechat" && L.Code == "zh" ? "微信" : Name; } }
        static bool Has(string s, string x) { return s != null && s.IndexOf(x, StringComparison.OrdinalIgnoreCase) >= 0; }

        public bool Matches(Alerts.Toast t, string site)
        {
            string a = (t.App ?? "").Trim(); if (Apps.Any(x => Exact ? string.Equals(a, x, StringComparison.OrdinalIgnoreCase) : Has(a, x)) || Key == "teams" && string.Equals(a, "teams", StringComparison.OrdinalIgnoreCase)) return true;
            return Ids.Any(x => Has(t.AppId, x)) || site != "" && Sites.Any(d => site == d || site.EndsWith("." + d));
        }
        public bool Window(string title) { return !string.IsNullOrEmpty(title) && Regex.IsMatch(title, Title, RegexOptions.IgnoreCase); }
        public bool Program(string exe) { return !string.IsNullOrEmpty(exe) && Exe.Any(x => string.Equals(exe, x, StringComparison.OrdinalIgnoreCase) || exe.StartsWith(x + ".", StringComparison.OrdinalIgnoreCase)); }
        /// Nieprzeczytane z tytułu okna: "(3) WhatsApp" albo "Signal (3)".
        public int Count(string title)
        {
            if (!Window(title)) return 0; var m = Key == "slack" ? Regex.Match(title, @"(\d+) (new item|nowe|nowych|nowa)", RegexOptions.IgnoreCase) : Regex.Match(title, Key == "signal" || Key == "telegram" ? @"^\((\d+)\)|\((\d+)\)$" : @"^\((\d+)\)");
            int n; return m.Success && int.TryParse(m.Groups[1].Success ? m.Groups[1].Value : m.Groups[2].Value, out n) ? Math.Min(n, 999) : 0;
        }
    }
}
