using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;

namespace HSZitat
{
    /// <summary>
    /// Zitierregeln nach "Leitfaden zur Erstellung einer wissenschaftlichen Arbeit", 8. Auflage,
    /// Kapitel 3.3.5 bis 3.3.7. Reine Textlogik ohne Word.
    /// </summary>
    public class Style
    {
        const string NB = "\u00A0";                 // geschütztes Leerzeichen
        const string Dash = NB + "\u2013" + NB;     // Gedankenstrich mit geschützten Leerzeichen
        static readonly CompareInfo German = CultureInfo.GetCultureInfo("de-DE").CompareInfo;

        readonly Dictionary<string, Source> sources;
        readonly Dictionary<string, string> suffix = new Dictionary<string, string>();

        /// <param name="cited">Alle in der Arbeit zitierten Quellen; daraus ergeben sich a, b, c.</param>
        public Style(IEnumerable<Source> cited)
        {
            sources = cited.GroupBy(s => s.Id).ToDictionary(g => g.Key, g => g.First());
            foreach (var g in Sorted().GroupBy(s => Upper(ShortName(s)) + "|" + Year(s)).Where(g => g.Count() > 1))
            {
                int n = 0;
                foreach (var s in g) suffix[s.Id] = Letters(n++);
            }
        }

        static string Letters(int n)
        {
            string r = "";
            for (n++; n > 0; n = (n - 1) / 26) r = (char)('a' + (n - 1) % 26) + r;
            return r;
        }

        // ---------- Namen und Jahr ----------

        public class Person { public string Last, First; public bool Plain; }

        /// <summary>Eine Person pro Zeile als "Nachname, Vorname"; ohne Komma gilt die Zeile als Institution.</summary>
        public static List<Person> Persons(string text)
        {
            var r = new List<Person>();
            foreach (var line in (text ?? "").Split('\n', ';'))
            {
                string t = line.Trim();
                if (t == "") continue;
                int c = t.IndexOf(',');
                r.Add(c < 0 ? new Person { Last = t, First = "", Plain = true }
                            : new Person { Last = t.Substring(0, c).Trim(), First = t.Substring(c + 1).Trim() });
            }
            return r;
        }

        static List<Person> Creators(Source s)
        {
            if (s.Type == "law") return new List<Person> { new Person { Last = s["short"], First = "", Plain = true } };
            var p = Persons(s["authors"]);
            if (p.Count == 0 && s["institution"] != "") p.Add(new Person { Last = s["institution"], First = "", Plain = true });
            if (p.Count == 0) p.Add(new Person { Last = "[Autor fehlt]", First = "", Plain = true });
            return p;
        }

        public static string Initials(string first)
        {
            var words = first.Replace(".", ". ").Split(new[] { ' ', '\u00A0' }, StringSplitOptions.RemoveEmptyEntries);
            return string.Join(NB, words.Select(w =>
                string.Join("-", w.Split('-').Where(x => x.Trim('.') != "").Select(x => char.ToUpper(x[0], German_()) + "."))).Where(x => x != ""));
        }
        static CultureInfo German_() { return CultureInfo.GetCultureInfo("de-DE"); }

        public static string Upper(string s) { return s.Replace("ß", "SS").ToUpper(German_()); }

        static string FullName(Person p, bool upper)
        {
            string last = upper ? Upper(p.Last) : p.Last, ini = Initials(p.First);
            return ini == "" ? last : last + "," + NB + ini;
        }

        /// <summary>Kurzname im Text: A / A und B / A et al.</summary>
        static string ShortName(Source s)
        {
            var c = Creators(s);
            if (c.Count == 1) return c[0].Last;
            if (c.Count == 2) return c[0].Last + " und " + c[1].Last;
            return c[0].Last + " et" + NB + "al.";
        }

        static string ShortName(Source s, bool upper)
        {
            if (!upper || s.Type == "law") return ShortName(s);   // Gesetze behalten ihre Schreibweise (DüV)
            var c = Creators(s);
            if (c.Count == 1) return Upper(c[0].Last);
            if (c.Count == 2) return Upper(c[0].Last) + " und " + Upper(c[1].Last);
            return Upper(c[0].Last) + " et" + NB + "al.";
        }

        static string Year(Source s)
        {
            string y = s["year"];
            return y == "" || Regex.IsMatch(y, @"^(o\.?\s*J\.?|n\.?\s*d\.?)$", RegexOptions.IgnoreCase) ? "o." + NB + "J." : y;
        }

        string YearSuffixed(Source s) { string x; return Year(s) + (suffix.TryGetValue(s.Id, out x) ? x : ""); }

        /// <summary>Alle Nachnamen für Listen und Dateinamen.</summary>
        public static string Who(Source s)
        {
            if (s.Type == "law") return s["short"];
            var p = Persons(s["authors"]);
            return p.Count == 0 ? s["institution"] : string.Join(", ", p.Select(x => x.Last));
        }
        public static string Label(Source s) { return Who(s) + " (" + (s["year"] == "" ? "o. J." : s["year"]) + "): " + s["title"].Replace("\n", " "); }

        // ---------- Sortierung ----------

