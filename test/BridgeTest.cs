using System; using System.Linq; using HSZitat;
static class B { static int F,N; static void Eq(string w,string g,string x){N++; g=(g??"").Replace('\u00A0',' ').Replace('\r','|').Replace("\u0013","<").Replace('\u0002','^'); if(g!=x){F++;Console.WriteLine("FAIL "+w+"\n  got  "+g+"\n  want "+x);}}
 static Source S(string a,string y,string t,string doi=""){ var s=new Source{Type="article"}; s["authors"]=a;s["year"]=y;s["title"]=t;s["journal"]="J";s["volume"]="1";s["pages"]="1-2";s["doi"]=doi;return s;}
 static Citation C(Source s,string p="",string pre="",bool n=false){var c=new Citation{Prefix=pre,Narrative=n};c.Items.Add(new CiteItem{SourceId=s.Id,Pages=p});return c;}
 static int Main(){
  var lib=new Library(System.IO.Path.Combine(System.IO.Path.GetTempPath(),Guid.NewGuid()+"","b.json"));
  var m1=S("Müller, A.","2003","Alpha","10.1/a"); var z=S("Zorn, B.","2001","Zeta","10.1/z"); var m2=S("Müller, A.","2003","Beta"); m1.Note="geheim"; lib.Put(m1,z,m2);
  // Textvariante
  var app=new FApp("Erster Satz.\rZweiter Satz .\rLiteraturverzeichnis\r"); var doc=app.ActiveDocument; doc.Headings.Add("Literaturverzeichnis"); var w=new WordBridge(app,()=>lib);
  app.At("Literaturverzeichnis"); var d=w.Load(); d.Style=CiteStyle.ShortPages; d.StyleChosen=true; w.InsertBibliography(d);
  Eq("leer",doc.Main.T,"Erster Satz.|Zweiter Satz .|Literaturverzeichnis|[Noch keine Quellen zitiert]|");
  app.At("Erster Satz"); d=w.Load(); Eq("stil",d.Style+"","ShortPages"); w.CheckPosition(d); w.Insert(d,C(m1,"3"));
  app.At("Zweiter Satz "); d=w.Load(); w.Insert(d,C(z));
  Eq("zwei",doc.Main.T,"Erster Satz (MÜLLER 2003, S. 3).|Zweiter Satz (ZORN 2001).|Literaturverzeichnis|MÜLLER, A. (2003): Alpha. J 1, 1 – 2. DOI: <10.1/a.|ZORN, B. (2001): Zeta. J 1, 1 – 2. DOI: <10.1/z.|");
  app.At("Erster"); d=w.Load(); w.Insert(d,C(m2,"","",true));
  Eq("suffix",doc.Main.T,"Erster MÜLLER (2003b) Satz (MÜLLER 2003a, S. 3).|Zweiter Satz (ZORN 2001).|Literaturverzeichnis|MÜLLER, A. (2003a): Alpha. J 1, 1 – 2. DOI: <10.1/a.|MÜLLER, A. (2003b): Beta. J 1, 1 – 2.|ZORN, B. (2001): Zeta. J 1, 1 – 2. DOI: <10.1/z.|");
  d=w.Load(); w.SetStyle(d,CiteStyle.Short); Eq("a",doc.Main.T.Split('\r')[0],"Erster MÜLLER (2003b) Satz (MÜLLER 2003a).");
  app.At("Zweiter Satz (ZO"); d=w.Load(); var m=w.AtCursor(d,false); Eq("cursor",m.Citation.Items[0].SourceId,z.Id); w.Replace(d,m,C(m1)); Eq("ersetzt",doc.Main.T.Split('\r')[1],"Zweiter Satz (MÜLLER 2003a)."); Eq("weg",(doc.Main.T.Contains("ZORN"))+"","False");
  app.At("Erster MÜL"); d=w.Load(); w.Remove(d,w.AtCursor(d,true)); Eq("gelöscht",doc.Main.T.Split('\r')[0]+"/"+doc.Main.T.Split('\r')[3],"Erster  Satz (MÜLLER 2003)./MÜLLER, A. (2003): Alpha. J 1, 1 – 2. DOI: <10.1/a.");
  app.At("MÜLLER,"); try{w.CheckPosition(w.Load());Eq("sperre","nein","ja");}catch(UserError){}
  Eq("Notiz bleibt privat",doc.CustomXMLParts.L[0].XML.Contains("geheim")+"","False"); lib.Remove(m1.Id); d=w.Load(); w.Refresh(d); Eq("ohne Bibliothek",doc.Main.T.Split('\r')[1],"Zweiter Satz (MÜLLER 2003)."); w.AdoptSources(d); Eq("übernommen",(lib.Find(m1.Id)!=null)+"","True");
  Eq("track",doc.TrackRevisions+"/"+doc.CustomXMLParts.L.Count,"True/1");
  // Fußnoten
  app=new FApp("Kapitel\rEins. Zwei. Drei. Vier.\r"); doc=app.ActiveDocument; doc.Headings.Add("Kapitel"); w=new WordBridge(app,()=>lib); d=w.Load(); w.CheckPositionTest(app,d);
  d.Style=CiteStyle.Footnote; d.StyleChosen=true; app.At("Kap"); try{w.CheckPosition(d);Eq("überschrift","nein","ja");}catch(UserError){}
  Action<string,Citation> ins=(p,c)=>{app.At(p);w.CheckPosition(d);w.Insert(d,c);d=w.Load();};
  ins("Eins.",C(m1,"43","vgl.")); ins("Zwei.",C(m1,"46","vgl.")); ins("Vier.",C(m1,"47","vgl.")); 
  Func<string> fn=()=>string.Join("/",doc.Footnotes.L.Select(f=>f.Range.Text));
  Eq("fn",doc.Main.T,"Kapitel|Eins.^ Zwei.^ Drei. Vier.^|"); Eq("fn",fn(),"vgl. Müller (2003), S. 43/vgl. ebd., S. 46/vgl. ebd., S. 47");
  ins("Drei.",C(z,"1","vgl.")); Eq("dazwischen",fn(),"vgl. Müller (2003), S. 43/vgl. ebd., S. 46/vgl. Zorn (2001), S. 1/vgl. Müller (2003), S. 47");
  app.At("Eins.\u0002"); w.Remove(d,w.AtCursor(d,true)); Eq("fn del",fn(),"vgl. Müller (2003), S. 46/vgl. Zorn (2001), S. 1/vgl. Müller (2003), S. 47"); Eq("fn del",doc.Main.T,"Kapitel|Eins. Zwei.^ Drei. Vier.^|".Replace("Drei.","Drei.^"));
  Console.WriteLine((N-F)+" von "+N+" bestanden"); return F; }
 static void CheckPositionTest(this WordBridge w,FApp app,DocData d){ app.At("Kap"); w.CheckPosition(d); } }
