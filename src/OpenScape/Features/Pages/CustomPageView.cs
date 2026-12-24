using System;
using System.Diagnostics;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;

namespace OpenScape;

// Draws a page both in the island and in the Page Creator preview. It does not depend on App,
// because the Page Creator runs without the island services.
internal static class CustomPageView
{
    internal static FrameworkElement Build(CustomPage page,Func<string,bool> isTicked,Action<string,bool> tick,Action<string> openLink)
    {
        var panel=new StackPanel{Margin=new(3,0,3,0)};
        var title=UI.Text(page.Title,19);title.FontWeight=FontWeights.SemiBold;title.Margin=new(0,0,0,10);panel.Children.Add(title);
        for(int index=0;index<page.Blocks.Count;index++)
        {
            var block=page.Blocks[index];FrameworkElement? view=null;
            switch(block.Type)
            {
                case "heading":var heading=UI.Text(block.Text,15);heading.FontWeight=FontWeights.SemiBold;view=heading;break;
                case "text":view=UI.Text(block.Text,12);break;
                case "link":
                    if(!CustomPage.IsWebLink(block.Url))break;
                    string url=block.Url;var button=UI.Button(block.Text.Length>0?block.Text:url,()=>openLink(url));button.ToolTip=url;button.HorizontalAlignment=HorizontalAlignment.Left;view=button;break;
                case "checklist":
                    var list=new StackPanel();
                    for(int i=0;i<block.Items.Count;i++)
                    {
                        string item=block.Items[i],key=index+":"+item;
                        var check=new CheckBox{Content=item,IsChecked=isTicked(key),Margin=new(0,0,0,6)};
                        check.Click+=(_,_)=>tick(key,check.IsChecked==true);list.Children.Add(check);
                    }
                    view=list;break;
                case "image":
                    if(Picture(block.Data) is {} source)view=new Image{Source=source,MaxHeight=180,Stretch=Stretch.Uniform,HorizontalAlignment=HorizontalAlignment.Left};
                    break;
                case "clock":
                    var clock=UI.Text("",30);view=clock;Live(clock,()=>clock.Text=DateTime.Now.ToString("HH:mm"));break;
                case "countdown":
                    if(!CustomPage.TryDate(block.Date,out var target))break;
                    var days=UI.Text("",15);view=days;
                    Live(days,()=>
                    {
                        int left=(target-DateTime.Today).Days;
                        string when=left>1?left+" days left":left==1?"Tomorrow":left==0?"Today":-left+(left==-1?" day ago":" days ago");
                        days.Text=block.Text.Length>0?block.Text+" · "+when:when;
                    });
                    break;
                case "separator":view=new Border{Height=1,Background=UI.Brush("#35FFFFFF")};break;
            }
            if(view==null)continue;
            view.Margin=new(0,0,0,10);panel.Children.Add(view);
        }
        return panel;
    }
    // The timer only runs while the element is on screen.
    private static void Live(FrameworkElement owner,Action refresh)
    {
        var timer=new DispatcherTimer{Interval=TimeSpan.FromSeconds(5)};timer.Tick+=(_,_)=>refresh();refresh();
        owner.IsVisibleChanged+=(_,_)=>{if(owner.IsVisible){refresh();timer.Start();}else timer.Stop();};
        owner.Unloaded+=(_,_)=>timer.Stop();
    }
    internal static BitmapImage? Picture(string data)
    {
        if(data.Length==0)return null;
        try
        {
            using var stream=new MemoryStream(Convert.FromBase64String(data));
            var image=new BitmapImage();image.BeginInit();image.CacheOption=BitmapCacheOption.OnLoad;image.DecodePixelWidth=800;image.StreamSource=stream;image.EndInit();image.Freeze();return image;
        }
        catch(Exception ex) when(ex is FormatException or NotSupportedException or IOException or ArgumentException or System.Runtime.InteropServices.COMException){return null;}
    }
    internal static void OpenWebLink(string url)
    {
        if(CustomPage.IsWebLink(url))Process.Start(new ProcessStartInfo(url){UseShellExecute=true});
    }
}
