using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading;
using System.Web.Script.Serialization;

namespace HSZitat
{
    /// <summary>Eine Quelle: Typ plus frei benannte Felder (siehe SourceTypes).</summary>
    public class Source
    {
        public string Id = Guid.NewGuid().ToString("N").Substring(0, 12);
        public string Type = "article";
        public Dictionary<string, string> Fields = new Dictionary<string, string>();

        // Persönliche Angaben. Sie bleiben in der Bibliothek und gelangen nie in die Word-Datei.
        public string Note = "";
        public string Pdf = "";                            // Dateiname im PDF-Ordner
        public List<string> Folders = new List<string>();
        public bool Check;                                 // automatisch ausgelesen, noch nicht geprüft
        // Zum Zusammenführen, wenn zwei Geräte gleichzeitig geändert haben.
        public long Modified;
        public bool Deleted;

        public string this[string key]
        {
            get { string v; return Fields.TryGetValue(key, out v) && v != null ? v.Trim() : ""; }
            set { if (string.IsNullOrWhiteSpace(value)) Fields.Remove(key); else Fields[key] = value.Trim(); }
        }

        public Source Clone()
        {
            var s = ForDocument();
            s.Note = Note; s.Pdf = Pdf; s.Folders = new List<string>(Folders); s.Check = Check;
            return s;
        }

        public Source ForDocument() { return new Source { Id = Id, Type = Type, Fields = new Dictionary<string, string>(Fields) }; }
    }

    /// <summary>Eine Quelle innerhalb eines Belegs.</summary>
    public class CiteItem
    {
        public string SourceId;
        public string Pages = "";
        /// <summary>Id der Originalquelle bei "ORIGINAL zitiert nach SourceId", sonst leer.</summary>
        public string OriginalId = "";
    }

    public class Citation
    {
        public string Id = Guid.NewGuid().ToString("N").Substring(0, 12);
        public bool Footnote;
        /// <summary>true: MÜLLER (2003) im Satz; false: (MÜLLER 2003).</summary>
        public bool Narrative;
        public string Prefix = "";
        public List<CiteItem> Items = new List<CiteItem>();
    }

    public enum CiteStyle { Short = 0, ShortPages = 1, Footnote = 2 }

    public class FieldDef
    {
        public string Key, Label, Hint; public bool Required, Multi;
        public FieldDef(string key, string label, bool required = false, string hint = "", bool multi = false)
        { Key = key; Label = label; Required = required; Hint = hint; Multi = multi; }
    }

    public class SourceType
    {
        public string Key, Label; public FieldDef[] Fields;
        public SourceType(string key, string label, params FieldDef[] fields) { Key = key; Label = label; Fields = fields; }
        public override string ToString() { return Label; }
    }

    public static class SourceTypes
    {
        static FieldDef Authors(string label = "Autor/innen")
        { return new FieldDef("authors", label, false, "Eine Person pro Zeile: Nachname, Vorname", true); }
        static FieldDef Inst(string label = "oder Institution")
        { return new FieldDef("institution", label, false, "Nur ausfüllen, wenn keine Person genannt ist"); }
        static FieldDef Year() { return new FieldDef("year", "Jahr", false, "Leer lassen für „o. J.“"); }
        static FieldDef Title(string label = "Titel") { return new FieldDef("title", label, true, "", true); }

