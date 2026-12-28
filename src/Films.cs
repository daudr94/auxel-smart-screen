using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;

namespace Auxel
{
    /// Muzyka czy film. Przeglądarki zgłaszają Windows wszystko jako muzykę, więc decyduje strona w tytule okna, album i kształt okładki.
    public static class Films
    {
        public enum Sort { Unknown, Music, Film }
        public class Verdict { public Sort Is; public string Why = ""; public bool Sure; }
        static readonly string[] MusicSites = { "youtube music", "spotify", "soundcloud", "tidal", "deezer", "apple music", "amazon music", "bandcamp", "qobuz", "last.fm" };
        static readonly string[] FilmSites = { "youtube", "twitch", "netflix", "vimeo", "dailymotion", "cda", "prime video", "disney+", "hbo max", "tiktok", "facebook", "instagram", "kick" };
        /// Czy to przeglądarka albo strona z niej zainstalowana. Zwykłe odtwarzacze zawsze liczą się jako muzyka.
        public static bool Browser(string app) { string a = (app ?? "").ToLowerInvariant(); return Players.IsHash(a) || a.Contains("_crx_") || a.Contains(".com-") || Players.Browsers.Any(b => Players.Score(a, b) >= 60); }

        static readonly string[] Marks = { "official music video", "official video", "official hd video", "official 4k video", "official audio", "official lyric", "official visuali", "music video", "lyric video", "(lyrics)", "[lyrics]", "(audio)", "[audio]", "(official)", "[official]", "teledysk" };
        /// Teledysk albo sam utwór na zwykłym YouTube to też muzyka, choć strona jest z filmami.
        public static bool Song(string title, string artist) { string t = (title ?? "").ToLowerInvariant(); return (artist ?? "").EndsWith("VEVO", StringComparison.OrdinalIgnoreCase) || Marks.Any(t.Contains) && !t.Contains("trailer") && !t.Contains("reaction") && !t.Contains("reakcja") && !t.Contains("making of"); }

        /// own: poprawka użytkownika dla wykonawcy; w, h: wymiary okładki, 0 = jeszcze jej nie ma.
        public static Verdict Judge(string app, string title, string artist, string album, int w, int h, IEnumerable<string> windows, Sort own)
        {
            if (own != Sort.Unknown) return Say(own, "Twoja poprawka", true); if (!Browser(app)) return Say(Sort.Music, "odtwarzacz muzyki", true);
            string id = app.ToLowerInvariant(); if (id.StartsWith("music.youtube.com") || id.StartsWith("open.spotify.com")) return Say(Sort.Music, "strona z muzyką", true); if (id.StartsWith("www.youtube.com")) return Say(Sort.Film, "strona z filmami", true);
            if ((artist ?? "").EndsWith(" - Topic")) return Say(Sort.Music, "kanał z muzyką", true);
            string t = (title ?? "").Trim().ToLowerInvariant(); if (Song(t, artist)) return Say(Sort.Music, "teledysk", true);
            if (t.Length > 1) foreach (var win in windows)
            {
                string x = win.ToLowerInvariant(); int at = x.IndexOf(t, StringComparison.Ordinal); if (at < 0) continue; string rest = x.Substring(at + t.Length);
                if (MusicSites.Any(rest.Contains)) return Say(Sort.Music, "strona z muzyką", true); if (FilmSites.Any(s => Tail(rest, s))) return Say(Sort.Film, "strona z filmami", true);
            }
            if (!string.IsNullOrEmpty(album)) return Say(Sort.Music, "ma album", false);
            if (w > 0 && h > 0) { double k = w / (double)h; return k > .87 && k < 1.15 ? Say(Sort.Music, "kwadratowa okładka", false) : Say(Sort.Film, "okładka w kształcie filmu", false); }
            return Say(Sort.Unknown, "za mało danych", false);
        }
        /// Nazwa strony stoi po kresce: „Tytuł - YouTube — Zen Browser”.
        static bool Tail(string rest, string site) { return rest.Split(new[] { " - ", " | ", " — ", " – ", " • " }, StringSplitOptions.RemoveEmptyEntries).Any(p => p.Trim(' ', '-', '|', '—', '–', '•') == site); }
        /// Czy okładka w kształcie filmu to raczej teledysk z YouTube Music w ukrytej karcie. Zwykły YouTube daje obrazki 336x188, YouTube Music 400x225 albo 320x180.
        public static bool Clip(Size art, Sort before)
        {
            if (art.Height < 1 || before == Sort.Film || Math.Abs(art.Width / (double)art.Height - 16 / 9.0) > .03 || art.Width == 336) return false; bool like = art.Width == 400 || art.Width == 320; if (before == Sort.Unknown && !like) return false;
            return like && before == Sort.Music || !Windows().Any(w => { string x = w.ToLowerInvariant(); return !MusicSites.Any(x.Contains) && FilmSites.Any(s => Tail(x, s)); });
        }
        static Verdict Say(Sort s, string why, bool sure) { return new Verdict { Is = s, Why = why, Sure = sure }; }

