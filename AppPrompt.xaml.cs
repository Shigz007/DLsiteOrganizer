using System.Windows;
using System.Windows.Input;
using System.Windows.Media;

namespace Organizer;
public partial class AppPrompt : Window {
    internal const string RecycleText="解压成功后将请求 Windows 回收单卷压缩包，分卷保留。若系统提示永久删除，请选择取消。继续吗？";
    internal AppPrompt(Window? owner,string heading,string message,string? action=null,bool error=false) {
        InitializeComponent();
        if(owner?.IsVisible==true)Owner=owner;
        else WindowStartupLocation=WindowStartupLocation.CenterScreen;
        Question.Text=L.T(heading);
        Detail.Text=L.T(message);
        ItemName.Visibility=Visibility.Collapsed;
        if(action==null){
            Keep.Visibility=Delete.Visibility=Visibility.Collapsed;
            Keep.IsDefault=Keep.IsCancel=false;
            Ok.Visibility=Visibility.Visible;
            Ok.IsDefault=true;
            Glyph.Data=(Geometry)FindResource(error?"warning":"info");
            if(!error){
                Badge.Background=new SolidColorBrush(Color.FromRgb(229,244,240));
                Glyph.Stroke=(Brush)FindResource("accent");
            }
        }else Delete.Content=L.T(action);
        var focus=action==null?Ok:Keep;
        FocusManager.SetFocusedElement(this,focus);
        Loaded+=(_,_)=>focus.Focus();
        PreviewKeyDown+=(_,e)=>{
            if(e.Key is Key.Enter or Key.Escape){
                e.Handled=true;
                DialogResult=action==null && e.Key==Key.Enter;
            }
        };
    }
    internal static void Notice(Window? owner,string heading,string message,bool error=false)=>
        new AppPrompt(owner,heading,message,error:error).ShowDialog();
    internal static AppPrompt AlreadyRunning()=>new(null,"程序已打开","请在原窗口添加文件。");
    internal static AppPrompt Recycle(Window? owner)=>new(owner,"回收源文件？",RecycleText,"继续解压");
    internal AppPrompt(Window owner, bool all, Work[] items)
        :this(owner,all ? $"清空全部 {items.Length} 条缓存？" : $"删除选中的 {items.Length} 条缓存？",
            "只删除本地作品信息。原压缩包、已解压文件和当前队列都会保留。",all ? "清空全部" : "删除选中"){
        Title=L.T("缓存管理");
        if(items.Length==1){
            ItemName.Text=$"{items[0].Id}  ·  {items[0].Title}";
            ItemName.Visibility=Visibility.Visible;
        }
    }
    void CancelClick(object sender,RoutedEventArgs e)=>DialogResult=false;
    void AcceptClick(object sender,RoutedEventArgs e)=>DialogResult=true;
}
