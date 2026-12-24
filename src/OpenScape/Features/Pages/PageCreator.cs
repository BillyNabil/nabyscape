using System;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using Microsoft.Win32;

namespace OpenScape;

// The optional second app chosen during setup: it writes page files that Settings can import.
internal static class PageCreator
{
    internal static void Run()
    {
        var application=new Application();application.Resources.MergedDictionaries.Add(new ResourceDictionary{Source=new Uri("/OpenScape;component/Theme.xaml",UriKind.Relative)});
        application.DispatcherUnhandledException+=(_,e)=>{e.Handled=true;MessageBox.Show(e.Exception.Message,"OpenScape Page Creator",MessageBoxButton.OK,MessageBoxImage.Warning);};
        application.Run(CreateWindow());
    }
    internal static Window CreateWindow()
    {
        var page=new CustomPage();bool dirty=false,loading=false;
        var window=new Window{Title="OpenScape Page Creator",Width=920,Height=660,MinWidth=760,MinHeight=480,WindowStartupLocation=WindowStartupLocation.CenterScreen,Background=UI.Brush("#101114")};
        window.Icon=System.Windows.Media.Imaging.BitmapFrame.Create(new Uri("pack://application:,,,/Assets/island.ico"));window.SourceInitialized+=(_,_)=>Native.DarkTitleBar(window);
        var title=UI.Input("Page title",page.Title);title.MaxLength=CustomPage.MaxTitle;
        var editors=new StackPanel();var preview=new ContentControl{Focusable=false};
        var status=UI.Text("Add blocks, then save your page and import it in OpenScape Settings.",11,UI.Muted);
        void Preview()=>preview.Content=CustomPageView.Build(page,_=>false,(_,_)=>{},url=>status.Text="Link: "+url);
        void Changed(){if(loading)return;dirty=true;Preview();}
        title.TextChanged+=(_,_)=>{page.Title=title.Text;Changed();};

        TextBox Field(string name,string value,Action<string> set,bool multiline=false)
        {
            var box=UI.Input(name,value);box.ToolTip=name;box.Margin=new(0,4,0,0);box.MaxLength=CustomPage.MaxText;
            if(multiline){box.AcceptsReturn=true;box.TextWrapping=TextWrapping.Wrap;box.MinHeight=70;box.MaxHeight=180;box.VerticalScrollBarVisibility=ScrollBarVisibility.Auto;box.VerticalContentAlignment=VerticalAlignment.Top;}
            box.TextChanged+=(_,_)=>{set(box.Text);Changed();};return box;
        }
        void Editors()
        {
            editors.Children.Clear();
            for(int i=0;i<page.Blocks.Count;i++)
            {
                int index=i;var block=page.Blocks[i];var content=new StackPanel();
                var header=new DockPanel();
                void Move(int delta){int to=index+delta;if(to<0 || to>=page.Blocks.Count)return;(page.Blocks[index],page.Blocks[to])=(page.Blocks[to],page.Blocks[index]);Editors();Changed();}
                var up=UI.Button("↑",()=>Move(-1));UI.Named(up,"Move up");up.IsEnabled=i>0;var down=UI.Button("↓",()=>Move(1));UI.Named(down,"Move down");down.IsEnabled=i<page.Blocks.Count-1;
                var tools=UI.Row(up,down,UI.Button("Remove",()=>{page.Blocks.RemoveAt(index);Editors();Changed();}));DockPanel.SetDock(tools,Dock.Right);header.Children.Add(tools);
                header.Children.Add(UI.Text(char.ToUpperInvariant(block.Type[0])+block.Type[1..],12,UI.Muted));content.Children.Add(header);
                switch(block.Type)
                {
                    case "heading":content.Children.Add(Field("Heading",block.Text,v=>block.Text=v));break;
                    case "text":content.Children.Add(Field("Text",block.Text,v=>block.Text=v,true));break;
                    case "link":
                        content.Children.Add(UI.Text("Button label",11,UI.Muted));content.Children.Add(Field("Button label",block.Text,v=>block.Text=v));
                        content.Children.Add(UI.Text("Web address (http or https)",11,UI.Muted));content.Children.Add(Field("Web address",block.Url,v=>block.Url=v.Trim()));break;
                    case "checklist":
                        content.Children.Add(UI.Text("One item per line",11,UI.Muted));
                        content.Children.Add(Field("Checklist items",string.Join("\n",block.Items),v=>block.Items=v.Split('\n').Select(x=>x.Trim()).Where(x=>x.Length>0).Take(CustomPage.MaxItems).ToList(),true));break;
                    case "countdown":
                        content.Children.Add(UI.Text("Label",11,UI.Muted));content.Children.Add(Field("Countdown label",block.Text,v=>block.Text=v));
                        content.Children.Add(UI.Text("Date (YYYY-MM-DD)",11,UI.Muted));content.Children.Add(Field("Countdown date",block.Date,v=>block.Date=v.Trim()));break;
                    case "image":
                        var choose=UI.Button(block.Data.Length>0?"Replace picture…":"Choose picture…",()=>
                        {
                            var dialog=new OpenFileDialog{Filter="Pictures (*.png;*.jpg;*.jpeg;*.gif;*.bmp)|*.png;*.jpg;*.jpeg;*.gif;*.bmp"};
                            if(dialog.ShowDialog(window)!=true)return;
                            try
                            {
                                if(new FileInfo(dialog.FileName).Length>CustomPage.MaxImageBytes){status.Text="Choose a picture of 2 MB or less.";return;}
                                string data=Convert.ToBase64String(File.ReadAllBytes(dialog.FileName));
                                if(CustomPageView.Picture(data)==null){status.Text="This picture could not be read.";return;}
                                block.Data=data;Editors();Changed();
                            }
                            catch(Exception ex) when(ex is IOException or UnauthorizedAccessException){status.Text=ex.Message;}
                        });
                        choose.HorizontalAlignment=HorizontalAlignment.Left;choose.Margin=new(0,6,0,0);content.Children.Add(choose);break;
                }
                editors.Children.Add(new Border{Child=content,Padding=new(12),Margin=new(0,0,0,10),CornerRadius=new(10),BorderThickness=new(1),BorderBrush=UI.Brush("#2A2F39"),Background=UI.Brush("#16191F")});
            }
        }
        bool Save()
        {
            page.Title=title.Text;
            var invalid=page.Blocks.FirstOrDefault(b=>b.Type=="link" && !CustomPage.IsWebLink(b.Url) || b.Type=="countdown" && !CustomPage.TryDate(b.Date,out _));
            if(invalid!=null){status.Text=invalid.Type=="link"?"Enter a complete http or https address for every link.":"Enter every countdown date as YYYY-MM-DD.";return false;}
            var dialog=new SaveFileDialog{Filter=CustomPage.FileFilter,DefaultExt=CustomPage.Extension,FileName=string.Concat(page.Title.Split(Path.GetInvalidFileNameChars()))};
            if(dialog.ShowDialog(window)!=true)return false;
            try
            {
                string json=page.Serialize();
                if(System.Text.Encoding.UTF8.GetByteCount(json)>CustomPage.MaxFileBytes){status.Text="This page is too large (8 MB maximum). Use smaller pictures.";return false;}
                File.WriteAllText(dialog.FileName,json);dirty=false;status.Text="Saved. In OpenScape, open Settings > Widgets & tools > Custom pages > Import.";return true;
            }
            catch(Exception ex) when(ex is IOException or UnauthorizedAccessException){status.Text="Could not save: "+ex.Message;return false;}
        }
        bool Discard()
        {
            if(!dirty)return true;
            var answer=MessageBox.Show(window,"Save the changes to this page?","OpenScape Page Creator",MessageBoxButton.YesNoCancel,MessageBoxImage.Question);
            return answer==MessageBoxResult.No || answer==MessageBoxResult.Yes && Save();
        }
        void Show(CustomPage next){loading=true;page=next;title.Text=page.Title;Editors();loading=false;dirty=false;Preview();}

        var files=UI.Row(
            UI.Button("New page",()=>{if(Discard())Show(new CustomPage());}),
            UI.Button("Open…",()=>
            {
                if(!Discard())return;
                var dialog=new OpenFileDialog{Filter=CustomPage.FileFilter};if(dialog.ShowDialog(window)!=true)return;
                try{Show(CustomPage.Read(dialog.FileName));status.Text="Opened "+Path.GetFileName(dialog.FileName);}
                catch(Exception ex) when(ex is IOException or UnauthorizedAccessException or InvalidDataException){status.Text=ex.Message;}
            }),
            UI.Button("Save page…",()=>Save(),true));
        var adds=new WrapPanel{Margin=new(0,8,0,8)};
        foreach(string type in CustomPage.Types)
        {
            string kind=type;var add=UI.Button("+ "+char.ToUpperInvariant(kind[0])+kind[1..],()=>
            {
                if(page.Blocks.Count>=CustomPage.MaxBlocks){status.Text=$"A page holds up to {CustomPage.MaxBlocks} blocks.";return;}
                page.Blocks.Add(new PageBlock{Type=kind,Date=kind=="countdown"?DateTime.Today.AddDays(7).ToString("yyyy-MM-dd"):""});Editors();Changed();
            });
            add.Margin=new(0,0,6,6);adds.Children.Add(add);
        }
        var top=new StackPanel();top.Children.Add(files);var label=UI.Text("Page title",11,UI.Muted);label.Margin=new(0,10,0,4);top.Children.Add(label);top.Children.Add(title);top.Children.Add(adds);
        var left=new DockPanel{Margin=new(20,18,12,10)};DockPanel.SetDock(top,Dock.Top);left.Children.Add(top);left.Children.Add(new ScrollViewer{Content=editors,VerticalScrollBarVisibility=ScrollBarVisibility.Auto});
        var island=new Border{Background=Brushes.Black,CornerRadius=new(26),Padding=new(18),Margin=new(8,18,20,10),VerticalAlignment=VerticalAlignment.Top,Child=new ScrollViewer{Content=preview,VerticalScrollBarVisibility=ScrollBarVisibility.Auto,MaxHeight=520}};
        var grid=new Grid();grid.ColumnDefinitions.Add(new(){Width=new GridLength(1,GridUnitType.Star)});grid.ColumnDefinitions.Add(new(){Width=new GridLength(400)});grid.RowDefinitions.Add(new());grid.RowDefinitions.Add(new(){Height=GridLength.Auto});
        grid.Children.Add(left);Grid.SetColumn(island,1);grid.Children.Add(island);status.Margin=new(20,0,20,14);Grid.SetRow(status,1);Grid.SetColumnSpan(status,2);grid.Children.Add(status);
        window.Content=grid;window.Closing+=(_,e)=>e.Cancel=!Discard();
        Editors();Preview();return window;
    }
}
