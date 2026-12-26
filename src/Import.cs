using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Net;
using System.Text;
using System.Text.RegularExpressions;

namespace HSZitat
{
    /// <summary>Import aus Crossref (DOI), BibTeX und RIS.</summary>
    public static class Importer
    {
        /// <summary>Heutiges Datum in der Schreibweise des Leitfadens, z. B. "12. Okt. 2021".</summary>
        public static string Today() { return DateText(DateTime.Now); }

        static string DateText(DateTime d)
        {
            string[] m = { "Jan.", "Feb.", "März", "Apr.", "Mai", "Juni", "Juli", "Aug.", "Sept.", "Okt.", "Nov.", "Dez." };
            return d.Day + ". " + m[d.Month - 1] + " " + d.Year;
        }

        /// <summary>Zugriffsdatum aus einer Importdatei (2021-10-12 oder 2021/10/12/); ohne Angabe gilt der heutige Tag.</summary>
        static string Accessed(string v)
        {
            var m = Regex.Match(v, @"^(\d{4})[-/](\d{1,2})[-/](\d{1,2})");
            DateTime d;
            if (m.Success && DateTime.TryParseExact(m.Groups[1].Value + "-" + m.Groups[2].Value + "-" + m.Groups[3].Value, "yyyy-M-d", CultureInfo.InvariantCulture, DateTimeStyles.None, out d)) return DateText(d);
            return v.Trim('/', ' ') == "" ? Today() : v.Trim('/', ' ');
        }

        // ---------- DOI ----------

        public static string CleanDoi(string s)
        {
            var m = Regex.Match(s ?? "", @"10\.\d{4,9}/[^\s""<>]+");
            string d = m.Success ? m.Value.TrimEnd('.', ',', ';', ':') : "";
            // Schließende Klammer gehört nur zur DOI, wenn sie darin auch geöffnet wurde.
            while (d.EndsWith("]") && !d.Contains("[") || d.EndsWith(")") && d.Count(c => c == ')') > d.Count(c => c == '(')) d = d.Substring(0, d.Length - 1).TrimEnd('.', ',', ';');
            return d;
        }

        public static Source FromDoi(string doi)
        {
            return ParseCrossref(Get("https://api.crossref.org/works/" + Uri.EscapeDataString(doi)));
        }

        /// <summary>Die besten Treffer zu einem Titel. Ob einer passt, muss der Aufrufer prüfen.</summary>
        public static List<Source> SearchTitle(string title)
        {
            var root = (Dictionary<string, object>)Json.ReadAny(Get("https://api.crossref.org/works?rows=5&filter=type:journal-article,type:book,type:monograph,type:book-chapter,type:proceedings-article&query.bibliographic=" + Uri.EscapeDataString(title)));
            return ((object[])((Dictionary<string, object>)root["message"])["items"]).Cast<Dictionary<string, object>>().Select(FromMessage).ToList();
        }

        static string Get(string url)
        {
            ServicePointManager.SecurityProtocol |= (SecurityProtocolType)3072;   // TLS 1.2
            for (int attempt = 1; ; attempt++)
                using (var w = new TimedClient { Encoding = Encoding.UTF8 })
                {
                    w.Headers["User-Agent"] = "HSZitat/1.1";
                    try { return w.DownloadString(url); }
                    catch (WebException e)
                    {
                        var r = e.Response as HttpWebResponse;
                        if (r == null || (int)r.StatusCode != 429 || attempt == 4) throw;   // 429: zu viele Anfragen, kurz warten
                    }
                    System.Threading.Thread.Sleep(1500 * attempt);
                }
        }

        class TimedClient : WebClient
        {
            protected override WebRequest GetWebRequest(Uri u) { var r = base.GetWebRequest(u); r.Timeout = 15000; return r; }
        }

        public static Source ParseCrossref(string json)
        {
            return FromMessage((Dictionary<string, object>)((Dictionary<string, object>)Json.ReadAny(json))["message"]);
        }

