using System.Windows;
using System.Windows.Input;
using System.Windows.Controls;

namespace Organizer;
public partial class MainWindow {
    string lookupId="",lookupPath="",lookupSource="";
    Work? displayed;

    void LookupKey(object sender,KeyEventArgs e){
        if(e.Key==Key.Enter){e.Handled=true;DirectLookup(false);}
        if(e.Key==Key.Escape){e.Handled=true;HideLookup(sender,e);}
    }
    void LookupClick(object sender,RoutedEventArgs e)=>DirectLookup(false);
    void ForceLookupClick(object sender,RoutedEventArgs e)=>DirectLookup(true);
    void LookupChanged(object sender,TextChangedEventArgs e){
        if(LookupHint==null||LookupPanel==null)return;
        LookupHint.Visibility=LookupInput.Text.Length==0?Visibility.Visible:Visibility.Collapsed;
        HideLookup(sender,e);
    }
    void SyncDetails()=>Details.Visibility=rows.Count>0 && LookupPanel.Visibility!=Visibility.Visible
        ? Visibility.Visible : Visibility.Collapsed;
    void HideLookup(object sender,RoutedEventArgs e)=>DismissResult();
    void DismissResult(){
        LookupPanel.Visibility=Visibility.Collapsed;
        displayed=null;lookupPath=lookupId=lookupSource="";
        SyncDetails();
    }
    void CopyLookupPath(object sender,RoutedEventArgs e){
        if(lookupPath.Length==0)return;
        try{Clipboard.SetText(lookupPath);StatusMessage="已复制预计解压路径";}
        catch(System.Runtime.InteropServices.ExternalException){StatusMessage="剪贴板正忙，请重试。";}
    }
    void UpdateLookup(){
        if(lookupId.Length==0)return;
        if(!db.Items.TryGetValue(lookupId,out var info)){
            DismissResult();
            return;
        }
        if(displayed!=null && displayed!=info)lookupSource="已更新";
        displayed=info;
        info=Archive.ForEdition(info,Archive.IsTrial(LookupInput.Text));
        lookupPath="";
        string note="";
        try{
            if(info.Kind=="")note="分类待确认";
            else if(string.IsNullOrEmpty(root))note="选择目录后可预览路径";
            else{
                lookupPath=info.Folder(root);
                if(Directory.Exists(lookupPath))note="目录已存在";
            }
        }catch(Exception ex) when(ex is IOException or ArgumentException or UnauthorizedAccessException){
            note=ex.Message;
        }
        LookupPath.Text=lookupPath.Length>0?DisplayPath(lookupPath):info.Title;
        LookupPath.ToolTip=lookupPath.Length>0?lookupPath:info.Title;
        LookupInfo.Text=string.Join("  ·  ",new[]{info.Id,L.T(lookupSource),info.Circle,info.Kind,L.T(note)}.Where(x=>x.Length>0));
        CopyPath.IsEnabled=lookupPath.Length>0;
        LookupPanel.Visibility=Visibility.Visible;
        SyncDetails();
    }
    void DirectLookup(bool force){
        if(job!=null)return;
        string input=LookupInput.Text.Trim();
        bool trial=Archive.IsTrial(input);
        string id=(trial?input.Split('_')[0]:input).ToUpperInvariant();
        if(!Regex.IsMatch(id,@"^RJ[0-9]{6,9}$")){
            StatusMessage="请输入 RJ 和 6 至 9 位数字，例如 RJ01169914";
            LookupInput.Focus();LookupInput.SelectAll();return;
        }
        LookupInput.Text=id+(trial?"_trial":"");
        lookupId=id;
        bool cached=db.Items.ContainsKey(id);
        Run(async ct=>{
            Progress.Value=0;Progress.IsIndeterminate=true;
            StatusMessage=$"正在查询 {id}…";
            try{
                var work=await db.Lookup(id,force,ct);
                lookupSource=cached&&!force?"本地缓存":"官网查询";
                displayed=work;
                StatusMessage=cached&&!force?"已读取本地缓存":"已更新作品缓存";
            }catch(IOException ex){
                lookupSource="本地缓存";
                StatusMessage=ex.Message;
            }finally{Progress.IsIndeterminate=false;}
        });
    }
}
