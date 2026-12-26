using System;
using System.Diagnostics;
using System.Drawing;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Forms;

[assembly: System.Reflection.AssemblyTitle("HS-Zitat")]
[assembly: System.Reflection.AssemblyVersion("1.3.1.0")]

namespace HSZitat
{
    static class Program
    {
        [DllImport("user32.dll")] static extern bool SetForegroundWindow(IntPtr h);
        [DllImport("user32.dll")] static extern bool ShowWindow(IntPtr h, int cmd);
        [DllImport("user32.dll")] static extern bool IsIconic(IntPtr h);

        /// <summary>Ist der gewählte Ordner nicht erreichbar, darf man ihn neu auswählen. Es entsteht nie stillschweigend eine leere Sammlung.</summary>
        static Library Open()
        {
            while (true)
            {
                try { return Settings.OpenLibrary(); }
                catch (UserError e)
                {
                    if (Settings.Folder == "") throw;
                    var a = MessageBox.Show(e.Message + "\n\nJa: noch einmal versuchen\nNein: den Ordner neu auswählen", "HS-Zitat", MessageBoxButtons.YesNoCancel, MessageBoxIcon.Warning);
                    if (a == DialogResult.Cancel) throw new OperationCanceledException();
                    if (a == DialogResult.Yes) continue;
                    using (var f = new FolderBrowserDialog { Description = "Ordner mit deiner Quellensammlung (darin liegt die Datei bibliothek.json)" })
                        if (f.ShowDialog() == DialogResult.OK) Settings.Folder = f.SelectedPath;
                }
            }
        }

        [STAThread]
        static void Main(string[] args)
        {
            if (args.Length == 1 && args[0] == "--update") { Updater.WaitAndInstall(AppDomain.CurrentDomain.BaseDirectory); return; }
            bool first;
            using (new Mutex(true, "HSZitat.App", out first))
            {
                if (!first)   // läuft schon: das vorhandene Fenster nach vorn holen
                {
                    var me = Process.GetCurrentProcess();
                    var other = Process.GetProcessesByName(me.ProcessName).FirstOrDefault(p => p.Id != me.Id && p.MainWindowHandle != IntPtr.Zero);
                    if (other != null) { if (IsIconic(other.MainWindowHandle)) ShowWindow(other.MainWindowHandle, 9); SetForegroundWindow(other.MainWindowHandle); }
                    return;
                }
                Application.EnableVisualStyles();
                Application.SetCompatibleTextRenderingDefault(false);
                Application.ThreadException += (o, e) => { Log.Write(e.Exception); MessageBox.Show("Unerwarteter Fehler:\n" + e.Exception.Message + "\n\nEinzelheiten stehen in:\n" + Log.FilePath, "HS-Zitat"); };
                try
                {
                    var f = new MainForm(Open(), false);
                    f.Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath);
                    f.Shown += (o, e) => Updater.StartInBackground(m => f.BeginInvoke((Action)(() => f.ShowUpdate(m))));
                    Application.Run(f);
                }
                catch (UserError e) { MessageBox.Show(e.Message, "HS-Zitat"); }
                catch (OperationCanceledException) { }
            }
        }
    }
}
