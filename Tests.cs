#if TEST
using System.IO.Compression;
namespace Organizer;
class Tests {
    static async Task<int> Main(){
        using var log=File.CreateText("results.txt");log.AutoFlush=true;
        void Check(bool ok,string text){if(!ok)throw new Exception(text);log.WriteLine("PASS "+text);}
        var root=Directory.CreateDirectory("test-"+Guid.NewGuid()).FullName;
        try{
            var db=new Catalog(root);db.Load();db.SetRoot(root);
            var isolated=new Catalog(Path.Combine(root,"limits"));isolated.Load();
            var times=new List<long>();
            isolated.TestHandler=()=>new FakeHandler(()=>times.Add(Environment.TickCount64),404,null);
            async Task Miss(string id){
                try{await isolated.Lookup(id,false,default);throw new Exception("expected refusal");}
                catch(IOException){}
            }
            await Task.WhenAll(Miss("RJ123456"),Miss("RJ234567"));
            Check(times.Count==2 && times[1]-times[0]>=1950,"request spacing "+(times[1]-times[0])+"ms");
            isolated.TestHandler=()=>new FakeHandler(()=>times.Add(Environment.TickCount64),429,2);
            await Miss("RJ345678");await Miss("RJ456789");
            Check(times.Count==3 && isolated.PauseMessage!=null,"pause on 429");
            await Task.Delay(2100);
            isolated.TestHandler=()=>new FakeHandler(()=>times.Add(Environment.TickCount64),503,null);
            await Miss("RJ567890");await Miss("RJ678901");
            Check(times.Count==4 && isolated.PauseMessage!=null,"resume then pause on 503 without Retry-After");
            var id=Catalog.Number("RJ01760920 (1).zip");
            Work w=new(id,"清掃員伝説EX","三しょく工房","Game","SLN",DateTime.Now);
            if(Environment.GetEnvironmentVariable("LIVE")=="1"){
                w=await db.Lookup(id,false,default);log.WriteLine(w);
                Check(w.Title=="清掃員伝説EX"&&w.Circle=="三しょく工房"&&w.Kind=="Game"&&w.Code=="SLN","live HTML via system proxy");
                var next=new Catalog(root); Check(next.Load()==root,"remember destination");
                Check((await next.Lookup(id,false,new CancellationToken(true)))==w,"offline cache");
                next.Remove(next.Items.Values);Check(next.Bytes==0 && next.Load()==root,"clear cache preserves destination");
            }
            async Task Try(string file,string? pass,string title,bool valid, string? error=null){
                var item=w with {Title=title};
                try{await Archive.Extract(Path.GetFullPath(file),item,root,pass,default);}
                catch(Exception ex) when(!valid && (error==null||ex.Message.Contains(error))){log.WriteLine("PASS blocked "+title+": "+ex.Message);return;}
                Check(valid && Directory.Exists(item.Folder(root)),title);
            }
            await Try("test.zip",null,w.Title,true);
            Check(File.Exists(Path.Combine(root,@"Game\三しょく工房\清掃員伝説EX\engine\License.txt")),"nested structure");
            await Try("test.zip",null,w.Title,false,"目标已存在");
            await Try(Archive.First("split.zip.002"),null,"Split",true);
            await Try("missing.zip.001",null,"Incomplete",false);
            await Try("part.7z.001","123","EncryptedSplit",true);
            await Try("normal.rar",null,"RAR5",true);
            Check(!Archive.Supported.IsMatch("installer.exe")&&!Archive.Supported.IsMatch("setup.part1.exe"),"ignore unrelated EXE");
            Check(Archive.ForEdition(w,true).Kind=="TrialGame"&&w.Kind=="Game"&&Archive.ForEdition(w with{Kind="Illust"},true).Kind=="","edition isolation");
            var volumes=Directory.GetFiles(".","RJ01499436.part*").Select(Archive.First).Distinct().ToArray();
            Check(volumes.Length==1 && volumes[0].EndsWith(".part1.exe"),"group all volumes");
            await Try(volumes[0],null,"RAR-SFX",true);
            var noNext=Path.Combine(root,"RJ01499436.part1.exe");
            File.Copy(volumes[0],noNext);
            await Try(noNext,null,"Missing second",false,"part2.rar");
            File.Copy("RJ01499436.part2.rar",Path.Combine(root,"RJ01499436.part2.rar"));
            await Try(noNext,null,"Missing last",false);
            await Try("sample.rar",null,"Link",false,"链接");
            await Try("RJ01760920.7z.001",null,"7z",true);
            await Try("pw.7z",null,"Locked",false,"密码");
            await Try("pw.7z","abc","Unlocked",true);
            var bad=Path.Combine(root,"bad.zip");
            using(var z=ZipFile.Open(bad,ZipArchiveMode.Create))z.CreateEntry("../bad.txt");
            await Try(bad,null,"Traversal",false);
            Check(!File.Exists(Path.Combine(root,"bad.txt")),"no escape");
            File.WriteAllText(bad,"bad");await Try(bad,null,"Broken",false);
            Check(!Directory.EnumerateDirectories(root,".dlo-*").Any(),"clean staging");
            log.WriteLine("ALL OK");return 0;
        }catch(Exception ex){log.WriteLine(ex);return 1;}
        finally{Archive.Cleanup();}
    }
}
#endif