        static Source FromMessage(Dictionary<string, object> m)
        {
            Func<string, string> str = k =>
            {
                object v; if (!m.TryGetValue(k, out v) || v == null) return "";
                var a = v as object[];
                return Plain(a != null ? (a.Length > 0 ? Convert.ToString(a[0]) : "") : Convert.ToString(v, CultureInfo.InvariantCulture));
            };
            Func<string, string> people = k =>
            {
                object v; if (!m.TryGetValue(k, out v) || !(v is object[])) return "";
                return string.Join("\n", ((object[])v).OfType<Dictionary<string, object>>().Select(p =>
                    p.ContainsKey("family") ? p["family"] + (p.ContainsKey("given") ? ", " + p["given"] : ",") : p.ContainsKey("name") ? (string)p["name"] : "")
                    .Where(x => x != ""));
            };
            var s = new Source();
            string t = str("type");
            s.Type = t == "book-chapter" || t == "proceedings-article" ? "chapter"
                : t == "book" || t == "monograph" || t == "edited-book" || t == "reference-book" ? "book"
                : t == "dissertation" ? "thesis" : "article";
            s["authors"] = people("author");
            string title = str("title"), sub = str("subtitle");
            s["title"] = sub != "" && title.IndexOf(sub, StringComparison.OrdinalIgnoreCase) < 0 ? title + ". " + sub : title;
            // Jahr der gedruckten Ausgabe geht vor, sonst früheste Veröffentlichung.
            foreach (var k in new[] { "published-print", "issued", "published-online" })
            {
                object v; if (s["year"] != "" || !m.TryGetValue(k, out v)) continue;
                var dp = ((v as Dictionary<string, object>) ?? new Dictionary<string, object>()).Where(x => x.Key == "date-parts").Select(x => x.Value as object[]).FirstOrDefault();
                var first = dp != null && dp.Length > 0 ? dp[0] as object[] : null;
                if (first != null && first.Length > 0 && first[0] != null) s["year"] = Convert.ToString(first[0]);
            }
            string container = str("container-title");
            if (s.Type == "chapter") { s["booktitle"] = container; s["editors"] = people("editor"); }
            if (s.Type == "article") { s["journal"] = container; s["volume"] = str("volume"); }
            if (s.Type != "book" && s.Type != "thesis") { s["pages"] = str("page"); if (s["pages"] == "" && s.Type == "article") s["pages"] = str("article-number"); }
            if (s.Type == "thesis") s["university"] = str("publisher");
            else if (s.Type != "article") { s["publisher"] = str("publisher"); s["place"] = str("publisher-location"); }
            if (s.Type == "book" && s["authors"] == "") s["authors"] = people("editor");
            s["doi"] = str("DOI");
            return s;
        }

        static string Plain(string s)
        {
            return Regex.Replace(WebUtility.HtmlDecode(Regex.Replace(s, "<[^>]+>", "")), @"\s+", " ").Trim();
        }

        // ---------- Dateien ----------

        public static List<Source> Parse(string text)
        {
            return Regex.IsMatch(text, @"^\uFEFF?\s*TY\s+-", RegexOptions.Multiline) ? ParseRis(text) : ParseBibtex(text);
        }

        public static List<Source> ParseRis(string text)
        {
            var list = new List<Source>();
            Dictionary<string, List<string>> r = null;
            foreach (var line in text.Split('\n'))
            {
                var m = Regex.Match(line.TrimEnd('\r'), @"^\uFEFF?([A-Z][A-Z0-9])\s{1,2}-\s?(.*)$");
                if (!m.Success) continue;
                string tag = m.Groups[1].Value, val = m.Groups[2].Value.Trim();
                if (tag == "TY") r = new Dictionary<string, List<string>> { { "TY", new List<string> { val } } };
                else if (tag == "ER") { if (r != null) list.Add(FromRis(r)); r = null; }
                else if (r != null && val != "") { if (!r.ContainsKey(tag)) r[tag] = new List<string>(); r[tag].Add(val); }
            }
            if (r != null) list.Add(FromRis(r));
            return list;
        }

