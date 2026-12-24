using System;
using System.IO;

namespace OpenScape;

internal static class CustomPageTests
{
    internal static void Run(Action<string,bool> test)
    {
        var page=new CustomPage{Title="Home"};
        page.Blocks.Add(new(){Type="link",Text="Docs",Url="https://example.com"});
        page.Blocks.Add(new(){Type="checklist",Items=new(){"One","Two"}});
        var copy=CustomPage.Parse(page.Serialize());
        test("Custom page round trip",copy.Id==page.Id && copy.Title=="Home" && copy.Blocks.Count==2 && copy.Blocks[1].Items.Count==2);
        var unsafePage=CustomPage.Parse("{\"format\":\"openscape-page\",\"id\":\"..\\\\..\\\\x\",\"blocks\":[{\"type\":\"link\",\"url\":\"file:///C:/Windows/System32/cmd.exe\"},{\"type\":\"program\"}]}");
        test("Custom page rejects programs and unsafe ids",unsafePage.Blocks.Count==1 && unsafePage.Blocks[0].Url.Length==0 && Guid.TryParseExact(unsafePage.Id,"N",out _));
        bool refused=false;try{CustomPage.Parse("{\"format\":\"other\"}");}catch(InvalidDataException){refused=true;}
        test("Custom page refuses foreign files",refused);
        string root=Path.Combine(Path.GetTempPath(),"openscape-pages-"+Guid.NewGuid().ToString("N"));
        try
        {
            Directory.CreateDirectory(root);string file=Path.Combine(root,"home"+CustomPage.Extension);File.WriteAllText(file,page.Serialize());
            var library=new CustomPageLibrary(root,_=>{});library.Import(file);library.Import(file);
            test("Importing the same page replaces it",library.All.Count==1);
            library.SetTicked(page.Id,"1:One",true);
            test("Custom checklist state persists",new CustomPageLibrary(root,_=>{}).IsTicked(page.Id,"1:One"));
            library.Remove(page.Id);test("Custom page removal",new CustomPageLibrary(root,_=>{}).All.Count==0);
        }
        finally{if(Directory.Exists(root))Directory.Delete(root,true);}
    }
}
