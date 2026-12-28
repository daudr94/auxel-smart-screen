using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Windows.Forms;

namespace Auxel
{
    /// Lista komunikatorów: kolejność zmienia się przeciąganiem albo klawiszami Alt i strzałki, spacja włącza, Delete usuwa.
    class ChatList : Ctl
    {
        public class Row { public string Text, Link; public Color Tint = Ui.Dim; public Image Icon; }
        readonly List<ChatPick> list; public Func<string, Row> State; public Action Changed; public Action<string> Link; int at, drag = -1, over = -1, from, shift; bool moved; readonly Dictionary<string, Row> rows = new Dictionary<string, Row>();
        static int U(int v) { return Ui.U(v); } int Step { get { return U(60); } } int Gap { get { return U(24); } }
        public ChatList(List<ChatPick> l) { list = l; SetStyle(ControlStyles.Selectable, true); TabStop = true; Cursor = Cursors.Hand; }
        int Live { get { return list.Count(x => !x.Off); } }
        /// Kreska "poza motywami" stoi za trzecim włączonym komunikatorem.
        int Cut { get { int n = 0; for (int i = 0; i < list.Count; i++) if (!list[i].Off && ++n == 3) return i + 1 < list.Count ? i + 1 : -1; return -1; } }
        public int Tall { get { return list.Count * Step + (Cut >= 0 ? Gap : 0); } }
        Rectangle Box(int i) { int c = Cut; return new Rectangle(0, i * Step + (c >= 0 && i >= c ? Gap : 0), Width, Step - U(6)); }
        int Hit(int y) { for (int i = 0; i < list.Count; i++) { var b = Box(i); if (y >= b.Y && y < b.Bottom + U(6)) return i; } return -1; }
        Rectangle Cross(int i) { var b = Box(i); return new Rectangle(b.Right - U(34), b.Y, U(34), b.Height); }
        Rectangle Knob(int i) { var b = Box(i); return new Rectangle(b.Right - U(78), b.Y, U(44), b.Height); }
        Rectangle Word(int i) { var b = Box(i); Row r; int w = rows.TryGetValue(list[i].Key, out r) && !string.IsNullOrEmpty(r.Link) ? Ui.TextW(r.Link, Ui.F(14)) + U(16) : 0; return new Rectangle(b.Right - U(82) - w, b.Y, w, b.Height); }
        /// Odświeża stany; true, gdy coś się zmieniło.
        public void Look() { bool any = false; foreach (var p in list) { var n = State(p.Key); Row o; if (!rows.TryGetValue(p.Key, out o) || o.Text != n.Text || o.Link != n.Link || o.Tint != n.Tint || o.Icon != n.Icon) { rows[p.Key] = n; any = true; } } if (any) Invalidate(); }

