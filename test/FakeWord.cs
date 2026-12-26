// Nachbau des benutzten Teils des Word-Objektmodells: prüft Ablauf und Positionen, ersetzt keinen Test in Word.
using System; using System.Collections.Generic; using System.Linq;
public class Story { public string T="\r"; public int Type; public List<Rng> Live=new List<Rng>(); public FDoc D; public List<CC> Ccs=new List<CC>();
  public void Rep(int a,int b,string s,Rng self){ T=T.Substring(0,a)+s+T.Substring(b); int d=s.Length-(b-a);
    foreach(var r in Live){ if(r==self) continue; if(r.S0>=b&&!(r.S0==a&&r.E0==b)) r.S0+=d; else if(r.S0>a&&r.S0<b) r.S0=a; if(r.E0>=b&&!(a==b&&r.E0==a)) r.E0+=d; else if(r.E0>a&&r.E0<b) r.E0=a; } } }
public class Coll<X>{ public List<X> L; public Coll(IEnumerable<X> l){L=l.ToList();} public int Count{get{return L.Count;}} public X Item(int i){ if(i<1||i>L.Count) throw new Exception("Index"); return L[i-1];} }
public class PF{ public float SpaceAfter; } public class Fnt{ public int Color; public int Underline; }
public class Para{ public Rng Range; public int OutlineLevel{get{return Range.St.D.Headings.Any(h=>Range.Text.StartsWith(h))?1:10;}} }
public class Rng{ public Story St; public int S0,E0; public PF ParagraphFormat=new PF(); public object Style; public Fnt Font=new Fnt();
  public Rng(Story s,int a,int b){ if(a<0||b>s.T.Length||a>b) throw new Exception("Bereich "+a+"-"+b+"/"+s.T.Length); St=s;S0=a;E0=b;s.Live.Add(this);} 
  public int Start{get{return S0;}} public int End{get{return E0;}} public int StoryType{get{return St.Type;}}
  public string Text{ get{return E0>S0?St.T.Substring(S0,E0-S0):null;} set{ St.Rep(S0,E0,value,this); E0=S0+value.Length; } }
  public Rng Duplicate{get{return new Rng(St,S0,E0);}} public void Collapse(int d){ S0=E0; }
  public int MoveStart(int u,int n){ int o=S0; S0=Math.Max(0,Math.Min(E0,S0+n)); return S0-o; } public int MoveEnd(int u,int n){ int o=E0; E0=Math.Max(S0,Math.Min(St.T.Length,E0+n)); return E0-o; }
  public int Move(int u,int n){ return 0; } // Steuerelement-Grenzen zählen hier nicht als Zeichen
  public void InsertAfter(string s){ St.Rep(E0,E0,s,this); E0+=s.Length; } public void Select(){ St.D.A.Selection=new Sel{Range=this}; }
  public Coll<CC> ContentControls{get{return new Coll<CC>(St.Ccs.Where(c=>c.R.S0>=S0&&c.R.E0<=E0));}} public CC ParentContentControl{get{return St.Ccs.FirstOrDefault(c=>c.R.S0<S0&&c.R.E0>E0);}}
  public Coll<Fn> Footnotes{get{return new Coll<Fn>(St.D.Fns.Where(f=>f.Reference.S0>=S0&&f.Reference.E0<=E0));}} public Rng NextStoryRange{get{return null;}}
  public Coll<Para> Paragraphs{get{ int a=S0==0?0:St.T.LastIndexOf('\r',S0-1)+1; int b=St.T.IndexOf('\r',S0)+1; return new Coll<Para>(new[]{new Para{Range=new Rng(St,a,b)}});}} }
public class Sel{ public Rng Range; public int StoryType{get{return Range.St.Type;}} }
public class CC{ static int n; public string ID=(++n).ToString(); public string Title,Tag; public Rng R; public Rng Range{get{return R.Duplicate;}} public void Delete(bool c){ R.Text=""; R.St.Ccs.Remove(this);} }
public class CCs:Coll<CC>{ FDoc d; public CCs(FDoc d):base(d.Main.Ccs){this.d=d;} public CC Add(int t,Rng r){ var c=new CC{R=r.Duplicate}; r.St.Ccs.Add(c); return c; } }
public class Fn{ public Story S; public Rng Ref0; public Rng Reference{get{return Ref0.Duplicate;} set{Ref0=value;}} public FDoc D; public Rng Range{get{return new Rng(S,0,S.T.Length-1);}} public void Delete(){ D.Fns.Remove(this); Reference.Text=""; } }
public class Fns:Coll<Fn>{ FDoc d; public Fns(FDoc d):base(d.Fns.OrderBy(f=>f.Reference.S0)){this.d=d;} public Fn Add(Rng r){ var x=r.Duplicate; x.Text="\u0002"; var f=new Fn{D=d,Reference=x,S=new Story{Type=2,D=d}}; d.Fns.Add(f); return f; } }
public class Bms{ public Dictionary<string,Rng> B=new Dictionary<string,Rng>(); public bool Exists(string n){return B.ContainsKey(n);} public Item_ Item(string n){return new Item_{Range=B[n].Duplicate};} public void Add(string n,Rng r){B[n]=r.Duplicate;} }
public class Item_{ public Rng Range; }
public class Hl{ public Rng Range; public string Address; } public class Hls{ public FDoc D; public List<Hl> L=new List<Hl>(); public Hl Add(Rng r,string a){ var p=new Rng(r.St,r.S0,r.S0); p.InsertAfter("\u0013"); r.S0=p.E0; var h=new Hl{Range=r,Address=a}; L.Add(h); return h; } }
public class Part{ public string XML; public Parts P; public void Delete(){P.L.Remove(this);} } public class Parts{ public List<Part> L=new List<Part>(); public Coll<Part> SelectByNamespace(string n){return new Coll<Part>(L.Where(p=>p.XML.Contains(n)));} public void Add(string x){L.Add(new Part{XML=x,P=this});} }
public class SR{ public Rng Item(int i){throw new Exception("keine");} } public class Stys{ public object Item(int i){return "Standard";} }
public class FDoc{ public FApp A; public Story Main; public List<Fn> Fns=new List<Fn>(); public List<string> Headings=new List<string>(); public Bms Bookmarks=new Bms(); public Hls Hyperlinks=new Hls(); public Parts CustomXMLParts=new Parts(); public SR StoryRanges=new SR(); public Stys Styles=new Stys(); public bool TrackRevisions=true;
  public CCs ContentControls{get{return new CCs(this);}} public Fns Footnotes{get{return new Fns(this);}} public Rng Content{get{return new Rng(Main,0,Main.T.Length);}} public Rng Range(int a,int b){return new Rng(Main,a,b);} }
public class UR{ public void StartCustomRecord(string n){} public void EndCustomRecord(){} }
public class FApp{ public Coll<FDoc> Documents; public FDoc ActiveDocument; public Sel Selection; public bool ScreenUpdating; public UR UndoRecord=new UR();
  public FApp(string text){ var d=new FDoc{A=this}; d.Main=new Story{Type=1,D=d,T=text}; ActiveDocument=d; Documents=new Coll<FDoc>(new[]{d}); }
  public void At(string after){ int p=ActiveDocument.Main.T.IndexOf(after); if(p<0) throw new Exception("nicht gefunden: "+after); p+=after.Length; Selection=new Sel{Range=ActiveDocument.Range(p,p)}; } }
