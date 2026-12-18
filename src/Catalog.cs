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
    // Match Nest 2.0.34 SafePathService.Escape and WorkDestinationPath.EscapeSegment.
    // Only for generated directories, never for entries from an archive.
    internal static string NestSegment(string name,string fallback){
        var result=Regex.Replace(name.Trim(),@" ?[\\/?*:|""_]+ ?","_")
            .Replace(".","").Replace('<','(').Replace('>',')');
        result=Regex.Replace(result,"[－‒–—―]","-");
        result=Regex.Replace(result,@"\s+"," ");
        if(Regex.IsMatch(result,@"^(CON|PRN|AUX|CLOCK\$|NUL|COM\d|LPT\d)$",RegexOptions.IgnoreCase))
            result="_"+result;
        result=result.TrimEnd(' ','.');
        return string.IsNullOrWhiteSpace(result)?fallback:result;
    }
    internal string[] DirectoryParts(){
        var parts=new[]{NestSegment(Kind,"_"),NestSegment(Circle,"_"),NestSegment(Title,Id)};
        // Missing metadata must still be confirmed before extraction.
        if(string.IsNullOrWhiteSpace(Kind)||string.IsNullOrWhiteSpace(Circle)||string.IsNullOrWhiteSpace(Title))
            throw new IOException("名称含非法字符或保留名称，请手动修正");
        foreach(var part in parts)Check(part);
        return parts;
    }
    public string Folder(string root) {
        if(!Path.IsPathFullyQualified(root) || !Directory.Exists(root)) throw new IOException("请先选择已有的目标文件夹");
        if(!WorkId.IsValid(Id)) throw new IOException("编号无效");
        var dest=Path.GetFullPath(root);
        foreach(var part in DirectoryParts()){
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
    public static string Number(string file)=>WorkId.FromFilename(file);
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
                if(w!=null && w.Id!=null && w.Title!=null && w.Circle!=null && w.Kind!=null)
                    Items[w.Id]=w.Kind.Length==0 ? w with {Kind=FolderKind(w.Code)} : w;}
            catch(JsonException){File.Copy(Cache,Cache+"."+Guid.NewGuid()+".bak");}
        }
        return File.Exists(Settings) ? File.ReadAllText(Settings) : "";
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

    // Snapshot of /home/api/native-app/nest/all/work/types. Keep lookups offline for cached works.
    internal static readonly string[] Categories=["Game","Comic","Illust","Illust_novel","Novel","Movie","Audio","Music","Publication","Tool","Etc"];
    internal static string FolderKind(string? code,string? category=null){
        var known=code switch{
            "ACN" or "QIZ" or "ADV" or "RPG" or "TBL" or "DNV" or "SLN" or "TYP" or "STG" or "PZL" or "ETC"=>"game",
            "ACT" or "ETC_GAME" or "SHT"=>"game", // legacy pages
            "COM" or "MDC" or "MNG" or "SCM" or "WBT"=>"comic",
            "ICG" or "IST"=>"illust",
            "IN2" or "INV"=>"illust_novel",
            "NR2" or "NRE" or "KSV"=>"novel",
            "MOV"=>"movie", "SOU"=>"audio", "MUS"=>"music", "PBC"=>"publication",
            "TOL" or "MTR" or "IMT" or "AMT"=>"tool",
            "ET3" or "ET4" or "VCM"=>"etc",
            _=>""
        };
        if(!string.IsNullOrEmpty(category) && known!="" && known!=category)return "";
        var key=string.IsNullOrEmpty(category)?known:category;
        return Array.Find(Categories,c=>c.ToLowerInvariant()==key)??"";
    }

    // Nuxt stores object fields as indices into the same array. Ignore related products.
    static Work? ParseNuxt(string id,string html){
        foreach(Match script in Regex.Matches(html,@"<script\b[^>]*\bid=[""']__NUXT_DATA__[""'][^>]*>(.*?)</script>",RegexOptions.Singleline|RegexOptions.IgnoreCase)){
            try{
                using var doc=JsonDocument.Parse(script.Groups[1].Value);
                var data=doc.RootElement;
                if(data.ValueKind!=JsonValueKind.Array)continue;
                JsonElement Field(JsonElement obj,string key)=>
                    obj.ValueKind==JsonValueKind.Object && obj.TryGetProperty(key,out var index) &&
                    index.ValueKind==JsonValueKind.Number && index.TryGetInt32(out var i) &&
                    i>=0 && i<data.GetArrayLength()?data[i]:default;
                string Text(JsonElement obj,string key)=>Field(obj,key) is {ValueKind:JsonValueKind.String} value
                    ? value.GetString()!.Trim():"";
                foreach(var product in data.EnumerateArray()){
                    if(Text(product,"product_id")!=id)continue;
                    var name=Text(product,"work_name");
                    var maker=Text(Field(product,"maker"),"maker_name");
                    var type=Field(product,"work_type");
                    var code=Text(type,"work_type_value");
                    var category=Text(type,"work_type_category_id");
                    if(name=="" || maker=="" || (code=="" && category==""))continue;
                    var kind=FolderKind(code,category);
                    return new(id,name,maker,kind,kind==""?"":code,DateTime.UtcNow);
                }
            }catch(JsonException){}
        }
        return null;
    }

    public static Work Parse(string id,string html){
        if(ParseNuxt(id,html) is Work current)return current;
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
        var kind=FolderKind(code);
        return new(id,name,circle,kind,code,DateTime.UtcNow);
    }

    public async Task<Work> Lookup(string id,bool force,CancellationToken token){
        if(!WorkId.IsValid(id))throw new IOException("编号无效");
        id=id.ToUpperInvariant();
        if(!force && Items.TryGetValue(id,out var hit))return hit;
        var storefronts=WorkId.Storefronts(id);
        if(storefronts.Length==0)throw new IOException("旧台站 RT 编号可手动整理，无法在主站自动查询");
        await webGate.WaitAsync(token);
        try{
            if(!force && Items.TryGetValue(id,out hit))return hit;
            if(PauseMessage is string message)throw new IOException(message);
            return await Fetch(id,storefronts,token);
        }finally{webGate.Release();}
    }
    async Task<Work> Fetch(string id,string[] storefronts,CancellationToken token){
        string WorkPath(string floor)=>$"/{floor}/work/=/product_id/{id}.html";
        Uri LookupUri(string floor)=>new($"https://www.dlsite.com{WorkPath(floor)}?locale=ja_JP");
        bool CanFollow(string path)=>new[]{"home","maniax","girls","bl","pro","soft","books","comic","girls-pro"}
            .Any(floor=>string.Equals(WorkPath(floor),path.TrimEnd('/'),StringComparison.Ordinal));
        int storefront=0, redirects=0;
        var url=LookupUri(storefronts[0]);
        using HttpMessageHandler handler=
#if TEST
            TestHandler?.Invoke()??
#endif
            new HttpClientHandler{Proxy=WebRequest.GetSystemWebProxy(),UseProxy=true,UseCookies=false,
            AutomaticDecompression=DecompressionMethods.All,AllowAutoRedirect=false};
        using var http=new HttpClient(handler){Timeout=TimeSpan.FromSeconds(10),MaxResponseContentBufferSize=8*1024*1024};
        http.DefaultRequestHeaders.UserAgent.ParseAdd($"DLsiteOrganizer/{typeof(Catalog).Assembly.GetName().Version?.ToString(3)}");
        for(int i=0;;i++){
            token.ThrowIfCancellationRequested();
            try{
                while(nextRequest>Environment.TickCount64)
                    await Task.Delay((int)Math.Max(1,nextRequest-Environment.TickCount64),token);
                nextRequest=Environment.TickCount64+2000;
                using var r=await http.GetAsync(url,token);
                if(r.StatusCode==HttpStatusCode.NotFound && storefront+1<storefronts.Length){
                    url=LookupUri(storefronts[++storefront]);redirects=0;i=-1;continue;
                }
                if((int)r.StatusCode is 301 or 302 or 303 or 307 or 308 &&
                   redirects<2 && r.Headers.Location is Uri location && Uri.TryCreate(url,location,out var target) &&
                   target.Scheme=="https" && target.Host=="www.dlsite.com" && target.IsDefaultPort &&
                   target.UserInfo=="" && CanFollow(target.AbsolutePath)){
                    url=target;redirects++;i=-1;continue;
                }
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
