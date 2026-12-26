using System;
using System.Runtime.InteropServices;
using System.Windows.Forms;

[assembly: System.Reflection.AssemblyTitle("HS-Zitat")]
[assembly: System.Reflection.AssemblyVersion("1.0.0.0")]   // bleibt fest, steht so in der Registry
[assembly: System.Reflection.AssemblyFileVersion("1.3.0.0")]
[assembly: ComVisible(false)]

namespace HSZitat
{
    // Schnittstellen, über die Office Add-ins lädt; hier selbst deklariert, damit nichts nachinstalliert werden muss.
    [ComImport, ComVisible(true), Guid("B65AD801-ABAF-11D0-BB8B-00A0C90F2744"), InterfaceType(ComInterfaceType.InterfaceIsDual)]
    public interface IDTExtensibility2
    {
        [DispId(1)] void OnConnection([In, MarshalAs(UnmanagedType.IDispatch)] object Application, [In] int ConnectMode,
            [In, MarshalAs(UnmanagedType.IDispatch)] object AddInInst, [In, MarshalAs(UnmanagedType.SafeArray, SafeArraySubType = VarEnum.VT_VARIANT)] ref Array custom);
        [DispId(2)] void OnDisconnection([In] int RemoveMode, [In, MarshalAs(UnmanagedType.SafeArray, SafeArraySubType = VarEnum.VT_VARIANT)] ref Array custom);
        [DispId(3)] void OnAddInsUpdate([In, MarshalAs(UnmanagedType.SafeArray, SafeArraySubType = VarEnum.VT_VARIANT)] ref Array custom);
        [DispId(4)] void OnStartupComplete([In, MarshalAs(UnmanagedType.SafeArray, SafeArraySubType = VarEnum.VT_VARIANT)] ref Array custom);
        [DispId(5)] void OnBeginShutdown([In, MarshalAs(UnmanagedType.SafeArray, SafeArraySubType = VarEnum.VT_VARIANT)] ref Array custom);
    }

    [ComImport, ComVisible(true), Guid("000C0396-0000-0000-C000-000000000046"), InterfaceType(ComInterfaceType.InterfaceIsDual)]
    public interface IRibbonExtensibility
    {
        [DispId(1)] [return: MarshalAs(UnmanagedType.BStr)] string GetCustomUI([In, MarshalAs(UnmanagedType.BStr)] string RibbonID);
    }

    [ComVisible(true), Guid("6E1B7C52-3D0A-4E0F-9B57-2C1D8A94F6E3"), ProgId("HSZitat.Connect"), ClassInterface(ClassInterfaceType.AutoDispatch)]
    public class Connect : IDTExtensibility2, IRibbonExtensibility
    {
        object app;
        Commands commands;

        public void OnConnection(object Application, int ConnectMode, object AddInInst, ref Array custom)
        {
            System.Windows.Forms.Application.EnableVisualStyles();
            app = Application;
            commands = new Commands(app);
        }
        public void OnDisconnection(int RemoveMode, ref Array custom)
        {
            commands = null; app = null;
            GC.Collect(); GC.WaitForPendingFinalizers();   // sonst bleibt Word als Prozess hängen
        }
        public void OnAddInsUpdate(ref Array custom) { }
        public void OnStartupComplete(ref Array custom)
        {
            try { Updater.StartInBackground(null); } catch (Exception e) { Log.Write(e); }   // darf den Start von Word nie stören
        }
        public void OnBeginShutdown(ref Array custom) { }

        public string GetCustomUI(string RibbonID) { return Ribbon; }

        public const string Ribbon = @"<customUI xmlns=""http://schemas.microsoft.com/office/2009/07/customui""><ribbon><tabs>
<tab id=""hszTab"" label=""HS-Zitat"" insertAfterMso=""TabReferences"">
 <group id=""hszCite"" label=""Zitieren"">
  <button id=""hszInsert"" size=""large"" label=""Zitat einfügen"" imageMso=""CitationInsert"" onAction=""OnInsert"" screentip=""Zitat an der Cursorposition einfügen""/>
  <button id=""hszEdit"" size=""large"" label=""Zitat bearbeiten"" imageMso=""ReviewEditComment"" onAction=""OnEdit"" screentip=""Zitat ändern oder löschen"" supertip=""Setze den Cursor vorher in das Zitat oder direkt hinter die Fußnotenziffer.""/>
 </group>
 <group id=""hszSources"" label=""Quellen"">
  <button id=""hszLibrary"" size=""large"" label=""Quellen verwalten"" imageMso=""BibliographyManageSources"" onAction=""OnLibrary""/>
 </group>
 <group id=""hszDoc"" label=""Dokument"">
  <button id=""hszBib"" size=""large"" label=""Literaturverzeichnis"" imageMso=""BibliographyGallery"" onAction=""OnBibliography"" screentip=""Literaturverzeichnis an der Cursorposition einfügen""/>
  <button id=""hszRefresh"" size=""large"" label=""Alles aktualisieren"" imageMso=""TableOfContentsUpdate"" onAction=""OnRefresh"" screentip=""Alle Zitate und das Literaturverzeichnis neu erzeugen""/>
  <button id=""hszStyle"" size=""large"" label=""Zitierweise"" imageMso=""PropertySheet"" onAction=""OnStyle"" screentip=""Kurzbeleg, Kurzbeleg mit Seitenzahl oder Fußnoten""/>
 </group>
</tab></tabs></ribbon></customUI>";