        // ---------- pamięć i ustawienia ----------

        /// Co robić z filmami: 0 pomijać, 1 pokazywać, gdy nie gra muzyka, 2 traktować jak muzykę.
        public static volatile int Mode; public static volatile string[] Fixes = new string[0]; // "+wykonawca" muzyka, "-wykonawca" film
        public static volatile string LastArtist = "", LastTitle = "", LastWhy = ""; public static volatile bool LastFilm, Any;
        public static Sort Own(string artist) { if (string.IsNullOrEmpty(artist)) return Sort.Unknown; var f = Fixes; return f.Contains("+" + artist) ? Sort.Music : f.Contains("-" + artist) ? Sort.Film : Sort.Unknown; }
        public static Func<List<string>> Windows = Titles;
        static List<string> Titles()
        {
            var l = new List<string>(); try { EnumProc f = (h, p) => { if (IsWindowVisible(h)) { var s = new StringBuilder(400); GetWindowText(h, s, 400); if (s.Length > 0) l.Add(s.ToString()); } return true; }; EnumWindows(f, IntPtr.Zero); GC.KeepAlive(f); } catch { } return l;
        }
        delegate bool EnumProc(IntPtr h, IntPtr p);
        [DllImport("user32.dll")] static extern bool EnumWindows(EnumProc f, IntPtr p);
        [DllImport("user32.dll")] static extern bool IsWindowVisible(IntPtr h);
        [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern int GetWindowText(IntPtr h, StringBuilder s, int n);
    }

