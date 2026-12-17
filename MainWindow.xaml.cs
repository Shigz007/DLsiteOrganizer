using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using Microsoft.Win32;
using Microsoft.VisualBasic.FileIO;

namespace Organizer;

class Row(string path){
    public string FilePath=>path;
    public string Name=>Path.GetFileName(path);
    public string Id="";
    public Work? Info;
    public string Title=>Info?.Title??"—";
    public string Kind=>Info?.Kind??"";
    public string Circle=>Info?.Circle??"";
    public string State {get;set;}="等候查询";
    public string Hint=>path+"\n"+State;
    public string Source="",Target="";
    public bool Ready,Done;
}

public partial class MainWindow:Window {
    readonly ObservableCollection<Row> rows=new();
    readonly Catalog db;
    CancellationTokenSource? job;
    string root="";
    [STAThread]
    public static void Main(){
        using var mutex=new Mutex(true,@"Local\DLsiteOrganizer-v1",out bool first);
        if(!first){MessageBox.Show("程序已打开，请在原窗口添加文件。");return;}
        try{
            var app=new Application();
            app.DispatcherUnhandledException+=(_,e)=>{MessageBox.Show(e.Exception.Message,"操作失败");e.Handled=true;};
            app.Run(new MainWindow());
        }catch(Exception e){MessageBox.Show(e.Message,"启动失败");}
        finally{Archive.Cleanup();}
    }
    public MainWindow():this(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"DLsiteOrganizer")){}
    internal MainWindow(string data){
        db=new(data);
        InitializeComponent();Table.ItemsSource=rows;
        root=db.Load();UpdateView();
    }
    void Notify(string text)=>MessageBox.Show(this,text,"DLsite Organizer",MessageBoxButton.OK,MessageBoxImage.Information);
    bool Confirm(string text)=>MessageBox.Show(this,text,"请确认",MessageBoxButton.YesNo,MessageBoxImage.Question,MessageBoxResult.No)==MessageBoxResult.Yes;
    Row? Selected=>Table.SelectedItem as Row;
    void UpdateView(){
        bool idle=job==null;
        LookupBar.IsEnabled=LookupPanel.IsEnabled=idle;
        if(idle)UpdateLookup();
        Destination.Text=string.IsNullOrEmpty(root)?"请选择目标文件夹":root;
        Empty.Visibility=rows.Count==0?Visibility.Visible:Visibility.Collapsed;
        Table.Visibility=rows.Count==0?Visibility.Collapsed:Visibility.Visible;
        Count.Text=rows.Count>0?$"{rows.Count} 项":"";
        CacheButton.ToolTip=$"已缓存 {db.Items.Count} 个作品";
        Clear.Visibility=Table.Visibility;
        SyncDetails();
        AddPackages.Style=(Style)FindResource(rows.Count==0?"primary":typeof(Button));
        Progress.Visibility=idle?Visibility.Collapsed:Visibility.Visible;
        Actions.IsEnabled=Choose.IsEnabled=CacheButton.IsEnabled=Recycle.IsEnabled=idle;
        Cancel.Visibility=idle?Visibility.Collapsed:Visibility.Visible;
        int count=rows.Count(x=>x.Ready);
        Start.IsEnabled=idle&&count>0;
        Start.Content=count>0?$"开始解压  ({count})":"开始解压";
        Table.Items.Refresh();Selection();
    }
    string DisplayPath(string path)=>root.Length>36 && path.StartsWith(root,StringComparison.OrdinalIgnoreCase)
        ? "…"+path[root.TrimEnd('\\').Length..] : path;
    void Selection(){
        RowActions.IsEnabled=job==null && Selected!=null && !Selected.Done;
        string path=Selected is Row r?(r.Target.Length>0?r.Target:r.Name):"添加后可预览解压路径";
        Preview.ToolTip=path;
        Preview.Text=DisplayPath(path);
        Detail.Text=Selected is Row a?string.Join("  ·  ",new[]{a.Id,a.Source,a.State}.Where(s=>s!="")):
            "首次查询会向 DLsite 发送作品编号，已有缓存可离线使用。";
    }
    void SelectRow(object sender,SelectionChangedEventArgs e){
        if(Table.IsKeyboardFocusWithin && Selected!=null && job==null)DismissResult();
        Selection();
    }
    void ReturnToRow(object sender,MouseButtonEventArgs e){
        if(job==null && e.OriginalSource is DependencyObject obj && ItemsControl.ContainerFromElement(Table,obj) is DataGridRow)
            DismissResult();
    }
    void Recheck(Row r){
        r.Ready=false;r.Target="";
        if(r.Info==null||r.Done)return;
        try{
            if(string.IsNullOrWhiteSpace(r.Kind)){r.State="分类待确认，请编辑";return;}
            r.Target=r.Info.Folder(root);
            if(!File.Exists(r.FilePath)){r.State="缺少首卷或源文件";return;}
            if(Directory.Exists(r.Target)){r.State="目标已存在，跳过";return;}
            r.State="等待解压";r.Ready=true;
        }catch(Exception ex){r.State=ex.Message;}
    }
    void PickRoot(object sender,RoutedEventArgs e){
        var d=new OpenFolderDialog{Title="选择归档目标目录",InitialDirectory=Directory.Exists(root)?root:""};
        if(d.ShowDialog(this)!=true)return;
        db.SetRoot(d.FolderName);root=d.FolderName;
        foreach(var r in rows)if(!r.Done)Recheck(r);UpdateView();
    }
    void PickFiles(object sender,RoutedEventArgs e){
        if(job!=null)return;
        var d=new OpenFileDialog{Title="添加压缩包",Filter="压缩文件及首卷|*.zip;*.rar;*.7z;*.part1.exe;*.001;*.z01;*.r00|所有文件|*.*",Multiselect=true};
        if(d.ShowDialog(this)==true)Add(d.FileNames);
    }
    void PickFolder(object sender,RoutedEventArgs e){
        var d=new OpenFolderDialog{Title="选择含压缩包的文件夹（包含子目录）",Multiselect=true};
        if(d.ShowDialog(this)==true)Add(d.FolderNames);
    }
    void Dragging(object sender,DragEventArgs e){e.Effects=job==null && e.Data.GetDataPresent(DataFormats.FileDrop)?DragDropEffects.Copy:DragDropEffects.None;e.Handled=true;}
    void Dropped(object sender,DragEventArgs e){if(job==null && e.Data.GetData(DataFormats.FileDrop) is string[] files)Add(files);}
    static IEnumerable<string> Find(string[] paths,CancellationToken ct){
        foreach(var path in paths){
            if(!Directory.Exists(path)){yield return path;continue;}
            foreach(var f in Directory.EnumerateFiles(path,"*",new EnumerationOptions{RecurseSubdirectories=true,IgnoreInaccessible=true,AttributesToSkip=FileAttributes.ReparsePoint})){
                ct.ThrowIfCancellationRequested();
                if(Archive.Supported.IsMatch(f))yield return f;
            }
        }
    }
    void Add(string[] paths)=>Run(async ct=>{
        Status.Text="正在扫描文件…";Progress.Value=0;
        var files=await Task.Run(()=>Find(paths,ct).Select(Archive.First).Distinct(StringComparer.OrdinalIgnoreCase).Take(1001).ToArray(),ct);
        if(files.Length>1000)throw new IOException("一次最多添加 1000 个压缩包，请分批添加");
        var unique=rows.Select(r=>r.FilePath).ToHashSet(StringComparer.OrdinalIgnoreCase);
        var batch=files.Where(unique.Add).Select(path=>new Row(path)).ToArray();
        if(batch.Length>0)DismissResult();
        foreach(var r in batch)rows.Add(r);
        if(batch.Length==0){Status.Text="未发现新的压缩包";return;}
        Table.SelectedItem=batch[0];UpdateView();
        int i=0;
        foreach(var r in batch){
            ct.ThrowIfCancellationRequested();Status.Text=$"正在识别  {++i} / {batch.Length}";
            await Query(r,false,ct);Progress.Value=100d*i/batch.Length;
        }
        Progress.Value=0;Status.Text=db.PauseMessage??$"已添加 {batch.Length} 项，{batch.Count(r=>r.Ready)} 项可解压";
    });
    async Task Query(Row r,bool refresh,CancellationToken ct){
        r.State="正在查询…";r.Info=null;r.Source="";r.Target="";r.Ready=false;UpdateView();
        try{
            if(!Archive.Supported.IsMatch(r.Name))throw new IOException("不支持该格式");
            if(!File.Exists(r.FilePath))throw new IOException("缺少首卷或源文件");
            r.Id=Catalog.Number(r.Name);
            bool trial=Archive.IsTrial(r.Name);
            if(!trial && Regex.IsMatch(r.Name,@"(?i)trial|体験版|体验版|(?:^|[_. -])demo\b"))throw new IOException("体验版，需手动确认");
            bool cached=!refresh&&db.Items.ContainsKey(r.Id);
            var info=await db.Lookup(r.Id,refresh,ct);
            r.Info=Archive.ForEdition(info,trial);r.Source=cached?"本地缓存":"官网查询";Recheck(r);
        }catch(OperationCanceledException){if(r.Info==null)r.State="已取消，可重新查询";throw;}
        catch(Exception ex){r.State=ex.Message;}
        UpdateView();
    }
    void RefreshClick(object sender,RoutedEventArgs e){
        if(job==null && Selected is Row r && !r.Done)Run(async ct=>{Status.Text="正在重新查询…";await Query(r,true,ct);Status.Text=r.State;});
    }
    void RemoveClick(object sender,RoutedEventArgs e){if(job==null&&Selected!=null){rows.Remove(Selected);UpdateView();Status.Text="已移出队列";}}
    void Shortcuts(object sender,KeyEventArgs e){if(e.Key==Key.Delete&&Table.IsKeyboardFocusWithin)RemoveClick(sender,e);}
    void ClearClick(object sender,RoutedEventArgs e){rows.Clear();Progress.Value=0;Status.Text="首次查询会向 DLsite 发送作品编号";UpdateView();}
    void CancelClick(object sender,RoutedEventArgs e){job?.Cancel();Status.Text="正在取消…";}
    void ClosingWindow(object? sender,CancelEventArgs e){if(job!=null){e.Cancel=true;job.Cancel();Status.Text="正在取消，结束后可关闭窗口";}}
    async void Run(Func<CancellationToken,Task> task){
        if(job!=null)return;
        using var c=new CancellationTokenSource();job=c;UpdateView();
        try{await task(c.Token);}
        catch(OperationCanceledException){Status.Text="已取消，已完成的归档保留";foreach(var r in rows.Where(x=>x.State=="等候查询"))r.State="已取消，可重新查询";}
        catch(Exception ex){Status.Text="操作未完成";Notify(ex.Message);}
        finally{job=null;UpdateView();}
    }
    void StartClick(object sender,RoutedEventArgs e){
        bool recycle=Recycle.IsChecked==true;
        if(recycle&&!Confirm("解压成功后将请求 Windows 回收单卷压缩包，分卷保留。若系统提示永久删除，请选择取消。继续吗？"))return;
        DismissResult();
        Run(async ct=>{
            var batch=rows.Where(x=>x.Ready).ToArray();int i=0,ok=0;Progress.Value=0;
            foreach(var r in batch){
                ct.ThrowIfCancellationRequested();Table.SelectedItem=r;Table.ScrollIntoView(r);
                Status.Text=$"正在校验并解压  {++i} / {batch.Length}";
                string? pass=null;var index=i;
                var report=new Progress<int>(v=>{if(job?.Token==ct&&i==index&&!r.Done)Progress.Value=100d*(index-1+v/100d)/batch.Length;});
                try{
                    var before=new FileInfo(r.FilePath);var size=before.Length;var time=before.LastWriteTimeUtc;
                    while(true){
                        r.State="校验并解压中";UpdateView();
                        try{await Task.Run(()=>Archive.Extract(r.FilePath,r.Info!,root,pass,ct,report),ct);break;}
                        catch(NeedPassword){
                            pass=AskPassword(r.Name,pass!=null);
                            if(string.IsNullOrEmpty(pass))throw new IOException("已跳过加密包");
                        }
                    }
                    r.Done=true;r.Ready=false;r.State="已完成";ok++;
                    if(recycle){
                        try{
                            before.Refresh();
                            if(Regex.IsMatch(r.Name,@"(?i)\.part\d+\.(rar|exe)$|\.\d{3,}$")||File.Exists(Path.ChangeExtension(r.FilePath,"z01"))||File.Exists(Path.ChangeExtension(r.FilePath,"r00"))
                               ||before.Length!=size||before.LastWriteTimeUtc!=time||before.Attributes.HasFlag(FileAttributes.ReparsePoint))r.State="已完成，保留源文件";
                            else FileSystem.DeleteFile(r.FilePath,UIOption.AllDialogs,RecycleOption.SendToRecycleBin,UICancelOption.ThrowException);
                        }catch{r.State="已完成，未确认回收";}
                    }
                }catch(OperationCanceledException){r.State="已取消，可重试";throw;}
                catch(Exception ex){r.State=ex.Message;if(Directory.Exists(r.Target))r.Ready=false;}
                Progress.Value=100d*i/batch.Length;UpdateView();
            }
            Status.Text=$"完成 {ok} 项，跳过或失败 {batch.Length-ok} 项";
        });
    }
}
