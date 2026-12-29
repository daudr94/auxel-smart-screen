using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.Linq;
using System.Threading;
using System.Windows.Forms;

namespace Auxel
{
    /// Miasto na start: stolica albo największe miasto kraju danego języka. Numery z Open-Meteo (GeoNames).
    public class HomeCity
    {
        public string Code, Name; public int Id; public double Lat, Lon;
        public static readonly HomeCity[] All = {
            new HomeCity { Code = "en", Name = "London", Id = 2643743, Lat = 51.50853, Lon = -0.12574 }, new HomeCity { Code = "zh", Name = "北京", Id = 1816670, Lat = 39.9075, Lon = 116.39723 }, new HomeCity { Code = "pl", Name = "Warszawa", Id = 756135, Lat = 52.2298, Lon = 21.0118 },
            new HomeCity { Code = "de", Name = "Berlin", Id = 2950159, Lat = 52.52437, Lon = 13.41053 }, new HomeCity { Code = "es", Name = "Madrid", Id = 3117735, Lat = 40.4165, Lon = -3.70256 }, new HomeCity { Code = "ja", Name = "東京", Id = 1850147, Lat = 35.6895, Lon = 139.69171 } };
        public static HomeCity Of(string code) { return All.FirstOrDefault(c => c.Code == code) ?? All[0]; }
        public void Put(Settings s) { s.City = Name; s.CityId = Id; s.Lat = Lat; s.Lon = Lon; }
    }

    /// Pierwsze kroki: język i miasto, podłączenie ekranu, wygląd. Pokazuje się raz, zanim otworzy się główne okno.
    public class WelcomeForm : Form
    {
        readonly App app; readonly bool first; readonly System.Windows.Forms.Timer tm = new System.Windows.Forms.Timer { Interval = 400 }; Action live; int step, y; static int U(int v) { return Ui.U(v); } const int W = 620, Tall = 560;
        public WelcomeForm(App a, bool first)
        {
            app = a; this.first = first; Icon = App.AppIcon(); BackColor = Ui.Side; FormBorderStyle = FormBorderStyle.FixedDialog; MaximizeBox = false; MinimizeBox = first; ShowInTaskbar = first; StartPosition = first ? FormStartPosition.CenterScreen : FormStartPosition.CenterParent; AutoScaleMode = AutoScaleMode.None; KeyPreview = true; Ui.DarkTitle(this);
            ClientSize = new Size(U(W + 48), U(Tall)); tm.Tick += (s, e) => { if (live != null) live(); }; tm.Start(); FormClosed += (s, e) => tm.Dispose(); Build();
        }
        public int Step { get { return step; } set { step = Math.Max(0, Math.Min(2, value)); Build(); } }
        protected override bool ProcessCmdKey(ref Message m, Keys k) { if (k == Keys.Escape && !first) { Close(); return true; } return base.ProcessCmdKey(ref m, k); }
        void Put(Control c, int h, int x = 0, int w = 0) { c.SetBounds(U(24) + x, y, w > 0 ? w : U(W), h); Controls.Add(c); }
        void Note(string s, bool ink = false) { var l = new Lbl(s, 15) { Wrap = true }; if (ink) l.Tint = Ui.Ink; int h = l.Fit(U(W)); Put(l, h); y += h + U(10); }
        void Head(string s) { Put(new Lbl(s, 16, true) { Tint = Ui.Ink }, U(24)); y += U(32); }
        void Later(Action a) { if (IsHandleCreated && !IsDisposed) BeginInvoke((Action)(() => { if (!IsDisposed) a(); })); }

        void Build()
        {
            SuspendLayout(); live = null; var old = Controls.Cast<Control>().ToArray(); Controls.Clear(); foreach (var o in old) o.Dispose(); Text = L.T("Pierwsze kroki"); y = U(22);
            Put(new Lbl(step == 0 ? first ? L.T("Witaj w Auxelu") : L.T("Twoje miasto") : step == 1 ? L.T("Podłącz ekran") : L.T("Wybierz wygląd"), 26, true) { Tint = Ui.Ink }, U(38), 0, U(W - 70)); Controls.Add(new Lbl(step + 1 + " / 3", 15) { Al = StringAlignment.Far, Bounds = new Rectangle(U(24 + W - 60), U(22), U(60), U(38)) }); y += U(50);
            if (step == 0) Start(); else if (step == 1) Plug(); else Look();
            int by = ClientSize.Height - U(54); if (step > 0) Controls.Add(new Btn(L.T("Wstecz"), () => Later(() => Step--)) { Bounds = new Rectangle(U(24), by, U(120), U(36)) });
            else if (first) { var skip = new Btn(L.T("Pomiń"), Close) { Quiet = true }; skip.SetBounds(U(24), by, Math.Max(U(100), skip.Width), U(36)); Controls.Add(skip); }
            var next = new Btn(step < 2 ? L.T("Dalej") : first ? L.T("Zaczynamy") : L.T("Gotowe"), () => { if (step < 2) Later(() => Step++); else Close(); }) { Primary = true, Bounds = new Rectangle(ClientSize.Width - U(24 + 170), by, U(170), U(36)) }; Controls.Add(next); ActiveControl = next; ResumeLayout(); if (live != null) live();
        }

