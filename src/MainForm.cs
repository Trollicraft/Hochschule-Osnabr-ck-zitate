using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Text;
using System.Windows.Forms;

namespace HSZitat
{
    /// <summary>Suchfeld, Ordnerfilter und Quellenliste.</summary>
    public class SourceList : TableLayoutPanel
    {
        public const string All = "Alle Quellen", None = "Ohne Ordner", ToCheck = "Noch zu prüfen";

        readonly Library lib; readonly bool full;
        readonly TextBox search = new TextBox { Dock = DockStyle.Fill };
        readonly ComboBox folders = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Width = Ui.Px(160) };
        readonly ListView list = new ListView { Dock = DockStyle.Fill, View = View.Details, FullRowSelect = true, HideSelection = false, ShowItemToolTips = true };
        string folder = All; int sort = -1; bool descending, loading;
        public event EventHandler Chosen, SelectionChanged;

        /// <param name="full">Ansicht der App: Spalten PDF und Status, Mehrfachauswahl. Sonst Ordnerauswahl neben der Suche.</param>
        public SourceList(Library lib, bool full)
        {
            this.lib = lib; this.full = full;
            Dock = DockStyle.Fill; ColumnCount = 3; RowCount = 2; Margin = new Padding(0);
            ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize)); ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100)); ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            RowStyles.Add(new RowStyle(SizeType.AutoSize)); RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            Controls.Add(new Label { Text = "Suchen:", AutoSize = true, Margin = Ui.Pad(0, 6, 6, 4) }, 0, 0);
            Controls.Add(search, 1, 0);
            if (!full) Controls.Add(folders, 2, 0);
            Controls.Add(list, 0, 1); SetColumnSpan(list, 3);
            list.MultiSelect = full;
            list.Columns.Add("Autor/innen", Ui.Px(170)); list.Columns.Add("Jahr", Ui.Px(50)); list.Columns.Add("Titel", Ui.Px(260));
            if (full) { list.Columns.Add("PDF", Ui.Px(42)); list.Columns.Add("Status", Ui.Px(110)); }
            list.Resize += (s, e) => list.Columns[2].Width = Math.Max(Ui.Px(120), list.ClientSize.Width - list.Columns.Cast<ColumnHeader>().Where(c => c.Index != 2).Sum(c => c.Width) - 4);
            search.TextChanged += (s, e) => Reload();
            folders.SelectedIndexChanged += (s, e) => { if (!loading) { folder = (string)folders.SelectedItem; Reload(); } };
            list.DoubleClick += (s, e) => Fire();
            list.KeyDown += (s, e) => { if (e.KeyCode == Keys.Enter) { Fire(); e.Handled = true; } };
            list.SelectedIndexChanged += (s, e) => { if (!loading && SelectionChanged != null) SelectionChanged(this, e); };
            list.ColumnClick += (s, e) => { descending = sort == e.Column && !descending; sort = e.Column; Reload(); };
            Reload();
        }

        public ListView List { get { return list; } }
        public string Folder { get { return folder; } set { folder = value; Reload(); } }
        void Fire() { if (Selected != null && Chosen != null) Chosen(this, EventArgs.Empty); }
        public Source Selected { get { return list.SelectedItems.Count == 0 ? null : (Source)list.SelectedItems[0].Tag; } }
        public List<Source> SelectedAll { get { return list.SelectedItems.Cast<ListViewItem>().Select(i => (Source)i.Tag).ToList(); } }

        public static List<string> FolderNames(Library lib)
        { return lib.Sources.SelectMany(s => s.Folders).Distinct().OrderBy(f => f, StringComparer.CurrentCultureIgnoreCase).ToList(); }

        public static string Status(Source s) { return s.Check ? "bitte prüfen" : SourceTypes.Missing(s).Count > 0 ? "Angaben fehlen" : "vollständig"; }

        static bool InFolder(Source s, string f)
        { return f == All || (f == None ? s.Folders.Count == 0 : f == ToCheck ? Status(s) != "vollständig" : s.Folders.Contains(f)); }

        /// <summary>Baut die Liste neu auf; die Auswahl bleibt, sofern keine andere Quelle genannt ist.</summary>
        public void Reload(string select = null)
        {
            loading = true;
            var keep = select != null ? new HashSet<string> { select } : new HashSet<string>(SelectedAll.Select(s => s.Id));
            var names = new[] { All, None, ToCheck }.Concat(FolderNames(lib)).ToList();
            if (!names.Contains(folder) || select != null && lib.Find(select) != null && !InFolder(lib.Find(select), folder)) folder = All;
            folders.Items.Clear(); folders.Items.AddRange(names.ToArray()); folders.SelectedItem = folder;
            var words = search.Text.ToLower().Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
            var hits = lib.Sources.Where(s => InFolder(s, folder)).Where(s =>
            {
                string all = (string.Join(" ", s.Fields.Values) + " " + s.Note + " " + string.Join(" ", s.Folders)).ToLower();
                return words.All(all.Contains);
            }).ToList();
            hits.Sort(Style.Compare);
            if (sort >= 0)
            {
                hits = hits.OrderBy(s => Cells(s)[sort], StringComparer.CurrentCultureIgnoreCase).ToList();
                if (descending) hits.Reverse();
            }
            list.BeginUpdate();
            list.Items.Clear();
            foreach (var s in hits)
            {
                var i = new ListViewItem(Cells(s)) { Tag = s, ToolTipText = s.Note };
                if (full && Status(s) != "vollständig") { i.UseItemStyleForSubItems = false; i.SubItems[4].ForeColor = Color.Firebrick; }
                list.Items.Add(i);
                if (keep.Contains(s.Id)) { i.Selected = true; i.EnsureVisible(); }
            }
            list.EndUpdate();
            loading = false;
            if (SelectionChanged != null) SelectionChanged(this, EventArgs.Empty);
        }

        string[] Cells(Source s)
        {
            var c = new List<string> { Style.Who(s), s["year"] == "" ? "o. J." : s["year"], s["title"].Replace("\n", " ") };
            if (full) { c.Add(s.Pdf == "" ? "" : "ja"); c.Add(Status(s)); }
            return c.ToArray();
        }
    }

    /// <summary>Ordner für die ausgewählten Quellen; eine Quelle darf in mehreren liegen.</summary>
    public class FolderDialog : BaseDialog
    {
        readonly CheckedListBox box = new CheckedListBox { Dock = DockStyle.Fill, CheckOnClick = true, IntegralHeight = false };
        readonly TextBox name = new TextBox { Width = Ui.Px(220) };
        readonly List<Source> sources; readonly List<string> before;

        public FolderDialog(Library lib, List<Source> sources) : base("Ordner zuweisen", 460, 380)
        {
            this.sources = sources;
            before = SourceList.FolderNames(lib).Where(f => sources.All(s => s.Folders.Contains(f))).ToList();
            foreach (var f in SourceList.FolderNames(lib)) box.Items.Add(f, before.Contains(f));
            var g = Rows(0, 100, 0, 0);
            g.Controls.Add(Lbl(sources.Count == 1 ? "In welchen Ordnern soll die Quelle liegen?" : "In welchen Ordnern sollen die " + sources.Count + " Quellen liegen?"));
            g.Controls.Add(box);
            g.Controls.Add(Row(false, Lbl("Neuer Ordner:"), name, Btn("Anlegen", (o, e) => AddNew())));
            var ok = Btn("Speichern"); ok.DialogResult = DialogResult.OK;
            ok.Click += (o, e) => AddNew();
            var no = Btn("Abbrechen"); no.DialogResult = DialogResult.Cancel;
            g.Controls.Add(Row(true, ok, no));
            Controls.Add(g); CancelButton = no;
            name.KeyDown += (o, e) => { if (e.KeyCode == Keys.Enter) { AddNew(); e.SuppressKeyPress = true; } };
        }

        void AddNew()
        {
            string n = name.Text.Trim();
            if (n == "" || n == SourceList.All || n == SourceList.None || n == SourceList.ToCheck) return;
            int i = box.Items.IndexOf(n);
            if (i < 0) i = box.Items.Add(n);
            box.SetItemChecked(i, true);
            name.Clear();
        }

        public List<Source> Apply()
        {
            var on = box.CheckedItems.Cast<string>().ToList();
            return sources.Select(s =>
            {
                var c = s.Clone();
                c.Folders = c.Folders.Where(f => on.Contains(f) || !before.Contains(f)).Union(on).ToList();
                return c;
            }).ToList();
        }
    }

    class ProgressDialog : BaseDialog
    {
        readonly BackgroundWorker work = new BackgroundWorker { WorkerReportsProgress = true, WorkerSupportsCancellation = true };
        public readonly List<PdfOutcome> Outcomes = new List<PdfOutcome>();

        public ProgressDialog(List<string> files, Library lib, PdfStore store) : base("PDFs werden gelesen", 460, 130)
        {
            FormBorderStyle = FormBorderStyle.FixedDialog; ControlBox = false; MinimumSize = Size.Empty;
            var label = new Label { AutoSize = false, Dock = DockStyle.Fill, AutoEllipsis = true };
            var bar = new ProgressBar { Dock = DockStyle.Fill, Maximum = files.Count };
            var stop = Btn("Abbrechen", (o, e) => work.CancelAsync());
            var g = Rows(100, 0, 0);
            g.Controls.Add(label); g.Controls.Add(bar); g.Controls.Add(Row(true, stop));
            Controls.Add(g);
            work.DoWork += (o, e) =>
            {
                for (int i = 0; i < files.Count && !work.CancellationPending; i++)
                {
                    work.ReportProgress(i, files[i]);
                    Outcomes.Add(PdfImport.Run(files[i], lib, store));
                }
            };
            work.ProgressChanged += (o, e) => { bar.Value = e.ProgressPercentage; label.Text = (e.ProgressPercentage + 1) + " von " + files.Count + ": " + Path.GetFileName((string)e.UserState); };
            work.RunWorkerCompleted += (o, e) => DialogResult = DialogResult.OK;
            Shown += (o, e) => work.RunWorkerAsync();
        }
    }

    /// <summary>Hauptfenster der Quellenverwaltung, eigenständig als App und aus Word heraus.</summary>
    public class MainForm : BaseDialog
    {
        readonly Library lib; readonly PdfStore store;
        readonly SourceList list;
        readonly ListBox folders = new ListBox { Dock = DockStyle.Fill, IntegralHeight = false };
        readonly TextBox preview = PreviewBox(), note = new TextBox { Dock = DockStyle.Fill, Multiline = true, ScrollBars = ScrollBars.Vertical, AcceptsReturn = true };
        readonly Label folderText = new Label { AutoSize = true, Margin = Ui.Pad(0, 6, 6, 4) };
        readonly ToolStrip bar = new ToolStrip { GripStyle = ToolStripGripStyle.Hidden, Dock = DockStyle.Top, RenderMode = ToolStripRenderMode.System, LayoutStyle = ToolStripLayoutStyle.Flow, Font = Ui.Font };
        readonly List<ToolStripItem> needOne = new List<ToolStripItem>();
        readonly Button setFolder;
        ToolStripItem openPdf;
        string noteFor; bool filling;
        /// <summary>true, wenn sich Angaben geändert haben, die in Word erscheinen können.</summary>
        public bool Changed;

        public MainForm(Library lib, bool fromWord, PdfStore store = null) : base("Meine Quellen", 1040, 640)
        {
            this.lib = lib; this.store = store ?? new PdfStore(Settings.PdfRoot);
            Padding = new Padding(0); MinimumSize = new Size(Ui.Px(700), Ui.Px(420));
            if (!fromWord) { ShowInTaskbar = true; ShowIcon = true; MinimizeBox = true; StartPosition = FormStartPosition.CenterScreen; Text = "HS-Zitat – Meine Quellen"; }

            Tool("Neue Quelle", "Quelle von Hand oder per DOI eintragen", AddNew, false);
            Tool("PDF hinzufügen", "PDFs auswählen; du kannst sie auch einfach ins Fenster ziehen", PickPdf, false);
            Tool("BibTeX/RIS importieren", "Quellen aus Citavi, Zotero oder einem Bibliothekskatalog übernehmen", PickData, false);
            bar.Items.Add(new ToolStripSeparator());
            Tool("Bearbeiten", "Angaben ändern (Doppelklick)", Edit, true);
            Tool("Löschen", "Ausgewählte Quellen löschen", Delete, true);
            bar.Items.Add(new ToolStripSeparator());
            openPdf = Tool("PDF öffnen", "PDF der Quelle anzeigen", OpenPdf, true);
            Tool("PDF zuordnen", "Der ausgewählten Quelle eine PDF-Datei geben", AttachPdf, true);
            Tool("PDF-Ordner", "Ordner mit allen PDFs öffnen", () => { Directory.CreateDirectory(this.store.Folder); Process.Start(this.store.Folder); }, false);
            Tool("Speicherort", "Sammlung in einen anderen Ordner legen, z. B. einen synchronisierten Teams-Ordner", ChangeFolder, false);

            list = new SourceList(lib, true);
            list.Chosen += (o, e) => Guard(Edit);
            list.SelectionChanged += (o, e) => Guard(ShowDetails);
            folders.SelectedIndexChanged += (o, e) => { if (!filling && folders.SelectedItem != null) Guard(() => { SaveNote(); list.Folder = (string)folders.SelectedItem; }); };
            setFolder = Btn("Ordner zuweisen…", (o, e) => Guard(SetFolders));

            var left = Rows(0, 100); left.Controls.Add(Lbl("Ordner")); left.Controls.Add(folders);
            var details = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 3, Margin = new Padding(0) };
            details.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 55)); details.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 45));
            details.RowStyles.Add(new RowStyle(SizeType.AutoSize)); details.RowStyles.Add(new RowStyle(SizeType.Percent, 100)); details.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            details.Controls.Add(Lbl("Eintrag im Literaturverzeichnis"), 0, 0); details.Controls.Add(Lbl("Meine Notiz (nur für dich, erscheint nicht in Word)"), 1, 0);
            details.Controls.Add(preview, 0, 1); details.Controls.Add(note, 1, 1);
            var fr = Row(false, setFolder, folderText); details.Controls.Add(fr, 0, 2); details.SetColumnSpan(fr, 2);
            var right = Rows(66, 34); right.Controls.Add(list); right.Controls.Add(details);
            var main = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1, Padding = Ui.Pad(10, 10, 10, 10) };
            main.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, Ui.Px(190))); main.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            main.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            main.Controls.Add(left, 0, 0); main.Controls.Add(right, 1, 0);
            Controls.Add(main); Controls.Add(bar);

            note.Leave += (o, e) => Guard(SaveNote);
            FormClosing += (o, e) => Guard(SaveNote);
            Activated += (o, e) => Guard(() => { if (!note.Focused && lib.Refresh()) Fill(null); });
            AllowDrop = true;
            DragEnter += (o, e) => e.Effect = e.Data.GetDataPresent(DataFormats.FileDrop) ? DragDropEffects.Copy : DragDropEffects.None;
            DragDrop += (o, e) => { var f = (string[])e.Data.GetData(DataFormats.FileDrop); BeginInvoke((Action)(() => Guard(() => Dropped(f)))); };
            Fill(null);
        }

        ToolStripItem Tool(string text, string tip, Action a, bool one)
        {
            var b = new ToolStripButton(text) { DisplayStyle = ToolStripItemDisplayStyle.Text, ToolTipText = tip, Padding = Ui.Pad(6, 4, 6, 4) };
            b.Click += (o, e) => Guard(a);
            bar.Items.Add(b);
            if (one) needOne.Add(b);
            return b;
        }

        /// <summary>Unaufdringlicher Hinweis in der Titelzeile.</summary>
        public void ShowUpdate(Updater.Manifest m) { Text = "HS-Zitat – Meine Quellen (Version " + m.Version + " wird installiert, sobald App und Word geschlossen sind)"; }

        void Guard(Action a)
        {
            try { a(); }
            catch (UserError e) { Say(e.Message); }
            catch (Exception e) { Log.Write(e); Say("Das hat nicht geklappt:\n" + e.Message + "\n\nEinzelheiten stehen in:\n" + Log.FilePath); }
        }

        void Say(string t) { MessageBox.Show(this, t, "HS-Zitat", MessageBoxButtons.OK, MessageBoxIcon.Information); }

        void Fill(string select)
        {
            list.Reload(select);
            filling = true;
            folders.Items.Clear();
            folders.Items.AddRange(new[] { SourceList.All, SourceList.None, SourceList.ToCheck }.Concat(SourceList.FolderNames(lib)).ToArray());
            folders.SelectedItem = list.Folder;
            filling = false;
        }

        void ShowDetails()
        {
            SaveNote();
            var all = list.SelectedAll;
            var s = all.Count == 1 ? lib.Find(all[0].Id) : null;
            foreach (var t in needOne) t.Enabled = s != null || t.Text == "Löschen" && all.Count > 0;
            openPdf.Enabled = s != null && s.Pdf != "";
            setFolder.Enabled = all.Count > 0;
            note.Enabled = s != null;
            noteFor = s == null ? null : s.Id;
            note.Text = s == null ? "" : s.Note.Replace("\n", "\r\n");
            var missing = s == null ? new List<string>() : SourceTypes.Missing(s);
            preview.Text = s == null ? (all.Count > 1 ? all.Count + " Quellen ausgewählt" : lib.Sources.Count == 0 ? "Noch keine Quellen. Ziehe PDFs in dieses Fenster oder klicke auf „Neue Quelle“." : "")
                : new Style(new[] { s }).Format(s).Text
                + (s.Check ? "\r\n\r\nAutomatisch ausgelesen. Bitte mit der PDF vergleichen und über „Bearbeiten“ speichern." : "")
                + (missing.Count > 0 ? "\r\n\r\nEs fehlt noch: " + string.Join(", ", missing) : "");
            folderText.Text = s == null ? "" : s.Folders.Count == 0 ? "in keinem Ordner" : "in: " + string.Join(", ", s.Folders);
        }

        void SaveNote()
        {
            if (noteFor == null) return;
            var s = lib.Find(noteFor);
            string t = note.Text.Replace("\r", "");
            if (s == null || s.Note == t) return;
            string id = noteFor;
            lib.Update(l => { int i = l.FindIndex(x => x.Id == id); if (i >= 0) { l[i] = l[i].Clone(); l[i].Note = t; } });
        }

        Source Current() { var s = list.Selected; return s == null ? null : lib.Find(s.Id); }

        void AddNew() { var s = SourceDialog.Create(this, lib); if (s != null) { Changed = true; Fill(s.Id); } }

        void Edit()
        {
            SaveNote();
            var s = Current();
            if (s == null) return;
            using (var f = new SourceDialog(s, false))
                if (f.ShowDialog(this) == DialogResult.OK) { lib.Put(f.Result); Changed = true; Fill(f.Result.Id); }
        }

        void Delete()
        {
            var all = list.SelectedAll;
            if (all.Count == 0) return;
            string what = all.Count == 1 ? "Diese Quelle löschen?\n\n" + Style.Label(all[0]) : all.Count + " Quellen löschen?";
            if (MessageBox.Show(this, what + "\n\nNotizen gehen verloren. PDF-Dateien bleiben liegen, und Dokumente, die schon daraus zitieren, bleiben unverändert.", "HS-Zitat", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;
            noteFor = null;
            lib.Remove(all.Select(s => s.Id).ToArray());
            Fill(null);
        }

        void SetFolders()
        {
            SaveNote();
            var all = list.SelectedAll.Select(s => lib.Find(s.Id)).Where(s => s != null).ToList();
            if (all.Count == 0) return;
            using (var f = new FolderDialog(lib, all))
                if (f.ShowDialog(this) == DialogResult.OK) { lib.Put(f.Apply().ToArray()); Fill(null); }
        }

        void OpenPdf()
        {
            var s = Current();
            if (s == null || s.Pdf == "") return;
            if (!File.Exists(store.PathOf(s))) throw new UserError("Die PDF wurde nicht gefunden:\n" + store.PathOf(s) + "\n\nÜber „PDF zuordnen“ kannst du sie neu auswählen. Liegt die Sammlung in Teams oder OneDrive, ist die Datei vielleicht noch nicht synchronisiert.");
            Process.Start(store.PathOf(s));
        }

        void ChangeFolder()
        {
            SaveNote();
            using (var f = new FolderBrowserDialog { ShowNewFolderButton = true, SelectedPath = Path.GetDirectoryName(lib.FilePath),
                Description = "Wo sollen deine Quellen und PDFs liegen? Einen Teams-Ordner findest du hier, sobald er mit OneDrive synchronisiert ist. Jetzt: " + Path.GetDirectoryName(lib.FilePath) })
            {
                if (f.ShowDialog(this) != DialogResult.OK) return;
                string folder = f.SelectedPath, path = Path.Combine(folder, Library.FileName);
                if (string.Equals(path, lib.FilePath, StringComparison.OrdinalIgnoreCase)) return;
                bool existing = File.Exists(path);
                if (MessageBox.Show(this, (existing ? "In diesem Ordner liegt schon eine Sammlung. Sie wird mit deiner jetzigen vereint:" : "Quellen und PDFs werden in diesen Ordner kopiert:") + "\n\n" + folder
                    + "\n\nDie bisherigen Dateien bleiben als Sicherung liegen.", "HS-Zitat", MessageBoxButtons.OKCancel, MessageBoxIcon.Question) != DialogResult.OK) return;
                var target = new PdfStore(folder);
                Cursor = Cursors.WaitCursor;
                try { store.CopyTo(target, lib.Sources); lib.MoveTo(path); Settings.Folder = folder; store.Root = folder; }
                finally { Cursor = Cursors.Default; }
                noteFor = null; Changed = true;
                Fill(null);
                var free = store.Unassigned(lib);
                if (free.Count > 0 && MessageBox.Show(this, "In dem Ordner liegen " + free.Count + " PDFs, die noch nicht in deiner Sammlung sind. Jetzt aufnehmen?", "HS-Zitat", MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.Yes) ImportPdfs(free);
            }
        }

        const string PdfFilter = "PDF-Dateien (*.pdf)|*.pdf";

        void AttachPdf()
        {
            SaveNote();
            var s = Current();
            if (s == null) return;
            using (var f = new OpenFileDialog { Title = "PDF zuordnen", Filter = PdfFilter })
            {
                if (f.ShowDialog(this) != DialogResult.OK) return;
                s = s.Clone(); store.Attach(s, f.FileName); lib.Put(s); Fill(s.Id);
            }
        }

        void PickPdf()
        {
            using (var f = new OpenFileDialog { Title = "PDFs hinzufügen", Filter = PdfFilter, Multiselect = true })
                if (f.ShowDialog(this) == DialogResult.OK) ImportPdfs(f.FileNames.ToList());
        }

        void PickData()
        {
            using (var f = new OpenFileDialog { Title = "Quellen importieren", Filter = "Literaturdaten (*.bib;*.ris;*.txt)|*.bib;*.ris;*.txt|Alle Dateien|*.*" })
                if (f.ShowDialog(this) == DialogResult.OK) ImportData(f.FileName);
        }

        void Dropped(string[] paths)
        {
            var files = paths.SelectMany(p => Directory.Exists(p) ? Directory.GetFiles(p, "*.pdf", SearchOption.AllDirectories) : new[] { p }).ToList();
            var pdfs = files.Where(f => f.EndsWith(".pdf", StringComparison.OrdinalIgnoreCase)).ToList();
            var data = files.Where(f => f.EndsWith(".bib", StringComparison.OrdinalIgnoreCase) || f.EndsWith(".ris", StringComparison.OrdinalIgnoreCase)).ToList();
            if (pdfs.Count + data.Count == 0) throw new UserError("Hier kannst du PDF-, BibTeX- und RIS-Dateien ablegen.");
            foreach (var d in data) ImportData(d);
            if (pdfs.Count > 0) ImportPdfs(pdfs);
        }

        void ImportPdfs(List<string> files)
        {
            SaveNote();
            List<PdfOutcome> r;
            using (var p = new ProgressDialog(files, lib, store)) { p.ShowDialog(this); r = p.Outcomes; }
            Changed = true;
            var last = r.LastOrDefault(o => o.Source != null && o.Result != PdfResult.Failed);
            Fill(last == null ? null : last.Source.Id);
            Say(Summary(r));
        }

        public static string Summary(List<PdfOutcome> r)
        {
            var t = new StringBuilder(r.Count == 1 ? "1 PDF verarbeitet." : r.Count + " PDFs verarbeitet.");
            Action<PdfResult, string> line = (k, text) =>
            {
                var l = r.Where(o => o.Result == k).ToList();
                if (l.Count == 0) return;
                t.Append("\n\n").Append(l.Count).Append(" ").Append(text);
                if (k != PdfResult.Found) foreach (var o in l.Take(8)) t.Append("\n– ").Append(Path.GetFileName(o.File)).Append(o.Error == null ? "" : ": " + o.Error);
                if (k != PdfResult.Found && l.Count > 8) t.Append("\n– und ").Append(l.Count - 8).Append(" weitere");
            };
            line(PdfResult.Found, "mit Angaben von crossref.org eingetragen.");
            line(PdfResult.Unsure, "wahrscheinlich erkannt. Bitte prüfen:");
            line(PdfResult.Manual, "ohne sichere Angaben aufgenommen. Bitte über „Bearbeiten“ ergänzen:");
            line(PdfResult.Existing, "schon vorhanden:");
            line(PdfResult.Failed, "nicht aufgenommen:");
            if (r.Any(o => o.Offline)) t.Append("\n\ncrossref.org war nicht erreichbar. Bitte prüfe die Internetverbindung.");
            return t.ToString();
        }

        void ImportData(string file)
        {
            SaveNote();
            List<Source> found;
            try { found = Importer.Parse(ReadText(file)); }
            catch (Exception e) { Log.Write(e); throw new UserError("Die Datei konnte nicht gelesen werden.\n\n" + e.Message); }
            var added = new List<Source>();
            foreach (var s in found) if (lib.Duplicate(s) == null) added.Add(s);
            if (added.Count > 0) { lib.Put(added.ToArray()); Changed = true; Fill(null); }
            int incomplete = added.Count(s => SourceTypes.Missing(s).Count > 0);
            Say(found.Count == 0 ? "In der Datei wurden keine Quellen gefunden." : added.Count + " Quellen importiert, " + (found.Count - added.Count) + " waren schon vorhanden."
                + (incomplete > 0 ? "\n\nBei " + incomplete + " Quellen fehlen Pflichtangaben. Du findest sie unter „Noch zu prüfen“." : ""));
        }

        static string ReadText(string path)
        {
            var b = File.ReadAllBytes(path);
            try { return new UTF8Encoding(false, true).GetString(b).TrimStart('\uFEFF'); }
            catch (ArgumentException) { return Encoding.GetEncoding(1252).GetString(b); }   // ältere Exporte
        }
    }
}
