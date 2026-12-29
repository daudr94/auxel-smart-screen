using System;
using System.Collections.Generic;
using System.IO.Ports;
using System.Linq;
using Microsoft.Win32;

namespace Auxel
{
    /// Sposób rozmowy z ekranem. A: Turing 3.5 i UsbPCMonitor, B: XuanFang, C: starsze większe Turing, D: Kipye, W: WeAct, Usb: nowa rodzina TURZX.
    public enum Proto { A, B, C, D, W, Usb }

    /// Model ekranu: rozmiar w pikselach (dłuższy i krótszy bok) i protokół. Dane i protokoły według turing-smart-screen-python i libre-panel (oba GPL-3.0).
    public class ScreenModel
    {
        public string Id, Name; public int L, S; public Proto P; public bool Round, Jpeg; public int Pad; /* kolumny pamięci ekranu schowane za ramką */ public int Pid;
        public bool Classic { get { return P == Proto.A && L == 480 && S == 320; } }
        /// Długość kanwy motywu, gdy jej krótszy bok to 320.
        public int Wide { get { return Math.Max(320, (int)Math.Round(L * 320.0 / S)); } }
        public string Title { get { return L_.Size(Name) + "  ·  " + L + " × " + S; } }
        static class L_ { public static string Size(string n) { return Auxel.L.Code == "en" || Auxel.L.Code == "zh" || Auxel.L.Code == "ja" ? n.Replace(',', '.') : n; } }
    }

    /// Znaleziony ekran.
    public class ScreenHit { public ScreenModel M; public string Port, Serial = ""; public List<string> Paths; public bool Asleep; public string Trouble; }

    public static class Screens
    {
        static ScreenModel M(string id, string name, int l, int s, Proto p, int pid = 0, bool round = false, bool jpeg = false, int pad = 0) { return new ScreenModel { Id = id, Name = name, L = l, S = s, P = p, Pid = pid, Round = round, Jpeg = jpeg, Pad = pad }; }
        public static readonly ScreenModel Usual = M("turing-3.5", "Turing 3,5\"", 480, 320, Proto.A);
        public static readonly ScreenModel[] All =
        {
            Usual, M("xuanfang-3.5", "XuanFang 3,5\"", 480, 320, Proto.B), M("kipye-3.5", "Kipye Qiye 3,5\"", 480, 320, Proto.D), M("weact-3.5", "WeAct FS V1 3,5\"", 480, 320, Proto.W),
            M("usbmonitor-5", "UsbPCMonitor 5\"", 800, 480, Proto.A), M("usbmonitor-7", "UsbPCMonitor 7\"", 1024, 600, Proto.A),
            M("turing-2.1", "Turing 2,1\" COM", 480, 480, Proto.C, 0, true), M("turing-5", "Turing 5\" COM", 800, 480, Proto.C), M("turing-8", "Turing 8\" COM", 1280, 800, Proto.C), M("turing-8.8", "Turing 8,8\" COM", 1920, 480, Proto.C),
            M("turzx-1.6", "Turing 1,6\" USB", 400, 400, Proto.Usb, 0x16), M("turzx-2.1", "Turing 2,1\" USB", 480, 480, Proto.Usb, 0x21, true), M("turzx-2.8", "Turing 2,8\" USB", 480, 480, Proto.Usb, 0x28, true), M("turzx-4.6", "Turing 4,6\" USB", 960, 320, Proto.Usb, 0x46),
            M("turzx-5.2", "Turing 5,2\" USB", 1280, 720, Proto.Usb, 0x50, false, true), M("turzx-8", "Turing 8\" USB", 1280, 800, Proto.Usb, 0x80), M("turzx-8.8", "Turing 8,8\" USB", 1920, 480, Proto.Usb, 0x88), M("turzx-9.2", "Turing 9,2\" USB", 1920, 462, Proto.Usb, 0x92, false, false, 18), M("turzx-12.3", "Turing 12,3\" USB", 1920, 720, Proto.Usb, 0x123)
        };
        public static ScreenModel Of(string id) { return All.FirstOrDefault(m => m.Id == id); }

