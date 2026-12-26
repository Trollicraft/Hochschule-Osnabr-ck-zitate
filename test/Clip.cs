// Öffnet jedes Fenster und meldet Beschriftungen, die nicht ganz sichtbar sind.
using System; using System.Linq; using System.Drawing; using System.Windows.Forms; using System.Collections.Generic; using HSZitat;
static class K { static int bad;
 static void Walk(string form, Control c, bool scrolled){ foreach(Control x in c.Controls){ if(!x.Visible) continue; bool sc=scrolled||(c is Panel p&&p.AutoScroll);
   if(x is Label||x is ButtonBase){ var need=TextRenderer.MeasureText(x.Text,x.Font); if(x is Label&&need.Width>x.Width+6) need=TextRenderer.MeasureText(x.Text,x.Font,new Size(x.Width+4,0),TextFormatFlags.WordBreak); string w=null;
     if(x.Text!=""&&(need.Width>x.Width+6||need.Height>x.Height+3)) w="Text "+need+" in "+x.Size;
     for(Control a=x,q=x.Parent;q!=null&&w==null;a=q,q=q.Parent){ if(q is Panel ps&&ps.AutoScroll){ if(a.Right>q.ClientSize.Width+2) w="ragt rechts aus dem Scrollbereich"; break; } if(a.Right>q.ClientSize.Width+2||a.Bottom>q.ClientSize.Height+2||a.Left<0||a.Top<0) w=a.GetType().Name+" "+a.Bounds+" ragt aus "+q.GetType().Name+" "+q.ClientSize; }
     if(w!=null){ bad++; Console.WriteLine("ABGESCHNITTEN "+form+": \""+x.Text.Replace("\n","/")+"\" "+w); } }
   if(x is TextBox t&&!t.Multiline&&t.Height<t.Font.Height) { bad++; Console.WriteLine("Feld zu flach "+form); }
   Walk(form,x,sc);} }
 [STAThread] static int Main(string[] a){ string tag=a[1]; Ui.Zoom=float.Parse(a[2],System.Globalization.CultureInfo.InvariantCulture); Application.EnableVisualStyles(); var lib=new Library("/tmp/clip"+tag+"/b.json"); lib.Remove(lib.Sources.Select(x=>x.Id).ToArray()); lib.Put(Importer.Parse(System.IO.File.ReadAllText(a[0])).ToArray());
 lib.Update(l=>{ for(int i=0;i<l.Count;i++){ l[i]=l[i].Clone(); l[i].Folders.Add("Kapitel "+i); } });
 var c=new Citation(); foreach(var s in lib.Sources.Take(2)) c.Items.Add(new CiteItem{SourceId=s.Id,Pages="13"});
 var forms=new List<KeyValuePair<string,Func<Form>>>(); Action<string,Func<Form>> add=(n,f)=>forms.Add(new KeyValuePair<string,Func<Form>>(n,f));
 add("app",()=>new MainForm(lib,false,new PdfStore("/tmp/clip"+tag))); add("zitat",()=>new CiteDialog(lib,new List<Source>(),CiteStyle.ShortPages,c)); add("zitat-a",()=>new CiteDialog(lib,new List<Source>(),CiteStyle.Short,c)); add("fussnote",()=>new CiteDialog(lib,new List<Source>(),CiteStyle.Footnote,null)); add("stil",()=>new StyleDialog(CiteStyle.Short)); add("ordner",()=>new FolderDialog(lib,lib.Sources));
 foreach(var t in SourceTypes.All){ var k=t.Key; add("quelle-"+k,()=>new SourceDialog(new Source{Type=k},true)); }
 using(var g=Graphics.FromHwnd(IntPtr.Zero)) Console.WriteLine("dpi "+g.DpiX+", Schrift "+Ui.Font.Height+" px, Bildschirm "+Screen.PrimaryScreen.WorkingArea.Size);
 foreach(var f in forms) using(var w=f.Value()){ w.Show(); for(int i=0;i<6;i++){Application.DoEvents();System.Threading.Thread.Sleep(15);} var wa=Screen.FromControl(w).WorkingArea; if(!wa.Contains(w.Bounds)){bad++;Console.WriteLine("Fenster größer als Bildschirm: "+f.Key+" "+w.Bounds);} Walk(f.Key,w,false);
   if(new[]{"app","zitat","stil","quelle-law","quelle-chapter","ordner"}.Contains(f.Key)) using(var b=new Bitmap(wa.Width,wa.Height)){ using(var g=Graphics.FromImage(b)) g.CopyFromScreen(0,0,0,0,b.Size); b.Save("/tmp/k_"+tag+"_"+f.Key+".png"); } }
 Console.WriteLine(tag+": "+bad+" Probleme in "+forms.Count+" Fenstern"); return bad; } }
