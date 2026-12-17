global using System.IO;
global using System.Text;
global using System.Text.RegularExpressions;
global using System.Globalization;
global using System.Diagnostics;
using System.Net;
using System.Net.Http;
using System.Text.Json;

namespace Organizer;

record Work(string Id,string Title,string Circle,string Kind,string Code,DateTime Time)
{
    public string LocalTime => Time.ToLocalTime().ToString("yyyy-MM-dd HH:mm");
    public string Folder(string root) {
        if(!Path.IsPathFullyQualified(root) || !Directory.Exists(root)) throw new IOException("请先选择已有的目标文件夹");
        if(!Regex.IsMatch(Id,@"^RJ[0-9]{6,9}$")) throw new IOException("编号无效");
        var dest=Path.GetFullPath(root);
        foreach(var part in new[]{Kind,Circle,Title}){
            Check(part);
            dest=Path.Combine(dest,part);
            if(Path.Exists(dest) && (!Directory.Exists(dest) || File.GetAttributes(dest).HasFlag(FileAttributes.ReparsePoint)))
                throw new IOException("路径中存在同名文件或链接");
        }
        if(dest.Length>235) throw new IOException("目标路径太长，请缩短名称");
        return dest;
    }
    public static void Check(string name){
        if(string.IsNullOrWhiteSpace(name) || name.Length>255 || name.Trim()!=name || name.EndsWith('.') ||
           name.IndexOfAny(Path.GetInvalidFileNameChars())>=0 ||
           Regex.IsMatch(name,@"^(CON|NUL|PRN|AUX|CONIN\$|CONOUT\$|(?:COM|LPT)[0-9¹²³]) *(?:\.|$)",RegexOptions.IgnoreCase))
            throw new IOException("名称含非法字符或保留名称，请手动修正");
    }
}

class Catalog(string dir)
{
    public readonly Dictionary<string,Work> Items=new();
    static readonly Regex IdPattern=new(@"(?<![a-zA-Z0-9])RJ[0-9]{6,9}(?![0-9])",RegexOptions.IgnoreCase);
    public static string Number(string file){
        var ids=IdPattern.Matches(Path.GetFileName(file)).Select(m=>m.Value.ToUpperInvariant()).Distinct().ToList();
        if(ids.Count!=1)throw new IOException(ids.Count==0?"未找到 RJ 编号":"存在多个 RJ 编号");
        return ids[0];
    }
    string Cache=>Path.Combine(dir,"works.json");
    string Settings=>Path.Combine(dir,"destination.txt");
    string PauseFile=>Path.Combine(dir,"retry-after.txt");
    readonly SemaphoreSlim webGate=new(1,1);
    long nextRequest;
    DateTimeOffset resume;
    public string? PauseMessage=>resume>DateTimeOffset.UtcNow
        ? $"官网请求已暂停，请在 {resume.ToLocalTime():MM-dd HH:mm:ss} 后重试。缓存仍可用。" : null;
#if TEST
    internal Func<HttpMessageHandler>? TestHandler;
#endif
    public string Load(){
        Directory.CreateDirectory(dir);
        if(File.Exists(PauseFile))DateTimeOffset.TryParse(File.ReadAllText(PauseFile),CultureInfo.InvariantCulture,DateTimeStyles.RoundtripKind,out resume);
        if(File.Exists(Cache)){
            try{foreach(var w in JsonSerializer.Deserialize<Work[]>(File.ReadAllText(Cache))??[])
                if(w!=null && w.Id!=null && w.Title!=null && w.Circle!=null && w.Kind!=null) Items[w.Id]=w;}
            catch(JsonException){File.Copy(Cache,Cache+"."+Guid.NewGuid()+".bak");}
        }
        return File.Exists(Settings)? File.ReadAllText(Settings) : Directory.Exists(@"D:\DLsiteNest Library")?@"D:\DLsiteNest Library":"";
    }
    static void Save(string file,string text){
        var tmp=file+"."+Guid.NewGuid()+".tmp";
        File.WriteAllText(tmp,text);File.Move(tmp,file,true);
    }
    public void SetRoot(string root)=>Save(Settings,root);
    public long Bytes=>File.Exists(Cache)?new FileInfo(Cache).Length:0;
    public void Remove(IEnumerable<Work> rows){
        var ids=rows.Select(w=>w.Id).ToHashSet();
        var keep=Items.Values.Where(w=>!ids.Contains(w.Id)).ToArray();
        if(keep.Length==0)File.Delete(Cache);else Save(Cache,JsonSerializer.Serialize(keep));
        foreach(var id in ids)Items.Remove(id);
    }

