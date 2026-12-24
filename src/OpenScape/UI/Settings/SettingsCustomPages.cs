using System;
using System.Windows;
using System.Windows.Controls;

namespace OpenScape;

public sealed partial class SettingsWindow
{
    private void CustomPagesSettings()
    {
        var list=new StackPanel();
        list.Children.Add(UI.Caption("Pages made with Page Creator appear as panels in your island. Page Creator is an optional choice in OpenScape Setup.",11,UI.Muted));
        foreach(var item in app.Pages.All)
        {
            var custom=item;var row=new DockPanel{Margin=new(0,8,0,0)};
            var remove=UI.CaptionButton("Remove",()=>
            {
                try{app.Pages.Remove(custom.Id);Navigate(current);}
                catch(Exception ex){app.Store.Log(ex);SetSaveFeedback(ex.Message,true);}
            });
            DockPanel.SetDock(remove,Dock.Right);row.Children.Add(remove);row.Children.Add(UI.Text(custom.Title,12));list.Children.Add(row);
        }
        var import=UI.CaptionButton("Import page",()=>
        {
            var dialog=new Microsoft.Win32.OpenFileDialog{Filter=CustomPage.FileFilter,Multiselect=true};
            if(dialog.ShowDialog(this)!=true)return;
            string? error=null;
            foreach(string file in dialog.FileNames)
            {
                try{app.Pages.Import(file);}
                catch(Exception ex){app.Store.Log(ex);error=ex.Message;}
            }
            Navigate(current);if(error!=null)app.Notify("Could not import page",error);
        },true);
        page.Children.Add(Section("Custom pages",list,import));
    }
}
