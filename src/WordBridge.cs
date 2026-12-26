using System;
using System.Collections.Generic;
using System.Linq;
using System.Security;
using System.Xml;

namespace HSZitat
{
    /// <summary>Zitierdaten, die unsichtbar in der Word-Datei selbst gespeichert werden.</summary>
    public class DocData
    {
        public CiteStyle Style = CiteStyle.Short;
        public bool StyleChosen;
        public Dictionary<string, Citation> Citations = new Dictionary<string, Citation>();
        public List<Source> Sources = new List<Source>();
        public string BibText = "";
    }

    /// <summary>
    /// Liest und schreibt Belege im aktiven Word-Dokument. Jeder Beleg steckt in einem Inhaltssteuerelement,
    /// das Literaturverzeichnis in einer Textmarke. Zugriff auf Word spät gebunden, damit jede Word-Version passt.
    /// </summary>
    public class WordBridge
    {
        const string TagPrefix = "HSZ_", Bookmark = "HSZitat_Literatur", Ns = "urn:hszitat:dokument:1";
        const int MainStory = 1, FootnoteStory = 2, TextFrameStory = 5, CollapseEnd = 0, Character = 1, BodyLevel = 10;

        readonly dynamic app;
        readonly Func<Library> library;

        public WordBridge(object app, Func<Library> library) { this.app = app; this.library = library; }

        /// <summary>Ein Beleg im Text samt Steuerelement; Note ist die Fußnotennummer oder 0.</summary>
        public class Mark { public dynamic Control; public Citation Citation; public int Note; }

        dynamic Doc
        {
            get
            {
                if (app.Documents.Count == 0) throw new UserError("Bitte öffne zuerst ein Word-Dokument.");
                try { return app.ActiveDocument; }
                catch (Exception) { throw new UserError("Das Dokument ist schreibgeschützt geöffnet. Klicke oben auf „Bearbeitung aktivieren“."); }
            }
        }

        // ---------- Daten im Dokument ----------

        public DocData Load()
        {
            dynamic parts = Doc.CustomXMLParts.SelectByNamespace(Ns);
            if (parts.Count == 0) return new DocData();
            var x = new XmlDocument { XmlResolver = null };
            x.LoadXml((string)parts.Item(1).XML);
            return Json.Read<DocData>(x.DocumentElement.InnerText) ?? new DocData();
        }

        void Save(DocData d)
        {
            dynamic doc = Doc, old = doc.CustomXMLParts.SelectByNamespace(Ns);
            int n = old.Count;
            doc.CustomXMLParts.Add("<hszitat xmlns=\"" + Ns + "\">" + SecurityElement.Escape(Json.Write(d)) + "</hszitat>");
            for (int i = n; i >= 1; i--) old.Item(i).Delete();
        }

        // ---------- Belege finden ----------

        static bool IsOurs(dynamic cc) { string t = cc.Tag as string; return t != null && t.StartsWith(TagPrefix); }

        static void Collect(dynamic controls, int note, DocData d, List<Mark> into)
        {
            var found = new List<Mark>();
            int n = controls.Count;
            for (int i = 1; i <= n; i++)
            {
                dynamic cc = controls.Item(i);
                if (!(bool)IsOurs(cc)) continue;
                string id = ((string)cc.Tag).Substring(TagPrefix.Length);
                Citation c;
                if (d.Citations.TryGetValue(id, out c)) found.Add(new Mark { Control = cc, Citation = c, Note = note });
            }
            into.AddRange(found.OrderBy(m => (int)m.Control.Range.Start));
        }

        public List<Mark> Marks(DocData d)
        {
            dynamic doc = Doc;
            var r = new List<Mark>();
            Collect(doc.ContentControls, 0, d, r);
            int n = doc.Footnotes.Count;
            for (int i = 1; i <= n; i++) Collect(doc.Footnotes.Item(i).Range.ContentControls, i, d, r);
            dynamic frame = null;
            try { frame = doc.StoryRanges.Item(TextFrameStory); } catch (Exception) { }   // keine Textfelder vorhanden
            for (; frame != null; frame = frame.NextStoryRange) Collect(frame.ContentControls, 0, d, r);
            return r;
        }

        public Source Resolve(string id, DocData d) { return library().Find(id) ?? d.Sources.FirstOrDefault(s => s.Id == id); }

        public List<Source> CitedSources(DocData d)
        {
            return Marks(d).SelectMany(m => m.Citation.Items).SelectMany(i => new[] { i.SourceId, i.OriginalId })
                .Where(id => !string.IsNullOrEmpty(id)).Distinct().Select(id => Resolve(id, d)).Where(s => s != null).ToList();
        }

        /// <summary>Nimmt zitierte Quellen, die nur im Dokument stehen (z. B. von einem anderen PC), in die Bibliothek auf.</summary>
        public void AdoptSources(DocData d)
        {
            var missing = CitedSources(d).Where(s => library().Find(s.Id) == null).ToList();
            if (missing.Count == 0) return;
            library().Put(missing.ToArray());
        }

