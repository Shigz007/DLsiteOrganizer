using System.Reflection;

namespace Organizer;

class NeedPassword:IOException { public NeedPassword():base("需要密码或密码错误"){} }

static class Archive {
    public static readonly Regex Supported=new(@"\.(?:zip|rar|7z|(?:zip|7z)\.\d{3,}|[rz]\d{2,})$|^"+WorkId.Pattern+@"\.part1\.exe$",RegexOptions.IgnoreCase);
    public static bool IsTrial(string name)=>Regex.IsMatch(name,@"(?i)^"+WorkId.Pattern+@"_trial(?:\.zip)?$");
    public static Work ForEdition(Work w,bool trial)=>trial?w with {Kind=w.Kind=="Game"?"TrialGame":""}:w;
    static bool IsSfx(string file)=>file.EndsWith(".part1.exe",StringComparison.OrdinalIgnoreCase)&&Supported.IsMatch(Path.GetFileName(file));
    public static string First(string file){
        var m=Regex.Match(file,@"(?i)(?:\.part(\d+)\.rar|(?:\.zip|\.7z)\.(\d{3,})|\.([rz])\d{2,})$");
        if(!m.Success)return file;
        if(m.Groups[3].Success)return Path.ChangeExtension(file,m.Groups[3].Value.ToLowerInvariant()=="z"?"zip":"rar");
        var g=m.Groups[1].Success?m.Groups[1]:m.Groups[2];
        var first=file[..g.Index]+"1".PadLeft(g.Length,'0')+file[(g.Index+g.Length)..];
        if(m.Groups[1].Success && !File.Exists(first)){
            var sfx=Path.ChangeExtension(first,"exe");
            if(IsSfx(sfx)&&File.Exists(sfx))return sfx;
        }
        return first;
    }
    static string? engine;
    public static string Resource(string name){
        using var s=Assembly.GetExecutingAssembly().GetManifestResourceStream(name)!;
        using var r=new StreamReader(s);return r.ReadToEnd();
    }
    static string Engine(){
        if(engine!=null)return engine;
        var dir=Directory.CreateTempSubdirectory("DLO-").FullName;
        foreach(var n in new[]{"7z.exe","7z.dll","License.txt"}){
            using var src=Assembly.GetExecutingAssembly().GetManifestResourceStream(n)!;
            using var dst=File.Open(Path.Combine(dir,n),FileMode.CreateNew,FileAccess.Write,FileShare.None);
            src.CopyTo(dst);
        }
        engine=Path.Combine(dir,"7z.exe");return engine;
    }
    public static void Cleanup(){
        if(engine!=null)try{Directory.Delete(Path.GetDirectoryName(engine)!,true);}catch{}
        engine=null;
    }
    static async Task<string> Run(string file,string? password,string? stage,CancellationToken token,IProgress<int>? progress){
        token.ThrowIfCancellationRequested();
        var si=new ProcessStartInfo(Engine()){UseShellExecute=false,CreateNoWindow=true,RedirectStandardOutput=true,
            RedirectStandardError=true,RedirectStandardInput=true,StandardOutputEncoding=Encoding.UTF8,StandardErrorEncoding=Encoding.UTF8,
            StandardInputEncoding=new UTF8Encoding(false),WorkingDirectory=Path.GetDirectoryName(engine)!};
        foreach(var arg in new[]{stage==null?"l":"x","-sccUTF-8","-spd","-y"})si.ArgumentList.Add(arg);
        if(IsSfx(file))si.ArgumentList.Add("-stxPE");
        if(stage==null)si.ArgumentList.Add("-slt");
        else foreach(var arg in new[]{"-ba","-aos","-bsp1","-bso0","-sns-","-o"+stage})si.ArgumentList.Add(arg);
        si.ArgumentList.Add("--");si.ArgumentList.Add(file);
        using var p=Process.Start(si)!;
        void Stop(){try{if(!p.HasExited)p.Kill(true);}catch{}}
        using var reg=token.Register(Stop);
        var err=p.StandardError.ReadToEndAsync();
        var output=new StringBuilder();
        try{
            try{p.StandardInput.WriteLine(password??"");p.StandardInput.Close();}catch(IOException){}
            char[] buf=new char[8192];int n;int last=-1;
            while((n=await p.StandardOutput.ReadAsync(buf))!=0){
                if(stage==null){
                    if(output.Length+n>64*1024*1024)throw new IOException("文件清单过大");
                    output.Append(buf,0,n);
                }else if(progress!=null){
                    var m=Regex.Match(new string(buf,0,n),@"(\d{1,3})%",RegexOptions.RightToLeft);
                    if(m.Success && int.TryParse(m.Groups[1].Value,out int v)&&v>last && v<=100){progress.Report(v);last=v;}
                }
            }
            await p.WaitForExitAsync();token.ThrowIfCancellationRequested();
            var error=await err;
            if(p.ExitCode!=0){
                if(error.Contains("password",StringComparison.OrdinalIgnoreCase))throw new NeedPassword();
                throw new IOException("解压校验失败，请检查压缩包和分卷是否完整（"+p.ExitCode+"）");
            }
            if(stage!=null)return "";
            string listing=output.ToString().Replace("\r","");
            const string delimiter="\n----------\n";
            int boundary=listing.IndexOf(delimiter,StringComparison.Ordinal);
            if(boundary<0 || Regex.IsMatch(listing[..boundary],@"(?im)^(errors?|warnings?):"))
                throw new IOException("清单不完整，请检查文件和分卷");
            var types=Regex.Matches(listing[..boundary],@"(?m)^Type = (.+)$");
            var ext=Path.GetExtension(Regex.Replace(file,@"\.[0-9]{3,}$","")).ToLowerInvariant();
            if(IsSfx(file)){
                if(!listing[..boundary].Contains("\nMultivolume = +\n",StringComparison.Ordinal) ||
                    !Regex.IsMatch(listing[..boundary],@"(?m)^Volumes = (?:[2-9]|[1-9]\d+)$"))
                    throw new IOException("未识别到完整的 RAR 分卷");
                ext=".rar";
            }
            if(types.Count==0 || (ext,types[^1].Groups[1].Value) is not ((".rar","Rar" or "Rar5") or (".7z","7z") or (".zip","zip")))
                throw new IOException("文件格式与扩展名不符或缺少分卷");
            return listing[(boundary+delimiter.Length)..];
        }finally{Stop();await p.WaitForExitAsync();}
    }
    static Dictionary<string,long> Manifest(string listing,string? password){
        var files=new Dictionary<string,long>(StringComparer.OrdinalIgnoreCase);
        foreach(var block in Regex.Split(listing.Replace("\r",""),@"\n\n+")){
            if(string.IsNullOrWhiteSpace(block))continue;
            var fields=new Dictionary<string,string>();
            foreach(var line in block.Split('\n')){
                if(line.Length==0 || line.StartsWith("Enter password"))continue;
                int sep=line.IndexOf(" = ",StringComparison.Ordinal);
                if(sep<1 || !fields.TryAdd(line[..sep],line[(sep+3)..]))throw new IOException("无法安全解析压缩包清单");
            }
            if(fields.Count==0)continue;
            string Get(string k)=>fields.GetValueOrDefault(k,"");
            if(Get("Encrypted")=="+" && string.IsNullOrEmpty(password))throw new NeedPassword();
            var name=Get("Path").Replace('/','\\').TrimEnd('\\');
            foreach(var part in name.Split('\\'))Work.Check(part);
            if(fields.Keys.Any(k=>k.Contains("Link",StringComparison.OrdinalIgnoreCase)&&Get(k).Length>0)
                ||Regex.IsMatch(Get("Attributes"),@"(^| )l[rwx\-]{9}|^[A-Z_]*L")||Get("Alternate Stream")=="+")
                throw new IOException("拒绝解压链接或附加数据流");
            if(Get("Folder")=="+"||Get("Attributes").StartsWith("D"))continue;
            if(!long.TryParse(Get("Size"),out var size)||size<0||!files.TryAdd(name,size))
                throw new IOException("文件大小异常或包含同名文件");
        }
        if(files.Count==0)throw new IOException("压缩包中没有文件");
        return files;
    }
    static void Verify(string stage,Dictionary<string,long> files){
        var dirs=new Stack<string>();dirs.Push(stage);
        while(dirs.TryPop(out var dir)){
            foreach(var f in Directory.EnumerateFileSystemEntries(dir)){
                var attr=File.GetAttributes(f);
                if(attr.HasFlag(FileAttributes.ReparsePoint))throw new IOException("解压结果包含链接");
                if(attr.HasFlag(FileAttributes.Directory)){dirs.Push(f);continue;}
                if(!files.Remove(Path.GetRelativePath(stage,f),out var len)||new FileInfo(f).Length!=len)
                    throw new IOException("解压结果与清单不一致");
            }
        }
        if(files.Count!=0)throw new IOException("解压结果不完整");
    }
    public static async Task Extract(string file,Work work,string root,string? password,CancellationToken token,IProgress<int>? progress=null){
        if(IsSfx(file)){
            var prefix=file[..^".part1.exe".Length];
            if(File.Exists(prefix+".part1.rar"))throw new IOException("存在两个同名首卷，请分开存放");
            if(!File.Exists(prefix+".part2.rar"))throw new IOException("缺少 .part2.rar，请补齐分卷");
        }
        string target=work.Folder(root);
        if(Path.Exists(target))throw new IOException("目标已存在，未覆盖");
        using var locked=new FileStream(file,FileMode.Open,FileAccess.Read,FileShare.Read);
        var files=Manifest(await Run(file,password,null,token,null),password);
        long bytes=files.Values.Sum();
        if(bytes>128L*1024*1024*1024 || bytes>1024L*1024*1024 && bytes/Math.Max(1,locked.Length)>3000 &&
            !IsSfx(file) && !Regex.IsMatch(file,@"(?i)(part\d+\.rar|\.\d{3,})$") && !File.Exists(Path.ChangeExtension(file,"z01")) && !File.Exists(Path.ChangeExtension(file,"r00")))
            throw new IOException("展开体积异常，已停止");
        var drive=Path.GetPathRoot(root)!;
        if(drive.Length==3 && new DriveInfo(drive).AvailableFreeSpace<bytes+64*1024*1024)throw new IOException("目标磁盘空间不足");
        token.ThrowIfCancellationRequested();
        var stage=Path.Combine(root,".dlo-"+Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(stage);
        try{
            await Run(file,password,stage,token,progress);
            Verify(stage,files);token.ThrowIfCancellationRequested();
            work.Folder(root);
            Directory.CreateDirectory(Path.GetDirectoryName(target)!);
            work.Folder(root);
            Directory.Move(stage,target);
        }finally{
            if(Directory.Exists(stage))Directory.Delete(stage,true);
        }
    }
}