        /// Własne ustawienie: "own:USB:1280x800". Zła treść daje null.
        public static ScreenModel Own(string s)
        {
            if (s == null || !s.StartsWith("own:")) return null; var p = s.Split(':'); Proto k; if (p.Length != 3 || !Enum.TryParse(p[1], true, out k)) return null; var q = p[2].Split('x'); int a, b; if (q.Length != 2 || !int.TryParse(q[0], out a) || !int.TryParse(q[1], out b)) return null;
            a = Math.Max(120, Math.Min(2560, a)); b = Math.Max(120, Math.Min(2560, b)); int l = Math.Max(a, b), sh = Math.Min(a, b); if (l > sh * 6) sh = (l + 5) / 6; return new ScreenModel { Id = "own:" + k + ":" + l + "x" + sh, Name = Auxel.L.T("Własny"), L = l, S = sh, P = k };
        }
        /// Wybór użytkownika; null = automatycznie.
        public static ScreenModel Chosen(Settings c) { return c.Screen == "auto" ? null : Of(c.Screen) ?? Own(c.Screen); }
        /// Ekran, pod który teraz układamy motywy: wybrany, a przy wykrywaniu ostatnio widziany.
        public static ScreenModel Now(Settings c) { return Chosen(c) ?? Of(c.ScreenSeen) ?? Usual; }
        /// Długość kanwy motywów i czy ekran jest okrągły. 480 = zwykły układ 3:2.
        public static int Wide = 480; public static bool Round;
        public static bool Use(ScreenModel m) { bool other = Wide != m.Wide || Round != m.Round; Wide = m.Wide; Round = m.Round; return other; }

        // ---------- szukanie ----------

        /// Test podstawia tu gotowe ekrany.
        public static Func<ScreenModel, List<ScreenHit>> Fake;

        class Dev { public string Vid, Pid, Inst, Id, Service, Port; public List<string> Guids = new List<string>(); }
        static List<Dev> Usb()
        {
            var r = new List<Dev>(); string[] live; try { live = SerialPort.GetPortNames(); } catch { live = new string[0]; }
            using (var root = Registry.LocalMachine.OpenSubKey(@"SYSTEM\CurrentControlSet\Enum\USB"))
            {
                if (root == null) return r;
                foreach (var name in root.GetSubKeyNames())
                {
                    var m = System.Text.RegularExpressions.Regex.Match(name, @"^VID_([0-9A-F]{4})&PID_([0-9A-F]{4})", System.Text.RegularExpressions.RegexOptions.IgnoreCase); if (!m.Success) continue; string vid = m.Groups[1].Value.ToUpperInvariant(), pid = m.Groups[2].Value.ToUpperInvariant();
                    if (Array.IndexOf(Vids, vid) < 0) continue;
                    using (var dk = root.OpenSubKey(name)) foreach (var inst in dk.GetSubKeyNames())
                        try
                        {
                            string id = "USB\\" + name + "\\" + inst; if (!ScreenLink.Present(id)) continue; var d = new Dev { Vid = vid, Pid = pid, Inst = inst, Id = id };
                            using (var k = dk.OpenSubKey(inst)) d.Service = k == null ? "" : k.GetValue("Service") as string ?? "";
                            using (var k = dk.OpenSubKey(inst + @"\Device Parameters")) if (k != null)
                            {
                                d.Port = k.GetValue("PortName") as string; if (d.Port != null && !live.Contains(d.Port, StringComparer.OrdinalIgnoreCase)) d.Port = null;
                                foreach (var v in new[] { "DeviceInterfaceGUIDs", "DeviceInterfaceGUID" }) { var o = k.GetValue(v); var many = o as string[] ?? (o is string ? new[] { (string)o } : new string[0]); d.Guids.AddRange(many.Where(x => !string.IsNullOrWhiteSpace(x))); }
                            }
                            r.Add(d);
                        }
                        catch (Exception e) { Log.Add("Szukanie ekranu: " + e.Message); }
                }
            }
            return r;
        }
        static readonly string[] Vids = { "1A86", "1CBE", "0525", "1D6B", "454D" };
        const string Awake = "20080411";
        static bool Slept(Dev d) { return d.Vid == "1A86" && d.Pid == "CA21" || d.Inst == "CT21INCH" || d.Inst == "USB7INCH" || d.Inst == "CT88INCH"; }
        static bool Risen(Dev d) { return d.Vid == "0525" && d.Pid == "A4A7" || d.Vid == "1D6B" && (d.Pid == "0121" || d.Pid == "0106" || d.Pid == "A080"); }

