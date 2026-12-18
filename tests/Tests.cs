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
            foreach(var (folder,codes) in new[]{
                ("Game","ACN QIZ ADV RPG TBL DNV SLN TYP STG PZL ETC"),("Comic","COM MDC MNG SCM WBT"),
                ("Illust","ICG IST"),("Illust_novel","IN2 INV"),("Novel","NR2 NRE KSV"),
                ("Movie","MOV"),("Audio","SOU"),("Music","MUS"),("Publication","PBC"),
                ("Tool","TOL MTR IMT AMT"),("Etc","ET3 ET4 VCM")})
                Check(codes.Split(' ').All(c=>Catalog.FolderKind(c)==folder && Catalog.FolderKind(c,folder.ToLowerInvariant())==folder),folder);
            Check(Catalog.FolderKind("SOU","movie")=="" && Catalog.FolderKind("UNK","../bad")=="" &&
                Catalog.FolderKind("UNK")=="" && Catalog.FolderKind("UNK","comic")=="Comic","category validation");
            const string sample="""
                <script id="__NUXT_DATA__">[{"product_id":2,"work_name":4,"maker":5,"work_type":7},
                {"product_id":3,"work_name":4,"maker":5,"work_type":8},"RJ123456","RJ01769801","Title",
                {"maker_name":6},"Circle",{"work_type_value":9},{"work_type_value":10,"work_type_category_id":11},
                "SOU","MOV","movie"]</script>
                """;
            var movie=Catalog.Parse("RJ01769801",sample);
            foreach(var idCase in new[]{"RJ01169914","VJ014316","BJ000001","RE000001","RT000001"}){
                Check(Catalog.Number("DLsite_"+idCase.ToLowerInvariant()+".zip")==idCase &&
                    (movie with{Id=idCase}).Folder(root)==movie.Folder(root),"recognize and organize "+idCase);
            }
            foreach(var file in new[]{"RG123456.zip","VG123456.zip","BG123456.zip","XVJ014316.zip","VJ0143169876.zip","VJ014316_BJ000001.rar"}){
                try{Catalog.Number(file);throw new Exception("incorrect match: "+file);}
                catch(IOException){Check(true,"reject non-work or ambiguous filename "+file);}
            }
            Check(Archive.IsTrial("vj014316_trial.zip") && Archive.Supported.IsMatch("VJ014316.part1.exe") &&
                !Archive.Supported.IsMatch("VG014316.part1.exe"),"trial and known split archive naming");
            foreach(var (idCase,first,next) in new[]{("VJ014316","pro","soft"),("BJ000001","books","comic"),("RE000001","maniax","")}){
                var stub=new Catalog(Path.Combine(root,idCase));stub.Load();
                var handler=new WorkIdHandler(sample.Replace("RJ01769801",idCase),next!="");
                stub.TestHandler=()=>handler;
                var result=await stub.Lookup(idCase.ToLowerInvariant(),false,default);
                Check(result.Id==idCase && handler.Paths.SequenceEqual((next==""?new[]{first}:new[]{first,next})
                    .Select(f=>$"/{f}/work/=/product_id/{idCase}.html")),"look up and route "+idCase);
                Check(await stub.Lookup(idCase,false,new CancellationToken(true))==result &&
                    handler.Paths.Count==(next==""?1:2),"reuse cache "+idCase);
            }
            var rt=new Catalog(Path.Combine(root,"legacy"));rt.Load();
            rt.TestHandler=()=>throw new Exception("retired RT storefront must not be queried");
            try{await rt.Lookup("RT000001",false,default);throw new Exception("expected manual setup");}
            catch(IOException ex){Check(ex.Message.Contains("RT"),"legacy RT remains available for manual organization");}
            Check(Work.NestSegment(@" A \/?*:|""__ B. <C> ","_")=="A_B (C)","Nest punctuation");
            Check(Work.NestSegment("a\t　 b－‒–—―？","_")=="a b-----？","Nest spaces and dashes");
            Check(new[]{"CON","prn","Aux","clock$","COM0","lpt9","NUL"}.All(n=>Work.NestSegment(n,"_")=="_"+n),"Nest devices");
            Check((movie with{Title="...",Circle="."}).Folder(root)==Path.Combine(root,"Movie","_",movie.Id),"Nest empty segment fallback");
            Check((movie with{Title="../a?b",Circle="A/B"}).Folder(root)==Path.Combine(root,"Movie","A_B","_a_b"),"one segment per name");
            try{Work.Check("a?b");throw new Exception("archive entry validation changed");}
            catch(IOException){Check(true,"strict archive entry validation");}
            Check(movie.Kind=="Movie" && movie.Code=="MOV" && movie.Folder(root)==Path.Combine(root,"Movie","Circle","Title"),"match product and path");
            var newSettings=Path.Combine(root,"new-settings");
            var firstRun=new Catalog(newSettings);
            Check(firstRun.Load()=="","first run requires choosing a destination");
            firstRun.SetRoot(root);
            Check(new Catalog(newSettings).Load()==root,"remember an explicitly chosen destination");

            var refreshCatalog=new Catalog(Path.Combine(root,"refresh-catalog"));refreshCatalog.Load();
            var rowPath=Path.Combine(root,movie.Id+".zip");
            File.WriteAllText(rowPath,"");
            var original=movie with {Title="Manual",Circle="Circle",Kind="Edits"};
            var row=new Row(rowPath){Id=original.Id,Info=original,Source="手动确认",Target=original.Folder(root),Ready=true,State="等待解压"};
            string previousTarget=row.Target,previousState=row.State;
            refreshCatalog.TestHandler=()=>new FakeHandler(()=>{},404,null);
            var outcome=await MainWindow.ResolveRow(row,refreshCatalog,root,true,default);
            Check(outcome.Contains("404") && row.Info==original && row.Ready && row.Target==previousTarget &&
                row.Source=="手动确认" && row.State==previousState,"failed refresh keeps manual details and destination");
            try{
                await MainWindow.ResolveRow(row,refreshCatalog,root,true,new CancellationToken(true));
                throw new Exception("expected cancellation");
            }catch(OperationCanceledException){}
            Check(row.Info==original && row.Ready && row.Target==previousTarget,"cancelled refresh keeps existing details");
            var newRow=new Row(rowPath);
            await MainWindow.ResolveRow(newRow,refreshCatalog,root,false,default);
            Check(newRow.Info==null && newRow.Id==movie.Id && !newRow.Ready && newRow.State.Contains("404"),
                "failed first lookup keeps the parsed ID for manual editing");
            refreshCatalog.Items[movie.Id]=movie;
            await MainWindow.ResolveRow(row,refreshCatalog,root,false,default);
            Check(row.Info==movie && row.Target==movie.Folder(root) && row.Source=="本地缓存",
                "successful lookup updates details and target");

            var cacheDir=Directory.CreateDirectory(Path.Combine(root,"old-cache")).FullName;
            File.WriteAllText(Path.Combine(cacheDir,"works.json"),System.Text.Json.JsonSerializer.Serialize(new[]{
                movie with{Kind=""},movie with{Id="RJ123456",Kind="Custom"}}));
            var old=new Catalog(cacheDir);old.Load();
            Check((await old.Lookup(movie.Id,false,new CancellationToken(true))).Kind=="Movie" && old.Items["RJ123456"].Kind=="Custom","upgrade blank category offline");
            if(Environment.GetEnvironmentVariable("NEST_SAMPLES")=="1"){
                using var json=System.Text.Json.JsonDocument.Parse(File.ReadAllText("nest-types.json"));
                foreach(var entry in json.RootElement.GetProperty("data").GetProperty("all_work_types").EnumerateArray()){
                    var code=entry.GetProperty("value").GetString();
                    var key=entry.GetProperty("category_id").GetString()!;
                    Check(Catalog.FolderKind(code)==char.ToUpperInvariant(key[0])+key[1..],"official "+code+" "+key);
                }
                var video=Catalog.Parse(movie.Id,File.ReadAllText("RJ01769801-sample.html"));
                Check(video.Kind=="Movie" && video.Circle=="臨終サーカス" && video.Title=="3Dアニメサーシャちゃんがようこそ","RJ01769801 MOV");
                var game=Catalog.Parse("RJ01760920",File.ReadAllText("RJ01760920-sample.html"));
                Check(game.Kind=="Game" && game.Title=="清掃員伝説EX" && game.Circle=="三しょく工房","RJ01760920 SLN");
                var audio=Catalog.Parse("RJ377583",File.ReadAllText("RJ377583-sample.html"));
                var expected=Path.Combine(root,"Audio","上海飯店",audio.Title.Replace('?','_'));
                Check(audio.Title.Contains('?') && audio.Folder(root)==expected,"RJ377583 original name and Nest path");
                await Archive.Extract(Path.GetFullPath("test.zip"),audio,root,null,default);
                Check(File.Exists(Path.Combine(expected,"engine","License.txt")),"RJ377583 extraction matches preview");
            }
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
            await Try("test.zip",null,"A?B",true);
            await Try("test.zip",null,"A:B",false,"目标已存在");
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

sealed class WorkIdHandler(string page,bool missFirst):System.Net.Http.HttpMessageHandler {
    public readonly List<string> Paths=new();
    protected override Task<System.Net.Http.HttpResponseMessage> SendAsync(System.Net.Http.HttpRequestMessage request,CancellationToken token){
        Paths.Add(request.RequestUri!.AbsolutePath);
        return Task.FromResult(missFirst && Paths.Count==1
            ? new System.Net.Http.HttpResponseMessage(System.Net.HttpStatusCode.NotFound)
            : new System.Net.Http.HttpResponseMessage(System.Net.HttpStatusCode.OK){Content=new System.Net.Http.StringContent(page)});
    }
}
#endif