    /// Pamięta ocenę każdego utworu i ostatnią muzykę, żeby film z tej samej przeglądarki jej nie zasłonił.
    public class FilmGate
    {
        class Note { public Films.Verdict V; public long At; public bool Next; public Size Art; }
        readonly Dictionary<string, Films.Sort> before = new Dictionary<string, Films.Sort>(); // co ostatnio na pewno grało w danej przeglądarce
        readonly Dictionary<string, Note> notes = new Dictionary<string, Note>(); Track song; long songAt; double left; const int Wait = 3000;
        /// size: wymiary okładki, pytane tylko wtedy, gdy są potrzebne. Zwraca ocenę; Unknown = jeszcze poczekaj.
        public Films.Sort Look(Track t, string rawArtist, string album, Func<Size> size, long now)
        {
            string key = t.App + "|" + t.Title + "|" + rawArtist; Note n; bool known = notes.TryGetValue(key, out n); var own = Films.Own(t.Artist);
            if (!known) { if (notes.Count > 80) notes.Clear(); notes[key] = n = new Note { At = now }; }
            if (n.V == null || !n.V.Sure || own != Films.Sort.Unknown || n.V.Why == "Twoja poprawka")
            {
                var s = Size.Empty; bool web = Films.Browser(t.App); if (web && own == Films.Sort.Unknown && (n.V == null || n.V.Is == Films.Sort.Unknown)) { s = size(); if (s.Width > 0) n.Art = s; } var v = Films.Judge(t.App, t.Title, rawArtist, album, s.Width, s.Height, web ? Films.Windows() : new List<string>(), own);
                if (v.Is != Films.Sort.Unknown || n.V == null || n.V.Why == "Twoja poprawka") { if (web && (n.V == null || n.V.Is != v.Is) && v.Is != Films.Sort.Unknown) Log.Add("Przeglądarka: " + (v.Is == Films.Sort.Film ? "film" : "muzyka") + ", " + v.Why + (s.Width > 0 ? " " + s.Width + "x" + s.Height : "")); n.V = v; }
            }
            // Tytuł okna pokazuje tylko otwartą kartę, a YouTube Music przy teledyskach daje okładkę w kształcie filmu. Film włącza się ręcznie, więc jego karta jest wtedy widoczna;
            // jeśli nie jest, a przed chwilą grała muzyka, to po prostu następny utwór z kolejki.
            if (Films.Browser(t.App) && own == Films.Sort.Unknown)
            {
                Films.Sort was; if (n.V.Is != Films.Sort.Unknown && (n.V.Sure || n.V.Is == Films.Sort.Music)) before[t.App] = n.V.Is;
                else if (n.V.Is == Films.Sort.Film && Films.Clip(n.Art, before.TryGetValue(t.App, out was) ? was : Films.Sort.Unknown)) { if (now - n.At < 2500) return Films.Sort.Unknown; if (!n.Next) { n.Next = true; Log.Add("Przeglądarka: jednak muzyka, następny utwór z kolejki"); } Films.LastArtist = t.Artist ?? ""; Films.LastTitle = t.Title; Films.LastWhy = "następny utwór z kolejki"; Films.LastFilm = false; Films.Any = true; return Films.Sort.Music; }
            }
            if (Films.Browser(t.App)) { Films.LastArtist = t.Artist ?? ""; Films.LastTitle = t.Title; Films.LastWhy = n.V.Why; Films.LastFilm = n.V.Is == Films.Sort.Film; Films.Any = true; }
            return n.V.Is == Films.Sort.Unknown && now - n.At > Wait ? Films.Sort.Music : n.V.Is;
        }
        public void Shown(Track t, long now) { ghost = null; silent = 0; song = t; songAt = now; left = t.Len > 0 && t.Pos >= 0 ? t.Len - t.Pos : 600; }
        /// Muzyka grała w tej samej przeglądarce do chwili, gdy ruszył film, więc zapewne gra dalej, tylko Windows jej już nie widzi. Trzymamy ją do końca utworu.
        public Track Held(string app, long now) { if (song == null || song.App != app || !song.Playing) return null; double gone = (now - songAt) / 1000.0; if (gone > left + 2) { song = null; return null; } return new Track { App = song.App, Title = song.Title, Artist = song.Artist, Len = song.Len, Playing = true, Bare = song.Bare, Pos = song.Pos < 0 ? -1 : song.Pos + gone }; }
        /// Przeglądarka zgłasza Windows tylko jedną kartę. Gdy film zasłoni muzykę, która grała, szukamy jej dalej: w tytule okna z YouTube Music, potem w pamięci (do końca utworu).
        /// Gdy film stoi, a przeglądarka wciąż gra, wiemy chociaż tyle, że gra coś innego niż film.
        public Track Behind(string app, bool filmPlays, bool sounds, long now)
        {
            if (song != null && song.App == app && song.Playing) ghost = app; if (ghost != app) return null; if (sounds || filmPlays) silent = 0; else if (++silent > 2) { song = null; ghost = null; return null; }
            string title, artist; if (Tab(Films.Windows(), out title, out artist)) { if (song != null && string.Equals(song.Title, title, StringComparison.OrdinalIgnoreCase)) { var h = Held(app, now); if (h != null) return h; } return new Track { App = app, Title = title, Artist = artist, Playing = true, Pos = -1 }; }
            var held = Held(app, now); if (held != null) return held; if (filmPlays) { ghost = null; return null; } return new Track { App = app, Title = L.T("Muzyka z innej karty"), Artist = "", Playing = true, Pos = -1 };
        }
        /// „Tytuł - Wykonawca | YouTube Music — Zen Browser”. Sama nazwa strony, bez utworu, się nie liczy.
        public static bool Tab(IEnumerable<string> windows, out string title, out string artist)
        {
            title = artist = ""; foreach (var w in windows) { int at = w.LastIndexOf("YouTube Music", StringComparison.OrdinalIgnoreCase); if (at < 4) continue; string x = w.Substring(0, at).Trim(' ', '-', '|', '—', '–', '•'); if (x.Length < 1) continue; int k = x.LastIndexOf(" - ", StringComparison.Ordinal); if (k < 0) k = x.LastIndexOf(" • ", StringComparison.Ordinal); title = k > 0 ? x.Substring(0, k).Trim() : x; artist = k > 0 ? x.Substring(k + 3).Trim() : ""; return true; }
            return false;
        }
        public bool Same(Track t) { return song != null && t.Title == song.Title; }
        int silent; string ghost;
    }
}
