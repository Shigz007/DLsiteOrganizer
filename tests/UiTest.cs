#if TEST
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using System.Windows.Controls;
using System.Net.Http;
namespace Organizer;
public partial class MainWindow {
    [STAThread]
    public static void UiTestMain(){
        var app=new Application();
        var tmp=Directory.CreateDirectory("ui-"+Guid.NewGuid()).FullName;
        var w=new MainWindow(tmp);
        void MenuShot(FrameworkElement menu,string name){
            menu.UpdateLayout();
            var img=new RenderTargetBitmap((int)Math.Ceiling(menu.ActualWidth),(int)Math.Ceiling(menu.ActualHeight),96,96,PixelFormats.Pbgra32);
            img.Render(menu);
            var encoder=new PngBitmapEncoder();encoder.Frames.Add(BitmapFrame.Create(img));
            using var fs=File.Create(name+".png");encoder.Save(fs);
        }
        void Snap(Window x,string name){
            x.UpdateLayout();
            var content=(FrameworkElement)x.Content;
            var margin=content.Margin;
            var img=new RenderTargetBitmap((int)(content.ActualWidth+margin.Left+margin.Right),(int)(content.ActualHeight+margin.Top+margin.Bottom),96,96,PixelFormats.Pbgra32);img.Render(x);
            var encoder=new PngBitmapEncoder();encoder.Frames.Add(BitmapFrame.Create(img));using var fs=File.Create(name+".png");encoder.Save(fs);
        }
        w.Loaded+=async(_,_)=>{
            try{
                var logo=new VisualBrush(w.Logo);
                var sizes=new[]{16,20,24,32,40,48,64,128,256};
                using(var icon=new BinaryWriter(File.Create("new.ico"))){
                    icon.Write((short)0);icon.Write((short)1);icon.Write((short)sizes.Length);
                    int offset=6+16*sizes.Length;
                    var blobs=new List<byte[]>();
                    foreach(int s in sizes){
                        var draw=new DrawingVisual();
                        using(var dc=draw.RenderOpen())dc.DrawRectangle(logo,null,new Rect(0,0,s,s));
                        var image=new RenderTargetBitmap(s,s,96,96,PixelFormats.Pbgra32);image.Render(draw);
                        var enc=new PngBitmapEncoder();enc.Frames.Add(BitmapFrame.Create(image));
                        using var ms=new MemoryStream();enc.Save(ms);var bytes=ms.ToArray();blobs.Add(bytes);
                        icon.Write((byte)s);icon.Write((byte)s);icon.Write((short)0);icon.Write((short)1);icon.Write((short)32);
                        icon.Write(bytes.Length);icon.Write(offset);offset+=bytes.Length;
                    }
                    foreach(var blob in blobs)icon.Write(blob);
                }
                Snap(w,"empty");
                if(L.Selected!="auto"||L.Resolve("fr-FR")!="en"||L.Resolve("zh-HK")!="zh-Hant")throw new Exception("locale fallback");
                var languages=w.LanguageMenu();languages.IsOpen=true;await Task.Delay(220);
                MenuShot(languages,"languages");languages.IsOpen=false;
                var tip=new ToolTip{PlacementTarget=w.About,Content=w.About.ToolTip,IsOpen=true};
                await Task.Delay(220);MenuShot(tip,"hint");tip.IsOpen=false;
                w.SetLanguage("zh-Hans");
                _=w.Dispatcher.BeginInvoke(DispatcherPriority.ApplicationIdle,new Action(()=>{
                    var dialog=w.OwnedWindows[0];Snap(dialog,"about");dialog.Close();
                }));
                w.AboutClick(w,new());
                w.LookupInput.Focus();w.LookupInput.Text="RJ01499436_trial";w.LookupInput.SelectAll();
                var inputMenu=w.LookupInput.ContextMenu!;
                inputMenu.PlacementTarget=w.LookupInput;inputMenu.IsOpen=true;await Task.Delay(230);
                MenuShot(inputMenu,"textmenu");
                if(((MenuItem)inputMenu.Items[1]).CommandTarget!=w.LookupInput || !((MenuItem)inputMenu.Items[1]).IsEnabled)throw new Exception("wrong copy target");
                inputMenu.IsOpen=false;w.LookupInput.Select(0,0);await Task.Delay(180);
                inputMenu.IsOpen=true;await Task.Delay(200);
                if(((MenuItem)inputMenu.Items[1]).IsEnabled)throw new Exception("empty selection");
                inputMenu.IsOpen=false;
                w.db.Items["RJ01499436"]=new("RJ01499436","淫呪の迷宮 ～ミラと遊蕩の主～","GrayGreed","Game","RPG",DateTime.UtcNow);
                w.DirectLookup(false);
                if(w.displayed?.Kind!="Game" || w.db.Items["RJ01499436"].Kind!="Game")throw new Exception("trial lookup");
                var initialRoot=w.root;
                w.root=tmp;w.UpdateView();
                if(!w.lookupPath.Contains(@"\TrialGame\"))throw new Exception("trial path");
                w.root=initialRoot;w.UpdateView();
                Snap(w,"trial");
                w.db.Items.Remove("RJ01499436");
                if(w.Icon is not BitmapFrame frame || frame.Decoder?.Frames.Count!=sizes.Length)
                    throw new Exception("Missing multi-size window icon");
                var check=w.Form("Icon check").Item1;
                if(check.Icon!=w.Icon)throw new Exception("Mismatched dialog icon");
                check.Close();
                const string key="RJ01760920";
                if(Environment.GetEnvironmentVariable("LIVE")!="1")
                    w.db.Items[key]=new(key,"清掃員伝説EX","三しょく工房","Game","SLN",DateTime.UtcNow);
                w.LookupInput.Text="RJ0";w.DirectLookup(false);
                if(w.job!=null||w.LookupPanel.IsVisible)throw new Exception("invalid number");
                w.LookupInput.Text=" rj01760920 ";w.DirectLookup(false);
                while(w.job!=null)await Task.Delay(100);
                if(w.displayed?.Title!="清掃員伝説EX" || w.rows.Count!=0)throw new Exception(w.Status.Text);
                Snap(w,"direct");
                w.root=tmp;w.UpdateView();
                if(w.lookupPath!=Path.Combine(tmp,"Game","三しょく工房","清掃員伝説EX"))throw new Exception("incorrect path");
                int sent=0;
                w.db.TestHandler=()=>new FakeHandler(()=>sent++,429,90);
                w.DirectLookup(false);
                if(sent!=0 || w.lookupSource!="本地缓存")throw new Exception("cache missed");
                var f=Path.Combine(tmp,"RJ01760920.zip");File.Copy("test.zip",f);
                w.Add([f]);
                while(w.job!=null)await Task.Delay(100);
                if(w.rows[0].Source!="本地缓存" || sent!=0)throw new Exception("cache not shared");
                Snap(w,"queue");
                var actions=w.Table.ContextMenu!;
                actions.PlacementTarget=w.Table;actions.IsOpen=true;
                await Task.Delay(200);MenuShot(actions,"queue-menu");actions.IsOpen=false;
                w.Width=w.MinWidth;w.Height=w.MinHeight;
                await Task.Delay(180);Snap(w,"compact");
                var path=w.rows[0].Target;
                foreach(var code in L.Codes){
                    w.SetLanguage(code);await Task.Delay(100);
                    Snap(w,"queue-"+code);
                    if(w.rows[0].Target!=path||w.rows[0].Title!="清掃員伝説EX"||
                        !Equals(w.CacheButton.Content,L.T("缓存管理"))||w.rows[0].State!=L.T("等待解压")||
                        File.ReadAllText(Path.Combine(tmp,"language.txt"))!=code)throw new Exception("language "+code);
                }
                w.SetLanguage("en");
                if(L.T("完成 1 项，跳过或失败 0 项")!="Done: 1 · Skipped or failed: 0")throw new Exception("translation format");
                if(!w.Details.IsVisible||w.LookupPanel.IsVisible)throw new Exception("expected queue preview");
                double queueHeight=w.Table.ActualHeight;
                w.DirectLookup(false);
                while(w.job!=null)await Task.Delay(100);
                Snap(w,"compact-search");
                if(w.Details.IsVisible||!w.LookupPanel.IsVisible||Math.Abs(w.Table.ActualHeight-queueHeight)>1)
                    throw new Exception("search changed queue height");
                w.HideLookup(w,new());w.UpdateLayout();
                if(!w.Details.IsVisible||w.LookupPanel.IsVisible)throw new Exception("queue preview not restored");
                if(!w.Start.IsEnabled)throw new Exception(w.rows[0].State);
                Exception? menuFailure=null;
                _=w.Dispatcher.BeginInvoke(DispatcherPriority.ApplicationIdle,new Action(async ()=>{
                    var dialog=w.OwnedWindows[0];
                    try{
                        Snap(dialog,"cache");
                        var grid=((StackPanel)dialog.Content).Children.OfType<DataGrid>().Single();
                        if(grid.CanUserReorderColumns||grid.CanUserResizeColumns||
                           grid.HorizontalScrollBarVisibility!=ScrollBarVisibility.Disabled||
                           grid.VerticalScrollBarVisibility!=ScrollBarVisibility.Auto)
                            throw new Exception("cache columns can move or scroll sideways");
                        var info=(Work)grid.Items[0];
                        foreach(var recycle in new[]{false,true})
                        foreach(var mode in new[]{"enter","escape","close","confirm"}){
                            bool all=mode is "escape" or "confirm";
                            var prompt=recycle?AppPrompt.Recycle(dialog):new AppPrompt(dialog,all,all?[info,info with{Id="RJ123456"}]:[info]);
                            bool safe=false;
                            prompt.ContentRendered+=(_,_)=>{
                                safe=prompt.Keep.IsKeyboardFocused && prompt.Keep.IsDefault && !prompt.Delete.IsDefault;
                                Snap(prompt,recycle?"recycle":all?"prompt-all":"prompt-one");
                                if(mode=="close")prompt.Close();
                                else if(mode=="confirm")prompt.Delete.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                                else prompt.RaiseEvent(new System.Windows.Input.KeyEventArgs(System.Windows.Input.Keyboard.PrimaryDevice,
                                    PresentationSource.FromVisual(prompt)!,0,mode=="escape"?System.Windows.Input.Key.Escape:System.Windows.Input.Key.Enter)
                                    {RoutedEvent=UIElement.PreviewKeyDownEvent});
                            };
                            bool result=prompt.ShowDialog()==true;
                            if(!safe||result!=(mode=="confirm"))throw new Exception("confirmation error "+mode+" "+safe+" "+result);
                        }
                        string copied="";
                        w.EnableCellCopy(grid,s=>copied=s);grid.UpdateLayout();
                        string[] expected=[info.Id,info.Title,info.Circle,info.Kind,info.LocalTime];
                        for(int i=0;i<5;i++){
                            var text=grid.Columns[i].GetCellContent(info);
                            DependencyObject v=text;
                            while(v is not DataGridCell)v=VisualTreeHelper.GetParent(v);
                            var cell=(DataGridCell)v;
                            if(text is not TextBlock {TextTrimming:TextTrimming.CharacterEllipsis}||
                               cell.ToolTip is not ToolTip cacheTip||!Equals(cacheTip.Content,expected[i])||
                               ToolTipService.GetInitialShowDelay(cell)!=650||ToolTipService.GetBetweenShowDelay(cell)!=0)
                                throw new Exception("cache hover text mismatch "+i);
                            var menu=cell.ContextMenu!;
                            menu.PlacementTarget=cell;menu.IsOpen=true;
                            await Task.Delay(160);
                            if(i==0)MenuShot(menu,"cell-menu");
                            if(menu.Items.Count!=1)throw new Exception("extra actions");
                            var action=(MenuItem)menu.Items[0];
                            action.RaiseEvent(new RoutedEventArgs(MenuItem.ClickEvent));
                            if(copied!=expected[i])throw new Exception("copy mismatch "+i+" "+copied);
                            menu.IsOpen=false;await Task.Delay(100);
                        }
                    }catch(Exception ex){menuFailure=ex;}
                    finally{dialog.Close();}
                }));
                w.CacheClick(w,new());
                if(menuFailure!=null)throw menuFailure;
                _=w.Dispatcher.BeginInvoke(DispatcherPriority.ApplicationIdle,new Action(async ()=>{
                    var dialog=w.OwnedWindows[0];
                    try{
                        Snap(dialog,"edit");
                        var picker=((StackPanel)dialog.Content).Children.OfType<CategoryPicker>().Single();
                        picker.Choices.IsDropDownOpen=true;
                        await Task.Delay(150);
                        if(picker.Choices.ItemContainerGenerator.ContainerFromIndex(12) is not ComboBoxItem last || !last.IsVisible)
                            throw new Exception("missing custom choice");
                        picker.Choices.SelectedIndex=12;
                        picker.Choices.IsDropDownOpen=false;
                        picker.Custom.Text="MyCollection";
                        dialog.UpdateLayout();
                        Snap(dialog,"edit-custom");
                        if(!picker.Custom.IsVisible||picker.Value()!="MyCollection")throw new Exception("custom input");
                    }catch(Exception ex){menuFailure=ex;}
                    finally{dialog.Close();}
                }));
                w.EditClick(w,new());
                if(menuFailure!=null)throw menuFailure;
                w.DirectLookup(true);
                while(w.job!=null)await Task.Delay(100);
                if(sent!=1||w.db.PauseMessage==null||w.displayed==null||!w.Status.Text.Contains("429"))throw new Exception("429 not handled");
                w.DirectLookup(true);
                if(sent!=1)throw new Exception("pause bypass");
                w.DirectLookup(false);
                if(w.lookupSource!="本地缓存"||sent!=1)throw new Exception("offline cache failed");
                var reload=new Catalog(tmp);reload.Load();
                if(reload.PauseMessage==null)throw new Exception("pause lost");
                w.db.Remove(w.db.Items.Values);w.UpdateView();
                if(w.LookupPanel.IsVisible || w.rows.Count!=1)throw new Exception("cache clearing");
                w.StartClick(w,new());
                while(w.job!=null)await Task.Delay(100);
                Snap(w,"finish");
                if(!w.rows[0].Done)throw new Exception(w.rows[0].State);
                w.ClearClick(w,new());
                w.db.Items["RJ01499436"]=new("RJ01499436","淫呪の迷宮 ～ミラと遊蕩の主～","GrayGreed","Game","RPG",DateTime.UtcNow);
                string demo=Path.Combine(tmp,"RJ01499436_trial.zip"),full=Path.Combine(tmp,"RJ01499436.zip");
                File.Copy("test.zip",demo);File.Copy("test.zip",full);
                w.Add([demo,full]);
                while(w.job!=null)await Task.Delay(80);
                if(w.rows[0].Kind!="TrialGame"||w.rows[1].Kind!="Game"||sent!=1)throw new Exception("edition routing failure");
                w.StartClick(w,new());
                while(w.job!=null)await Task.Delay(80);
                if(w.rows.Any(r=>!r.Done||!Directory.Exists(r.Target))||w.db.Items.Count!=1)throw new Exception("edition extraction failure");
                File.WriteAllText("ui-result.txt","PASS");
            }catch(Exception e){File.WriteAllText("ui-result.txt",e.ToString());}
            finally{Archive.Cleanup();app.Shutdown();}
        };
        app.Run(w);
    }
}
class UiRunner {
    [STAThread]
    public static void Main()=>MainWindow.UiTestMain();
}
class FakeHandler(Action count,int status,int? seconds):HttpMessageHandler{
    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage req,CancellationToken token){
        count();
        var result=new HttpResponseMessage((System.Net.HttpStatusCode)status);
        if(seconds.HasValue)result.Headers.RetryAfter=new System.Net.Http.Headers.RetryConditionHeaderValue(TimeSpan.FromSeconds(seconds.Value));
        return Task.FromResult(result);
    }
}
#endif
