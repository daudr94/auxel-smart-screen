using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Reflection;

namespace Auxel
{
    /// Sterownik trybu wgrywania (CH375 firmy WCH, podpisany przez Microsoft), dołączony bez zmian. Trafia do magazynu sterowników Windows, który sam użyje go, gdy ekran się zgłosi.
    public static class UsbDriver
    {
        static readonly string[] Files = { "CH375WDM.INF", "CH375WDM.CAT", "CH375WDM.sys", "CH375W64.sys", "CH375M64.sys", "CH375DLL.dll", "CH375DLL64.dll" };
        public static Func<bool> TestReady; public static Func<int> Ask = () => App.ElevateWait("--sterownik"); // podmieniane w testach
        public static bool Ready
        {
            get
            {
                if (TestReady != null) return TestReady();
                try { return Directory.GetDirectories(Path.Combine(Environment.SystemDirectory, @"DriverStore\FileRepository"), "ch375wdm.inf_*").Length > 0; } catch (Exception e) { Log.Add(e); return false; }
            }
        }
        /// Wywoływane w kopii programu uruchomionej jako administrator. 0 = gotowe.
        public static int Install()
        {
            // Program Files: zwykły program nie podmieni tam plików przed instalacją
            string d = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles), "Auxel", "sterownik");
            try
            {
                Directory.CreateDirectory(d); foreach (var f in Files) using (var r = Assembly.GetExecutingAssembly().GetManifestResourceStream(f)) using (var o = File.Create(Path.Combine(d, f))) r.CopyTo(o);
                using (var p = Process.Start(new ProcessStartInfo(Path.Combine(Environment.SystemDirectory, "pnputil.exe"), "/add-driver \"" + Path.Combine(d, Files[0]) + "\" /install") { UseShellExecute = false, CreateNoWindow = true, RedirectStandardOutput = true }))
                {
                    string said = p.StandardOutput.ReadToEnd(); p.WaitForExit(); Log.Add("Sterownik wgrywania: kod " + p.ExitCode + ", " + string.Join(" / ", said.Split('\n').Select(x => x.Trim()).Where(x => x != "")));
                    return Ready ? 0 : p.ExitCode == 0 ? 1 : p.ExitCode; // 259 i 3010 to też powodzenie, więc liczy się wpis w magazynie
                }
            }
            catch (Exception e) { Log.Add(e); return 2; }
            finally { try { Directory.Delete(d, true); } catch { } }
        }
        /// null = sterownik jest. Pyta Windows o zgodę tylko wtedy, gdy go brakuje.
        public static string Need(IspLog log)
        {
            if (Ready) return null; log.Add("Brak sterownika, instaluję dołączony"); int r = Ask(); log.Add("Instalacja sterownika: " + r);
            return r == 0 || Ready ? null : r == -1 ? L.T("Windows nie dostał zgody na instalację sterownika. Kliknij „Spróbuj ponownie” i wybierz „Tak”.") : L.T("Nie udało się zainstalować sterownika do wgrywania. Kod błędu: ") + r;
        }
    }
}
