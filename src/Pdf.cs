using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Net;
using System.Text;
using System.Text.RegularExpressions;
using UglyToad.PdfPig;

namespace HSZitat
{
    /// <summary>PDF-Dateien der Sammlung. Neue Dateien kommen als Kopie nach "PDFs"; gespeichert wird der Pfad relativ zum Sammlungsordner.</summary>
    public class PdfStore
    {
        public string Root { get; set; }
        public PdfStore(string root) { Root = root; }
        public string Folder { get { return Path.Combine(Root, "PDFs"); } }

        public string PathOf(Source s) { return s.Pdf == "" ? "" : Path.Combine(Root, s.Pdf.Replace('/', Path.DirectorySeparatorChar)); }

        /// <summary>Relativer Pfad, wenn die Datei schon im Sammlungsordner liegt, sonst null.</summary>
        public string Relative(string file)
        {
            string root = Path.GetFullPath(Root).TrimEnd(Path.DirectorySeparatorChar) + Path.DirectorySeparatorChar, f = Path.GetFullPath(file);
            return f.StartsWith(root, StringComparison.OrdinalIgnoreCase) ? f.Substring(root.Length).Replace(Path.DirectorySeparatorChar, '/') : null;
        }

        /// <summary>PDFs im Sammlungsordner, die noch zu keiner Quelle gehören.</summary>
        public List<string> Unassigned(Library lib)
        {
            if (!Directory.Exists(Root)) return new List<string>();
            var used = new HashSet<string>(lib.Sources.Select(s => s.Pdf), StringComparer.OrdinalIgnoreCase);
            return Directory.GetFiles(Root, "*.pdf", SearchOption.AllDirectories).Where(f => !used.Contains(Relative(f))).ToList();
        }

        /// <summary>Kopiert die PDFs der Sammlung in einen neuen Ordner. Vorhandene Dateien bleiben unberührt.</summary>
        public void CopyTo(PdfStore target, IEnumerable<Source> sources)
        {
            foreach (var s in sources.Where(s => s.Pdf != "" && File.Exists(PathOf(s)) && !File.Exists(target.PathOf(s))))
            {
                Directory.CreateDirectory(Path.GetDirectoryName(target.PathOf(s)));
                File.Copy(PathOf(s), target.PathOf(s));
            }
        }

        /// <summary>Trägt die Datei bei der Quelle ein und kopiert sie vorher unter sprechendem Namen in den Sammlungsordner, falls sie woanders liegt.</summary>
        public void Attach(Source s, string file)
        {
            string here = Relative(file);
            if (here != null) { s.Pdf = here; return; }
            Directory.CreateDirectory(Folder);
            string who = Style.Who(s);
            if (who.Count(c => c == ',') > 1) who = who.Substring(0, who.IndexOf(',')) + " et al";
            string name = Regex.Replace((who + " " + s["year"] + " - " + s["title"]).Trim(' ', '-'), "[\\\\/:*?\"<>|\\x00-\\x1f]+", " ");
            name = Regex.Replace(name, @"\s+", " ");
            if (name.Length > 90) name = name.Substring(0, 90);
            name = name.Trim(' ', '.');
            if (name == "") name = "Quelle";
            string target = name + ".pdf";
            for (int n = 2; File.Exists(Path.Combine(Folder, target)); n++) target = name + " (" + n + ").pdf";
            File.Copy(file, Path.Combine(Folder, target));
            s.Pdf = "PDFs/" + target;
        }
    }

    public enum PdfResult { Found, Unsure, Manual, Existing, Failed }

    public class PdfOutcome { public string File; public PdfResult Result; public Source Source; public bool Offline; public string Error; }

    /// <summary>Liest eine PDF und sucht dazu die Quellenangaben bei Crossref.</summary>
    public static class PdfImport
    {
        public class Info { public string Text = "", Title = "", Authors = "", Year = ""; public List<string> Dois = new List<string>(); }

        public static Info Read(string file)
        {
            var info = new Info();
            using (var doc = PdfDocument.Open(file))
            {
                var found = new List<string>();
                try { UglyToad.PdfPig.Content.XmpMetadata x; if (doc.TryGetXmpMetadata(out x)) found.AddRange(Dois(x.GetXDocument().ToString())); } catch (Exception) { }
                var text = new StringBuilder();
                for (int i = 1; i <= Math.Min(3, doc.NumberOfPages); i++)
                {
                    var page = doc.GetPage(i);
                    var words = page.GetWords().ToList();
                    string t = string.Join(" ", words.Select(w => w.Text));
                    text.Append(t).Append(' ');
                    found.AddRange(Dois(t));
                    if (i == 1) info.Title = BiggestText(words);
                }
                info.Text = text.ToString();
                info.Dois = found.Distinct(StringComparer.OrdinalIgnoreCase).Take(6).ToList();
                string mt = (doc.Information.Title ?? "").Trim(), ma = (doc.Information.Author ?? "").Trim();
                // Titel aus den Dateieigenschaften nur, wenn er auch auf den ersten Seiten steht (oft steht dort "Microsoft Word - ...").
                if (mt.Length > 10 && Flat(info.Text).Contains(Flat(mt))) info.Title = mt;
                if (ma != "" && Regex.IsMatch(ma, @"^[\p{L} .,\-]+$") && ma.Contains(" ")) info.Authors = AuthorLines(ma);
                info.Year = Regex.Match(info.Text.Substring(0, Math.Min(3000, info.Text.Length)), @"\b(19[5-9]\d|20[0-4]\d)\b").Value;
            }
            return info;
        }

