using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Net;
using System.Security.Cryptography;
using System.Text;
using System.Threading;

namespace HSZitat
{
    /// <summary>
    /// Automatische Updates. Am Ablageort (https-Adresse oder lokaler Ordner) liegen version.json und die ZIP-Datei.
    /// Ablauf: prüfen, laden, Prüfsumme vergleichen, unter "update\neu" entpacken. Von dort startet die neue HS-Zitat.exe
    /// mit "--update", wartet, bis Word und App geschlossen sind, und ersetzt die Programmdateien.
    /// </summary>
    public class Updater
    {
        public const string CurrentVersion = "1.3.1";
        /// <summary>Ablageort der Updates; leer heißt ausgeschaltet.</summary>
        public const string DefaultSource = "https://raw.githubusercontent.com/Trollicraft/Hochschule-Osnabr-ck-zitate/main/update";

        public class Manifest { public string Version = "", File = "", Sha256 = "", Notes = ""; }

        readonly string source, install, version;
        public Updater(string source, string installFolder, string version = CurrentVersion) { this.source = source; install = installFolder; this.version = version; }

        public static string InstallFolder { get { return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "HSZitat"); } }

        string Work { get { return Path.Combine(install, "update"); } }
        string Fresh { get { return Path.Combine(Work, "neu"); } }
        string Ready { get { return Path.Combine(Fresh, "bereit.json"); } }

        /// <summary>Im Hintergrund prüfen und vorbereiten. Fehler (z. B. kein Internet) werden nur protokolliert.</summary>
        public static void StartInBackground(Action<Manifest> found)
        {
            string s = Settings.UpdateSource;
            // Nur die installierte Fassung aktualisiert sich, keine von woanders gestartete Kopie.
            if (s == "" || !File.Exists(Path.Combine(InstallFolder, "HS-Zitat.exe"))) return;
            new Thread(() =>
            {
                try
                {
                    var u = new Updater(s, InstallFolder);
                    var m = u.Prepare();
                    if (m == null) return;
                    u.LaunchInstaller();
                    if (found != null) found(m);
                }
                catch (Exception e) { Log.Write(e); }
            }) { IsBackground = true }.Start();
        }

        bool IsNewer(string v) { Version a, b; return Version.TryParse(v, out a) && Version.TryParse(version, out b) && a > b; }

        Manifest Pending()
        {
            if (!File.Exists(Ready)) return null;
            var m = Json.Read<Manifest>(File.ReadAllText(Ready));
            return IsNewer(m.Version) ? m : null;
        }

        /// <summary>Lädt eine neuere Version und legt sie bereit. Liefert null, wenn es nichts Neues gibt.</summary>
        public Manifest Prepare()
        {
            using (var one = new Mutex(false, "HSZitat.UpdateLaden"))
            {
                try { if (!one.WaitOne(0)) return null; } catch (AbandonedMutexException) { }   // Word und App prüfen nicht doppelt
                try
                {
                    var pending = Pending();
                    Manifest m;
                    try { m = Json.Read<Manifest>(Encoding.UTF8.GetString(Load("version.json")).TrimStart('\uFEFF')); }
                    catch (Exception) { if (pending != null) return pending; throw; }
                    if (!IsNewer(m.Version)) return null;
                    if (pending != null && pending.Version == m.Version) return pending;
                    if (m.File != Path.GetFileName(m.File)) throw new InvalidDataException("Ungültiger Dateiname im Update.");
                    var zip = Load(m.File);
                    using (var sha = SHA256.Create())
                        if (!string.Equals(BitConverter.ToString(sha.ComputeHash(zip)).Replace("-", ""), m.Sha256, StringComparison.OrdinalIgnoreCase))
                            throw new InvalidDataException("Die Prüfsumme des Updates stimmt nicht.");
                    if (Directory.Exists(Fresh)) Directory.Delete(Fresh, true);
                    Directory.CreateDirectory(Fresh);
                    using (var a = new ZipArchive(new MemoryStream(zip)))
                        foreach (var e in a.Entries.Where(e => e.Name != "" && e.FullName.Replace('\\', '/').Contains("/setup/programm/")))
                            using (var from = e.Open()) using (var to = File.Create(Path.Combine(Fresh, Path.GetFileName(e.Name)))) from.CopyTo(to);
                    if (!File.Exists(Path.Combine(Fresh, "HS-Zitat.exe")) || !File.Exists(Path.Combine(Fresh, "HSZitat.dll"))) throw new InvalidDataException("Das Update ist unvollständig.");
                    File.WriteAllText(Ready, Json.Write(m));   // zuletzt: erst jetzt gilt es als vollständig
                    return m;
                }
                finally { one.ReleaseMutex(); }
            }
        }