        static int CompareText(string a, string b)
        {
            int c = German.Compare(a, b, CompareOptions.IgnoreCase);
            return c != 0 ? c : string.CompareOrdinal(a, b);
        }

        /// <summary>Alphabetisch nach Personen, dann chronologisch (älteste zuerst), dann nach Titel.</summary>
        public static int Compare(Source a, Source b)
        {
            var x = Creators(a); var y = Creators(b);
            for (int i = 0; i < Math.Min(x.Count, y.Count); i++)
            {
                int c = CompareText(Upper(x[i].Last), Upper(y[i].Last));
                if (c == 0) c = CompareText(Initials(x[i].First), Initials(y[i].First));
                if (c != 0) return c;
            }
            int d = x.Count.CompareTo(y.Count);
            if (d == 0) d = YearKey(a).CompareTo(YearKey(b));
            if (d == 0) d = CompareText(a["title"], b["title"]);
            return d != 0 ? d : string.CompareOrdinal(a.Id, b.Id);
        }

        static int YearKey(Source s) { var m = Regex.Match(Year(s), @"\d{4}"); return m.Success ? int.Parse(m.Value) : 9999; }

        public List<Source> Sorted()
        {
            var l = sources.Values.ToList();
            l.Sort(Compare);
            return l;
        }

        // ---------- Kurzbeleg ----------

        /// <summary>"13" wird "S. 13", "35-37" wird "S. 35 – 37"; anderes (z. B. "Kap. 3") bleibt.</summary>
        public static string Pages(string p)
        {
            p = (p ?? "").Trim();
            if (p == "") return "";
            p = Regex.Replace(p, @"^S\.\s*(?=\d)", "");
            return Regex.IsMatch(p, @"^\d") ? "S." + NB + PageRange(p) : Protect(p);
        }

        static string PageRange(string p) { return Regex.Replace(p.Trim(), @"(?<=\w)\s*[-\u2013\u2014]+\s*(?=\w)", Dash); }

        IEnumerable<CiteItem> Known(Citation c)
        {
            return c.Items.Where(i => sources.ContainsKey(i.SourceId))
                .OrderBy(i => sources[Lead(i)], Comparer<Source>.Create(Compare));
        }

        string Lead(CiteItem i) { return HasOriginal(i) ? i.OriginalId : i.SourceId; }
        bool HasOriginal(CiteItem i) { return !string.IsNullOrEmpty(i.OriginalId) && sources.ContainsKey(i.OriginalId); }

        public string InText(Citation c, bool showPages)
        {
            var items = Known(c).ToList();
            if (items.Count == 0) return "[Quelle fehlt]";
            var parts = items.Select(i =>
            {
                string t = Ref(sources[i.SourceId], c.Narrative, true, showPages ? Pages(i.Pages) : "");
                return HasOriginal(i) ? Ref(sources[i.OriginalId], c.Narrative, true, "") + " zitiert nach " + t : t;
            });
            string body = Join(c.Prefix, string.Join(", ", parts));
            return c.Narrative ? body : "(" + body + ")";
        }

        string Ref(Source s, bool yearInBrackets, bool upper, string pages)
        {
            string p = pages == "" ? "" : ", " + pages, n = ShortName(s, upper);
            return yearInBrackets ? n + " (" + YearSuffixed(s) + p + ")" : n + " " + YearSuffixed(s) + p;
        }

        static string Join(string prefix, string body)
        {
            prefix = (prefix ?? "").Trim();
            return prefix == "" ? body : prefix + " " + body;
        }

        /// <param name="previous">Beleg der unmittelbar vorhergehenden Fußnote oder null.</param>
        public string InFootnote(Citation c, Citation previous)
        {
            var items = Known(c).ToList();
            if (items.Count == 0) return "[Quelle fehlt]";
            if (previous != null && items.Count == 1 && !HasOriginal(items[0]))
            {
                var prev = Known(previous).ToList();
                // Ohne eigene Seitenzahl wäre "ebd." nach einem Beleg mit Seitenzahl missverständlich.
                if (prev.Count == 1 && !HasOriginal(prev[0]) && prev[0].SourceId == items[0].SourceId
                    && (Pages(items[0].Pages) != "" || Pages(prev[0].Pages) == ""))
                {
                    string p = Pages(items[0].Pages);
                    return Join(c.Prefix, "ebd." + (p == "" ? "" : ", " + p));
                }
            }
            var parts = items.Select(i =>
            {
                string p = Pages(i.Pages), t = Ref(sources[i.SourceId], true, false, "") + (p == "" ? "" : ", " + p);
                return HasOriginal(i) ? Ref(sources[i.OriginalId], true, false, "") + " zitiert nach " + t : t;
            });
            return Join(c.Prefix, string.Join(", ", parts));
        }

        // ---------- Literaturverzeichnis ----------

        public class Entry { public string Text, LinkText, LinkUrl; }

        public List<Entry> Bibliography() { return Sorted().Select(Format).ToList(); }