        /// <param name="wide">Auch Belege in der Markierung oder in der Fußnote direkt vor dem Cursor.</param>
        public Mark AtCursor(DocData d, bool wide)
        {
            dynamic r = app.Selection.Range;
            dynamic cc = r.ParentContentControl;
            if (cc != null && IsOurs(cc)) return Find(d, cc);
            if (!wide) return null;
            r = r.Duplicate;
            r.MoveStart(Character, -1);
            r.MoveEnd(Character, 1);
            var l = new List<Mark>();
            Collect(r.ContentControls, 0, d, l);
            if (l.Count == 0 && (int)r.StoryType == MainStory && r.Footnotes.Count > 0) Collect(r.Footnotes.Item(1).Range.ContentControls, 0, d, l);
            return l.Count > 0 ? Find(d, l[0].Control) : null;
        }

        Mark Find(DocData d, dynamic cc)
        {
            string id = cc.ID;
            return Marks(d).FirstOrDefault(m => (string)m.Control.ID == id);
        }

        // ---------- Einfügen und ändern ----------

        /// <summary>Prüft die Cursorposition, bevor der Zitierdialog aufgeht.</summary>
        public void CheckPosition(DocData d)
        {
            dynamic doc = Doc, sel = app.Selection;
            int story = (int)sel.StoryType;
            if (story != MainStory && story != FootnoteStory && story != TextFrameStory)
                throw new UserError("Hier kann kein Zitat eingefügt werden. Setze den Cursor in den Text deiner Arbeit.");
            if (story == MainStory && doc.Bookmarks.Exists(Bookmark))
            {
                dynamic b = doc.Bookmarks.Item(Bookmark).Range;
                if (sel.Range.Start >= b.Start && sel.Range.Start < b.End)
                    throw new UserError("Der Cursor steht im Literaturverzeichnis. Dieses wird automatisch erzeugt.");
            }
            if (d.Style != CiteStyle.Footnote) return;
            if (story == TextFrameStory) throw new UserError("In Textfeldern erlaubt Word keine Fußnoten.");
            if (story == MainStory && (int)sel.Range.Paragraphs.Item(1).OutlineLevel != BodyLevel)
                throw new UserError("Laut Leitfaden dürfen Überschriften keine Fußnote enthalten.");
        }

        public void Insert(DocData d, Citation c)
        {
            Change("Zitat einfügen", () =>
            {
                dynamic doc = Doc, r = app.Selection.Range;
                bool inMain = (int)r.StoryType == MainStory;
                string selected = r.Text as string;
                if (r.End > r.Start && selected != null && selected.EndsWith("\r")) r.MoveEnd(Character, -1);
                r.Collapse(CollapseEnd);
                c.Footnote = (int)r.StoryType == FootnoteStory || d.Style == CiteStyle.Footnote;
                dynamic note = null;
                if (c.Footnote && inMain) { note = doc.Footnotes.Add(r); r = note.Range; }
                else AddSpace(r);
                // Erst Text, dann Steuerelement: so erscheint nie der graue Platzhaltertext.
                r.Text = "[Zitat]";
                dynamic cc = doc.ContentControls.Add(0, r);
                cc.Title = "HS-Zitat";
                cc.Tag = TagPrefix + c.Id;
                d.Citations[c.Id] = c;
                Update(d, false);
                dynamic after;
                if (note != null) { after = note.Reference; after.Collapse(CollapseEnd); }
                else { after = cc.Range; after.Collapse(CollapseEnd); after.Move(Character, 1); }
                after.Select();
            });
        }

        static void AddSpace(dynamic r)
        {
            dynamic before = r.Duplicate;
            if (before.MoveStart(Character, -1) == 0) return;
            string t = before.Text as string;
            if (string.IsNullOrEmpty(t)) return;
            char last = t[t.Length - 1];
            if (char.IsWhiteSpace(last) || char.IsControl(last) || "([„‚/".IndexOf(last) >= 0) return;
            r.InsertAfter(" ");
            r.Collapse(CollapseEnd);
        }

        /// <summary>Ersetzt den Beleg. Er bekommt eine neue Id, damit eine kopierte Fassung an anderer Stelle unverändert bleibt.</summary>
        public void Replace(DocData d, Mark m, Citation c)
        {
            Change("Zitat ändern", () =>
            {
                c.Id = new Citation().Id;
                c.Footnote = m.Citation.Footnote;
                d.Citations[c.Id] = c;
                m.Control.Tag = TagPrefix + c.Id;
                Update(d, false);
            });
        }