    public static Work Parse(string id,string html){
        string? name=null,circle=null;
        foreach(Match m in Regex.Matches(html,@"<script\b[^>]*application/ld\+json[^>]*>(.*?)</script>",RegexOptions.Singleline|RegexOptions.IgnoreCase)){
            try{
                using var doc=JsonDocument.Parse(m.Groups[1].Value);
                void Walk(JsonElement node){
                    if(node.ValueKind==JsonValueKind.Array){foreach(var part in node.EnumerateArray())Walk(part);return;}
                    if(node.ValueKind!=JsonValueKind.Object)return;
                    if(node.TryGetProperty("itemListElement",out var list) && list.ValueKind==JsonValueKind.Array){
                        string? candidate=null,title=null;
                        foreach(var e in list.EnumerateArray()){
                            if(!e.TryGetProperty("item",out var url)||!e.TryGetProperty("name",out var n)||
                               !Uri.TryCreate(url.ToString(),UriKind.Absolute,out var u)||u.Host!="www.dlsite.com")continue;
                            if(u.AbsolutePath.Contains("/circle/profile/=/maker_id/"))candidate=n.ToString().Trim();
                            if(u.AbsolutePath.EndsWith("/work/=/product_id/"+id+".html",StringComparison.Ordinal))title=n.ToString().Trim();
                        }
                        if(title!=null && candidate!=null){name=title;circle=candidate;}
                    }
                    foreach(var prop in node.EnumerateObject())Walk(prop.Value);
                }
                Walk(doc.RootElement);
            }catch(Exception ex) when(ex is JsonException or InvalidOperationException){}
        }
        if(string.IsNullOrEmpty(name)||string.IsNullOrEmpty(circle))throw new IOException("官网信息不完整或编号不符，请手动核对");
        var section=Regex.Match(html,@"作品形式\s*</dt>(.*?)</dd>",RegexOptions.Singleline).Groups[1].Value;
        var code=Regex.Match(section,@"/work_type/([A-Z0-9]+)/").Groups[1].Value;
        var kind=code switch{
            "SLN" or "RPG" or "ADV" or "ACT" or "STG" or "PZL" or "QIZ" or "TBL" or "ETC_GAME" or "ACN" or "SHT" =>"Game",
            "ICG"=>"Illust", _=>""
        };
        return new(id,name,circle,kind,code,DateTime.UtcNow);
    }

    public async Task<Work> Lookup(string id,bool force,CancellationToken token){
        if(!force && Items.TryGetValue(id,out var hit))return hit;
        if(!Regex.IsMatch(id,@"^RJ[0-9]{6,9}$"))throw new IOException("编号无效");
        await webGate.WaitAsync(token);
        try{
            if(!force && Items.TryGetValue(id,out hit))return hit;
            if(PauseMessage is string message)throw new IOException(message);
            return await Fetch(id,token);
        }finally{webGate.Release();}
    }
    async Task<Work> Fetch(string id,CancellationToken token){
        using HttpMessageHandler handler=
#if TEST
            TestHandler?.Invoke()??
#endif
            new HttpClientHandler{Proxy=WebRequest.GetSystemWebProxy(),UseProxy=true,UseCookies=false,
            AutomaticDecompression=DecompressionMethods.All,AllowAutoRedirect=false};
        using var http=new HttpClient(handler){Timeout=TimeSpan.FromSeconds(10),MaxResponseContentBufferSize=8*1024*1024};
        http.DefaultRequestHeaders.UserAgent.ParseAdd("DLsiteOrganizer/1.2");
        for(int i=0;;i++){
            token.ThrowIfCancellationRequested();
            try{
                while(nextRequest>Environment.TickCount64)
                    await Task.Delay((int)Math.Max(1,nextRequest-Environment.TickCount64),token);
                nextRequest=Environment.TickCount64+2000;
                using var r=await http.GetAsync($"https://www.dlsite.com/maniax/work/=/product_id/{id}.html?locale=ja_JP",token);
                if((int)r.StatusCode is 429 or 403 or 503){
                    var now=DateTimeOffset.UtcNow;
                    var retry=r.Headers.RetryAfter;
                    var wait=retry?.Delta??(retry?.Date-now)??TimeSpan.FromMinutes(1);
                    if(wait<TimeSpan.FromSeconds(2))wait=TimeSpan.FromSeconds(2);
                    resume=wait>=DateTimeOffset.MaxValue-now ? DateTimeOffset.MaxValue : now+wait;
                    Save(PauseFile,resume.ToString("O",CultureInfo.InvariantCulture));
                    throw new IOException($"HTTP {(int)r.StatusCode}。{PauseMessage}");
                }
                if((int)r.StatusCode is >=300 and <500)throw new IOException($"官网返回 {(int)r.StatusCode}，请手动核对");
                r.EnsureSuccessStatusCode();
                var w=Parse(id,await r.Content.ReadAsStringAsync(token));
                Save(Cache,JsonSerializer.Serialize(Items.Values.Where(v=>v.Id!=id).Append(w)));
                Items[id]=w;
                return w;
            }catch(Exception ex) when(!token.IsCancellationRequested && ex is HttpRequestException or TaskCanceledException){
                if(i==2)throw new IOException("连接官网失败，请检查系统代理后重试");
                await Task.Delay(2000<<i,token);
            }
        }
    }
}