        /// Wszystkie podłączone ekrany znanych rodzin poza zwykłym 3,5" (ten ma własne, sprawdzone szukanie). want: model wybrany ręcznie albo null.
        public static List<ScreenHit> Look(ScreenModel want, string seen)
        {
            if (Fake != null) return Fake(want); var r = new List<ScreenHit>(); List<Dev> all; try { all = Usb(); } catch (Exception e) { Log.Add(e); return r; }
            Func<Proto, bool> may = p => want == null || want.P == p;
            foreach (var d in all)
            {
                if (d.Vid == "1CBE" && may(Proto.Usb))
                {
                    if (d.Pid == "F000") { r.Add(new ScreenHit { Trouble = L.T("Ekran jest w trybie aktualizacji. Odłącz go od prądu i podłącz ponownie.") }); continue; }
                    int pid = Convert.ToInt32(d.Pid, 16); var m = want ?? All.FirstOrDefault(x => x.Pid == pid); if (m == null) { if ((pid & 0xF000) == 0) r.Add(new ScreenHit { Trouble = L.T("Widzę ekran USB, ale nie znam tego modelu (") + d.Vid + ":" + d.Pid + L.T("). Wybierz rozmiar w Ustawieniach, na stronie Ekran.") }); continue; }
                    if ((pid & 0xF000) != 0 || want != null && want.Pid != 0 && want.Pid != pid) continue; // inny model albo inny producent z tym samym numerem
                    if (d.Service != "" && d.Service.IndexOf("WinUSB", StringComparison.OrdinalIgnoreCase) < 0) { r.Add(new ScreenHit { M = m, Trouble = L.T("Ekran używa innego sterownika niż WinUSB (") + d.Service + L.T("), więc Auxel nie może się z nim połączyć.") }); continue; }
                    if (d.Service == "") { r.Add(new ScreenHit { M = m, Trouble = L.T("Windows nie dobrał sterownika do ekranu. Odłącz go i podłącz ponownie.") }); continue; }
                    r.Add(new ScreenHit { M = m, Port = "USB", Serial = d.Inst, Paths = d.Guids.Concat(new[] { "{DEE824EF-729B-4A0E-9C14-B7117D33A817}", "{A5DCBF10-6530-11D2-901F-00C04FB951ED}" }).Distinct(StringComparer.OrdinalIgnoreCase).Select(g => @"\\?\" + d.Id.Replace('\\', '#').ToLowerInvariant() + "#" + g).ToList() });
                }
                else if (d.Vid == "1A86" && d.Pid.StartsWith("AD1") && may(Proto.Usb)) r.Add(new ScreenHit { Trouble = L.T("Ekran działa teraz jako dodatkowy monitor Windows. Przełącz go na zwykły tryb w programie producenta.") });
                else if (d.Port == null) continue;
                else if (Slept(d) && may(Proto.C)) r.Add(new ScreenHit { M = want ?? (d.Inst == "CT21INCH" ? Of("turing-2.1") : d.Inst == "CT88INCH" ? Of("turing-8.8") : Of("turing-5")), Port = d.Port, Serial = d.Inst, Asleep = true });
                else if (Risen(d) && may(Proto.C))
                {   // te same numery ma każdy komputerek z Linuksem w roli urządzenia USB, więc bez pewnego znaku o nic go nie pytamy
                    bool sure = d.Pid == "A080" || d.Inst == Awake || all.Any(x => x.Vid == d.Vid && x.Pid == d.Pid && x.Inst == Awake); if (!sure && want == null) { r.Add(new ScreenHit { Trouble = L.T("Widzę urządzenie, które może być ekranem (") + d.Port + L.T("). Wybierz jego model w Ustawieniach, na stronie Ekran.") }); continue; }
                    var old = Of(seen); r.Add(new ScreenHit { M = want ?? (d.Pid == "A080" ? Of("turing-8") : old != null && old.P == Proto.C ? old : Of("turing-5")), Port = d.Port, Serial = d.Inst });
                }
                else if (d.Vid == "454D" && d.Pid == "4E41" && may(Proto.D)) r.Add(new ScreenHit { M = want ?? Of("kipye-3.5"), Port = d.Port, Serial = d.Inst });
                else if (d.Vid == "1A86" && d.Pid == "FE0C" && may(Proto.W)) { if (d.Inst.StartsWith("AD") && want == null) continue; /* 0,96 cala: za mały na motywy */ r.Add(new ScreenHit { M = want ?? Of("weact-3.5"), Port = d.Port, Serial = d.Inst }); }
                else if (d.Vid == "1A86" && d.Pid == "5722")
                {
                    if (d.Inst == "2017-2-25") { if (may(Proto.B)) r.Add(new ScreenHit { M = want ?? Of("xuanfang-3.5"), Port = d.Port, Serial = d.Inst }); }
                    else if (want != null && want.P == Proto.B || want != null && want.P == Proto.A && !want.Classic) r.Add(new ScreenHit { M = want, Port = d.Port, Serial = d.Inst });
                    else if (want == null && d.Inst.IndexOf("USB35INCH", StringComparison.OrdinalIgnoreCase) < 0) { var old = Of(seen); if (old != null && old.P == Proto.A && !old.Classic) r.Add(new ScreenHit { M = old, Port = d.Port, Serial = d.Inst }); }
                }
            }
            return r.OrderBy(h => h.Trouble != null).ThenBy(h => h.Asleep).ThenBy(h => h.M == null || h.M.Id != seen).ToList();
        }
    }
}
