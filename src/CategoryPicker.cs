using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;

namespace Organizer;

internal sealed class CategoryPicker : StackPanel {
    internal readonly ComboBox Choices=new();
    internal readonly TextBox Custom=new(){Margin=new Thickness(0,8,0,0)};
    bool IsCustom=>Choices.SelectedIndex==Choices.Items.Count-1;

    internal CategoryPicker(string? initial){
        Margin=new Thickness(0,0,0,9);
        Choices.SetResourceReference(StyleProperty,"categorySelector");
        AutomationProperties.SetName(Choices,L.T("分类文件夹"));
        AutomationProperties.SetName(Custom,L.T("请输入自定义文件夹名称"));
        Children.Add(Choices);
        Children.Add(Custom);
        foreach(var category in Catalog.Categories)Choices.Items.Add(category);
        Choices.Items.Insert(1,"TrialGame");
        Choices.Items.Add(L.T("自定义"));
        var selected=string.IsNullOrWhiteSpace(initial)?-1:Choices.Items.IndexOf(initial);
        if(!string.IsNullOrWhiteSpace(initial) && (selected<0 || selected==Choices.Items.Count-1)){
            Custom.Text=initial;
            selected=Choices.Items.Count-1;
        }
        Choices.SelectedIndex=selected;
        void Refresh()=>Custom.Visibility=IsCustom?Visibility.Visible:Visibility.Collapsed;
        Refresh();
        Choices.SelectionChanged+=(_,_)=>Refresh();
        Choices.DropDownClosed+=(_,_)=>{if(IsCustom)Custom.Focus();};
    }

    internal string Value(){
        if(Choices.SelectedIndex<0)throw new IOException("请选择分类");
        if(!IsCustom)return (string)Choices.SelectedItem;
        var value=Custom.Text.Trim();
        if(value.Length==0)throw new IOException("请输入自定义文件夹名称");
        return value;
    }
}
