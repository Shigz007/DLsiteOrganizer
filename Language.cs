using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using System.ComponentModel;
using System.Windows.Data;
using System.Windows.Markup;
namespace Organizer;

public class TrExtension(string key):MarkupExtension,IValueConverter {
    internal sealed class Change : INotifyPropertyChanged {
        public int Revision {get;private set;}
        public event PropertyChangedEventHandler? PropertyChanged;
        public void Refresh(){
            Revision++;
            PropertyChanged?.Invoke(this,new(nameof(Revision)));
        }
    }
    internal static readonly Change Locale=new();
    public override object ProvideValue(IServiceProvider services)=>
        new Binding(nameof(Change.Revision)){Source=Locale,Mode=BindingMode.OneWay,Converter=this}.ProvideValue(services);
    public object Convert(object value,Type targetType,object parameter,CultureInfo culture)=>L.T(key);
    public object ConvertBack(object value,Type targetType,object parameter,CultureInfo culture)=>Binding.DoNothing;
}

static class L {
    public static readonly string[] Codes=["zh-Hans","en","ja","ko","zh-Hant"];
    static readonly Dictionary<string,string[]> strings=Archive.Resource("Languages.txt")
        .Split('\n',StringSplitOptions.RemoveEmptyEntries).Select(line=>line.TrimEnd('\r').Split('|')).ToDictionary(a=>a[0]);
    static readonly Dictionary<string,Regex> templates=strings.Keys.Where(k=>k.Contains("{0}"))
        .ToDictionary(k=>k,k=>new Regex("^"+Regex.Escape(k).Replace(@"\{0}",k.StartsWith("{0}")?@"(\d+)":"(.+?)").Replace(@"\{1}","(.+?)")+"$"));
    static int index;
    public static string Selected{get;private set;}="auto";
    public static string Resolve(string tag){
        var parts=tag.ToLowerInvariant().Split('-');
        return parts[0] switch{
            "zh"=>parts.Any(p=>p is "hant" or "tw" or "hk" or "mo" or "cht")?"zh-Hant":"zh-Hans",
            "ja"=>"ja","ko"=>"ko",_=>"en"
        };
    }
    public static void Load(string dir){
        var path=Path.Combine(dir,"language.txt");
        string code="auto";
        try{if(File.Exists(path))code=File.ReadAllText(path).Trim();}catch(IOException){}
        Apply(code);
    }
    public static void Apply(string code){
        Selected=Codes.Contains(code)?code:"auto";
        var active=Selected=="auto"?Resolve(CultureInfo.CurrentUICulture.Name):Selected;
        index=Array.IndexOf(Codes,active);
        TrExtension.Locale.Refresh();
    }
    public static string T(string key){
        if(index==0||string.IsNullOrEmpty(key))return key;
        if(strings.TryGetValue(key,out var row))return row[index];
        if(key.StartsWith("HTTP ")&&key.Contains('。')){
            int i=key.IndexOf('。');
            return key[..i]+". "+T(key[(i+1)..]);
        }
        foreach(var (template,regex) in templates){
            var m=regex.Match(key);
            if(m.Success)return string.Format(CultureInfo.InvariantCulture,strings[template][index],m.Groups.Cast<Group>().Skip(1).Select(g=>g.Value).ToArray<object>());
        }
        return key;
    }
}

public partial class MainWindow {
    string settingsDir="";
    string lastMessage="首次查询会向 DLsite 发送作品编号";
    string StatusMessage{set{lastMessage=value;Status.Text=L.T(value);}}
    readonly string[] headings=["压缩包","作品名称","社团","分类","状态"];
    void SetLanguage(string code){
        var path=Path.Combine(settingsDir,"language.txt");
        try{File.WriteAllText(path,code);}
        catch(Exception ex)when(ex is IOException or UnauthorizedAccessException){Notify(ex.Message);return;}
        L.Apply(code);
        Relabel();
        UpdateView();
    }
    void Relabel(){
        for(int i=0;i<headings.Length;i++)Table.Columns[i].Header=L.T(headings[i]);
        Status.Text=L.T(lastMessage);
    }
    ContextMenu LanguageMenu(){
        var menu=new ContextMenu{Style=(Style)FindResource("actionMenu"),PlacementTarget=Globe,
            Placement=PlacementMode.Bottom,HorizontalOffset=-130,MinWidth=174};
        foreach(var (code,label) in new[]{("auto",L.T("跟随系统")),("zh-Hans","简体中文"),("zh-Hant","繁體中文"),("ja","日本語"),("en","English"),("ko","한국어")}){
            bool active=code==L.Selected;
            var item=new MenuItem{Header=label,Style=(Style)FindResource("actionItem"),Tag=active?FindResource("tick"):Geometry.Empty,IsChecked=active};
            if(active)item.Foreground=(Brush)FindResource("accent");
            item.Click+=(_,_)=>{if(!active)SetLanguage(code);};
            menu.Items.Add(item);
        }
        return menu;
    }
    void LanguageClick(object sender,RoutedEventArgs e)=>LanguageMenu().IsOpen=true;
}