        static IEnumerable<string> Dois(string t)
        {
            return Regex.Matches(t, @"10\.\d{4,9}/[^\s""<>]+").Cast<Match>().Select(m => Importer.CleanDoi(m.Value)).Where(d => d != "");
        }

        static string AuthorLines(string a)
        {
            // "Nachname, V." ist mehrdeutig; nur "Vorname Nachname, Vorname Nachname" sicher zerlegen.
            var parts = Regex.Split(a, @"\s*(?:,|\band\b|\bund\b)\s*").Where(p => p != "").ToList();
            if (parts.Any(p => !p.Contains(" "))) return "";
            return string.Join("\n", parts.Select(p => p.Substring(p.LastIndexOf(' ') + 1) + ", " + p.Substring(0, p.LastIndexOf(' '))));
        }

        /// <summary>Der größte zusammenhängende Text der ersten Seite ist fast immer der Titel.</summary>
        static string BiggestText(List<UglyToad.PdfPig.Content.Word> words)
        {
            foreach (var g in words.Where(w => w.Letters.Count > 0 && w.Letters[0].PointSize > 0).GroupBy(w => Math.Round(w.Letters[0].PointSize)).OrderByDescending(g => g.Key))
            {
                var l = g.Where(w => w.Text.Any(char.IsLetter) || w.Text.Any(char.IsDigit)).ToList();
                string t = string.Join(" ", l.OrderByDescending(w => Math.Round(w.Letters[0].StartBaseLine.Y / 3)).ThenBy(w => w.BoundingBox.Left).Select(w => w.Text));
                if (l.Count >= 2 && t.Count(char.IsLetter) >= 12) return t.Length > 300 ? "" : Regex.Replace(t, @"(?<=\p{Ll})- (?=\p{Ll})", "");
            }
            return "";
        }

        /// <summary>Nur Buchstaben und Ziffern, damit Umbrüche, Trennstriche und Akzente beim Vergleich nicht stören.</summary>
        static string Flat(string s)
        {
            return new string(s.Normalize(NormalizationForm.FormKD).Where(c => char.IsLetterOrDigit(c)).ToArray()).ToLowerInvariant();
        }

        static bool TitleInText(Source s, string flat)
        {
            string t = Flat(s["title"]);
            return t.Length >= 8 && flat.Contains(t);
        }

        static bool AuthorInText(Source s, string flat)
        {
            var p = Style.Persons(s["authors"]);
            return p.Count > 0 && flat.Contains(Flat(p[0].Last));
        }

        public static Source Lookup(Info info, out PdfResult result, out bool offline)
        {
            offline = false;
            string flat = Flat(info.Text);
            var candidates = new List<Source>();
            foreach (var d in info.Dois)
            {
                try
                {
                    var s = Importer.FromDoi(d);
                    // Eine DOI kann auch aus dem Literaturverzeichnis der PDF stammen. Deshalb muss der Titel vorkommen.
                    if (TitleInText(s, flat) && (s["authors"] == "" || AuthorInText(s, flat))) { result = PdfResult.Found; return s; }
                    candidates.Add(s);
                }
                catch (WebException e) { if (e.Response == null) { offline = true; break; } }
            }
            if (!offline && info.Title.Length >= 20)
            {
                try
                {
                    var hit = Importer.SearchTitle(info.Title).FirstOrDefault(s => Flat(s["title"]).Length >= 20 && TitleInText(s, flat) && AuthorInText(s, flat)
                        && (Flat(info.Title).Contains(Flat(s["title"])) || Flat(s["title"]).Contains(Flat(info.Title))));
                    // Gleicher Titel und Autor können auch eine andere Ausgabe sein, darum prüfen lassen.
                    if (hit != null) { hit.Check = true; result = PdfResult.Unsure; return hit; }
                }
                catch (WebException e) { offline = e.Response == null; }
            }
            if (candidates.Count == 1 && info.Dois.Count == 1) { candidates[0].Check = true; result = PdfResult.Unsure; return candidates[0]; }
            var m = new Source { Check = true };
            m["title"] = info.Title; m["authors"] = info.Authors; m["year"] = info.Year;
            if (offline && info.Dois.Count == 1) m["doi"] = info.Dois[0];
            result = PdfResult.Manual;
            return m;
        }

        public static PdfOutcome Run(string file, Library lib, PdfStore store)
        {
            var o = new PdfOutcome { File = file };
            try
            {
                Info info;
                try { info = Read(file); }
                catch (Exception e) { Log.Write(e); info = new Info(); }   // z. B. Kennwortschutz: trotzdem aufnehmen
                o.Source = Lookup(info, out o.Result, out o.Offline);
                if (o.Source["title"] == "") o.Source["title"] = Path.GetFileNameWithoutExtension(file);
                var old = lib.Duplicate(o.Source);
                if (old != null)
                {
                    o.Result = PdfResult.Existing;
                    o.Source = old.Clone();
                    if (old.Pdf != "" && File.Exists(store.PathOf(old))) return o;
                }
                store.Attach(o.Source, file);
                lib.Put(o.Source);
            }
            catch (Exception e) { Log.Write(e); o.Result = PdfResult.Failed; o.Error = e.Message; }
            return o;
        }
    }
}