        public static readonly SourceType[] All =
        {
            new SourceType("article", "Zeitschriftenartikel (Journal)", Authors(), Inst(), Year(), Title(),
                new FieldDef("journal", "Zeitschrift", true), new FieldDef("volume", "Jahrgang", true, "z. B. 38"),
                new FieldDef("pages", "Seiten", true, "z. B. 50-52"),
                new FieldDef("doi", "DOI / URN / PURL", false, "Immer angeben, wenn vorhanden"),
                new FieldDef("url", "URL (nur ohne DOI)"), new FieldDef("accessed", "Zugriff am", false, "Wird mit dem heutigen Datum gefüllt, sobald du eine URL einträgst; änderbar")),
            new SourceType("book", "Buch / Monografie / Broschüre", Authors(), Inst(), Year(), Title(),
                new FieldDef("edition", "Auflage", false, "z. B. 3. Aufl. (im Leitfaden nicht vorgesehen)"),
                new FieldDef("place", "Verlagsort", true), new FieldDef("publisher", "Verlag", true),
                new FieldDef("isbn", "ISBN", false, "Nur bei wenig bekannten Werken"), new FieldDef("doi", "DOI / URN / PURL")),
            new SourceType("chapter", "Beitrag in Herausgeberband / Lehrbuch", Authors(), Inst(), Year(), Title("Titel des Beitrags"),
                new FieldDef("editors", "Herausgeber/innen", true, "Eine Person pro Zeile: Nachname, Vorname; Institution ohne Komma", true),
                new FieldDef("booktitle", "Titel des Bandes", true, "", true),
                new FieldDef("place", "Verlagsort", true), new FieldDef("publisher", "Verlag", true),
                new FieldDef("pages", "Seiten", true, "z. B. 317-338"), new FieldDef("doi", "DOI / URN / PURL")),
            new SourceType("web", "Internetquelle", Authors(), Inst("oder Urheber der Seite"), Year(), Title(),
                new FieldDef("url", "URL (genauer Pfad)", true), new FieldDef("accessed", "Zugriff am", true, "Heutiges Datum ist schon eingetragen; änderbar")),
            new SourceType("av", "Podcast / Video", Authors(), Inst(), Year(), Title(),
                new FieldDef("series", "Podcast / Reihe", false, "ggf. mit Folgennummer"),
                new FieldDef("published", "Veröffentlicht am", true, "z. B. 8.06.2021"),
                new FieldDef("url", "URL", true), new FieldDef("accessed", "Zugriff am", true, "Heutiges Datum ist schon eingetragen; änderbar")),
            new SourceType("thesis", "Dissertation", Authors(), Year(), Title(),
                new FieldDef("university", "Universität", true, "z. B. Humboldt-Universität Berlin"),
                new FieldDef("place", "Verlagsort", false, "Nur wenn im Verlag erschienen"), new FieldDef("publisher", "Verlag"),
                new FieldDef("doi", "DOI / URN / PURL")),
            new SourceType("report", "Hochschulschrift", Authors(), Inst(), Year(), Title(),
                new FieldDef("series", "Schriftenreihe"), new FieldDef("number", "Heft / Nummer", false, "z. B. Heft 16/1980"),
                new FieldDef("university", "Hochschule", true), new FieldDef("isbn", "ISSN oder ISBN", false, "z. B. ISSN 0175-8756"),
                new FieldDef("doi", "DOI / URN / PURL")),
            new SourceType("law", "Gesetz / Verordnung", new FieldDef("short", "Abkürzung", true, "z. B. DüMV"),
                new FieldDef("year", "Jahr", true, "Jahr der letzten Änderung"),
                new FieldDef("title", "Vollständiger Titel", true, "", true),
                new FieldDef("date", "Beschlossen am", true, "z. B. 5. Dezember 2012"),
                new FieldDef("gazette", "Fundstelle", true, "z. B. BGBl. I S. 2482"),
                new FieldDef("amended", "Letzte Änderung", false, "z. B. zuletzt geändert durch Artikel 1 der Verordnung vom 27. Mai 2015. BGBl. I S. 886", true)),
            new SourceType("norm", "Norm (DIN, ISO …)", new FieldDef("institution", "Normungsinstitut", true, "z. B. DIN"), Year(),
                new FieldDef("number", "Normnummer", true, "z. B. DIN 69901-1:2009-01"), Title("Normbezeichnung"),
                new FieldDef("place", "Verlagsort", true), new FieldDef("publisher", "Verlag", true)),
            new SourceType("patent", "Patent", Authors("Erfinder/innen"), Inst(), Year(), Title(),
                new FieldDef("number", "Patentstelle und Nummer", true, "z. B. US patent 8449938 B2")),
            new SourceType("personal", "Persönliche Mitteilung / Vortrag", Authors("Name"), Inst(), Year(),
                new FieldDef("title", "Titel (z. B. des Vortrags)", false, "", true),
                new FieldDef("kind", "Art und Datum", true, "z. B. E-Mail vom 23. Februar 2013"),
                new FieldDef("place", "Ort"), new FieldDef("organisation", "Organisation", true)),
            new SourceType("other", "Sonstiges (freie Angabe)", Authors(), Inst(), Year(), Title("Angabe nach dem Jahr")),
        };

        public static SourceType Get(string key) { return All.FirstOrDefault(t => t.Key == key) ?? All[All.Length - 1]; }

        /// <summary>Beschriftungen fehlender Pflichtangaben.</summary>
        public static List<string> Missing(Source s)
        {
            var type = Get(s.Type);
            var m = type.Fields.Where(f => f.Required && s[f.Key] == "").Select(f => f.Label).ToList();
            if (type.Fields.Any(f => f.Key == "authors") && s["authors"] == "" && s["institution"] == "")
                m.Insert(0, "Autor/in oder Institution");
            return m;
        }
    }

    public static class Json
    {
        static JavaScriptSerializer New() { return new JavaScriptSerializer { MaxJsonLength = int.MaxValue, RecursionLimit = 100 }; }
        public static string Write(object o) { return New().Serialize(o); }
        public static T Read<T>(string s) { return New().Deserialize<T>(s); }
        public static object ReadAny(string s) { return New().DeserializeObject(s); }
    }

