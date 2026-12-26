using System; using System.IO; using System.IO.Compression; using System.Security.Cryptography; using System.Text; using HSZitat;
static class V { static int F,N; static void Eq(string w,object g,object x){N++; if(!Equals(g,x)){F++;Console.WriteLine("FAIL "+w+": "+g+" statt "+x);}}
 static byte[] Zip(string content,bool full=true){ var m=new MemoryStream(); using(var z=new ZipArchive(m,ZipArchiveMode.Create,true)) foreach(var n in full?new[]{"HS-Zitat/setup/programm/HS-Zitat.exe","HS-Zitat/setup/programm/HSZitat.dll","HS-Zitat/setup/install.ps1","HS-Zitat/setup/programm/../../../boese.txt"}:new[]{"HS-Zitat/setup/programm/HSZitat.dll"}) using(var s=z.CreateEntry(n).Open()){var b=Encoding.UTF8.GetBytes(content);s.Write(b,0,b.Length);} return m.ToArray(); }
 static void Publish(string dir,string v,byte[] zip,string sha=null){ File.WriteAllBytes(dir+"/u.zip",zip); using(var h=SHA256.Create()) sha=sha??BitConverter.ToString(h.ComputeHash(zip)).Replace("-","").ToLower(); File.WriteAllText(dir+"/version.json",Json.Write(new Updater.Manifest{Version=v,File="u.zip",Sha256=sha})); }
 static bool Fails(Action a){ try{a();return false;}catch(Exception){return true;} }
 static int Main(){ string t=Path.Combine(Path.GetTempPath(),Guid.NewGuid()+""),src=t+"/quelle",ins=t+"/inst"; Directory.CreateDirectory(src); Directory.CreateDirectory(ins); File.WriteAllText(ins+"/HSZitat.dll","alt"); File.WriteAllText(ins+"/HS-Zitat.exe","alt");
  var u=new Updater(src,ins,"1.3.0"); string neu=ins+"/update/neu";
  Publish(src,"1.3.0",Zip("x")); Eq("gleich",u.Prepare(),null); Publish(src,"1.2.9",Zip("x")); Eq("älter",u.Prepare(),null);
  Publish(src,"1.10.0",Zip("neu"),"00"); Eq("Prüfsumme",Fails(()=>u.Prepare()),true); Eq("nichts bereit",File.Exists(neu+"/bereit.json"),false);
  Publish(src,"1.10.0",Zip("neu",false)); Eq("unvollständig",Fails(()=>u.Prepare()),true); Updater.Replace(neu,ins); Eq("unverändert",File.ReadAllText(ins+"/HSZitat.dll"),"alt");
  Publish(src,"1.10.0",Zip("neu")); Eq("neu",u.Prepare().Version,"1.10.0"); Eq("kein Ausbruch",Directory.GetFiles(t,"boese.txt",SearchOption.TopDirectoryOnly).Length,0); Eq("nur Programm",File.Exists(neu+"/install.ps1"),false);
  Eq("Programm noch alt",File.ReadAllText(ins+"/HSZitat.dll"),"alt"); File.Delete(src+"/version.json"); Eq("offline: wartendes bleibt",u.Prepare().Version,"1.10.0");
  Updater.Replace(neu,ins); Eq("ersetzt",File.ReadAllText(ins+"/HSZitat.dll")+File.ReadAllText(ins+"/HS-Zitat.exe"),"neuneu"); Eq("fertig",File.Exists(neu+"/bereit.json"),false);
  // Fehler mitten im Austausch: alles bleibt beim Alten
  Publish(src,"1.11.0",Zip("kaputt")); new Updater(src,ins,"1.10.0").Prepare(); Directory.CreateDirectory(ins+"/zz"); File.WriteAllText(neu+"/zz","x"); Eq("Abbruch",Fails(()=>Updater.Replace(neu,ins)),true); Eq("aufgeräumt",Directory.GetFiles(ins,"*.neu").Length,0); Eq("zurückgerollt",File.ReadAllText(ins+"/HSZitat.dll")+File.ReadAllText(ins+"/HS-Zitat.exe"),"neuneu");
  Eq("http abgelehnt",Fails(()=>new Updater("http://example.invalid",t+"/leer","1.0").Prepare()),true);
  Console.WriteLine((N-F)+" von "+N+" bestanden (Update)"); return F; } }
