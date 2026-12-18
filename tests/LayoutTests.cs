#if LAYOUT
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
namespace Organizer;
public partial class MainWindow {
    internal void LayoutChecks(){
        var content=(Grid)Content;
        Content=null;
        var surface=new Border{Child=content,Background=Brushes.White,Resources=Resources,
            UseLayoutRounding=true,Padding=new Thickness(0)};
        surface.SetValue(System.Windows.Documents.TextElement.FontFamilyProperty,FontFamily);
        surface.SetValue(System.Windows.Documents.TextElement.FontSizeProperty,FontSize);
        surface.SetValue(System.Windows.Documents.TextElement.ForegroundProperty,Foreground);
        void Draw(FrameworkElement item,int w,int h,string name){
            item.Measure(new Size(w,h));item.Arrange(new Rect(0,0,w,h));item.UpdateLayout();
            item.Dispatcher.Invoke(()=>{},System.Windows.Threading.DispatcherPriority.ContextIdle);
            item.UpdateLayout();
            var bmp=new RenderTargetBitmap(w,h,96,96,PixelFormats.Pbgra32);
            bmp.Render(item);var file=new PngBitmapEncoder();
            file.Frames.Add(BitmapFrame.Create(bmp));using var dst=File.Create(name+".png");file.Save(dst);
        }
        if(L.Resolve("de-DE")!="en"||L.Resolve("zh-HK")!="zh-Hant"||L.Selected!="auto")throw new Exception("system locale");
        var fixture=new Work("RJ01760920","清掃員伝説EX","三しょく工房","Game","SLN",DateTime.UtcNow);
        root=@"D:\DLsiteNest Library";
        var item=new Row("RJ01760920.zip"){Id=fixture.Id,Info=fixture,Source="本地缓存",State="等待解压",Target=Path.Combine(root,fixture.Kind,fixture.Circle,fixture.Title),Ready=true};
        foreach(var code in L.Codes){
            rows.Clear();StatusMessage="首次查询会向 DLsite 发送作品编号";SetLanguage(code);
            if(File.ReadAllText(Path.Combine(settingsDir,"language.txt"))!=code)throw new Exception("write");
            L.Load(settingsDir);
            Draw(surface,916,593,"home-"+code);
            rows.Add(item);Table.SelectedItem=item;UpdateView();
            StatusMessage="已添加 1 项，1 项可解压";
            Draw(surface,766,503,"small-"+code);
            Console.WriteLine(string.Join(",",Table.Columns.Select(col=>col.ActualWidth)));
            if(!Equals(CacheButton.Content,L.T("缓存管理"))||!Equals(About.ToolTip,L.T("关于软件与作者"))||item.Info!=fixture||L.Selected!=code)throw new Exception("incorrect labels "+code+" "+CacheButton.Content);
            Console.WriteLine(code+" "+CacheButton.Content+" "+Status.Text+" "+Detail.Text);
            if(code=="en" && L.T("完成 1 项，跳过或失败 0 项")!="Done: 1 · Skipped or failed: 0")throw new Exception("format");
            var menu=LanguageMenu();
            void PromptPreview(AppPrompt prompt,string label,bool confirm){
                if(prompt.Keep.IsDefault!=confirm || prompt.Ok.IsDefault==confirm ||
                    prompt.Delete.Visibility!=(confirm?Visibility.Visible:Visibility.Collapsed) ||
                    prompt.Detail.Text.Length==0)throw new Exception("dialog "+label);
                var panel=(StackPanel)prompt.Content;
                prompt.Content=null;
                var preview=new Border{Child=panel,Background=Brushes.White,Resources=prompt.Resources};
                preview.SetValue(System.Windows.Documents.TextElement.FontFamilyProperty,FontFamily);
                preview.Measure(new Size(438,double.PositiveInfinity));
                Draw(preview,438,(int)Math.Ceiling(preview.DesiredSize.Height),label+"-"+code);
            }
            PromptPreview(AppPrompt.AlreadyRunning(),"running",false);
            PromptPreview(AppPrompt.Recycle(this),"recycle",true);
            PromptPreview(new AppPrompt(this,false,[fixture]),"delete",true);
            PromptPreview(new AppPrompt(this,"操作失败",new string('x',1000),error:true),"error",false);
            var picker=new CategoryPicker("TrialGame");
            var group=new StackPanel{Margin=new Thickness(22)};
            var editor=new Border{Child=group,Resources=Resources,Background=Brushes.White};
            editor.SetValue(System.Windows.Documents.TextElement.FontFamilyProperty,FontFamily);
            editor.SetValue(System.Windows.Documents.TextElement.FontSizeProperty,FontSize);
            AddLabel(group,"分类文件夹");
            group.Children.Add(picker);
            Draw(editor,444,116,"category-"+code);
            var combo=picker.Choices;
            if(combo.Template.FindName("PART_Popup",combo)==null||combo.Items.Count!=13||picker.Value()!="TrialGame")
                throw new Exception("category picker");
            foreach(var name in Catalog.Categories){
                combo.SelectedItem=name;
                if(picker.Value()!=name||picker.Custom.Visibility!=Visibility.Collapsed)throw new Exception(name);
            }
            combo.SelectedIndex=12;
            if(!Equals(combo.SelectedItem,L.T("自定义"))||picker.Custom.Visibility!=Visibility.Visible)throw new Exception("custom");
            try{picker.Value();throw new Exception("missing custom");}catch(IOException){}
            picker.Custom.Text="MyCollection";
            combo.SelectedIndex=0;
            combo.SelectedIndex=12;
            Draw(editor,444,162,"custom-"+code);
            if(picker.Value()!="MyCollection"||new CategoryPicker(picker.Value()).Value()!=picker.Value())throw new Exception("restore custom");
            try{new CategoryPicker("").Value();throw new Exception("unselected");}catch(IOException){}
            if(menu.Items.Count!=6||menu.Items.Cast<MenuItem>().Count(x=>x.IsChecked)!=1)throw new Exception("checkmark");
            if(code=="zh-Hans"){
                Draw(menu,178,231,"languages");
                var tip=new ToolTip{Style=(Style)FindResource("hint"),Content=About.ToolTip};
                Draw(tip,134,48,"tip");
            }
        }
        SetLanguage("auto");
        Console.WriteLine("PASS");
    }
}
class LayoutTests {
    [STAThread]
    static void Main(){
        var app=new Application();
        new MainWindow(Directory.CreateTempSubdirectory("layout-").FullName).LayoutChecks();
    }
}
#endif