        public void Remove(DocData d, Mark m)
        {
            Change("Zitat löschen", () =>
            {
                bool alone = false;
                dynamic note = null;
                if (m.Note > 0)
                {
                    note = Doc.Footnotes.Item(m.Note);
                    alone = ((string)note.Range.Text ?? "").Trim() == ((string)m.Control.Range.Text ?? "").Trim();
                }
                if (alone) note.Delete(); else m.Control.Delete(true);
                Update(d, false);
            });
        }

        public void SetStyle(DocData d, CiteStyle s)
        {
            d.Style = s; d.StyleChosen = true;
            Change("Zitierweise ändern", () => Update(d, false));
        }

        public void Refresh(DocData d) { Change("Zitate aktualisieren", () => Update(d, true)); }

        public void InsertBibliography(DocData d)
        {
            Change("Literaturverzeichnis einfügen", () =>
            {
                dynamic doc = Doc, sel = app.Selection;
                if ((int)sel.StoryType != MainStory) throw new UserError("Setze den Cursor in den normalen Text, dorthin, wo das Verzeichnis stehen soll.");
                if (doc.Bookmarks.Exists(Bookmark)) throw new UserError("Es gibt schon ein Literaturverzeichnis. Es wird automatisch aktualisiert.");
                dynamic para = sel.Range.Paragraphs.Item(1);
                bool heading = (int)para.OutlineLevel != BodyLevel;
                int pos = para.Range.End - 1;
                dynamic r = doc.Range(pos, pos);
                if (((string)para.Range.Text).Trim('\r', '\a') != "") { r.InsertAfter("\r"); r.Collapse(CollapseEnd); }
                if (heading) r.Style = doc.Styles.Item(-1);   // wdStyleNormal
                r.ParagraphFormat.SpaceAfter = 6;
                r.Text = "[Literaturverzeichnis]";
                doc.Bookmarks.Add(Bookmark, r);
                Update(d, true);
            });
        }

        // ---------- Aktualisieren ----------

        void Update(DocData d, bool force)
        {
            var marks = Marks(d);
            var cited = CitedSources(d);
            var style = new Style(cited);
            Mark prev = null;
            foreach (var m in marks)
            {
                string text;
                if (m.Citation.Footnote)
                {
                    // "ebd." nur, wenn die vorige Fußnote (oder der vorige Beleg derselben Fußnote) die gleiche Quelle nennt.
                    bool adjacent = prev != null && m.Note - prev.Note <= 1;
                    text = style.InFootnote(m.Citation, adjacent ? prev.Citation : null);
                    prev = m;
                }
                else text = style.InText(m.Citation, d.Style != CiteStyle.Short);
                if ((string)m.Control.Range.Text != text) m.Control.Range.Text = text;
            }
            WriteBibliography(d, style, force);
            foreach (var s in cited)
            {
                d.Sources.RemoveAll(x => x.Id == s.Id);
                d.Sources.Add(s.ForDocument());
            }
            Save(d);
        }

        void WriteBibliography(DocData d, Style style, bool force)
        {
            dynamic doc = Doc;
            if (!doc.Bookmarks.Exists(Bookmark)) return;
            var entries = style.Bibliography();
            string text = entries.Count == 0 ? "[Noch keine Quellen zitiert]" : string.Join("\r", entries.Select(e => e.Text));
            if (!force && text == d.BibText) return;
            dynamic r = doc.Bookmarks.Item(Bookmark).Range;
            int start = r.Start;
            r.Text = text;
            int tail = doc.Content.End - (start + text.Length);
            // Von hinten nach vorn, weil jeder Link die folgenden Positionen verschiebt.
            int offset = text.Length;
            for (int i = entries.Count - 1; i >= 0; i--)
            {
                var e = entries[i];
                offset -= e.Text.Length;
                int at = e.LinkUrl == null ? -1 : e.Text.LastIndexOf(e.LinkText, StringComparison.Ordinal);
                if (at >= 0)
                {
                    dynamic h = doc.Hyperlinks.Add(doc.Range(start + offset + at, start + offset + at + e.LinkText.Length), e.LinkUrl);
                    h.Range.Font.Color = -16777216;   // automatisch, wie im Leitfaden ohne Linkfarbe
                    h.Range.Font.Underline = 0;
                }
                offset--;
            }
            doc.Bookmarks.Add(Bookmark, doc.Range(start, doc.Content.End - tail));
            d.BibText = text;
        }

        /// <summary>Fasst alles zu einem Rückgängig-Schritt zusammen; die Überarbeitungsverfolgung pausiert dabei.</summary>
        void Change(string name, Action action)
        {
            dynamic doc = Doc;
            bool track = doc.TrackRevisions, undo = false;
            try { app.UndoRecord.StartCustomRecord(name); undo = true; } catch (Exception) { }
            app.ScreenUpdating = false;
            try
            {
                if (track) doc.TrackRevisions = false;
                action();
            }
            finally
            {
                if (track) doc.TrackRevisions = true;
                app.ScreenUpdating = true;
                if (undo) app.UndoRecord.EndCustomRecord();
            }
        }
    }
}