        // Diese Namen stehen im Menüband-XML und werden von Word aufgerufen.
        public void OnInsert(object control) { commands.Insert(); }
        public void OnEdit(object control) { commands.Edit(); }
        public void OnLibrary(object control) { commands.ManageSources(); }
        public void OnBibliography(object control) { commands.Bibliography(); }
        public void OnRefresh(object control) { commands.Refresh(); }
        public void OnStyle(object control) { commands.ChooseStyle(); }
    }

    /// <summary>Verbindet Menüband, Dialoge und Word. Fehler landen hier, nie in Word selbst.</summary>
    public class Commands
    {
        readonly dynamic app;
        readonly WordBridge word;
        Library lib;

        public Commands(object app) { this.app = app; word = new WordBridge(app, () => Lib); }

        Library Lib { get { return lib ?? (lib = Settings.OpenLibrary()); } }

        class Owner : IWin32Window { public IntPtr Handle { get; set; } }
        [DllImport("user32.dll")] static extern IntPtr GetForegroundWindow();

        IWin32Window Window
        {
            get
            {
                try { return new Owner { Handle = new IntPtr((int)app.ActiveWindow.Hwnd) }; }
                catch (Exception) { return new Owner { Handle = GetForegroundWindow() }; }
            }
        }

        void Guard(Action a)
        {
            try { if (lib != null && lib.FilePath != Settings.LibraryPath) lib = null; if (lib != null) lib.Refresh(); a(); }
            catch (UserError e) { MessageBox.Show(Window, e.Message, "HS-Zitat", MessageBoxButtons.OK, MessageBoxIcon.Information); }
            catch (Exception e)
            {
                Log.Write(e);
                MessageBox.Show(Window, "Das hat nicht geklappt:\r\n" + e.Message + "\r\n\r\nEinzelheiten stehen in:\r\n" + Log.FilePath, "HS-Zitat", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }

        bool EnsureStyle(DocData d) { return d.StyleChosen || AskStyle(d); }

        bool AskStyle(DocData d)
        {
            using (var f = new StyleDialog(d.Style))
            {
                if (f.ShowDialog(Window) != DialogResult.OK) return false;
                word.SetStyle(d, f.Choice);
                return true;
            }
        }

        public void Insert()
        {
            Guard(() =>
            {
                var d = word.Load();
                if (!EnsureStyle(d)) return;
                var here = word.AtCursor(d, false);
                if (here != null) { EditMark(d, here); return; }
                word.CheckPosition(d);
                word.AdoptSources(d);
                using (var f = new CiteDialog(Lib, word.CitedSources(d), d.Style, null))
                    if (f.ShowDialog(Window) == DialogResult.OK) word.Insert(d, f.Result);
            });
        }

        public void Edit()
        {
            Guard(() =>
            {
                var d = word.Load();
                var m = word.AtCursor(d, true);
                if (m == null) throw new UserError("Setze den Cursor in ein Zitat oder direkt hinter die Fußnotenziffer.");
                EditMark(d, m);
            });
        }

        void EditMark(DocData d, WordBridge.Mark m)
        {
            word.AdoptSources(d);
            var style = m.Citation.Footnote ? CiteStyle.Footnote : d.Style == CiteStyle.Footnote ? CiteStyle.ShortPages : d.Style;
            using (var f = new CiteDialog(Lib, word.CitedSources(d), style, m.Citation))
            {
                var r = f.ShowDialog(Window);
                if (r == DialogResult.OK) word.Replace(d, m, f.Result);
                else if (r == DialogResult.Abort) word.Remove(d, m);
            }
        }

        public void ManageSources()
        {
            Guard(() =>
            {
                using (var f = new MainForm(Lib, true)) { f.ShowDialog(Window); if (!f.Changed) return; }
                if (app.Documents.Count == 0) return;
                DocData d;
                try { d = word.Load(); } catch (UserError) { return; }   // schreibgeschützt: nichts zu aktualisieren
                if (d.Citations.Count > 0) word.Refresh(d);
            });
        }

        public void Bibliography() { Guard(() => { var d = word.Load(); if (EnsureStyle(d)) word.InsertBibliography(d); }); }
        public void Refresh() { Guard(() => word.Refresh(word.Load())); }
        public void ChooseStyle() { Guard(() => AskStyle(word.Load())); }
    }
}
