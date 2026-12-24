using System;
using System.Linq;
using System.Windows;

namespace OpenScape;

public sealed partial class OverlayWindow
{
    private const string CustomPagePrefix="custom:";
    private static bool IsCustomPage(string page)=>page.StartsWith(CustomPagePrefix,StringComparison.Ordinal);
    private string[] CustomPageIds()=>app.Pages.All.Select(p=>CustomPagePrefix+p.Id).ToArray();
    private FrameworkElement BuildCustomPage(CustomPage page)
        =>CustomPageView.Build(page,item=>app.Pages.IsTicked(page.Id,item),(item,value)=>app.Pages.SetTicked(page.Id,item,value),url=>
        {
            try{CustomPageView.OpenWebLink(url);Collapse();}
            catch(Exception ex){app.Store.Log(ex);app.Notify("Could not open link",ex.Message);}
        });
    private void CustomPagesChanged()
    {
        bodyDirty=true;
        if(expanded){EnsureBody();ResizeToolPanel();}
    }
}
