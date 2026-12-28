using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Text.RegularExpressions;

namespace Auxel
{
    /// Komunikator z listy: po czym poznać jego powiadomienia, okno i program. Ikona pochodzi z komputera użytkownika.
    public class Chat
    {
        public string Key, Name, Hint = ""; public string[] Apps, Ids = new string[0], Sites = new string[0], Exe = new string[0]; public string Title = ""; public Color Tint; public bool Exact;

        public static readonly Chat[] All =
        {
            new Chat { Key = "messenger", Name = "Messenger", Apps = new[] { "messenger", "facebook" }, Sites = new[] { "facebook.com", "messenger.com", "fb.com" }, Title = @"messenger|^(\(\d+\) )?facebook\b", Tint = Color.FromArgb(0x5B, 0x6C, 0xFF), Hint = "Messenger działa dziś przez przeglądarkę, więc włącz w niej powiadomienia dla facebook.com." },
            new Chat { Key = "whatsapp", Name = "WhatsApp", Apps = new[] { "whatsapp" }, Ids = new[] { "WhatsApp" }, Sites = new[] { "whatsapp.com" }, Exe = new[] { "WhatsApp" }, Title = @"^\W*(\(\d+\) )?whatsapp", Tint = Color.FromArgb(0x2B, 0xA8, 0x5F), Hint = "Możesz zamknąć okno WhatsAppa. Nie wybieraj tylko „Zakończ” przy zegarze, bo wtedy wiadomości nie dochodzą." },
            new Chat { Key = "telegram", Name = "Telegram", Apps = new[] { "telegram", "unigram" }, Ids = new[] { "Telegram", "Unigram" }, Sites = new[] { "telegram.org" }, Exe = new[] { "Telegram", "Unigram" }, Title = @"^\W*(\(\d+\) )?telegram", Tint = Color.FromArgb(0x35, 0x8F, 0xCF), Hint = "W Telegramie włącz systemowe powiadomienia Windows: Ustawienia, Powiadomienia i dźwięki. Własnych dymków Telegrama Auxel nie widzi." },
            new Chat { Key = "wechat", Name = "WeChat", Apps = new[] { "wechat", "weixin", "微信" }, Ids = new[] { "WeChat", "Weixin" }, Sites = new[] { "wechat.com", "wx.qq.com" }, Exe = new[] { "WeChat", "Weixin" }, Title = @"^(wechat|weixin|微信)", Tint = Color.FromArgb(0x35, 0xA8, 0x54), Hint = "Nie sprawdziliśmy tej aplikacji na żywo. Jeśli wiadomości się nie liczą, kliknij „Nie działa? Sprawdź, co widzę”." },
            new Chat { Key = "signal", Name = "Signal", Exact = true, Apps = new[] { "signal" }, Ids = new[] { "org.whispersystems.signal-desktop" }, Exe = new[] { "Signal" }, Title = @"^signal( \(\d+\))?$", Tint = Color.FromArgb(0x4B, 0x6B, 0xE0), Hint = "Nie sprawdziliśmy tej aplikacji na żywo. Jeśli wiadomości się nie liczą, kliknij „Nie działa? Sprawdź, co widzę”." },
            new Chat { Key = "line", Name = "LINE", Exact = true, Apps = new[] { "line" }, Exe = new[] { "LINE" }, Title = @"^line$", Tint = Color.FromArgb(0x32, 0xA8, 0x4C), Hint = "Nie sprawdziliśmy tej aplikacji na żywo. Jeśli wiadomości się nie liczą, kliknij „Nie działa? Sprawdź, co widzę”." },
            new Chat { Key = "teams", Name = "Teams", Apps = new[] { "microsoft teams" }, Ids = new[] { "MSTeams", "Microsoft.Teams", "com.squirrel.Teams" }, Sites = new[] { "teams.microsoft.com", "teams.live.com", "teams.cloud.microsoft" }, Exe = new[] { "ms-teams", "Teams" }, Title = @"microsoft teams", Tint = Color.FromArgb(0x5F, 0x63, 0xB8), Hint = "Teams zgłasza też spotkania i reakcje, więc liczba może być większa niż liczba wiadomości." },
            new Chat { Key = "discord", Name = "Discord", Apps = new[] { "discord" }, Sites = new[] { "discord.com" }, Exe = new[] { "Discord" }, Title = @"^\W*(\(\d+\) )?\W*discord| - discord$", Tint = Color.FromArgb(0x9A, 0x55, 0xC8) },
            new Chat { Key = "slack", Name = "Slack", Apps = new[] { "slack" }, Sites = new[] { "slack.com" }, Exe = new[] { "slack" }, Title = "slack", Tint = Color.FromArgb(0x2F, 0x9E, 0x7A) }
        };
        /// "WhatsApp" wpisane kiedyś ręcznie to ten sam komunikator co "whatsapp" z listy.
        public static Chat Of(string key) { return string.IsNullOrEmpty(key) ? null : All.FirstOrDefault(c => string.Equals(c.Key, key, StringComparison.OrdinalIgnoreCase) || string.Equals(c.Name, key, StringComparison.OrdinalIgnoreCase)); }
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
