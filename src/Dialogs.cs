using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;

namespace HSZitat
{
    /// <summary>
    /// Maße passend zur Windows-Anzeigegröße. Schriften wachsen mit der Skalierung von selbst, feste Pixelwerte nicht;
    /// darum läuft jedes feste Maß über Px. Die automatische Skalierung von WinForms greift hier zu früh, sie ist abgeschaltet.
    /// </summary>
    public static class Ui
    {
        /// <summary>Nur für Tests: simuliert eine andere Anzeigegröße.</summary>
        public static float Zoom = 1;
        static readonly float dpi = ScreenDpi();
        static float ScreenDpi() { using (var g = Graphics.FromHwnd(IntPtr.Zero)) return g.DpiX; }

        public static int Px(int n) { return (int)Math.Round(n * dpi / 96 * Zoom); }
        public static Padding Pad(int l, int t, int r, int b) { return new Padding(Px(l), Px(t), Px(r), Px(b)); }
        public static Font Font { get { return new Font("Segoe UI", 9f * Zoom); } }
    }

    public class BaseDialog : Form
    {
        /// <summary>Höhe richtet sich nach dem Inhalt.</summary>
        protected bool FitHeight;

        protected BaseDialog(string title, int w, int h)
        {
            Text = title + " – HS-Zitat";
            AutoScaleMode = AutoScaleMode.None;
            Font = Ui.Font;
            ClientSize = new Size(Ui.Px(w), Ui.Px(h));
            MinimumSize = new Size(Ui.Px(Math.Min(w, 480)), Ui.Px(Math.Min(h, 320)));
            StartPosition = FormStartPosition.CenterParent;
            ShowInTaskbar = false; ShowIcon = false; MinimizeBox = false;
            Padding = Ui.Pad(10, 10, 10, 10);
            KeyPreview = true;
        }

        /// <summary>Sorgt dafür, dass das Fenster den Inhalt fasst und ganz auf den Bildschirm passt.</summary>
        protected override void OnLoad(EventArgs e)
        {
            base.OnLoad(e);
            var area = Screen.FromControl(this).WorkingArea;
            if (FitHeight && Controls.Count > 0)
            {
                int inner = ClientSize.Width - Padding.Horizontal;
                ClientSize = new Size(ClientSize.Width, Controls[0].GetPreferredSize(new Size(inner, 0)).Height + Padding.Vertical);
            }
            MinimumSize = new Size(Math.Min(MinimumSize.Width, area.Width), Math.Min(MinimumSize.Height, area.Height));
            Size = new Size(Math.Min(Width, area.Width), Math.Min(Height, area.Height));
            Location = new Point(Math.Max(area.Left, Math.Min(Left, area.Right - Width)), Math.Max(area.Top, Math.Min(Top, area.Bottom - Height)));
        }

        protected static Button Btn(string text, EventHandler click = null)
        {
            var b = new Button { Text = text, AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink, Padding = Ui.Pad(8, 2, 8, 2), Margin = Ui.Pad(0, 0, 6, 0) };
            if (click != null) b.Click += click;
            return b;
        }
        protected static Label Lbl(string text) { return new Label { Text = text, AutoSize = true, Margin = Ui.Pad(0, 6, 6, 4) }; }

        protected static FlowLayoutPanel Row(bool right, params Control[] c)
        {
            var p = new FlowLayoutPanel { AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink, WrapContents = false, Margin = Ui.Pad(0, 8, 0, 0), Anchor = right ? AnchorStyles.Right : AnchorStyles.Left };
            p.Controls.AddRange(c);
            return p;
        }

        protected static TableLayoutPanel Rows(params float[] heights)
        {
            var t = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = heights.Length };
            t.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            foreach (var h in heights) t.RowStyles.Add(h == 0 ? new RowStyle(SizeType.AutoSize) : new RowStyle(SizeType.Percent, h));
            return t;
        }

