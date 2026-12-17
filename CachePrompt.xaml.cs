using System.Windows;
using System.Windows.Input;

namespace Organizer;
public partial class CachePrompt : Window {
    internal CachePrompt(Window owner, bool all, Work[] items) {
        InitializeComponent();
        Owner=owner;
        Icon=owner.Icon;
        Question.Text=all ? $"清空全部 {items.Length} 条缓存？" : $"删除选中的 {items.Length} 条缓存？";
        Delete.Content=all ? "清空全部" : "删除选中";
        if(items.Length==1) ItemName.Text=$"{items[0].Id}  ·  {items[0].Title}";
        else ItemName.Visibility=Visibility.Collapsed;
        Loaded+=(_,_)=>Keep.Focus();
        PreviewKeyDown+=(_,e)=>{
            if(e.Key is Key.Enter or Key.Escape){
                e.Handled=true;
                DialogResult=false;
            }
        };
    }
    void CancelClick(object sender,RoutedEventArgs e)=>DialogResult=false;
    void DeleteClick(object sender,RoutedEventArgs e)=>DialogResult=true;
}