        byte[] Load(string name)
        {
            if (Directory.Exists(source)) return File.ReadAllBytes(Path.Combine(source, name));
            if (!source.StartsWith("https://", StringComparison.OrdinalIgnoreCase)) throw new InvalidOperationException("Update-Ablageort nicht erreichbar: " + source);
            ServicePointManager.SecurityProtocol |= (SecurityProtocolType)3072;   // TLS 1.2
            using (var w = new WebClient())
            {
                w.Headers["User-Agent"] = "HSZitat/" + CurrentVersion;
                return w.DownloadData(source.TrimEnd('/') + "/" + name);
            }
        }

        void LaunchInstaller()
        { Process.Start(new ProcessStartInfo(Path.Combine(Fresh, "HS-Zitat.exe"), "--update") { UseShellExecute = false, WorkingDirectory = Fresh }); }

        /// <summary>Läuft in der neuen HS-Zitat.exe aus "update\neu": wartet auf das Schließen und tauscht die Dateien aus.</summary>
        public static void WaitAndInstall(string fresh)
        {
            using (var one = new Mutex(false, "HSZitat.UpdateInstallieren"))
            {
                try { if (!one.WaitOne(0)) return; } catch (AbandonedMutexException) { }
                try
                {
                    string install = Path.GetDirectoryName(Path.GetDirectoryName(fresh.TrimEnd(Path.DirectorySeparatorChar)));
                    int me = Process.GetCurrentProcess().Id;
                    // Beim Herunterfahren endet das Warten; der nächste Start von App oder Word stößt es neu an.
                    while (Process.GetProcessesByName("WINWORD").Any() || Process.GetProcessesByName("HS-Zitat").Any(p => p.Id != me)) Thread.Sleep(2000);
                    Replace(fresh, install);
                }
                catch (Exception e) { Log.Write(e); }
                finally { one.ReleaseMutex(); }
            }
        }

        /// <summary>Tauscht alle Dateien aus oder, wenn etwas schiefgeht, keine.</summary>
        public static void Replace(string fresh, string install)
        {
            string ready = Path.Combine(fresh, "bereit.json"), old = Path.Combine(install, "update", "alt");
            if (!File.Exists(ready)) return;
            if (Directory.Exists(old)) Directory.Delete(old, true);
            Directory.CreateDirectory(old);
            var files = Directory.GetFiles(fresh).Select(Path.GetFileName).Where(f => f != "bereit.json").OrderBy(f => f, StringComparer.Ordinal).ToList();
            foreach (var f in files.Where(f => File.Exists(Path.Combine(install, f)))) File.Copy(Path.Combine(install, f), Path.Combine(old, f));
            var done = new List<string>();
            try
            {
                // Erst alles danebenlegen, dann nur noch umbenennen: So bleibt nie eine halb geschriebene Datei zurück.
                foreach (var f in files) File.Copy(Path.Combine(fresh, f), Path.Combine(install, f + ".neu"), true);
                foreach (var f in files) { Swap(Path.Combine(install, f + ".neu"), Path.Combine(install, f)); done.Add(f); }
            }
            catch (Exception)
            {
                foreach (var f in done.Where(f => File.Exists(Path.Combine(old, f))))
                    try { File.Copy(Path.Combine(old, f), Path.Combine(install, f), true); } catch (Exception e) { Log.Write(e); }
                foreach (var f in files) try { File.Delete(Path.Combine(install, f + ".neu")); } catch (Exception) { }
                throw;
            }
            File.Delete(ready);
        }

        static void Swap(string from, string to)
        {
            for (int attempt = 1; ; attempt++)
            {
                try { if (File.Exists(to)) File.Replace(from, to, null); else File.Move(from, to); return; }
                catch (IOException) { if (attempt == 5) throw; }   // z. B. Virenscanner hält die Datei kurz fest
                Thread.Sleep(500);
            }
        }
    }
}