        protected static TextBox PreviewBox()
        { return new TextBox { Multiline = true, ReadOnly = true, ScrollBars = ScrollBars.Vertical, Dock = DockStyle.Fill, BackColor = SystemColors.Info, ForeColor = SystemColors.InfoText, TabStop = false }; }
    }

    public class StyleDialog : BaseDialog
    {
        readonly RadioButton[] r = new RadioButton[3];
        public CiteStyle Choice { get { return (CiteStyle)Array.FindIndex(r, x => x.Checked); } }

        public StyleDialog(CiteStyle current) : base("Zitierweise", 520, 330)
        {
            FormBorderStyle = FormBorderStyle.FixedDialog; MaximizeBox = false; FitHeight = true;
            string[] t = { "a) Kurzbeleg im Text\n     (OMTA und BIJMANS 2007)", "b) Kurzbeleg im Text mit Seitenzahl\n     (OMTA und BIJMANS 2007, S. 13)", "c) Fußnoten\n     vgl. Müller (2003), S. 43" };
            var g = Rows(0, 0, 0, 0, 0, 0);
            g.Controls.Add(new Label { Text = "Welche Variante aus Kapitel 3.3.6 des Leitfadens gilt für dieses Dokument? Sie ist mit der Betreuungsperson abzustimmen und durchgehend zu verwenden.", AutoSize = true, MaximumSize = new Size(Ui.Px(490), 0), Margin = Ui.Pad(0, 0, 0, 8) });
            for (int i = 0; i < 3; i++) { r[i] = new RadioButton { Text = t[i], AutoSize = true, Checked = i == (int)current, Margin = Ui.Pad(6, 4, 0, 6) }; g.Controls.Add(r[i]); }
            g.Controls.Add(new Label { Text = "Zwischen a und b kannst du jederzeit wechseln. Beim Wechsel zu oder von Fußnoten bleiben schon eingefügte Zitate an ihrer Stelle und müssen neu eingefügt werden.", AutoSize = true, MaximumSize = new Size(Ui.Px(490), 0), ForeColor = SystemColors.GrayText, Margin = Ui.Pad(0, 6, 0, 0) });
            var ok = Btn("Übernehmen"); ok.DialogResult = DialogResult.OK;
            var no = Btn("Abbrechen"); no.DialogResult = DialogResult.Cancel;
            g.Controls.Add(Row(true, ok, no));
            Controls.Add(g); AcceptButton = ok; CancelButton = no;
        }
    }

    public class SourceDialog : BaseDialog
    {
        readonly Source source;
        readonly ComboBox type = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Dock = DockStyle.Fill, MaxDropDownItems = 14 };
        readonly TextBox doi = new TextBox { Dock = DockStyle.Fill };
        readonly TableLayoutPanel fields = new TableLayoutPanel { ColumnCount = 2, AutoSize = true, Dock = DockStyle.Top };
        readonly Panel scroll = new Panel { Dock = DockStyle.Fill, AutoScroll = true, BorderStyle = BorderStyle.FixedSingle, Padding = Ui.Pad(8, 8, 8, 8) };
        readonly TextBox preview = PreviewBox();
        readonly Dictionary<string, TextBox> boxes = new Dictionary<string, TextBox>();
        public Source Result { get { return source; } }

        public SourceDialog(Source s, bool isNew) : base(isNew ? "Neue Quelle" : "Quelle bearbeiten", 700, 600)
        {
            MinimumSize = new Size(Ui.Px(690), Ui.Px(400));
            source = s.Clone();
            type.Items.AddRange(SourceTypes.All);
            var top = new TableLayoutPanel { ColumnCount = 3, RowCount = 2, AutoSize = true, Dock = DockStyle.Fill, Margin = Ui.Pad(0, 0, 0, 6) };
            top.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize)); top.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100)); top.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            top.Controls.Add(Lbl("DOI vorhanden?"), 0, 0); top.Controls.Add(doi, 1, 0);
            var fetch = Btn("Daten abrufen", (o, e) => Fetch()); fetch.Margin = Ui.Pad(6, 1, 0, 1);
            top.Controls.Add(fetch, 2, 0);
            top.Controls.Add(Lbl("Art der Quelle:"), 0, 1); top.Controls.Add(type, 1, 1); top.SetColumnSpan(type, 2);

            fields.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, Ui.Px(185))); fields.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            scroll.Controls.Add(fields);
            var g = Rows(0, 72, 0, 28, 0);
            g.Controls.Add(top); g.Controls.Add(scroll); g.Controls.Add(Lbl("So steht es im Literaturverzeichnis:")); g.Controls.Add(preview);
            var ok = Btn("Speichern", (o, e) => Accept()); var no = Btn("Abbrechen"); no.DialogResult = DialogResult.Cancel;
            g.Controls.Add(Row(true, ok, no));
            Controls.Add(g); CancelButton = no;

            type.SelectedItem = SourceTypes.Get(source.Type);
            type.SelectedIndexChanged += (o, e) => { source.Type = ((SourceType)type.SelectedItem).Key; Build(); };
            Build();
        }

        public static Source Create(IWin32Window owner, Library lib)
        {
            using (var f = new SourceDialog(new Source(), true))
            {
                if (f.ShowDialog(owner) != DialogResult.OK) return null;
                lib.Put(f.Result);
                return f.Result;
            }
        }

        void Build()
        {
            fields.SuspendLayout();
            foreach (Control c in fields.Controls.Cast<Control>().ToList()) c.Dispose();
            fields.Controls.Clear(); fields.RowStyles.Clear(); boxes.Clear();
            int row = 0;
            foreach (var f in SourceTypes.Get(source.Type).Fields)
            {
                var key = f.Key;
                fields.RowStyles.Add(new RowStyle(SizeType.AutoSize));
                fields.Controls.Add(Lbl(f.Label + (f.Required ? " *" : "")), 0, row);
                bool people = key == "authors" || key == "editors";
                var b = new TextBox { Dock = DockStyle.Fill, Multiline = f.Multi, AcceptsReturn = people, Text = source[key].Replace("\r", "").Replace("\n", "\r\n") };
                if (f.Multi) { b.Height = Font.Height * (people ? 4 : 3); b.ScrollBars = ScrollBars.Vertical; }
                b.TextChanged += (o, e) =>
                {
                    source[key] = b.Text.Replace("\r", "");
                    // Wer eine URL einträgt, ruft sie meist gerade ab. Ein vorhandenes Datum bleibt stehen.
                    if (key == "url" && source["url"] != "" && source["doi"] == "" && source["accessed"] == "" && boxes.ContainsKey("accessed")) boxes["accessed"].Text = Importer.Today();
                    ShowPreview();
                };
                boxes[key] = b;
                if (f.Hint == "") { fields.Controls.Add(b, 1, row++); continue; }
                fields.Controls.Add(b, 1, row++);
                fields.RowStyles.Add(new RowStyle(SizeType.AutoSize));
                fields.Controls.Add(new Label { Text = f.Hint, AutoSize = true, MaximumSize = new Size(Ui.Px(430), 0), ForeColor = SystemColors.GrayText, Margin = Ui.Pad(3, 0, 0, 6) }, 1, row++);
            }
            fields.RowCount = row;
            if (boxes.ContainsKey("accessed") && source["accessed"] == "" && (source.Type == "web" || source.Type == "av")) boxes["accessed"].Text = Importer.Today();
            fields.ResumeLayout(true);
            ShowPreview();
        }

        void ShowPreview() { preview.Text = new Style(new[] { source }).Format(source).Text; }

        void Fetch()
        {
            string d = Importer.CleanDoi(doi.Text);
            if (d == "") { Say("Das ist keine gültige DOI. Sie beginnt mit „10.“, zum Beispiel 10.1002/jpln.200700336."); return; }
            Cursor = Cursors.WaitCursor;
            try
            {
                var s = Importer.FromDoi(d);
                source.Type = s.Type; source.Fields = s.Fields;
                type.SelectedItem = SourceTypes.Get(s.Type);
                Build();
            }
            catch (Exception e)
            {
                var w = e as System.Net.WebException;
                var r = w == null ? null : w.Response as System.Net.HttpWebResponse;
                Say(r != null && (int)r.StatusCode == 404 ? "Zu dieser DOI sind bei Crossref keine Daten hinterlegt. Bitte trage die Quelle von Hand ein."
                    : "Die Daten konnten nicht abgerufen werden. Bitte prüfe die Internetverbindung oder trage die Quelle von Hand ein.\n\n" + e.Message);
            }
            finally { Cursor = Cursors.Default; }
        }

        void Say(string t) { MessageBox.Show(this, t, "HS-Zitat", MessageBoxButtons.OK, MessageBoxIcon.Information); }

        void Accept()
        {
            var m = SourceTypes.Missing(source);
            if (m.Count > 0 && MessageBox.Show(this, "Für den Leitfaden fehlt noch:\n\n– " + string.Join("\n– ", m) + "\n\nTrotzdem speichern?", "HS-Zitat", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;
            // Felder anderer Quellentypen nicht mitspeichern.
            var keep = SourceTypes.Get(source.Type).Fields.Select(f => f.Key).ToList();
            foreach (var k in source.Fields.Keys.Where(k => !keep.Contains(k)).ToList()) source.Fields.Remove(k);
            source.Check = false;
            DialogResult = DialogResult.OK;
        }
    }

    public class CiteDialog : BaseDialog
    {
        class Choice { public string Id { get; set; } public string Name { get; set; } }

        readonly Library lib; readonly List<Source> cited; readonly CiteStyle style; readonly bool footnote;
        readonly SourceList list;
        readonly DataGridView grid = new DataGridView
        {
            Dock = DockStyle.Fill, AllowUserToAddRows = false, AllowUserToResizeRows = false, RowHeadersVisible = false, BackgroundColor = SystemColors.Window,
            SelectionMode = DataGridViewSelectionMode.CellSelect, EditMode = DataGridViewEditMode.EditOnEnter, MultiSelect = false
        };
        readonly DataGridViewComboBoxColumn original = new DataGridViewComboBoxColumn { HeaderText = "Originalquelle (nur bei „zitiert nach“)", DisplayMember = "Name", ValueMember = "Id", FillWeight = 36, FlatStyle = FlatStyle.Flat };
        readonly RadioButton paren = new RadioButton { AutoSize = true, Text = "in Klammern: (MÜLLER 2012)" }, narr = new RadioButton { AutoSize = true, Text = "im Satz: MÜLLER (2012)" };
        readonly TextBox prefix = new TextBox { Width = Ui.Px(120) };
        readonly TextBox preview = PreviewBox();
        readonly Button ok;
        public Citation Result { get; private set; }

        public CiteDialog(Library lib, List<Source> cited, CiteStyle style, Citation existing) : base(existing == null ? "Zitat einfügen" : "Zitat bearbeiten", 800, 600)
        {
            this.lib = lib; this.cited = cited; this.style = style; footnote = style == CiteStyle.Footnote;
            list = new SourceList(lib, false);
            list.Chosen += (o, e) => AddSelected();
            grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Ausgewählte Quelle", ReadOnly = true, FillWeight = 40 });
            grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = style == CiteStyle.Short ? "Seite (bei a nicht gedruckt)" : "Seite (z. B. 13 oder 35f.)", FillWeight = 24 });
            grid.Columns.Add(original);
            grid.Font = Ui.Font; grid.DefaultCellStyle.Font = Ui.Font; grid.ColumnHeadersDefaultCellStyle.Font = Ui.Font;
            grid.RowTemplate.Height = Font.Height + Ui.Px(8);
            grid.ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.DisableResizing;
            grid.ColumnHeadersHeight = Font.Height * 2 + Ui.Px(6);   // Platz für zweizeilige Köpfe
            grid.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
            grid.DataError += (o, e) => e.ThrowException = false;
            grid.CellValueChanged += (o, e) => ShowPreview();
            grid.CurrentCellDirtyStateChanged += (o, e) => { if (grid.IsCurrentCellDirty) grid.CommitEdit(DataGridViewDataErrorContexts.Commit); };
            Originals();

            var g = Rows(48, 0, 26, 0, 0, 12, 0);
            g.Controls.Add(list);
            g.Controls.Add(Row(false, Btn("Quelle übernehmen ↓", (o, e) => AddSelected()), Btn("Neue Quelle…", (o, e) => { var s = SourceDialog.Create(this, lib); if (s != null) { Originals(); list.Reload(s.Id); AddRow(s, "", ""); } }), Btn("Auswahl entfernen", (o, e) => { if (grid.CurrentRow != null) { grid.Rows.Remove(grid.CurrentRow); ShowPreview(); } })));
            g.Controls.Add(grid);
            var opts = Row(false);
            if (!footnote) opts.Controls.AddRange(new Control[] { paren, narr });
            opts.Controls.Add(Lbl(footnote ? "Zusatz davor:" : "   Zusatz davor (z. B. vgl.):")); opts.Controls.Add(prefix);
            g.Controls.Add(opts);
            g.Controls.Add(Lbl("Vorschau:")); g.Controls.Add(preview);
            ok = Btn(existing == null ? "Einfügen" : "Übernehmen", (o, e) => { grid.EndEdit(); Result = Build(); DialogResult = DialogResult.OK; });
            var no = Btn("Abbrechen"); no.DialogResult = DialogResult.Cancel;
            var bottom = Row(true);
            if (existing != null) { var del = Btn("Zitat löschen"); del.DialogResult = DialogResult.Abort; bottom.Controls.Add(del); }
            bottom.Controls.Add(ok); bottom.Controls.Add(no);
            g.Controls.Add(bottom);
            Controls.Add(g); CancelButton = no;

            paren.Checked = existing == null || !existing.Narrative; narr.Checked = !paren.Checked;
            prefix.Text = existing != null ? existing.Prefix : footnote ? "vgl." : "";
            if (existing != null)
                foreach (var i in existing.Items) { var s = lib.Find(i.SourceId); if (s != null) AddRow(s, i.Pages, i.OriginalId); }
            paren.CheckedChanged += (o, e) => ShowPreview(); prefix.TextChanged += (o, e) => ShowPreview();
            ShowPreview();
        }

        void Originals()
        {
            var l = new List<Choice> { new Choice { Id = "", Name = "" } };
            var all = lib.Sources.ToList(); all.Sort(Style.Compare);
            l.AddRange(all.Select(s => new Choice { Id = s.Id, Name = Style.Label(s) }));
            original.DataSource = l;
        }

        void AddSelected() { if (list.Selected != null) AddRow(list.Selected, "", ""); }

        void AddRow(Source s, string pages, string orig)
        {
            if (grid.Rows.Cast<DataGridViewRow>().Any(r => (string)r.Tag == s.Id)) return;
            int i = grid.Rows.Add(Style.Label(s), pages, lib.Find(orig ?? "") == null ? "" : orig);
            grid.Rows[i].Tag = s.Id;
            grid.CurrentCell = grid.Rows[i].Cells[1];   // gleich die Seite eintippen können
            ShowPreview();
        }

        Citation Build()
        {
            var c = new Citation { Footnote = footnote, Narrative = !footnote && narr.Checked, Prefix = prefix.Text.Trim() };
            foreach (DataGridViewRow r in grid.Rows)
            {
                if (r.Tag == null) continue;   // Zeile wird gerade erst angelegt
                string o = r.Cells[2].Value as string ?? "";
                c.Items.Add(new CiteItem { SourceId = (string)r.Tag, Pages = (r.Cells[1].Value as string ?? "").Trim(), OriginalId = o == (string)r.Tag ? "" : o });
            }
            return c;
        }

        void ShowPreview()
        {
            if (ok == null) return;
            var c = Build();
            ok.Enabled = c.Items.Count > 0;
            if (c.Items.Count == 0) { preview.Text = "Wähle oben eine Quelle mit Doppelklick aus."; return; }
            var used = c.Items.SelectMany(i => new[] { i.SourceId, i.OriginalId }).Select(lib.Find).Where(s => s != null);
            var st = new Style(cited.Select(s => lib.Find(s.Id) ?? s).Concat(used));
            preview.Text = footnote ? st.InFootnote(c, null) : st.InText(c, style != CiteStyle.Short);
        }
    }
}
