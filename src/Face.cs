using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;
using Microsoft.Web.WebView2.Core;

namespace Auxel
{
    /// Jeden nieprzeczytany wątek. Id i Mark to skróty liczone na stronie: treść wiadomości nie trafia do programu.
    public class FaceRow { public string Id, Mark, Name; public int Age = -1, Seq; public string Page = ""; } // Age: ile minut temu przyszła ostatnia wiadomość, -1 = dawniej niż godzinę temu; Seq: ile wiadomości doszło, odkąd ta strona (Page) jest otwarta

    /// Messenger w tle: strona Facebooka w silniku WebView2, który Windows 11 ma w sobie. Auxel czyta z niej tylko listę
    /// nieprzeczytanych rozmów. Żadnej nie otwiera, więc nikomu nie pokazuje się "Wyświetlono". Hasła nie widzi.
    public class Face : IDisposable
    {
        public enum Mode { Off, Missing, Login, Loading, Ok, Paused, Stopped, Failed }
        const string List = "https://www.facebook.com/messages/new/", Enter = "https://www.facebook.com/login/", Site = "https://www.facebook.com/";
        public static string Folder { get { return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Auxel", "facebook"); } }

        readonly App app; readonly System.Windows.Forms.Timer clock = new System.Windows.Forms.Timer { Interval = 1000 };
        CoreWebView2Environment env; CoreWebView2Controller ctl; Form host; bool busy, dead, shown, light, asked; volatile bool broken; string parts = ""; double took; DateTime next = DateTime.MinValue, page; int fails; string report = "";
        public Mode Now { get; private set; } public DateTime Last { get; private set; } public int Unread { get; private set; } public long Memory { get; private set; }

        public Face(App a) { app = a; clock.Tick += (s, e) => Tick(); clock.Start(); }
        /// Włączone w ustawieniach i Messenger jest na liście.
        bool Wanted { get { return app.Cfg.FaceOn && Chat.On.Contains("messenger"); } }
        public void Changed() { fails = 0; next = DateTime.MinValue; if (Now == Mode.Stopped || Now == Mode.Failed || Now == Mode.Login || Now == Mode.Missing) Now = Mode.Loading; }
        public void Check() { asked = true; Changed(); }

        public string Text
        {
            get
            {
                switch (Now)
                {
                    case Mode.Missing: return L.T("Brakuje składnika Windows: WebView2");
                    case Mode.Login: return L.T("Zaloguj się, żeby połączyć");
                    case Mode.Loading: return Last == DateTime.MinValue ? L.T("Łączę się…") : L.T("Sprawdzam…");
                    case Mode.Ok: return L.T("Połączony, sprawdzony o ") + Last.ToString("HH:mm");
                    case Mode.Paused: return L.T("Wstrzymany na czas gry");
                    case Mode.Stopped: return L.T("Zatrzymany: Facebook otworzył rozmowę");
                    case Mode.Failed: return L.T("Nie udało się odczytać strony");
                    default: return L.T("Wyłączony");
                }
            }
        }

        async void Tick()
        {
            if (busy || dead) return;
            if (!Wanted) { if (ctl != null) Drop(); if (Now != Mode.Off) { Now = Mode.Off; app.Data.Alerts.FaceOff(); } next = DateTime.MinValue; return; } if (!Known) { Now = Ready ? Mode.Login : Mode.Missing; return; }
            if (app.Cfg.FaceGame && app.Data.Game && !asked) { if (ctl != null) Drop(); Now = Mode.Paused; next = DateTime.MinValue; return; }
            if (Now == Mode.Stopped || Now == Mode.Missing || DateTime.UtcNow < next) return;
            busy = true; try { await Round(); } catch (Exception e) { Log.Add("Messenger w tle: " + e.GetType().Name + ", " + e.Message); if (!plain && (broken || e is System.Runtime.InteropServices.COMException || e is TimeoutException && fails > 0)) { plain = true; Log.Add("Messenger w tle: następna próba bez trybu oszczędnego"); } Fail(); } finally { busy = false; asked = false; }
        }
        void Fail() { Drop(); if (dead) return; Now = Mode.Failed; fails++; next = DateTime.UtcNow.AddMinutes(Math.Min(30, 1 << Math.Min(5, fails))); }

        async Task Round()
        {
            bool stay = app.Cfg.FaceEvery == 0, fresh = ctl == null; var start = DateTime.UtcNow; if (ctl == null)
            {
                Now = Mode.Loading; if (!await Open(false)) return;
                if (!await Inside()) { Drop(); Now = Mode.Login; next = DateTime.UtcNow.AddMinutes(10); return; }
                await Wait(ctl.CoreWebView2, () => ctl.CoreWebView2.Navigate(List), 40);
            }
            string last = null; int same = 0; var began = DateTime.UtcNow; Dictionary<string, object> r = null;
            while (true)
            {
                if (dead || ctl == null || !Wanted) { Drop(); return; }
                if (broken) throw new InvalidOperationException("proces strony się zamknął"); string raw = await ctl.CoreWebView2.ExecuteScriptAsync(Script); r = Json.Parse(raw) as Dictionary<string, object>; if (r == null) throw new InvalidDataException("pusty odczyt");
                Keep(r); if (On(r, "login")) { Drop(); Now = Mode.Login; next = DateTime.UtcNow.AddMinutes(10); return; }
                if (On(r, "thread"))
                {   // strona sama weszła w rozmowę: nie ryzykujemy, że ktoś zobaczy "Wyświetlono"
                    Log.Add("Messenger w tle: strona otworzyła rozmowę, zatrzymuję"); Drop(); Now = Mode.Stopped; return;
                }
                int rows = (int)(double)r["rows"]; double t = (DateTime.UtcNow - began).TotalSeconds; string look = rows + "|" + r["weights"] + "|" + r["bold"]; same = rows > 0 && look == last ? same + 1 : 0; last = look;
                if (stay && Now == Mode.Ok || same >= 1) break;
                if (t > 20 && rows == 0 && !shown) { shown = true; Show(ctl); } // część stron nie rysuje się w ukrytym oknie: pokazujemy ją poza ekranem
                if (t > 50) throw new TimeoutException("lista rozmów się nie pojawiła"); await Task.Delay(2000);
            }
            var list = ((IEnumerable<object>)r["list"]).Cast<Dictionary<string, object>>().Select(x => new FaceRow { Id = (string)x["id"], Mark = (string)x["mark"], Name = (string)x["name"], Age = (int)(double)x["age"], Seq = (int)(double)x["seq"], Page = (string)r["page"] }).ToList();
            Unread = list.Count; app.Data.Alerts.Feed(list, DateTime.UtcNow); Weigh(); if (fresh) took = (DateTime.UtcNow - start).TotalSeconds; Last = DateTime.Now; Now = Mode.Ok; fails = 0;
            if (!stay) { Drop(); next = DateTime.UtcNow.AddMinutes(app.Cfg.FaceEvery); }
            else { next = DateTime.UtcNow.AddSeconds(2); if ((DateTime.UtcNow - page).TotalHours > 3) Drop(); } // długo otwarta strona puchnie, więc co kilka godzin zaczyna od nowa
        }
        static bool On(Dictionary<string, object> r, string k) { object o; return r.TryGetValue(k, out o) && o is bool && (bool)o; }

        // ---------- silnik ----------

        public static bool Ready { get { try { Loader(); return !string.IsNullOrEmpty(CoreWebView2Environment.GetAvailableBrowserVersionString(null)); } catch { return false; } } }
        static bool loaded;
        static void Loader()
        {
            if (loaded) return; string dir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Auxel", "webview"), f = Path.Combine(dir, "WebView2Loader.dll"); Directory.CreateDirectory(dir);
            using (var s = Assembly.GetExecutingAssembly().GetManifestResourceStream("WebView2Loader.dll")) using (var m = new MemoryStream()) { s.CopyTo(m); var b = m.ToArray(); if (!File.Exists(f) || !File.ReadAllBytes(f).SequenceEqual(b)) File.WriteAllBytes(f, b); }
            CoreWebView2Environment.SetLoaderDllFolderPath(dir); loaded = true;
        }
        static volatile bool plain; // tryb oszczędny zawiódł, więc do końca pracy programu działamy bez niego
        /// Tryb oszczędny: bez karty graficznej, z jednym procesem strony i mniejszą pamięcią skryptów.
        static CoreWebView2EnvironmentOptions Options() { return new CoreWebView2EnvironmentOptions(plain ? null : "--disable-gpu --renderer-process-limit=1 --disable-extensions --disable-background-networking --js-flags=\"--optimize-for-size --max-old-space-size=384\"", L.Culture.Name); }
        /// Strona w tle nic nie rysuje: bez animacji, obrazów i ikon.
        const string Bare = "try{var s=new CSSStyleSheet();s.replaceSync('*,*::before,*::after{animation:none!important;transition:none!important;background-image:none!important;filter:none!important;box-shadow:none!important}img,video,canvas,svg,iframe{display:none!important}');document.adoptedStyleSheets=[s]}catch(e){}";
        async Task<bool> Open(bool login)
        {
            if (!Ready) { Now = Mode.Missing; return false; } if (File.Exists(Folder + ".usun")) { Wipe(); }
            if (env == null) env = await CoreWebView2Environment.CreateAsync(null, Folder, Options());
            host = new Den { FormBorderStyle = FormBorderStyle.None, ShowInTaskbar = false, StartPosition = FormStartPosition.Manual, Bounds = new Rectangle(-32000, -32000, 1100, 900) };
            var c = await env.CreateCoreWebView2ControllerAsync(host.Handle); if (dead) { c.Close(); return false; } ctl = c; page = DateTime.UtcNow; light = true; Guard(c, () => light); c.Bounds = new Rectangle(0, 0, 1100, 900); c.IsVisible = false; broken = false; c.CoreWebView2.ProcessFailed += (o, e) => { Log.Add("Messenger w tle: proces strony, " + e.ProcessFailedKind + ", " + e.Reason); if (e.ProcessFailedKind != CoreWebView2ProcessFailedKind.GpuProcessExited && e.ProcessFailedKind != CoreWebView2ProcessFailedKind.UtilityProcessExited) broken = true; }; await c.CoreWebView2.AddScriptToExecuteOnDocumentCreatedAsync(Bare); if (dead || ctl == null) return false; c.CoreWebView2.MemoryUsageTargetLevel = CoreWebView2MemoryUsageTargetLevel.Low; if (shown) Show(c); return true;
        }
        void Show(CoreWebView2Controller c) { try { NoFocus.Show(host); c.IsVisible = true; } catch (Exception e) { Log.Add(e); } }
        void Drop()
        {
            var c = ctl; ctl = null; if (c != null) try { c.Close(); } catch { } var h = host; host = null; if (h != null) h.Dispose(); env = null;
        }
        /// Wspólne zabezpieczenia strony: tylko Facebook, żadnych uprawnień, pobrań, zapamiętywania haseł ani narzędzi.
        static void Guard(CoreWebView2Controller c, Func<bool> light)
        {
            var w = c.CoreWebView2; var s = w.Settings; s.AreDevToolsEnabled = false; s.AreHostObjectsAllowed = false; s.IsWebMessageEnabled = false; s.IsStatusBarEnabled = false; s.IsPasswordAutosaveEnabled = false; s.IsGeneralAutofillEnabled = false; c.AllowExternalDrop = false; w.IsMuted = true;
            w.NavigationStarting += (o, e) => { if (Ours(e.Uri)) return; e.Cancel = true; if (!light() && e.IsUserInitiated) Out(e.Uri); };
            w.NewWindowRequested += (o, e) => { e.Handled = true; if (Ours(e.Uri)) w.Navigate(e.Uri); else if (!light() && e.IsUserInitiated) Out(e.Uri); };
            w.PermissionRequested += (o, e) => e.State = CoreWebView2PermissionState.Deny; w.DownloadStarting += (o, e) => e.Cancel = true;
            foreach (var k in new[] { CoreWebView2WebResourceContext.Image, CoreWebView2WebResourceContext.Media, CoreWebView2WebResourceContext.Font }) w.AddWebResourceRequestedFilter("*", k);
            w.WebResourceRequested += (o, e) => { if (light()) e.Response = w.Environment.CreateWebResourceResponse(null, 403, "Blocked", ""); }; // w tle bez obrazów i filmów
        }
        static bool Ours(string url)
        {
            Uri u; if (url == "about:blank") return true; if (!Uri.TryCreate(url, UriKind.Absolute, out u) || u.Scheme != "https") return false; string h = u.Host.ToLowerInvariant();
            return new[] { "facebook.com", "messenger.com" }.Any(d => h == d || h.EndsWith("." + d));
        }
        static void Out(string url) { Uri u; if (Uri.TryCreate(url, UriKind.Absolute, out u) && (u.Scheme == "https" || u.Scheme == "http")) try { Process.Start(new ProcessStartInfo(u.AbsoluteUri) { UseShellExecute = true }); } catch (Exception e) { Log.Add(e); } }
        static async Task Wait(CoreWebView2 w, Action go, int seconds)
        {
            var done = new TaskCompletionSource<bool>(); EventHandler<CoreWebView2NavigationCompletedEventArgs> h = (o, e) => done.TrySetResult(e.IsSuccess); w.NavigationCompleted += h; go(); await Task.WhenAny(done.Task, Task.Delay(seconds * 1000)); w.NavigationCompleted -= h;
        }
        /// Czy ktoś jest zalogowany: liczy się sama obecność ciasteczka, jego wartości nie czytamy.
        Task<bool> Inside() { return Inside(ctl.CoreWebView2); }
        static async Task<bool> Inside(CoreWebView2 w) { return (await w.CookieManager.GetCookiesAsync(Site)).Any(c => c.Name == "c_user"); }
        /// RAM zajęty tylko przez tę stronę, tak jak w Menedżerze zadań. Części wspólne kilku procesów liczą się osobno, więc ich nie dodajemy.
        void Weigh()
        {
            long sum = 0; var each = new List<string>(); try { foreach (var p in ctl.CoreWebView2.Environment.GetProcessInfos()) try { using (var q = Process.GetProcessById(p.ProcessId)) { long m = Own(q); sum += m; each.Add(p.Kind + " " + m / 1048576); } } catch { } } catch { } Memory = sum; parts = string.Join(", ", each.ToArray());
        }
        [System.Runtime.InteropServices.StructLayout(System.Runtime.InteropServices.LayoutKind.Sequential)]
        struct Counters { public uint Size, Faults; public UIntPtr PeakSet, Set, PeakPaged, Paged, PeakNon, Non, Page, PeakPage, Private, PrivateSet; public ulong Shared; }
        [System.Runtime.InteropServices.DllImport("kernel32.dll", EntryPoint = "K32GetProcessMemoryInfo")] static extern bool MemoryInfo(IntPtr h, ref Counters c, uint size);
        static long Own(Process q)
        {
            var c = new Counters(); uint n = (uint)System.Runtime.InteropServices.Marshal.SizeOf(typeof(Counters)); c.Size = n; try { if (MemoryInfo(q.Handle, ref c, n) && c.PrivateSet != UIntPtr.Zero) return (long)c.PrivateSet.ToUInt64(); } catch { } return Math.Min(q.PrivateMemorySize64, q.WorkingSet64); // starszy Windows 11 nie podaje tego wprost
        }

        // ---------- logowanie i wylogowanie ----------

        /// Okno logowania. Zwraca true, gdy na końcu ktoś jest zalogowany.
        public bool SignIn(Form owner)
        {
            if (!Ready) { Now = Mode.Missing; return false; } while (busy) { Drop(); Application.DoEvents(); System.Threading.Thread.Sleep(20); } busy = true; Drop();
            try { using (var f = new Door()) { f.ShowDialog(owner); if (f.In) { app.Cfg.FaceOn = true; Changed(); } return f.In; } } catch (Exception e) { Log.Add(e); return false; } finally { busy = false; }
        }
        class Door : Form
        {
            public bool In; CoreWebView2Controller c; readonly Panel box = new Panel { BackColor = Ui.Bg }; readonly Lbl address = new Lbl("", 14) { Tint = Ui.Ink }, tip; readonly Btn ok; readonly System.Windows.Forms.Timer t = new System.Windows.Forms.Timer { Interval = 700 }; static int U(int v) { return Ui.U(v); }
            public Door()
            {
                Text = L.T("Logowanie do Facebooka"); Icon = App.AppIcon(); BackColor = Ui.Side; StartPosition = FormStartPosition.CenterParent; AutoScaleMode = AutoScaleMode.None; MinimizeBox = false; ShowInTaskbar = false; Ui.DarkTitle(this); var wa = Screen.FromPoint(Cursor.Position).WorkingArea; ClientSize = new Size(Math.Min(U(980), wa.Width - U(40)), Math.Min(U(760), wa.Height - U(80)));
                tip = new Lbl(L.T("Zaloguj się jak zwykle. Hasło wpisujesz na stronie Facebooka, Auxel go nie odczytuje."), 14); ok = new Btn(L.T("Gotowe"), Close) { Primary = true, Enabled = false }; Controls.AddRange(new Control[] { address, tip, ok, box }); Put(); Resize += (s, e) => Put();
                Shown += async (s, e) => { try { await Go(); } catch (Exception x) { Log.Add(x); tip.Text = L.T("Nie udało się otworzyć strony."); } }; t.Tick += async (s, e) => { if (c == null) return; address.Text = Host(c.CoreWebView2.Source); try { string p = new Uri(c.CoreWebView2.Source).AbsolutePath; In = await Inside(c.CoreWebView2) && !p.StartsWith("/checkpoint") && !p.StartsWith("/two_") && !p.StartsWith("/login"); } catch { } ok.Enabled = In; if (In) tip.Text = L.T("Zalogowano. Kliknij Gotowe."); };
                FormClosed += (s, e) => { t.Dispose(); if (c != null) try { c.Close(); } catch { } c = null; };
            }
            static string Host(string u) { Uri x; return Uri.TryCreate(u, UriKind.Absolute, out x) ? x.Scheme + "://" + x.Host : u; }
            void Put() { address.SetBounds(U(16), U(8), ClientSize.Width - U(180), U(22)); tip.SetBounds(U(16), U(30), ClientSize.Width - U(180), U(22)); ok.SetBounds(ClientSize.Width - U(146), U(13), U(130), U(34)); box.SetBounds(0, U(60), ClientSize.Width, ClientSize.Height - U(60)); if (c != null) c.Bounds = new Rectangle(0, 0, box.Width, box.Height); }
            async Task Go()
            {
                if (File.Exists(Folder + ".usun")) Wipe(); var env = await CoreWebView2Environment.CreateAsync(null, Folder, Options()); var q = await env.CreateCoreWebView2ControllerAsync(box.Handle); if (IsDisposed) { q.Close(); return; }
                c = q; Guard(c, () => false); Put(); c.IsVisible = true; c.CoreWebView2.Navigate(Face.Enter); t.Start();
            }
        }
        /// Wylogowuje i usuwa wszystko, co strona zapisała na komputerze.
        public async Task Forget()
        {
            app.Cfg.FaceOn = false; Store.Save(app.Cfg); app.Data.Alerts.FaceOff(); while (busy) await Task.Delay(50); busy = true;
            try { Drop(); File.WriteAllText(Folder + ".usun", ""); for (int i = 0; i < 20 && File.Exists(Folder + ".usun"); i++) { await Task.Delay(300); Wipe(); } } catch (Exception e) { Log.Add(e); } finally { busy = false; Now = Mode.Off; Last = DateTime.MinValue; Unread = 0; report = ""; }
        }
        static void Wipe() { try { if (Directory.Exists(Folder)) Directory.Delete(Folder, true); File.Delete(Folder + ".usun"); } catch { } } // silnik jeszcze trzyma pliki: spróbujemy przy następnym otwarciu
        public static bool Known { get { return Directory.Exists(Folder) && !File.Exists(Folder + ".usun"); } }

        // ---------- odczyt strony ----------

        /// Bez nazwisk i treści: tyle, ile trzeba, żeby poprawić odczyt, gdy Facebook zmieni stronę.
        public string Report { get { return "Auxel " + Updater.Mine + ", WebView2 " + Version() + "\r\n" + Now + ", " + (shown ? "poza ekranem" : "ukryta") + ", co " + app.Cfg.FaceEvery + " min, " + (plain ? "zwykły" : "oszczędny") + ", trwało " + took.ToString("0") + " s, RAM " + Memory / 1048576 + " MB (" + parts + "), nieprzeczytane " + Unread + ", nowe " + app.Data.Alerts.Fresh + "\r\nMotyw " + app.Current.Id + ", " + (app.Auto == null ? "zestaw wyłączony" : "zestaw " + app.Auto.Id + ": " + app.AutoState) + "\r\n" + report; } }
        static string Version() { try { Loader(); return CoreWebView2Environment.GetAvailableBrowserVersionString(null); } catch { return "brak"; } }
        void Keep(Dictionary<string, object> r) { var b = new StringBuilder(); foreach (var k in r.Keys.Where(k => k != "list" && k != "page")) b.Append(k + "=" + Convert.ToString(r[k], System.Globalization.CultureInfo.InvariantCulture) + "  "); report = b.ToString(); }

        /// Zwraca nieprzeczytane rozmowy z listy. Poznaje je po pogrubieniu albo po dopisku dla czytników ekranu.
        /// Między odczytami sama pilnuje listy i liczy każdą zmianę w nieprzeczytanej rozmowie (seq), więc kilka wiadomości
        /// od jednej osoby to kilka, a nie jedna. Rozmowy nie otwiera: ogląda tylko to, co i tak stoi na liście.
        public const string Script = @"(function(){var X=window.__auxel;if(!X){X=window.__auxel={id:Math.random().toString(36).slice(2),st:{},n:0};
var word=/^\s*(unread mess[^\s:]*|unread chat|nieprzeczytan[^\s:]* wiadomo[^\s:]*|ungelesene nachr[^\s:]*|mensaje[^\s:]* (no le[^\s:]*|sin leer)|\u672a\u8bfb\S{0,2}|\u672a\u8b80\S{0,2}|\u672a\u8aad\S{0,5})\s*[:\uff1a]?\s*/i,
typing=/(pisze|is typing|typing\u2026|schreibt|escribiendo|\u5165\u529b\u4e2d|\u6b63\u5728\u8f93\u5165)/i;
function hash(s){var h=5381;for(var i=0;i<s.length;i++)h=((h*33)^s.charCodeAt(i))>>>0;return h.toString(36)}
function leaves(a){var o=[];a.querySelectorAll('*').forEach(function(x){if(/^(SCRIPT|STYLE|svg|TITLE|path)$/.test(x.tagName))return;var t='';x.childNodes.forEach(function(n){if(n.nodeType===3)t+=n.nodeValue;else if(n.nodeName==='IMG'&&n.alt&&n.alt.length<9)t+=n.alt});t=t.trim();if(t)o.push({t:t,w:parseInt(getComputedStyle(x).fontWeight)||400})});return o}
function when(t){var q=/^(\d{1,3})\s*(\S{1,7})$/.exec(t),u=q?q[2].toLowerCase():'';if(q&&/^(m(in\.?)?|\u5206.*)$/.test(u))return +q[1];if(q&&/^(s(ek\.?|\.)?|\u79d2.*)$/.test(u)||t.length<16&&/^(teraz|przed chwil\S*|now|just now|jetzt|gerade eben|ahora|\u4eca|\u305f\u3063\u305f\u4eca|\u521a\u521a|\u525b\u525b)\.?$/i.test(t))return 0;return -1}
X.scan=function(){var p=location.pathname,r={page:X.id,path:p.replace(/[^\/]{12,}/g,'#').replace(/\d{4,}/g,'#'),state:document.readyState,vis:document.visibilityState,lang:document.documentElement.lang||'',
login:!!document.querySelector('input[type=password],input[name=pass]'),thread:/\/messages\/(e2ee\/)?t\//.test(p),rows:0,links:0,bold:0,word:0,weights:'',shape:'',list:[]},seen={},ws={};
document.querySelectorAll('a[href*=""/t/""]').forEach(function(a){r.links++;var m=/\/t\/([^\/?#]+)/.exec(a.getAttribute('href')||'');if(!m||seen[m[1]])return;
var l=leaves(a).filter(function(x){return /[^\s\u00b7.]/.test(x.t)});if(!l.length)return;seen[m[1]]=1;r.rows++;
var mark=[].some.call(a.querySelectorAll('[aria-label]'),function(x){return word.test(x.getAttribute('aria-label'))})||word.test(a.getAttribute('aria-label')||'');
l.forEach(function(x){if(word.test(x.t)){mark=true;x.t=x.t.replace(word,'').trim();x.w=400}});l=l.filter(function(x){return x.t});
var n=0;while(n<l.length&&l[n].w<500)n++;if(n>=l.length)n=0;
var name=l.length?l[n].t:'',heavy=l.length?l[n].w:0;[].some.call(a.querySelectorAll('span[dir=auto]'),function(x){var t=x.textContent.trim();if(name&&t.length<80&&t.indexOf(name)===0){name=t;return true}});
var rest=l.slice(n+1).filter(function(x){return x.w<500||name.indexOf(x.t)<0||x.t.length<2}),top=0,age=-1,end=rest.length?rest[rest.length-1]:null;
rest.forEach(function(x){var g=when(x.t);if(g>=0){age=g;x.time=1}});if(end&&!rest.some(function(x){return x.time})&&end.t.length<9&&(rest.length<2||/\d/.test(end.t)||end.w<600))end.time=1;
var body=rest.filter(function(x){return !x.time});body.forEach(function(x){if(x.w>top)top=x.w});var text=body.map(function(x){return x.t}).join(' ');
ws[n+':'+heavy+'/'+top]=(ws[n+':'+heavy+'/'+top]||0)+1;if(mark)r.word++;var bold=heavy>=600||top>=600,open=mark||bold,id=hash(m[1]);if(bold)r.bold++;
var o=X.st[id];if(!o)o=X.st[id]={text:text,age:age,open:open,seq:0};else{
var now=performance.now(),gone=now-(o.at||-1e9),fresh=text&&o.text&&text!==o.text&&!(typing.test(text)&&text.length<40),young=age>=0&&o.age>=0&&age<o.age||age>=0&&age<2&&o.age<0;
if(text&&typing.test(text)&&text.length<40)text=o.text;
if(!open)o.seq=0;else if(!o.open){o.seq=1;o.at=now;o.by='o'}
else if(fresh&&!(o.by==='o'&&gone<700||o.by==='a'&&gone<5000)){o.seq++;o.at=now;o.by='t'}
else if(young&&!fresh&&gone>5000){o.seq++;o.at=now;o.by='a'}
o.text=text||o.text;o.age=age;o.open=open}
if(open){r.shape+=(r.shape?' | ':'')+l.map(function(x){return x.w+'x'+x.t.length+(x.time?'t':'')}).join(',')+' s'+o.seq;r.list.push({id:id,mark:text?hash(text):'',age:age,seq:o.seq,name:name.slice(0,60)})}});
r.weights=Object.keys(ws).map(function(k){return k+'='+ws[k]}).join(' ');r.changes=X.n;return r};
var last=0;new MutationObserver(function(){var t=performance.now();if(t-last<60)return;last=t;X.n++;try{X.scan()}catch(e){}}).observe(document.documentElement,{subtree:true,childList:true,characterData:true})}
return X.scan()})()";

        public void Dispose() { dead = true; clock.Dispose(); Drop(); }
    }

    /// Okno poza ekranem: nie bierze klawiatury i nie widać go pod Alt+Tab.
    class Den : Form { protected override CreateParams CreateParams { get { var p = base.CreateParams; p.ExStyle |= 0x08000080; return p; } } protected override bool ShowWithoutActivation { get { return true; } } }

    /// Pokazuje okno bez zabierania klawiatury innemu programowi.
    static class NoFocus { [System.Runtime.InteropServices.DllImport("user32.dll")] static extern bool ShowWindow(IntPtr h, int n); public static void Show(Form f) { ShowWindow(f.Handle, 4); } }
}
