using System; using System.Collections.Generic; using System.Linq; using HSZitat;
static class T {
  public static int Fail, N;
  public static void Eq(string what, string got, string want) {
    N++; got = (got??"").Replace('\u00A0',' ');
    if (got != want) { Fail++; Console.WriteLine("FAIL " + what + "\n  got  " + got + "\n  want " + want); } }
  public static Source S(string type, params string[] kv) { var s = new Source { Type = type }; for (int i=0;i<kv.Length;i+=2) s[kv[i]] = kv[i+1]; return s; }
  static Citation C(bool narr, params object[] a) { var c = new Citation{Narrative=narr}; for (int i=0;i<a.Length;i+=2) c.Items.Add(new CiteItem{SourceId=((Source)a[i]).Id,Pages=(string)a[i+1]}); return c; }
  static void Bib(string want, Source s) { Eq("bib", new Style(new[]{s}).Format(s).Text, want); }
  static int Main() {
    // --- Alle Beispiele aus 3.3.7 ---
    Bib("KUHLMANN, A., GREGORASCHUK, J. (2006): In guter Atmosphäre. MAP führt zu längeren Haltbarkeiten bei Convenience-Salaten. Lebensmitteltechnik 38, 50 – 52.",
      S("article","authors","Kuhlmann, Anna\nGregoraschuk, J.","year","2006","title","In guter Atmosphäre. MAP führt zu längeren Haltbarkeiten bei Convenience-Salaten","journal","Lebensmitteltechnik","volume","38","pages","50-52"));
    var mr = S("article","authors","Möller, Kurt\nReents, Hans-Jürgen","year","2009","title","Effects of various cover crops after peas on nitrate leaching and nitrogen supply to succeeding winter wheat or potato crops.","journal","Journal of Plant Nutrition and Soil Science","volume","172","pages","277–287","doi","https://doi.org/10.1002/jpln.200700336");
    Bib("MÖLLER, K., REENTS, H.-J. (2009): Effects of various cover crops after peas on nitrate leaching and nitrogen supply to succeeding winter wheat or potato crops. Journal of Plant Nutrition and Soil Science 172, 277 – 287. DOI: 10.1002/jpln.200700336.", mr);
    Eq("doi link", new Style(new[]{mr}).Format(mr).LinkUrl, "https://doi.org/10.1002/jpln.200700336");
    Bib("MÜLLER, H., SCHMIDT, L. (2008): Senkung des Energieverbrauchs. Gartenbautechnik 77, 34 – 58.",
      S("article","authors","Müller, H.\nSchmidt, L.","year","2008","title","Senkung des Energieverbrauchs","journal","Gartenbautechnik","volume","77","pages","34 - 58"));
    Bib("METZNER, R. (1991): Das Schneiden der Obstbäume und Beerensträucher. Stuttgart: Eugen Ulmer.",
      S("book","authors","Metzner, R.","year","1991","title","Das Schneiden der Obstbäume und Beerensträucher","place","Stuttgart","publisher","Eugen Ulmer"));
    Bib("WILLAM, A., SIMIANER, H. (2017): Tierzucht. Stuttgart: Eugen Ulmer.",
      S("book","authors","Willam, A.\nSimianer, H.","year","2017","title","Tierzucht","place","Stuttgart","publisher","Eugen Ulmer"));
    Bib("BRÖRING, S. (2007): Die frühe Innovationsphase in Industriekonvergenz – Implikationen für das Innovationsmanagement. In: Herstatt, C., Verworn, B. (Hrsg.) „Das Management der frühen Innovationsphase“. Wiesbaden: Gabler-Verlag, 317 – 338.",
      S("chapter","authors","Bröring, S.","year","2007","title","Die frühe Innovationsphase in Industriekonvergenz – Implikationen für das Innovationsmanagement","editors","Herstatt, C.\nVerworn, B.","booktitle","Das Management der frühen Innovationsphase","place","Wiesbaden","publisher","Gabler-Verlag","pages","317-338"));
    Bib("OEHMICHEN, J., JACOBS, G., WEYER, T. (2006): Pflanzenernährung und Düngung. In: Lütke Entrup, N., Oehmichen, J. (Hrsg.) „Lehrbuch des Pflanzenbaues. Band 1: Grundlagen“. Gelsenkirchen-Buer: Verlag Th. Mann, 423 – 620.",
      S("chapter","authors","Oehmichen, J.\nJacobs, G.\nWeyer, T.","year","2006","title","Pflanzenernährung und Düngung","editors","Lütke Entrup, N.\nOehmichen, J.","booktitle","Lehrbuch des Pflanzenbaues. Band 1: Grundlagen","place","Gelsenkirchen-Buer","publisher","Verlag Th. Mann","pages","423-620"));
    Bib("STRICHLITZ, R. (1980): Nutztierrassen und Landschaftspflege. Mitteilungen aus dem Ergänzungsstudium Ökologische Umweltsicherung, Heft 16/1980, Gesamthochschule Kassel, ISSN 0175-8756.",
      S("report","authors","Strichlitz, R.","year","1980","title","Nutztierrassen und Landschaftspflege","series","Mitteilungen aus dem Ergänzungsstudium Ökologische Umweltsicherung","number","Heft 16/1980","university","Gesamthochschule Kassel","isbn","0175-8756"));
    Bib("MEYER, A. (2007): Über das Zitieren persönlicher Mitteilungen. Vortrag im Rahmen der Tagung „Wissenschaftliches Arbeiten im Studium“ am 18. September 2007, B-Dorf: Organisation XY.",
      S("personal","authors","Meyer, A.","year","2007","title","Über das Zitieren persönlicher Mitteilungen","kind","Vortrag im Rahmen der Tagung „Wissenschaftliches Arbeiten im Studium“ am 18. September 2007","place","B-Dorf","organisation","Organisation XY"));
    Bib("MÜLLER, F. (2013): E-Mail vom 23. Februar 2013. Robert Koch-Institut Berlin.",
      S("personal","authors","Müller, F.","year","2013","kind","E-Mail vom 23. Februar 2013","organisation","Robert Koch-Institut Berlin"));
    var web = S("web","institution","Statistisches Bundesamt","year","2021","title","Lebensgrundlage Landwirtschaft – Zwischen Spezialisierung und Diversifizierung","url","https://www.giscloud.nrw.de/arcgis/apps/storymaps/stories/0a145507a3154f8b8dc14f938a96f9b7","accessed","12. Okt. 2021");
    Bib("STATISTISCHES BUNDESAMT (2021): Lebensgrundlage Landwirtschaft – Zwischen Spezialisierung und Diversifizierung. https://www.giscloud.nrw.de/arcgis/apps/storymaps/stories/0a145507a3154f8b8dc14f938a96f9b7 (Zugriff am 12. Okt. 2021).", web);
    Bib("MAY, P. (2021): Wird in Deutschland das Wasser knapp? In: Deutschlandfunk – der Tag (veröffentlicht am 8.06.2021). https://www.deutschlandfunk.de/der-tag-wird-in-deutschland-das-wasser-knapp.3415.de.html?dram:article_id=498512 (Zugriff am 10.6.2021).",
      S("av","authors","May, P.","year","2021","title","Wird in Deutschland das Wasser knapp?","series","Deutschlandfunk – der Tag","published","8.06.2021","url","https://www.deutschlandfunk.de/der-tag-wird-in-deutschland-das-wasser-knapp.3415.de.html?dram:article_id=498512","accessed","10.6.2021"));
    Bib("DLG (1997): DLG-Futterwerttabellen für Wiederkäuer. Frankfurt am Main: DLG-Verlag.",
      S("book","institution","DLG","year","1997","title","DLG-Futterwerttabellen für Wiederkäuer","place","Frankfurt am Main","publisher","DLG-Verlag"));
    Bib("HOTHER, K. (1998): Qualitätserkennung am Apfel mit Hilfe der Streifenprojektion. Dissertation, Humboldt-Universität Berlin.",
      S("thesis","authors","Hother, K.","year","1998","title","Qualitätserkennung am Apfel mit Hilfe der Streifenprojektion","university","Humboldt-Universität Berlin"));
    Bib("SCHÄCHTL, J. (2004): Sensorgestützte Bonitur von Aufwuchs und Stickstoffversorgung bei Weizen- und Kartoffelbeständen. Dissertation, Technische Universität München. Aachen: Shaker Verlag.",
      S("thesis","authors","Schächtl, J.","year","2004","title","Sensorgestützte Bonitur von Aufwuchs und Stickstoffversorgung bei Weizen- und Kartoffelbeständen","university","Technische Universität München","place","Aachen","publisher","Shaker Verlag"));
    Bib("DüMV (2015): Verordnung über das Inverkehrbringen von Düngemitteln, Bodenhilfsstoffen, Kultursubstraten und Pflanzenhilfsmitteln (Düngemittelverordnung - DüMV) vom 5. Dezember 2012. BGBl. I S. 2482, zuletzt geändert durch Artikel 1 der Verordnung vom 27. Mai 2015. BGBl. I S. 886.",
      S("law","short","DüMV","year","2015","title","Verordnung über das Inverkehrbringen von Düngemitteln, Bodenhilfsstoffen, Kultursubstraten und Pflanzenhilfsmitteln (Düngemittelverordnung - DüMV)","date","5. Dezember 2012","gazette","BGBl. I S. 2482","amended","zuletzt geändert durch Artikel 1 der Verordnung vom 27. Mai 2015. BGBl. I S. 886"));
    Bib("TOSSAVAINEN, O., SAHLSTEIN, J. (2013): Lactose-free milk product and processes for producing the same. US patent 8449938 B2.",
      S("patent","authors","Tossavainen, O.\nSahlstein, J.","year","2013","title","Lactose-free milk product and processes for producing the same","number","US patent 8449938 B2"));
    Bib("DIN (2009): DIN 69901-1:2009-01, Projektmanagement – Projektmanagementsysteme, Teil 1: Grundlagen. Berlin: Beuth-Verlag.",
      S("norm","institution","DIN","year","2009","number","DIN 69901-1: 2009-01","title","Projektmanagement – Projektmanagementsysteme, Teil 1: Grundlagen","place","Berlin","publisher","Beuth-Verlag"));

    // --- Kurzbelege aus 3.3.5 / 3.3.6 ---
    var om = S("article","authors","Omta, O.\nBijmans, J.","year","2007","title","x"); var sch = S("book","authors","Schmidt, A.","year","2011","title","x");
    var me = S("book","authors","Meffert, H.\nBurmann, C.\nKirchgeorg, M.","year","2002","title","x");
    var ma = S("book","authors","Meffert, H.","year","2000","title","Alpha"); var mb = S("book","authors","Meffert, H.","year","2000","title","Beta");
    var mu = S("article","authors","Müller, B.","year","2012","title","x"); var su = S("article","authors","Schulze, B.\nA, B.\nC, D.","year","2011","title","x"); var wo = S("article","authors","Wood, B.","year","2014","title","x");
    var dv = S("law","short","DüV","year","2007","title","x"); var orig = S("book","authors","Schellmann, X.","year","1910","title","x");
    var m1 = S("book","authors","Müller, Z.","year","1980","title","A"); var m2 = S("book","authors","Müller, Z.","year","1980","title","B");
    var m3 = S("book","authors","Müller, C.","year","2003","title","A");
    var nd = S("web","institution","Beispiel GmbH & Co","title","x");
    var st = new Style(new[]{om,sch,me,ma,mb,mu,su,wo,dv,orig,m1,m2,m3,nd});
    Eq("a", st.InText(C(false,om,""),false), "(OMTA und BIJMANS 2007)");
    Eq("a ohne Seiten", st.InText(C(false,om,"13"),false), "(OMTA und BIJMANS 2007)");
    Eq("a2", st.InText(C(true,sch,""),false), "SCHMIDT (2011)");
    Eq("b", st.InText(C(false,om,"13"),true), "(OMTA und BIJMANS 2007, S. 13)");
    Eq("b2", st.InText(C(true,sch,"35f."),true), "SCHMIDT (2011, S. 35f.)");
    Eq("b3", st.InText(C(true,sch,"S. 35-37"),true), "SCHMIDT (2011, S. 35 – 37)");
    Eq("etal", st.InText(C(true,me,""),true), "MEFFERT et al. (2002)");
    Eq("suffix", st.InText(C(true,ma,""),true), "MEFFERT (2000a)");
    Eq("suffix", st.InText(C(false,mb,""),true), "(MEFFERT 2000b)");
    Eq("multi", st.InText(C(false,wo,"",mu,"",su,""),true), "(MÜLLER 2012, SCHULZE et al. 2011, WOOD 2014)");
    Eq("law", st.InText(C(false,dv,""),true), "(DüV 2007)");
    Eq("nd", st.InText(C(false,nd,""),true), "(BEISPIEL GMBH & CO o. J.)");
    var sec = new Citation{Narrative=true}; sec.Items.Add(new CiteItem{SourceId=m2.Id,OriginalId=orig.Id});
    Eq("sec", st.InText(sec,true), "SCHELLMANN (1910) zitiert nach MÜLLER (1980b)");
    var f1 = C(false,m3,"43"); f1.Prefix="vgl."; var f2 = C(false,m3,"46"); f2.Prefix="vgl.";
    Eq("fn1", st.InFootnote(f1,null), "vgl. Müller (2003), S. 43"); Eq("fn2", st.InFootnote(f2,f1), "vgl. ebd., S. 46");
    Eq("fn3", st.InFootnote(C(false,m3,""),f1), "Müller (2003)"); Eq("fn4", st.InFootnote(C(false,om,"1"),f1), "Omta und Bijmans (2007), S. 1");
    Eq("sort", string.Join(";", new Style(new[]{wo,mu,ma,om,dv,su,S("book","authors","Öztürk, A.","year","1999","title","x"),S("book","authors","Meffert, H.","year","1990","title","x"),S("book","authors","Zorn, H.","title","x")}).Bibliography().Select(e=>e.Text.Substring(0,e.Text.IndexOf(':')))),
      "DüV (2007);MEFFERT, H. (1990);MEFFERT, H. (2000);MÜLLER, B. (2012);OMTA, O., BIJMANS, J. (2007);ÖZTÜRK, A. (1999);SCHULZE, B., A, B., C, D. (2011);WOOD, B. (2014);ZORN, H. (o. J.)");
    Eq("missing src", st.InText(C(false,new Source(),""),true), "[Quelle fehlt]");

    // --- Import ---
    var b = Importer.Parse("@article{a1,\n author = {M{\\\"o}ller, Kurt and Hans-J{\\\"u}rgen Reents and Ursula von der Leyen},\n title = \"Effects of {N}itrate\", journal={J. Plant}, year = 2009, volume=172, pages={277--287}, doi={10.1002/jpln.1}\n}\n@book{b, author={{Deutsche Gesellschaft, e. V.}}, title={Gro\\ss e Tiere \\& mehr}, publisher={DLG}, address={Berlin}, year={2001}, edition={3}}\n@misc{w, author={{BMEL}}, title={Seite}, url={https://a.de/x_y}, year={2020}}\n@inproceedings{c, author={Kim, A. and Lee, B.}, editor={Ho, C.}, title={T}, booktitle={B}, pages={1-2}, year=2010}");
    Eq("bib n", b.Count.ToString(), "4");
    Eq("bibtex1", new Style(b).Format(b[0]).Text, "MÖLLER, K., REENTS, H.-J., VON DER LEYEN, U. (2009): Effects of Nitrate. J. Plant 172, 277 – 287. DOI: 10.1002/jpln.1.");
    Eq("bibtex2", new Style(b).Format(b[1]).Text, "DEUTSCHE GESELLSCHAFT E. V. (2001): Große Tiere & mehr. 3. Aufl. Berlin: DLG.");
    Eq("bibtex3", b[2].Type + b[2]["institution"] + b[2]["url"], "webBMELhttps://a.de/x_y"); Eq("bibtex4", b[3].Type+b[3]["editors"], "chapterHo, C.");
    var r = Importer.Parse("TY  - JOUR\r\nAU  - Möller, Kurt\r\nAU  - Reents, Hans-Jürgen\r\nPY  - 2009/02/01\r\nTI  - Effects\r\nJO  - J. Plant\r\nVL  - 172\r\nSP  - 277\r\nEP  - 287\r\nDO  - 10.1/x\r\nER  - \r\n\r\nTY  - CHAP\r\nAU  - A, B.\r\nED  - C, D.\r\nT1  - K\r\nT2  - Buch\r\nCY  - Berlin\r\nPB  - V\r\nSP  - 1-9\r\nPY  - 2001\r\nER  - ");
    Eq("ris n", r.Count.ToString(), "2"); Eq("ris", new Style(r).Format(r[0]).Text.Substring(0,60), "MÖLLER, K., REENTS, H.-J. (2009): Effects. J. Plant 172, 277");
    Eq("ris2", new Style(r).Format(r[1]).Text, "A, B. (2001): K. In: C, D. (Hrsg.) „Buch“. Berlin: V, 1 – 9.");
    var cr = Importer.ParseCrossref("{\"status\":\"ok\",\"message\":{\"type\":\"journal-article\",\"title\":[\"Effects <i>of</i> x &amp; y\"],\"subtitle\":[],\"author\":[{\"given\":\"Kurt\",\"family\":\"Möller\"},{\"name\":\"DLG\"}],\"issued\":{\"date-parts\":[[2008,12]]},\"published-print\":{\"date-parts\":[[2009,4]]},\"container-title\":[\"J. Plant\"],\"volume\":\"172\",\"page\":\"277-287\",\"DOI\":\"10.1002/jpln.200700336\"}}");
    Eq("crossref", new Style(new[]{cr}).Format(cr).Text, "MÖLLER, K., DLG (2009): Effects of x & y. J. Plant 172, 277 – 287. DOI: 10.1002/jpln.200700336.");
    Eq("ini", Style.Initials("Karl H.") + "|" + Style.Initials("H.J.") + "|" + Style.Initials(""), "K. H.|H. J.|");
    var p = System.IO.Path.Combine(System.IO.Path.GetTempPath(), Guid.NewGuid().ToString(), "b.json"); var lib = new Library(p); lib.Put(mr); lib.Put(web);
    Eq("lib", new Library(p).Sources.Count + new Library(p).Find(mr.Id)["authors"], "2Möller, Kurt\nReents, Hans-Jürgen");
    // zwei Programme, zwei Geräte, Umzug
    var l2=new Library(p); var y=l2.Find(web.Id).Clone(); y.Note="N"; l2.Put(y); lib.Put(ma); Eq("parallel", lib.Find(web.Id).Note+lib.Sources.Count, "N3"); Eq("refresh", l2.Refresh()+""+l2.Sources.Count, "True3");
    var dir=System.IO.Path.Combine(System.IO.Path.GetTempPath(), Guid.NewGuid().ToString()); System.IO.Directory.CreateDirectory(dir); var main=System.IO.Path.Combine(dir,"bibliothek.json");
    var g1=new Library(p); g1.MoveTo(main); System.IO.File.Copy(main, System.IO.Path.Combine(dir,"tmpkopie")); 
    g1.Remove(ma.Id); var other=System.IO.Path.Combine(dir,"x","bibliothek.json"); System.IO.Directory.CreateDirectory(System.IO.Path.Combine(dir,"x")); System.IO.File.Move(System.IO.Path.Combine(dir,"tmpkopie"),other);
    var g2=new Library(other); g2.Put(mb); System.IO.File.Move(other, System.IO.Path.Combine(dir,"bibliothek-LAPTOP.json"));
    Eq("konflikt", g1.Refresh()+""+(g1.Find(ma.Id)==null)+(g1.Find(mb.Id)!=null)+g1.Sources.Count, "TrueTrueTrue3"); Eq("konfliktdatei weg", System.IO.Directory.GetFiles(dir,"bibliothek-*").Length+"", "0");
    System.IO.File.Delete(main); try { g1.Refresh(); Eq("fehlt","leer","Fehler"); } catch(UserError) { } Eq("alte Sammlung bleibt", new Library(p).Sources.Count+"", "3");
    // Bibliothek aus Version 1.0
    var old=System.IO.Path.Combine(dir,"alt.json"); System.IO.File.WriteAllText(old, "[{\"Id\":\"abc\",\"Type\":\"book\",\"Fields\":{\"title\":\"T\",\"authors\":\"A, B\"}}]"); var o1=new Library(old); o1.Put(mr); Eq("v1.0", new Library(old).Find("abc")["title"]+new Library(old).Sources.Count, "T2");
    var td=Importer.Today();
    var ac=Importer.Parse("@online{a, author={{X}}, title={T}, url={https://a.de}, urldate={2021-10-02}}\n@online{b, author={{X}}, title={U}, url={https://b.de}}\n@article{c, author={A, B}, title={V}, journal={J}, doi={10.1234/x}, url={https://c.de}}");
    Eq("urldate", ac[0]["accessed"], "2. Okt. 2021"); Eq("heute", ac[1]["accessed"], td); Eq("mit DOI kein Datum", ac[2]["accessed"], "");
    Eq("ris Y2", Importer.Parse("TY  - ELEC\nAU  - X\nTI  - T\nUR  - https://a.de\nY2  - 2020/03/09/\nER  - ")[0]["accessed"], "9. März 2020");
    Eq("doi klammer", Importer.CleanDoi("(doi:10.1016/S0014-5793(01)03313-0)."), "10.1016/S0014-5793(01)03313-0");
    Console.WriteLine((N-Fail) + " von " + N + " bestanden"); return Fail; } }