        void Start()
        {
            if (first)
            {
                Note(L.T("Auxel zamienia mały ekran USB w panel z odczytami komputera, zegarem, pogodą, muzyką i wiadomościami. Ustawimy go w trzech krokach.")); y += U(10); Head(L.T("Język")); var l = L.Offered.ToList(); int w = (U(W) - 2 * U(8)) / 3;
                for (int i = 0; i < l.Count; i++) { string c = l[i]; var b = new Btn(L.Name(c), () => Later(() => { app.FirstLang(c); Build(); })) { Primary = c == L.Code }; b.SetBounds(U(24) + i % 3 * (w + U(8)), y + i / 3 * U(46), w, U(38)); Controls.Add(b); } y += (l.Count + 2) / 3 * U(46) + U(18); Head(L.T("Twoje miasto"));
            }
            Note(L.T("Z niego jest pogoda na ekranie. Dane daje serwis Open-Meteo.")); var f = new Field(app.Cfg.City, s => { }); Btn go = null; go = new Btn(L.T("Szukaj miasta"), () => Places.Ask(this, app, f.Box.Text, go, () => Later(Build))); int gw = Math.Max(U(150), go.Width); Put(f, U(34), 0, U(W) - gw - U(8)); Put(go, U(34), U(W) - gw, gw); y += U(44);
            f.Box.KeyDown += (s, e) => { if (e.KeyCode == Keys.Enter) { e.SuppressKeyPress = true; Places.Ask(this, app, f.Box.Text, go, () => Later(Build)); } };
        }
        void Plug()
        {
            var st = new Lbl("", 18, true); Put(st, U(30)); y += U(44); int top = y; Note(L.T("Podłącz ekran kablem USB do komputera. Auxel znajdzie go sam, zwykle w kilka sekund.")); y += U(6);
            Head(L.T("Gdy ekran się nie pojawia")); foreach (var s in new[] { L.T("Zamknij program producenta ekranu, także przy zegarze. Ekranu może używać tylko jeden program."), L.T("Spróbuj innego gniazda USB, najlepiej prosto w komputerze, bez rozdzielacza."), L.T("Spróbuj innego kabla. Część kabli tylko ładuje i nie przesyła danych."), L.T("Auxel zna ekrany Turing od 1,6 do 12,3 cala, XuanFang, Kipye, WeAct i UsbPCMonitor. Gdy nie rozpozna Twojego, wybierz go poniżej.") }) Note("•  " + s);
            Btn pick = null; Func<string> say = () => app.Cfg.Screen == "auto" ? L.T("Ekran: wykrywaj sam") : L.T("Ekran: ") + Screens.Now(app.Cfg).Title; pick = new Btn(say(), () => { var m = new DarkMenu(); m.Item(L.T("Wykrywaj sam"), () => { app.ChooseScreen("auto"); pick.Text = say(); pick.Invalidate(); }, app.Cfg.Screen == "auto"); m.Items.Add(new ToolStripSeparator()); foreach (var s in Screens.All.OrderBy(SettingsForm.Inches)) { var q = s; m.Item(s.Title, () => { app.ChooseScreen(q.Id); pick.Text = say(); pick.Invalidate(); }, app.Cfg.Screen == q.Id); } m.Under(pick); }) { Left = true, Arrow = true }; Put(pick, U(36), 0, U(360)); y += U(46);
            Note(L.T("Nie masz ekranu pod ręką? Idź dalej, podgląd w oknie działa bez niego."));
            live = () => { bool ok = app.Link.State == LinkState.Connected; string t = ok ? L.T("Ekran jest połączony") + (app.Link.Other ? ": " + app.Link.Model.Title : "") : app.Link.State == LinkState.Searching || app.Link.Detail == "" ? L.T("Szukam ekranu…") : app.Link.Detail; if (st.Text != t) st.Text = t; var c = ok ? Ui.Good : app.Link.State == LinkState.Searching ? Ui.Dim : Ui.Bad; if (st.Tint != c) { st.Tint = c; st.Invalidate(); } };
        }
        void Look()
        {
            Note(L.T("Każdy zestaw ma ekran na co dzień, do gry, muzyki, pogody, wiadomości i na noc. Wszystko zmienisz później w edytorze.")); const int cols = 5; int w = (U(W) - (cols - 1) * U(8)) / cols; var sets = app.Sets.Sets.Where(s => s.IsTemplate).ToList(); var tiles = new List<Thumb>(); var auto = (Toggle)null; int h = 0;
            Func<ThemeSet, Theme> main = s => app.Themes.FirstOrDefault(t => t.Id == s.Rest.Themes.FirstOrDefault()); ThemeSet now = sets.FirstOrDefault(s => s.Has(app.Cfg.ThemeId)) ?? sets.FirstOrDefault(); int n = 0;
            foreach (var s in sets) { var q = s; var t = main(s); if (t == null) continue; string name = q.Title; int i = name.IndexOfAny(new[] { ':', '：' }); if (i > 0) name = name.Substring(0, i); Thumb c = null; c = new Thumb(t, name, w, () => { now = q; app.Use(main(q)); app.SetAuto(auto.On ? q : null); foreach (var x in tiles) { x.Active = x == c; x.Invalidate(); } }) { Active = q == now }; c.Location = new Point(U(24) + n % cols * (w + U(8)), y + n / cols * (c.Height + U(8))); h = c.Height; tiles.Add(c); Controls.Add(c); n++; }
            y += (n + cols - 1) / cols * (h + U(8)) + U(12); auto = new Toggle(L.T("Zmieniaj ekran sam: przy grze, muzyce, wiadomościach i w nocy"), app.Sets.Active != "", v => app.SetAuto(v ? now : null)); Put(auto, U(32)); y += U(38);
            Toggle run = null; run = new Toggle(L.T("Uruchamiaj razem z Windows"), App.AutoStart, v => { if (!App.SetAutoStart(v)) { MessageBox.Show(this, L.T("Nie udało się zmienić tego ustawienia. Uruchom program jako administrator i spróbuj ponownie."), "Auxel"); run.On = App.AutoStart; run.Invalidate(); } }); Put(run, U(32)); y += U(44);
            Note(L.T("W edytorze przycisk ? pokazuje skróty i gesty. Te kroki powtórzysz w Ustawieniach, na stronie O aplikacji."));
        }
    }

