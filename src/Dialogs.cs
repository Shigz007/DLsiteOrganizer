using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Input;
using System.Windows.Data;

namespace Organizer;
public partial class MainWindow {
    void AboutClick(object sender,RoutedEventArgs e){
        var (dialog,body)=Form("关于 DLsite Organizer",410);
        var row=new StackPanel{Orientation=Orientation.Horizontal};
        var photo=new System.Windows.Media.Imaging.BitmapImage(new Uri("pack://application:,,,/avatar.jpg"));
        row.Children.Add(new System.Windows.Shapes.Ellipse{Width=62,Height=62,Fill=new ImageBrush(photo){Stretch=Stretch.UniformToFill}});
        var identity=new StackPanel{VerticalAlignment=VerticalAlignment.Center,Margin=new Thickness(15,0,0,0)};
        identity.Children.Add(new TextBlock{Text="Shigz007",FontFamily=new FontFamily("Segoe UI"),FontSize=21,FontWeight=FontWeights.SemiBold});
        var link=new System.Windows.Documents.Hyperlink(new System.Windows.Documents.Run("github.com/Shigz007")){
            Foreground=(Brush)FindResource("accent"),TextDecorations=null,ToolTip=L.T("打开 GitHub 个人主页")};
        void Open(string url){
            try{Process.Start(new ProcessStartInfo(url){UseShellExecute=true});}
            catch(System.ComponentModel.Win32Exception){AppPrompt.Notice(dialog,"请复制链接到浏览器打开",url);}
        }
        link.Click+=(_,_)=>Open("https://github.com/Shigz007");
        var profile=new TextBlock{Margin=new Thickness(0,3,0,0)};
        profile.Inlines.Add(link);identity.Children.Add(profile);row.Children.Add(identity);body.Children.Add(row);
        body.Children.Add(new TextBlock{Text=L.T("用 DLsite Nest 下载时，作品会自动按分类、社团和作品名整理好。自己下载的压缩包却通常只有 RJ 编号，所以做了这个小工具，尽可能还原 Nest 的解压路径。"),TextWrapping=TextWrapping.Wrap,LineHeight=23,Margin=new Thickness(0,17,0,15)});
        var footer=new DockPanel();
        var repo=new Button{Content=L.T("项目主页 ↗"),ToolTip=L.T("在 GitHub 打开项目仓库")};
        repo.Click+=(_,_)=>Open("https://github.com/Shigz007/DLsiteOrganizer");
        DockPanel.SetDock(repo,Dock.Right);footer.Children.Add(repo);
        var version=typeof(MainWindow).Assembly.GetName().Version?.ToString(3);
        footer.Children.Add(new TextBlock{Text="DLsite Organizer  v"+version,Style=(Style)FindResource("small")});
        body.Children.Add(footer);dialog.ShowDialog();
    }
    (Window,StackPanel) Form(string title,double width=460){
        var body=new StackPanel{Margin=new Thickness(22)};
        var window=new Window{Owner=this,Icon=this.Icon,Width=width,SizeToContent=SizeToContent.Height,WindowStartupLocation=WindowStartupLocation.CenterOwner,
            Title=L.T(title),ResizeMode=ResizeMode.NoResize,ShowInTaskbar=false,Background=Background,Foreground=Foreground,
            FontFamily=FontFamily,FontSize=FontSize,Content=body,UseLayoutRounding=true};
        window.Resources.MergedDictionaries.Add(Resources);
        window.KeyDown+=(_,e)=>{if(e.Key==Key.Escape)window.Close();};
        return(window,body);
    }
    static void AddLabel(StackPanel body,string text){
        body.Children.Add(new TextBlock{Text=L.T(text),Margin=new Thickness(0,4,0,7),TextWrapping=TextWrapping.Wrap,FontSize=13,Foreground=(Brush)body.FindResource("muted")});
    }
    static TextBox Input(StackPanel body,string caption,string? initial){
        AddLabel(body,caption);
        var box=new TextBox{Text=initial??"",Margin=new Thickness(0,0,0,9)};
        body.Children.Add(box);return box;
    }
    Button Btn(Panel body,string label,Action action,bool main=false){
        var icon=label switch{"删除选中"=>"trash","清空全部缓存"=>"trash","7-Zip 许可"=>"info","继续解压"=>"archive",_=>"tick"};
        var b=new Button{Content=L.T(label),Tag=FindResource(icon),Style=(Style)FindResource(main?"primary":label=="7-Zip 许可"?"quiet":typeof(Button)),Margin=new Thickness(0,12,main?0:8,0),MinWidth=main?86:0};
        b.Click+=(_,_)=>action();body.Children.Add(b);return b;
    }
    string? AskPassword(string name,bool again){
        var (d,b)=Form("加密压缩包");
        AddLabel(b,(again?L.T("密码错误，请重试。"):L.T("输入密码，仅用于本次解压。"))+"\n"+name);
        var p=new PasswordBox{Padding=new Thickness(8)};b.Children.Add(p);
        Btn(b,"继续解压",()=>d.DialogResult=true,true).IsDefault=true;
        d.ContentRendered+=(_,_)=>p.Focus();
        return d.ShowDialog()==true?p.Password:null;
    }
    void DoubleClick(object sender,MouseButtonEventArgs e){
        if(e.OriginalSource is DependencyObject obj && ItemsControl.ContainerFromElement(Table,obj) is DataGridRow)EditClick(sender,e);
    }
    void EditClick(object sender,RoutedEventArgs e){
        if(job!=null||Selected is not Row r||r.Done)return;
        if(!Archive.Supported.IsMatch(r.Name)||!File.Exists(r.FilePath)){Notify("请添加支持的压缩包或补齐首卷。");return;}
        var(d,b)=Form("编辑归档信息");
        b.Children.Add(new TextBlock{Text=r.Name,FontSize=17,FontWeight=FontWeights.SemiBold,TextTrimming=TextTrimming.CharacterEllipsis,ToolTip=r.FilePath});
        AddLabel(b,"修改仅用于当前任务，不写入缓存。");
        var id=Input(b,"作品编号",r.Id);
        var title=Input(b,"作品名称",r.Info?.Title);
        var circle=Input(b,"社团名称",r.Info?.Circle);
        AddLabel(b,"分类文件夹");
        var kind=new CategoryPicker(r.Info?.Kind);
        b.Children.Add(kind);
        Btn(b,"应用到当前任务",()=>{
            try{
                var code=id.Text.Trim().ToUpperInvariant();
                if(!WorkId.IsValid(code))throw new IOException("请填写有效的作品编号");
                var w=new Work(code,title.Text.Trim(),circle.Text.Trim(),kind.Value(),"",DateTime.UtcNow);
                w.DirectoryParts();
                r.Id=code;r.Info=w;r.Source="手动确认";Recheck(r);d.DialogResult=true;
            }catch(Exception ex){AppPrompt.Notice(d,"编辑归档信息",ex.Message,true);}
        },true);
        d.ShowDialog();UpdateView();
    }
    void EnableCellCopy(DataGrid grid,Action<string> write){
        var menu=new ContextMenu{Style=(Style)FindResource("actionMenu")};
        var copy=new MenuItem{Header=L.T("复制"),Tag=FindResource("copy"),Style=(Style)FindResource("actionItem")};
        menu.Items.Add(copy);
        string value="";
        menu.Opened+=(_,_)=>{
            value=menu.PlacementTarget is DataGridCell {Content:TextBlock text}?text.Text:"";
            copy.IsEnabled=value.Length>0;
        };
        copy.Click+=(_,_)=>{
            if(value.Length==0)return;
            try{write(value);}
            catch(System.Runtime.InteropServices.ExternalException){
                AppPrompt.Notice(Window.GetWindow(grid),"复制","剪贴板正忙，请重试。");
            }
        };
        var style=new Style(typeof(DataGridCell),(Style)FindResource(typeof(DataGridCell)));
        style.Setters.Add(new Setter(Control.BackgroundProperty,Brushes.Transparent));
        style.Setters.Add(new Setter(FrameworkElement.ContextMenuProperty,menu));
        style.Setters.Add(new EventSetter(UIElement.PreviewMouseRightButtonDownEvent,
            new MouseButtonEventHandler((_,e)=>e.Handled=true)));
        grid.CellStyle=style;
    }
    sealed class CacheTextColumn(Style hint):DataGridTextColumn {
        protected override FrameworkElement GenerateElement(DataGridCell cell,object dataItem){
            var text=(TextBlock)base.GenerateElement(cell,dataItem);
            text.TextTrimming=TextTrimming.CharacterEllipsis;
            var tip=new ToolTip{Style=hint};
            tip.SetBinding(ContentControl.ContentProperty,new Binding(nameof(TextBlock.Text)){Source=text});
            cell.ToolTip=tip;
            ToolTipService.SetInitialShowDelay(cell,650);
            ToolTipService.SetBetweenShowDelay(cell,0);
            ToolTipService.SetShowDuration(cell,25000);
            return text;
        }
    }
    void CacheClick(object sender,RoutedEventArgs e){
        var(d,b)=Form("作品信息缓存",780);
        var count=new TextBlock{FontSize=17,FontWeight=FontWeights.SemiBold,Margin=new Thickness(0,0,0,8)};
        b.Children.Add(count);
        var find=Input(b,"按作品编号、作品名称或社团搜索","");
        var grid=new DataGrid{Height=275,SelectionMode=DataGridSelectionMode.Extended,AutoGenerateColumns=false,
            Style=(Style)FindResource(typeof(DataGrid)),CanUserReorderColumns=false,CanUserResizeColumns=false,
            HorizontalScrollBarVisibility=ScrollBarVisibility.Disabled,VerticalScrollBarVisibility=ScrollBarVisibility.Auto};
        EnableCellCopy(grid,Clipboard.SetText);
        var hint=(Style)FindResource("hint");
        void Col(string header,string path,double width)=>grid.Columns.Add(new CacheTextColumn(hint){
            Header=L.T(header),Binding=new Binding(path),Width=new DataGridLength(width,DataGridLengthUnitType.Star)});
        Col("编号","Id",1.15);Col("作品名称","Title",1.8);Col("社团","Circle",1.25);Col("分类","Kind",.85);Col("查询时间","LocalTime",1.5);
        b.Children.Add(grid);
        void Fill(){
            count.Text=L.T($"已缓存 {db.Items.Count} 个作品")+$"    ·    {db.Bytes/1024d:N1} KB";
            grid.ItemsSource=db.Items.Values.Where(w=>(w.Id+" "+w.Title+" "+w.Circle).Contains(find.Text.Trim(),StringComparison.OrdinalIgnoreCase)).OrderByDescending(w=>w.Time).ToList();
        }
        find.TextChanged+=(_,_)=>Fill();Fill();
        var buttons=new DockPanel{LastChildFill=false};b.Children.Add(buttons);
        Button clear=null!;
        var remove=Btn(buttons,"删除选中",()=>Remove(false));
        clear=Btn(buttons,"清空全部缓存",()=>Remove(true));
        remove.IsEnabled=false;clear.IsEnabled=db.Items.Count>0;
        grid.SelectionChanged+=(_,_)=>remove.IsEnabled=grid.SelectedItems.Count>0;
        void Remove(bool all){
            var items=all?db.Items.Values.ToArray():grid.SelectedItems.Cast<Work>().ToArray();
            if(items.Length==0)return;
            if(new AppPrompt(d,all,items).ShowDialog()==true){
                db.Remove(items);Fill();clear.IsEnabled=db.Items.Count>0;
            }
        }
        Btn(buttons,"7-Zip 许可",()=>{
            var(w,p)=Form("7-Zip 26.06 · www.7-zip.org",650);w.Owner=d;
            p.Children.Add(new TextBox{Text=Archive.Resource("License.txt"),Height=390,IsReadOnly=true,TextWrapping=TextWrapping.Wrap,VerticalScrollBarVisibility=ScrollBarVisibility.Auto});w.ShowDialog();
        });
        DockPanel.SetDock(Btn(buttons,"完成",()=>d.Close(),true),Dock.Right);
        d.ShowDialog();UpdateView();
    }
}