        public Entry Format(Source s)
        {
            var e = new Entry();
            var sb = new StringBuilder();
            sb.Append(string.Join(", ", Creators(s).Select(p => FullName(p, s.Type != "law"))))
              .Append(" (").Append(YearSuffixed(s)).Append("): ");
            string title = s["title"].Replace("\r", "").Replace("\n", " ");
            string pub = s["place"] != "" && s["publisher"] != "" ? s["place"] + ": " + s["publisher"] : s["place"] + s["publisher"];
            var o = new List<string>();   // Teile, die jeweils mit einem Punkt enden
            switch (s.Type)
            {
                case "article":
                    o.Add(title);
                    o.Add(Comma((s["journal"] + " " + s["volume"]).Trim(), PageRange(s["pages"])));
                    if (s["doi"] == "" && s["url"] != "") o.Add(Url(s, e));
                    break;
                case "chapter":
                    o.Add(title);
                    o.Add("In: " + string.Join(", ", Persons(s["editors"]).Select(p => FullName(p, false)))
                        + " (Hrsg.) „" + s["booktitle"].Replace("\n", " ") + "“");
                    o.Add(Comma(pub, PageRange(s["pages"])));
                    break;
                case "web": o.Add(title); o.Add(Url(s, e)); break;
                case "av":
                    string pd = s["published"] == "" ? "" : " (veröffentlicht am " + s["published"] + ")";
                    if (s["series"] != "") { o.Add(title); o.Add("In: " + s["series"] + pd); } else o.Add(title + pd);
                    o.Add(Url(s, e));
                    break;
                case "thesis": o.Add(title); o.Add(Comma("Dissertation", s["university"])); o.Add(pub); break;
                case "report":
                    o.Add(title);
                    o.Add(Comma(s["series"], s["number"], s["university"], IdNumber(s["isbn"], "ISSN")));
                    break;
                case "law":
                    o.Add(title + (s["date"] == "" ? "" : " vom " + s["date"]));
                    o.Add(Comma(s["gazette"], s["amended"].Replace("\n", " ")));
                    break;
                case "norm":
                    // Laut Leitfaden folgt nach dem Doppelpunkt der Normnummer kein Leerzeichen.
                    o.Add(Comma(Regex.Replace(s["number"], @":\s+(?=\d)", ":"), title)); o.Add(pub);
                    break;
                case "patent": o.Add(title); o.Add(s["number"]); break;
                case "personal":
                    o.Add(title);
                    if (s["place"] != "") o.Add(Comma(s["kind"], s["place"] + (s["organisation"] == "" ? "" : ": " + s["organisation"])));
                    else { o.Add(s["kind"]); o.Add(s["organisation"]); }
                    break;
                case "book": o.Add(title); o.Add(s["edition"]); o.Add(Comma(pub, IdNumber(s["isbn"], "ISBN"))); break;
                default: o.Add(title); break;
            }
            if (s["doi"] != "" && SourceTypes.Get(s.Type).Fields.Any(f => f.Key == "doi")) o.Add(Pid(s["doi"], e));
            sb.Append(string.Join(" ", o.Where(x => !string.IsNullOrWhiteSpace(x)).Select(Stop)));
            e.Text = Protect(sb.ToString().Trim());
            return e;
        }

        static string Comma(params string[] p) { return string.Join(", ", p.Where(x => x != "")); }

        static string Stop(string s)
        {
            s = s.Trim();
            return Regex.IsMatch(s, @"[.?!][“""']?$") && !s.EndsWith(".“") ? s : s + ".";
        }

        static string IdNumber(string v, string label) { return v == "" || Regex.IsMatch(v, "^IS[SB]N") ? v : label + " " + v; }

        static string Url(Source s, Entry e)
        {
            string u = s["url"];
            if (u == "") return "";
            e.LinkText = u;
            e.LinkUrl = Regex.IsMatch(u, @"^[a-z][a-z0-9+.-]*:", RegexOptions.IgnoreCase) ? u : "https://" + u;
            string a = Regex.Replace(s["accessed"], @"^Zugriff( am)?:?\s*", "", RegexOptions.IgnoreCase);
            return u + (a == "" ? "" : " (Zugriff am " + a + ")");
        }

        static string Pid(string v, Entry e)
        {
            string doi = Regex.Replace(v, @"^(https?://(dx\.)?doi\.org/|doi:\s*)", "", RegexOptions.IgnoreCase).Trim().TrimEnd('.');
            if (doi.StartsWith("10.")) { e.LinkText = doi; e.LinkUrl = "https://doi.org/" + doi; return "DOI: " + doi; }
            e.LinkText = v;
            if (v.StartsWith("urn:nbn:", StringComparison.OrdinalIgnoreCase)) { e.LinkUrl = "https://nbn-resolving.org/" + v; return v; }
            e.LinkUrl = Regex.IsMatch(v, "^https?://") ? v : "https://" + v;
            return v;
        }

        /// <summary>Geschützte Leerzeichen bei Gedankenstrichen, §, S. und Abs.</summary>
        static string Protect(string s)
        {
            s = Regex.Replace(s, @" \u2013 ", Dash);
            return Regex.Replace(s, @"(?<=(^|[\s(])(§§?|Art\.|Abs\.|S\.)) (?=\d)", NB);
        }
    }
}