    /// <summary>
    /// Quellensammlung als JSON-Datei. App und Word dürfen gleichzeitig offen sein: Jede Änderung liest unter einer Sperre
    /// erst den aktuellen Stand und schreibt ihn dann zurück. Liegt die Datei in einem synchronisierten Ordner (OneDrive, Teams)
    /// und haben zwei Geräte gleichzeitig geändert, legt OneDrive eine Kopie "bibliothek-GERÄT.json" an; sie wird hier eingearbeitet.
    /// </summary>
    public class Library
    {
        public const string FileName = "bibliothek.json";
        public List<Source> Sources { get; private set; }
        public string FilePath { get; private set; }
        readonly string backup;
        bool mustExist;
        List<Source> all = new List<Source>();   // einschließlich der als gelöscht markierten
        DateTime stamp;

        /// <param name="mustExist">Fehlt die Datei, ist das ein Fehler (Ordner nicht synchronisiert) und keine leere Sammlung.</param>
        /// <param name="backup">Wohin der vorige Stand gesichert wird; ohne Angabe daneben als .bak.</param>
        public Library(string path, bool mustExist = false, string backup = null)
        {
            FilePath = path; this.mustExist = mustExist; this.backup = backup ?? path + ".bak";
            Locked(Read);
        }

        List<string> Conflicts()
        {
            string dir = Path.GetDirectoryName(FilePath);
            if (!Directory.Exists(dir)) return new List<string>();
            return Directory.GetFiles(dir, "bibliothek*.json").Where(f => !string.Equals(Path.GetFileName(f), FileName, StringComparison.OrdinalIgnoreCase)
                && string.Equals(Path.GetFileName(FilePath), FileName, StringComparison.OrdinalIgnoreCase)).ToList();
        }

        static List<Source> Parse(string file) { return Json.Read<List<Source>>(File.ReadAllText(file, Encoding.UTF8)) ?? new List<Source>(); }

        void Read()
        {
            if (!File.Exists(FilePath))
            {
                if (mustExist) throw new UserError("Deine Quellensammlung wurde nicht gefunden:\n" + FilePath + "\n\nBitte prüfe, ob OneDrive läuft und den Ordner fertig synchronisiert hat.");
                Set(all); return;
            }
            var t = File.GetLastWriteTimeUtc(FilePath);
            List<Source> now;
            try { now = Parse(FilePath); }
            catch (ArgumentException e) { throw new UserError("Die Quellendatei ist beschädigt:\n" + FilePath + "\n\nDer vorige Stand liegt hier:\n" + backup + "\n\n" + e.Message); }
            catch (IOException e) { throw new UserError("Die Quellendatei ist gerade nicht lesbar:\n" + FilePath + "\n\n" + e.Message); }
            Set(now);
            stamp = t;
            foreach (var c in Conflicts())
            {
                List<Source> other;
                try { other = Parse(c); } catch (Exception e) { Log.Write(e); continue; }   // unlesbare Kopie nicht anfassen
                Write(Merge(all, other));
                File.Delete(c);
            }
        }

        void Set(List<Source> l) { all = l; Sources = l.Where(s => !s.Deleted).ToList(); }

        /// <summary>Vereint zwei Stände; bei gleicher Quelle gewinnt die spätere Änderung.</summary>
        public static List<Source> Merge(List<Source> a, List<Source> b)
        {
            var r = a.ToList();
            foreach (var s in b)
            {
                int i = r.FindIndex(x => x.Id == s.Id);
                if (i < 0) r.Add(s); else if (s.Modified > r[i].Modified) r[i] = s;
            }
            return r;
        }

        void Write(List<Source> next)
        {
            string dir = Path.GetDirectoryName(FilePath), tmp = FilePath + ".tmp";
            Directory.CreateDirectory(dir);
            Directory.CreateDirectory(Path.GetDirectoryName(backup));
            if (File.Exists(FilePath)) File.Copy(FilePath, backup, true);
            File.WriteAllText(tmp, Json.Write(next), new UTF8Encoding(false));
            for (int attempt = 1; ; attempt++)
            {
                try { if (File.Exists(FilePath)) File.Replace(tmp, FilePath, null); else File.Move(tmp, FilePath); break; }
                catch (IOException) { if (attempt == 10) throw; }   // OneDrive hält die Datei beim Hochladen kurz fest
                Thread.Sleep(300);
            }
            Set(next);
            stamp = File.GetLastWriteTimeUtc(FilePath);
        }

        void Locked(Action a)
        {
            using (var m = new Mutex(false, "HSZitat.Bibliothek"))
            {
                try { if (!m.WaitOne(10000)) throw new UserError("Die Quellen werden gerade von einem anderen Programm gespeichert. Bitte versuche es noch einmal."); }
                catch (AbandonedMutexException) { }
                try { a(); } finally { m.ReleaseMutex(); }
            }
        }