        void Turn(int i) { list[i].Off = !list[i].Off; Changed(); } void Remove(int i) { list.RemoveAt(i); at = Math.Max(0, Math.Min(at, list.Count - 1)); Changed(); }
        protected override void OnMouseDown(MouseEventArgs e) { Focus(); int i = Hit(e.Y); if (i >= 0) { at = i; if (e.Button == MouseButtons.Left && !Cross(i).Contains(e.Location) && !Knob(i).Contains(e.Location) && !Word(i).Contains(e.Location)) { drag = i; from = e.Y; shift = 0; moved = false; } } base.OnMouseDown(e); }
        protected override void OnMouseMove(MouseEventArgs e)
        {
            int h = Hit(e.Y); if (h != over) { over = h; Invalidate(); } Cursor = drag >= 0 ? Cursors.SizeNS : Cursors.Hand;
            if (drag >= 0) { shift = e.Y - from; if (Math.Abs(shift) > U(4)) moved = true; if (moved && h >= 0 && h != drag) { int was = Box(drag).Y; var p = list[drag]; list.RemoveAt(drag); list.Insert(h, p); drag = at = h; from += Box(h).Y - was; shift = e.Y - from; } if (moved) Invalidate(); } base.OnMouseMove(e);
        }
        protected override void OnMouseUp(MouseEventArgs e)
        {
            int i = Hit(e.Y); bool was = moved; bool held = drag >= 0; drag = -1; moved = false; shift = 0; Invalidate(); base.OnMouseUp(e); if (was) { Changed(); return; }
            if (i < 0 || held || e.Button != MouseButtons.Left) return; if (Cross(i).Contains(e.Location)) Remove(i); else if (Knob(i).Contains(e.Location)) Turn(i); else if (Word(i).Contains(e.Location) && Link != null) Link(list[i].Key);
        }
        protected override void OnMouseLeave(EventArgs e) { over = -1; base.OnMouseLeave(e); }
        protected override bool IsInputKey(Keys k) { return (k & Keys.KeyCode) == Keys.Up || (k & Keys.KeyCode) == Keys.Down || base.IsInputKey(k); }
        protected override void OnKeyDown(KeyEventArgs e)
        {
            int d = e.KeyCode == Keys.Up ? -1 : e.KeyCode == Keys.Down ? 1 : 0; if (list.Count > 0)
            {
                if (d != 0 && at + d >= 0 && at + d < list.Count) { if (e.Alt || e.Control) { var p = list[at]; list.RemoveAt(at); list.Insert(at + d, p); at += d; Changed(); } else at += d; Invalidate(); e.Handled = true; }
                else if (e.KeyCode == Keys.Space) Turn(at); else if (e.KeyCode == Keys.Delete) Remove(at); else if (e.KeyCode == Keys.Enter) { Row r; if (rows.TryGetValue(list[at].Key, out r) && !string.IsNullOrEmpty(r.Link) && Link != null) Link(list[at].Key); }
            }
            base.OnKeyDown(e);
        }
        public int Mark { get { return at; } set { at = Math.Max(0, Math.Min(value, list.Count - 1)); } }
        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics; Ui.Quality(g); g.InterpolationMode = InterpolationMode.HighQualityBicubic; int cut = Cut;
            if (cut >= 0) { int y = Box(cut).Y - Gap / 2 - U(3); string s = L.T("niżej: liczone, ale poza motywami"); int w = Ui.TextW(s, Ui.F(13)) + U(20); using (var p = new Pen(Ui.Hover, 1) { DashStyle = DashStyle.Dash }) { g.DrawLine(p, 0, y, (Width - w) / 2, y); g.DrawLine(p, (Width + w) / 2, y, Width, y); } Ui.Text(g, s, Ui.F(13), Ui.Dim, new RectangleF(0, y - U(9), Width, U(18)), StringAlignment.Center); }
            for (int pass = 0; pass < 2; pass++) for (int i = 0; i < list.Count; i++)
            {   // przeciągany wiersz rysuje się na wierzchu
                bool held = i == drag && moved; if (held != (pass == 1)) continue; var b = Box(i); if (held) b.Y += shift; var p = list[i]; Row r; if (!rows.TryGetValue(p.Key, out r)) r = new Row { Text = "" }; Color ink = p.Off ? Ui.Dim : Ui.Ink; float mid = b.Y + b.Height / 2f;
                Ui.Box(g, b, U(6), held ? Ui.Hover : i == over ? Ui.Hover : Ui.Field); using (var q = new SolidBrush(Ui.Dim)) for (int k = 0; k < 6; k++) g.FillEllipse(q, b.X + U(12) + k % 2 * U(5), mid - U(7) + k / 2 * U(6), U(2) + 1, U(2) + 1);
                int no = p.Off ? 0 : list.Take(i + 1).Count(x => !x.Off); if (no > 0) Ui.Text(g, no.ToString(), Ui.F(15, true), no <= 3 ? Ui.Acc : Ui.Dim, new RectangleF(b.X + U(28), b.Y, U(18), b.Height), StringAlignment.Center);
                var ic = new Rectangle(b.X + U(54), (int)mid - U(16), U(32), U(32)); if (r.Icon != null) { float k = Math.Min(ic.Width / (float)r.Icon.Width, ic.Height / (float)r.Icon.Height), w = r.Icon.Width * k, h = r.Icon.Height * k; g.DrawImage(r.Icon, ic.X + (ic.Width - w) / 2, ic.Y + (ic.Height - h) / 2, w, h); }
                else { Ui.Box(g, ic, U(8), p.Off ? Ui.Hover : Alerts.Tint(p.Key)); Ui.Text(g, Alerts.Label(p.Key).Substring(0, 1).ToUpper(), Ui.F(17, true), Color.White, ic, StringAlignment.Center); }
                int tx0 = b.X + U(98), right = Word(i).X; Ui.Text(g, Alerts.Label(p.Key), Ui.F(15), ink, new RectangleF(tx0, b.Y + U(3), right - tx0, U(27))); Ui.Text(g, p.Off ? L.T("Wyłączony") : r.Text, Ui.F(13), p.Off ? Ui.Dim : r.Tint, new RectangleF(tx0, b.Y + U(25), right - tx0, U(24)));
                if (!string.IsNullOrEmpty(r.Link)) { var w = Word(i); if (held) w.Y += shift; Ui.Text(g, r.Link, Ui.F(14), Ui.Acc, w, StringAlignment.Center); }
                int tw = U(36), th = U(20); float tx = b.Right - U(74), ty = mid - th / 2f, dd = th - U(6); Ui.Box(g, new RectangleF(tx, ty, tw, th), th / 2f, p.Off ? Ui.Side : Ui.Acc); using (var q = new SolidBrush(p.Off ? Ui.Dim : Ui.AccInk)) g.FillEllipse(q, p.Off ? tx + U(3) : tx + tw - U(3) - dd, ty + U(3), dd, dd);
                using (var q = new Pen(Ui.Dim, 1.5f)) { float cx = b.Right - U(17), z = U(4); g.DrawLine(q, cx - z, mid - z, cx + z, mid + z); g.DrawLine(q, cx - z, mid + z, cx + z, mid - z); }
                if (Focused && i == at) using (var path = Renderer.Round(new RectangleF(b.X + 1, b.Y + 1, b.Width - 2, b.Height - 2), U(6))) using (var q = new Pen(Ui.Ink, U(1) + .5f)) g.DrawPath(q, path);
            }
        }
    }

    /// Stan komunikatora w edytorze, odświeżany na bieżąco.
    class ChatLine : Lbl
    {
        readonly System.Windows.Forms.Timer t = new System.Windows.Forms.Timer { Interval = 700 }; readonly App app; readonly string key;
        public ChatLine(App a, string k) : base("", 13) { app = a; key = k; Look(); t.Tick += (s, e) => Look(); t.Start(); }
        void Look() { var r = SettingsForm.ChatState(app, key); if (r.Text != Text || r.Tint != Tint) { Tint = r.Tint; Text = r.Text; } }
        protected override void Dispose(bool on) { if (on) t.Dispose(); base.Dispose(on); }
    }

    public partial class SettingsForm
    {
        static readonly Dictionary<string, Image> own = new Dictionary<string, Image>(); int chatRow; bool chatFocus;
        static Image ChatIcon(App app, string key)
        {
            string f = Builtin.AppIcon(key); if (f == null) return app.Data.Alerts.Get(key).Icon; Image i; if (own.TryGetValue(key, out i)) return i;
            using (var s = Assembly.GetExecutingAssembly().GetManifestResourceStream(key + ".png")) if (s != null) { var m = new MemoryStream(); s.CopyTo(m); i = Image.FromStream(m); } return own[key] = i;
        }
        internal static ChatList.Row ChatState(App app, string key)
        {
            var al = app.Data.Alerts; var r = new ChatList.Row { Icon = ChatIcon(app, key) }; bool face = key == "messenger" && app.Cfg.FaceOn;
            if (face && app.Face != null) { var n = app.Face.Now; r.Text = app.Face.Text; r.Tint = n == Face.Mode.Ok ? Ui.Good : n == Face.Mode.Loading || n == Face.Mode.Paused ? Ui.Dim : Ui.Acc; r.Link = n == Face.Mode.Login ? L.T("Zaloguj") : L.T("Zmień"); return r; }
            if (key == "messenger") r.Link = L.T("Połącz"); if (al.Problem != null) { r.Text = L.T("Brak dostępu do powiadomień Windows"); r.Tint = Ui.Bad; return r; }
            var last = al.Recent().FirstOrDefault(e => Alerts.Matches(key, e.T)); if (last != null) { r.Text = L.T("Działa, ostatnia wiadomość o ") + last.At.ToString("HH:mm"); r.Tint = Ui.Good; return r; }
            r.Text = key == "telegram" ? L.T("Włącz w nim powiadomienia Windows") : L.T("Czeka na pierwszą wiadomość"); if (key == "telegram") { r.Tint = Ui.Acc; r.Link = L.T("Pokaż jak"); } return r;
        }
        void ChatPage()
        {
            var c = app.Cfg; if (!app.ChatsOpen) { app.ChatsOpen = true; app.Edited(); FormClosed += (s, e) => { app.ChatsOpen = false; app.Edited(); }; }
            y -= U(6); var top = new Lbl("", 14); Put(top, U(22)); y += U(24); live.Add(() => { var al = app.Data.Alerts; string t = al.Problem != null ? L.T(al.Problem) : al.InCenter < 0 ? L.T("Czekam na odpowiedź Windows…") : L.T("Dostęp do powiadomień Windows działa"); if (top.Text == t) return; top.Tint = al.Problem != null ? Ui.Bad : al.InCenter < 0 ? Ui.Dim : Ui.Good; top.Text = t; });
            string bad = app.Data.Alerts.Problem; live.Add(() => { if ((app.Data.Alerts.Problem == null) != (bad == null)) { bad = app.Data.Alerts.Problem; Again(); } }); if (bad != null) Btns(new Btn(L.T("Otwórz ustawienia Windows"), () => Open("ms-settings:privacy-notifications")));
            if (!app.MessagesShown)
            {
                y += U(4); Note(L.T("Motyw, który jest teraz na ekranie, nie pokazuje wiadomości."), true); var set = app.MessageSet;
                if (set != null) { Note(L.T("Zestaw sam przełączy ekran na wiadomości, gdy coś przyjdzie, a potem wróci do tego motywu.")); Btns(new Btn(L.T("Włącz zestaw ") + set.Title, () => { app.SetAuto(set); Again(); }) { Primary = true }); } else Note(L.T("Wybierz motyw z wiadomościami albo dodaj do tego element Wiadomości.")); y += U(8);
            }
            y -= U(10); Head(L.T("Twoje komunikatory")); var mine = Chat.List; Note(mine.Count == 0 ? L.T("Lista jest pusta, więc motywy nie pokażą wiadomości.") : L.T("Motywy pokazują trzy pierwsze. Przeciągnij, żeby zmienić kolejność."));
            var box = new ChatList(mine) { State = k => ChatState(app, k), Mark = chatRow }; box.Changed = () => { chatRow = box.Mark; chatFocus = true; c.Chats = mine.Count == 0 ? new List<ChatPick> { new ChatPick { Key = Chat.Order[0].Key, Off = true } } : mine; app.ChatsChanged(); Again(); };
            box.Link = k => { if (k == "messenger") { using (var f = new FaceForm(app)) f.ShowDialog(this); Again(); } else MessageBox.Show(this, L.T(Chat.Of(k).Hint), Alerts.Label(k), MessageBoxButtons.OK, MessageBoxIcon.Information); };
            box.Width = U(Inner); Put(box, box.Tall); y += box.Tall + U(6); box.Look(); live.Add(box.Look); if (chatFocus) { chatFocus = false; box.Focus(); }
            Btn add = null; add = new Btn(L.T("Dodaj komunikator"), () => { var m = new DarkMenu(); foreach (var q in Chat.Order.Where(q => !mine.Any(x => x.Key == q.Key))) { var k = q.Key; m.Item(q.Shown, () => { mine.Add(new ChatPick { Key = k }); c.Chats = mine; chatRow = mine.Count - 1; app.ChatsChanged(); Again(); }); } m.Under(add); }) { Arrow = true, Enabled = Chat.Order.Any(q => !mine.Any(x => x.Key == q.Key)) }; add.Width += U(26);
            var reset = new Btn(L.T("Domyślne dla języka"), () => { c.Chats = new List<ChatPick>(); app.ChatsChanged(); Again(); }) { Enabled = c.Chats.Count > 0 }; Btns(add, reset);
            Note(L.T("Nie ma Twojej aplikacji? Dodaj w edytorze element Wiadomości, wybierz „Inna aplikacja” i wpisz jej nazwę."));
            Head(L.T("Prywatność")); Switch(L.T("Pokazuj nadawcę na ekranie"), c.ChatSender, v => { c.ChatSender = v; app.ChatsChanged(); }); Note(L.T("Treści wiadomości Auxel nie pokazuje i nie zapisuje."));
        }
    }

    /// Skąd Auxel bierze wiadomości z Messengera.
    class FaceForm : Form
    {
        readonly App app; int y; static int U(int v) { return Ui.U(v); } const int W = 520; readonly System.Windows.Forms.Timer tm = new System.Windows.Forms.Timer { Interval = 500 }; readonly List<Action> live = new List<Action>(); bool working;
        public FaceForm(App a)
        {
            app = a; Text = L.T("Połączenie z Messengerem"); Icon = App.AppIcon(); BackColor = Ui.Side; FormBorderStyle = FormBorderStyle.FixedDialog; MaximizeBox = MinimizeBox = false; StartPosition = FormStartPosition.CenterParent; ShowInTaskbar = false; AutoScaleMode = AutoScaleMode.None; KeyPreview = true; Ui.DarkTitle(this);
            KeyDown += (s, e) => { if (e.KeyCode == Keys.Escape) Close(); }; tm.Tick += (s, e) => { foreach (var x in live.ToArray()) x(); }; tm.Start(); FormClosed += (s, e) => tm.Dispose(); Build();
        }
        void Put(Control c, int h, int x = 0, int w = 0) { c.SetBounds(U(24) + x, y, w > 0 ? w : U(W), h); Controls.Add(c); }
        void Head(string s) { y += U(12); Put(new Lbl(s, 16, true) { Tint = Ui.Ink }, U(24)); y += U(30); }
        [System.Runtime.InteropServices.StructLayout(System.Runtime.InteropServices.LayoutKind.Sequential)] class Mem { public uint Size = 64, Load; public ulong Total, Free, PageTotal, PageFree, VirtTotal, VirtFree, Ext; }
        [System.Runtime.InteropServices.DllImport("kernel32.dll")] static extern bool GlobalMemoryStatusEx([System.Runtime.InteropServices.In, System.Runtime.InteropServices.Out] Mem m);
        /// RAM komputera w GB; gdy nie wiadomo, dużo, żeby nie ostrzegać bez powodu.
        static double Ram() { try { var m = new Mem(); return GlobalMemoryStatusEx(m) ? m.Total / 1073741824.0 : 99; } catch { return 99; } }
        void Note(string s, bool strong = false) { var l = new Lbl(s, 14) { Wrap = true }; if (strong) l.Tint = Ui.Acc; int h = l.Fit(U(W)); Put(l, h); y += h + U(8); }
        void Choice(string[] n, int now, Action<int> set) { int w = (U(W) - U(8) * (n.Length - 1)) / n.Length; for (int i = 0; i < n.Length; i++) { int k = i; Put(new Btn(n[i], () => { set(k); Store.Save(app.Cfg); app.Face.Changed(); Later(); }) { Primary = now == i, Enabled = !working }, U(34), i * (w + U(8)), w); } y += U(44); }
        void Later() { if (IsHandleCreated && !IsDisposed) BeginInvoke((Action)(() => { if (!IsDisposed) Build(); })); }
        void Build()
        {
            SuspendLayout(); var old = Controls.Cast<Control>().ToArray(); Controls.Clear(); foreach (var o in old) o.Dispose(); live.Clear(); y = U(8); var c = app.Cfg; bool known = Face.Known;
            Head(L.T("Skąd brać wiadomości")); Choice(new[] { L.T("Powiadomienia przeglądarki"), L.T("Facebook w tle") }, c.FaceOn ? 1 : 0, v => { c.FaceOn = v == 1; if (v == 1 && !Face.Known) SignIn(); });
            if (!c.FaceOn) { Note(L.T("Działa, gdy w przeglądarce otwarta jest karta Facebooka i strona ma zgodę na powiadomienia. Bez logowania w Auxelu.")); Finish(); return; }
            Note(L.T("Działa bez otwartej przeglądarki. Auxel odczytuje tylko nieprzeczytane rozmowy i nadawców, żadnej rozmowy nie otwiera.")); Note(L.T("To wersja próbna. Znajomi mogą widzieć Cię jako aktywnego, a Facebook może poprosić o potwierdzenie logowania."));
            if (!app.MessagesShown)
            {
                Note(L.T("Motyw, który jest teraz na ekranie, nie pokazuje wiadomości."), true); var set = app.MessageSet; if (set != null) { var on = new Btn(L.T("Włącz zestaw ") + set.Title, () => { app.SetAuto(set); Later(); }); Put(on, U(34), 0, on.Width); y += U(42); }
            }
            Head(L.T("Konto")); var st = new Lbl("", 15) { Tint = Ui.Ink }; Put(st, U(34), 0, U(280)); live.Add(() => { string t = working ? L.T("Usuwam dane…") : app.Face.Text; if (st.Text == t) return; var n = app.Face.Now; st.Tint = n == Face.Mode.Ok ? Ui.Good : n == Face.Mode.Loading || n == Face.Mode.Paused ? Ui.Dim : Ui.Acc; st.Text = t; });
            string was = app.Face.Now + "" + Face.Known; live.Add(() => { string z = app.Face.Now + "" + Face.Known; if (z != was) { was = z; Later(); } }); bool login = !known || app.Face.Now == Face.Mode.Login;
            if (app.Face.Now == Face.Mode.Missing) Put(new Btn(L.T("Pobierz z Microsoft"), () => { try { System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo("https://developer.microsoft.com/microsoft-edge/webview2/") { UseShellExecute = true }); } catch (Exception e) { Log.Add(e); } }), U(34), U(290), U(W - 290));
            else Put(new Btn(login ? L.T("Zaloguj się") : L.T("Wyloguj i usuń dane"), () => { if (login) SignIn(); else Forget(); }) { Primary = login, Enabled = !working }, U(34), U(290), U(W - 290)); y += U(42);
            Note(L.T("Hasło wpisujesz na stronie Facebooka. Auxel go nie odczytuje i nie zapisuje.")); if (app.Face.Now == Face.Mode.Stopped) Note(L.T("Strona sama weszła w rozmowę, więc Auxel przerwał, żeby nikt nie zobaczył „Wyświetlono”. Skopiuj raport i prześlij go autorowi."));
            Head(L.T("Jak często sprawdzać")); int[] every = { 0, 5, 15 }; Choice(new[] { L.T("Cały czas"), L.T("Co 5 minut"), L.T("Co 15 minut") }, Math.Max(0, Array.IndexOf(every, c.FaceEvery)), v => c.FaceEvery = every[v]);
            Note(c.FaceEvery == 0 ? L.T("Najdokładniej: wiadomość widać po kilku sekundach i każda liczy się osobno. Strona Facebooka zajmuje jednak zwykle około 400 MB RAM bez przerwy.") : L.T("Strona Facebooka zajmuje zwykle około 400 MB RAM, ale tylko w chwili sprawdzania. Potem Auxel ją zamyka i pamięć jest znowu wolna.") + " " + L.T("Kilka wiadomości od jednej osoby między sprawdzeniami liczy się jako jedna."));
            var mem = new Lbl("", 14); Put(mem, U(22)); y += U(28);
            live.Add(() => { string t = app.Face.Memory > 0 ? L.T("Pamięć RAM zajęta podczas sprawdzania: ") + app.Face.Memory / 1048576 + " MB" : L.T("Ile dokładnie u Ciebie, pokaże się tu po sprawdzeniu."); if (mem.Text != t) mem.Text = t; });
            Note(L.T("Masz mało RAM-u, na przykład 8 GB? Wybierz „Powiadomienia przeglądarki”. Jeśli i tak trzymasz tam otwartego Facebooka, Auxel nie zajmie nic dodatkowo."), Ram() < 8.6);
            var g = new Toggle(L.T("Wstrzymaj podczas gry"), c.FaceGame, v => { c.FaceGame = v; Store.Save(c); app.Face.Changed(); }); Put(g, U(32)); y += U(36); Finish();
        }
        void Finish()
        {
            y += U(10); int x = 0; if (app.Cfg.FaceOn) { var now = new Btn(L.T("Sprawdź teraz"), () => app.Face.Check()); Put(now, U(34), 0, now.Width); x = now.Width + U(8); var rep = new Btn(L.T("Kopiuj raport"), () => { try { Clipboard.SetText(app.Face.Report); } catch (Exception e) { Log.Add(e); } }); Put(rep, U(34), x, rep.Width); }
            Put(new Btn(L.T("Gotowe"), Close) { Primary = true }, U(34), U(W - 120), U(120)); y += U(52); ClientSize = new Size(U(W + 48), y); ResumeLayout(); foreach (var a in live.ToArray()) a();
        }
        void SignIn() { app.Face.SignIn(this); Store.Save(app.Cfg); app.Face.Changed(); Later(); }
        async void Forget() { working = true; Build(); await app.Face.Forget(); working = false; if (!IsDisposed) Build(); }
    }
}