        static Source FromRis(Dictionary<string, List<string>> r)
        {
            Func<string[], string> one = keys => keys.Where(r.ContainsKey).Select(k => r[k][0]).FirstOrDefault() ?? "";
            Func<string[], string> all = keys => string.Join("\n", keys.Where(r.ContainsKey).SelectMany(k => r[k]));
            string ty = one(new[] { "TY" });
            var s = new Source();
            s.Type = ty == "CHAP" || ty == "CPAPER" ? "chapter" : ty == "BOOK" || ty == "EDBOOK" ? "book" : ty == "THES" ? "thesis"
                : ty == "ELEC" || ty == "WEB" || ty == "BLOG" ? "web" : ty == "PAT" ? "patent" : ty == "STAND" ? "norm"
                : ty == "VIDEO" || ty == "SOUND" || ty == "PODCST" ? "av" : ty == "RPRT" ? "book" : "article";
            SetAuthors(s, all(new[] { "AU", "A1" }));
            s["year"] = Regex.Match(one(new[] { "PY", "Y1", "DA" }), @"\d{4}").Value;
            s["title"] = one(new[] { "TI", "T1", "CT" });
            string sp = one(new[] { "SP" }), ep = one(new[] { "EP" });
            string pages = ep != "" && ep != sp && !Regex.IsMatch(sp, @"[-\u2013]") ? sp + "-" + ep : sp;
            Common(s, one(new[] { "T2", "JO", "JF", "BT", "JA" }), one(new[] { "VL" }), pages, one(new[] { "PB" }), one(new[] { "CY", "PP" }),
                all(new[] { "A2", "ED" }), one(new[] { "DO" }), one(new[] { "UR", "L2" }), one(new[] { "ET" }), one(new[] { "M1", "SN" }), one(new[] { "Y2" }));
            return s;
        }

        static void SetAuthors(Source s, string a)
        {
            // Eine einzelne Angabe ohne Komma ist eine Institution.
            if (a != "" && !a.Contains(",") && !a.Contains("\n")) s["institution"] = a; else s["authors"] = a;
        }

        static void Common(Source s, string container, string volume, string pages, string publisher, string place, string editors,
            string doi, string url, string edition, string number, string accessed)
        {
            var has = new HashSet<string>(SourceTypes.Get(s.Type).Fields.Select(f => f.Key));
            Action<string, string> set = (k, v) => { if (has.Contains(k)) s[k] = v; };
            set("journal", container); set("booktitle", container); set("series", container);
            set("volume", volume); set("pages", pages); set("place", place);
            if (s.Type == "thesis") s["university"] = publisher; else set("publisher", publisher);
            set("editors", editors); set("number", number);
            string d = CleanDoi(doi); if (d == "" && url.Contains("doi.org/")) d = CleanDoi(url);
            set("doi", d);
            if (d == "" && url != "") { set("url", url); if (has.Contains("url")) set("accessed", Accessed(accessed)); }
            if (edition != "") set("edition", Regex.IsMatch(edition, @"^\d+\.?$") ? edition.TrimEnd('.') + ". Aufl." : edition);
        }

        public static List<Source> ParseBibtex(string t)
        {
            var list = new List<Source>();
            int i = 0;
            while ((i = t.IndexOf('@', i)) >= 0)
            {
                var m = new Regex(@"\G@(\w+)\s*[{(]").Match(t, i);
                if (!m.Success) { i++; continue; }
                i += m.Length;
                string type = m.Groups[1].Value.ToLowerInvariant();
                if (type == "comment" || type == "preamble" || type == "string") continue;
                int comma = t.IndexOf(',', i);
                if (comma < 0) break;
                i = comma + 1;
                var f = new Dictionary<string, string>();
                while (true)
                {
                    var n = new Regex(@"\G[\s,]*([\w-]+)\s*=\s*").Match(t, i);
                    if (!n.Success) break;
                    i += n.Length;
                    var val = new StringBuilder();
                    int depth = 0; bool quote = false;
                    for (; i < t.Length; i++)
                    {
                        char c = t[i];
                        if (c == '\\' && i + 1 < t.Length) { val.Append(c).Append(t[++i]); continue; }
                        if (c == '"' && depth == 0) { quote = !quote; continue; }
                        if (c == '{') depth++;
                        else if (c == '}') { if (depth == 0) break; depth--; }
                        else if (c == ',' && depth == 0 && !quote) break;
                        val.Append(c);
                    }
                    f[n.Groups[1].Value.ToLowerInvariant()] = val.ToString().Trim();
                }
                list.Add(FromBib(type, f));
            }
            return list;
        }