        /// <summary>Übernimmt Änderungen aus Word, der App oder von einem anderen Gerät. Liefert true, wenn es welche gab.</summary>
        public bool Refresh()
        {
            if (File.Exists(FilePath) ? File.GetLastWriteTimeUtc(FilePath) == stamp && Conflicts().Count == 0 : !mustExist) return false;
            Locked(Read);
            return true;
        }

        public void Update(Action<List<Source>> change)
        {
            Locked(() =>
            {
                Read();
                var before = new HashSet<Source>(Sources);
                var live = Sources.ToList();
                change(live);
                long now = DateTime.UtcNow.Ticks;
                foreach (var s in live) if (!before.Contains(s)) s.Modified = now;
                var ids = new HashSet<string>(live.Select(s => s.Id));
                // Gelöschte bleiben als leere Markierung stehen, sonst brächte ein anderes Gerät sie zurück.
                live.AddRange(all.Where(s => !ids.Contains(s.Id)).Select(s => s.Deleted ? s : new Source { Id = s.Id, Deleted = true, Modified = now }));
                Write(live);
            });
        }

        /// <summary>Zieht in eine andere Datei um. Gibt es dort schon eine Sammlung, werden beide vereint. Die alte Datei bleibt liegen.</summary>
        public void MoveTo(string path)
        {
            Locked(() =>
            {
                Read();
                var mine = all; string old = FilePath; bool oldMust = mustExist;
                try
                {
                    FilePath = path; mustExist = false;
                    if (File.Exists(path)) Read(); else all = new List<Source>();
                    Write(Merge(all, mine));
                    mustExist = true;
                }
                catch (Exception) { FilePath = old; mustExist = oldMust; Set(mine); throw; }
            });
        }

        public Source Find(string id) { return Sources.FirstOrDefault(s => s.Id == id); }

        public void Put(params Source[] items)
        {
            Update(l =>
            {
                foreach (var s in items)
                {
                    int i = l.FindIndex(x => x.Id == s.Id);
                    if (i >= 0) l[i] = s; else l.Add(s);
                }
            });
        }

        public void Remove(params string[] ids) { Update(l => l.RemoveAll(s => ids.Contains(s.Id))); }

        /// <summary>Eine schon vorhandene Quelle mit gleicher DOI oder gleichem Titel, Jahr und Urheber, sonst null.</summary>
        public Source Duplicate(Source b)
        {
            return Sources.FirstOrDefault(a => a["doi"] != "" && string.Equals(a["doi"], b["doi"], StringComparison.OrdinalIgnoreCase)
                || a["title"] != "" && a["year"] == b["year"] && string.Equals(a["title"], b["title"], StringComparison.OrdinalIgnoreCase) && Style.Who(a) == Style.Who(b));
        }
    }

    /// <summary>Speicherort der Sammlung, je Gerät unter %APPDATA%\HSZitat gemerkt.</summary>
    public static class Settings
    {
        public class Data { public string Folder = "", UpdateSource; }

        public static string LocalFolder { get { return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "HSZitat"); } }
        static string SettingsFile { get { return Path.Combine(LocalFolder, "einstellungen.json"); } }

        /// <summary>Selbst gewählter Ordner (z. B. ein synchronisierter Teams-Ordner) oder leer.</summary>
        public static string Folder
        {
            get { return Load().Folder ?? ""; }
            set { var d = Load(); d.Folder = value; Directory.CreateDirectory(LocalFolder); File.WriteAllText(SettingsFile, Json.Write(d)); }
        }

        /// <summary>Ablageort der Updates; in einstellungen.json überschreibbar.</summary>
        public static string UpdateSource { get { return Load().UpdateSource ?? Updater.DefaultSource; } }

        static Data Load() { return File.Exists(SettingsFile) ? Json.Read<Data>(File.ReadAllText(SettingsFile)) ?? new Data() : new Data(); }

        public static string LibraryPath { get { string f = Folder; return Path.Combine(f == "" ? LocalFolder : f, Library.FileName); } }
        public static string PdfRoot { get { string f = Folder; return f == "" ? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments), "HS-Zitat") : f; } }
        public static Library OpenLibrary() { return new Library(LibraryPath, Folder != "", Path.Combine(LocalFolder, "bibliothek.json.bak")); }
    }

    public class UserError : Exception { public UserError(string m) : base(m) { } }

    public static class Log
    {
        public static string FilePath { get { return Path.Combine(Settings.LocalFolder, "fehler.log"); } }
        public static void Write(Exception e)
        {
            try { Directory.CreateDirectory(Path.GetDirectoryName(FilePath)); File.AppendAllText(FilePath, DateTime.Now + "\r\n" + e + "\r\n\r\n"); } catch (Exception) { }
        }
    }
}