    /// Szukanie miasta wspólne dla ustawień i pierwszych kroków.
    public static class Places
    {
        public static void Ask(Form f, App app, string q, Btn b, Action done)
        {
            if (string.IsNullOrWhiteSpace(q)) return; b.Enabled = false; b.Text = L.T("Szukam…");
            ThreadPool.QueueUserWorkItem(_ =>
            {
                List<LiveData.Place> r = null; string err = null; try { r = LiveData.FindPlaces(q.Trim(), L.Code); } catch (Exception e) { Log.Add(e); err = L.T("Brak połączenia z serwisem pogodowym."); }
                try
                {
                    f.BeginInvoke((Action)(() =>
                    {
                        if (f.IsDisposed || b.IsDisposed) return; b.Enabled = true; b.Text = L.T("Szukaj miasta"); if (err != null) { MessageBox.Show(f, err, "Auxel"); return; }
                        if (r.Count == 0) { MessageBox.Show(f, L.T("Nie znalazłem takiego miasta. Sprawdź pisownię."), "Auxel"); return; }
                        var m = new DarkMenu(); foreach (var p in r) { var x = p; m.Item(p.Full, () => { app.Cfg.City = x.Name; app.Cfg.CityId = x.Id; app.Cfg.Lat = x.Lat; app.Cfg.Lon = x.Lon; Store.Save(app.Cfg); app.Data.SetPlace(x.Name, x.Lat, x.Lon); done(); }); } m.Under(b);
                    }));
                }
                catch { }
            });
        }
    }

    public partial class App
    {
        WelcomeForm guide;
        /// Pierwsze uruchomienie: najpierw krótki przewodnik, po nim główne okno.
        void First()
        {
            guide = new WelcomeForm(this, true); guide.FormClosed += (s, e) => { guide = null; if (e.CloseReason == CloseReason.WindowsShutDown || quitting) return; Cfg.Fresh = false; Store.Save(Cfg); Open(); }; guide.Show(); guide.Activate();
        }
        /// Zmiana języka, zanim powstanie główne okno. Miasto, którego nikt nie wybrał, zmienia się razem z językiem.
        public void FirstLang(string code)
        {
            if (code == L.Code) return; string from = L.Code; L.Set(code); Cfg.Lang = code; Link.TestText = null; bool mine = HomeCity.All.All(c => c.Id != Cfg.CityId); if (!mine) HomeCity.Of(code).Put(Cfg); Store.Save(Cfg); if (mine) MoveCity(from, code); else Data.SetPlace(Cfg.City, Cfg.Lat, Cfg.Lon); TellChats(); Edited();
        }
    }
}