        static Source FromBib(string type, Dictionary<string, string> f)
        {
            Func<string, string> raw = k => { string v; return f.TryGetValue(k, out v) ? v : ""; };
            Func<string, string> g = k => Detex(raw(k));
            Func<string, string, string> or = (a, b) => g(a) != "" ? g(a) : g(b);
            var s = new Source();
            s.Type = type == "article" ? "article" : type == "incollection" || type == "inbook" || type == "inproceedings" || type == "conference" ? "chapter"
                : type == "phdthesis" || type == "thesis" ? "thesis" : type == "online" || type == "electronic" || type == "www" ? "web"
                : type == "patent" ? "patent" : type == "misc" && raw("url") != "" ? "web" : type == "misc" ? "other" : "book";
            string authors = raw("author") != "" ? raw("author") : s.Type == "book" || s.Type == "web" ? raw("editor") : "";
            SetAuthors(s, BibNames(authors));
            if (s["authors"] == "" && s["institution"] == "" && s.Type != "chapter") s["institution"] = or("organization", "institution");
            s["year"] = Regex.Match(or("year", "date"), @"\d{4}").Value;
            string sub = g("subtitle");
            s["title"] = g("title") + (sub == "" ? "" : ". " + sub);
            string pub = g("publisher"); if (pub == "") pub = or("school", "institution");
            Common(s, s.Type == "article" ? or("journal", "journaltitle") : g("booktitle"), g("volume"), g("pages"), pub, or("address", "location"),
                BibNames(raw("editor")), g("doi"), raw("url").Trim('{', '}').Replace("\\", ""), g("edition"), g("number"), g("urldate"));
            return s;
        }

        static string BibNames(string v)
        {
            v = Regex.Replace(v, @"\s+", " ").Trim();
            // Ein ausgeschriebener Wert steht in {..}; eine zusätzliche Klammer kennzeichnet Institutionen.
            v = Unwrap(v);
            var names = new List<string>();
            int depth = 0, start = 0;
            for (int i = 0; i <= v.Length; i++)
            {
                if (i < v.Length && v[i] == '{') depth++;
                if (i < v.Length && v[i] == '}') depth--;
                bool sep = depth == 0 && i + 5 <= v.Length && string.Compare(v, i, " and ", 0, 5, StringComparison.OrdinalIgnoreCase) == 0;
                if (!sep && i != v.Length) continue;
                string n = v.Substring(start, i - start).Trim();
                if (n != "" && n != "others") names.Add(OneName(n));
                if (sep) { start = i + 5; i += 4; }
            }
            return string.Join("\n", names);
        }

        static string OneName(string n)
        {
            if (n.StartsWith("{") && n.EndsWith("}") && Unwrap(n) != n) return Detex(n).Replace(",", "");
            n = Detex(n);
            if (n.Contains(",") || !n.Contains(" ")) return n;
            var w = n.Split(' ').ToList();
            int k = w.FindIndex(x => char.IsLower(x[0]));         // "Ursula von der Leyen"
            if (k <= 0) k = w.Count - 1;
            return string.Join(" ", w.Skip(k)) + ", " + string.Join(" ", w.Take(k));
        }

        static string Unwrap(string v)
        {
            if (!v.StartsWith("{") || !v.EndsWith("}")) return v;
            int d = 0;
            for (int i = 0; i < v.Length; i++)
            {
                if (v[i] == '{') d++; else if (v[i] == '}') d--;
                if (d == 0 && i < v.Length - 1) return v;
            }
            return v.Substring(1, v.Length - 2).Trim();
        }

        static string Detex(string s)
        {
            var acc = new Dictionary<char, char> { { '"', '\u0308' }, { '\'', '\u0301' }, { '`', '\u0300' }, { '^', '\u0302' }, { '~', '\u0303' }, { 'c', '\u0327' }, { 'v', '\u030C' }, { 'r', '\u030A' } };
            s = Regex.Replace(s, @"\\([""'`^~])\s*\{?\\?([A-Za-z])\}?", m => ("" + m.Groups[2].Value + acc[m.Groups[1].Value[0]]).Normalize());
            s = Regex.Replace(s, @"\\([cvr])\s*\{([A-Za-z])\}", m => ("" + m.Groups[2].Value + acc[m.Groups[1].Value[0]]).Normalize());
            s = Regex.Replace(s, @"\\ss(\{\}|\b)\s?", "ß").Replace("\\o", "ø").Replace("\\O", "Ø").Replace("\\ae", "æ").Replace("\\aa", "å");
            s = Regex.Replace(s, @"\\([&%_$#])", "$1").Replace("---", "–").Replace("--", "–").Replace("{", "").Replace("}", "").Replace("~", " ");
            return Regex.Replace(s, @"\s+", " ").Trim();
        }
    }
}
