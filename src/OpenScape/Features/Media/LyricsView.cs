using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Threading;

namespace OpenScape;

internal sealed class LyricsView : Grid
{
    private readonly App app;
    private readonly TextBlock previous=UI.Text("",11,UI.Muted),current=UI.Text("",18),next=UI.Text("",12,UI.Muted),credit=UI.Text("",9,UI.Muted),highlight=UI.Text("",18);
    private readonly Grid line=new(){MinHeight=42,ClipToBounds=true};
    private readonly Run activeText=new();
    private readonly RectangleGeometry sweep=new(),completedRows=new();
    private readonly DispatcherTimer tick=new(){Interval=TimeSpan.FromMilliseconds(100)};
    private readonly Button retry;
    private int index=int.MinValue;
    private LyricResult? last;
    private bool attached;
    private ScrollViewer? viewport;
    private Window? host;
    private string style="";
    private (LyricResult Result,double At,double Duration)? fixture;
    internal void SetFixture(LyricResult result,double seconds,double duration){fixture=(result,seconds,duration);tick.Stop();Paint();}
    internal LyricsView(App app)
    {
        this.app=app;Height=158;Margin=new(0,6,0,12);ClipToBounds=true;
        for(int i=0;i<4;i++)RowDefinitions.Add(new(){Height=i==1?new GridLength(1,GridUnitType.Star):GridLength.Auto});
        previous.TextTrimming=next.TextTrimming=TextTrimming.CharacterEllipsis;previous.TextWrapping=next.TextWrapping=TextWrapping.NoWrap;previous.Opacity=.4;next.Opacity=.6;previous.Margin=new(0,0,0,5);next.Margin=new(0,5,0,8);
        foreach(var text in new[]{current,highlight}){text.FontWeight=FontWeights.SemiBold;text.VerticalAlignment=VerticalAlignment.Center;text.MaxHeight=52;text.TextTrimming=TextTrimming.CharacterEllipsis;}
        highlight.Inlines.Add(activeText);
        var mask=new GeometryGroup{FillRule=FillRule.Nonzero};mask.Children.Add(completedRows);mask.Children.Add(sweep);
        highlight.IsHitTestVisible=false;highlight.Clip=mask;line.Children.Add(current);line.Children.Add(highlight);
        Children.Add(previous);SetRow(line,1);var lineScroll=new ScrollViewer{Content=line,VerticalScrollBarVisibility=ScrollBarVisibility.Auto,HorizontalScrollBarVisibility=ScrollBarVisibility.Disabled};SetRow(lineScroll,1);Children.Add(lineScroll);SetRow(next,2);Children.Add(next);
        var footer=new StackPanel();
        retry=UI.Button("Retry lyrics",()=>{app.Lyrics.Retry();Refresh();});
        var sources=new LyricsSourcesControl(app,()=>{app.Lyrics.Retry();Refresh();},()=>{credit.Text=LyricsFiles.Import(app,Window.GetWindow(this));});
        credit.FontSize=11;credit.TextWrapping=TextWrapping.Wrap;credit.Margin=new(0,7,0,0);footer.Children.Add(sources);footer.Children.Add(credit);SetRow(footer,3);Children.Add(footer);
        Loaded+=(_,_)=>Attach();Unloaded+=(_,_)=>Detach();IsVisibleChanged+=(_,_)=>{if(IsVisible)Attach();else Detach();};
        tick.Tick+=(_,_)=>Paint();
    }
    private void Attach()
    {
        if(attached || !IsLoaded || !IsVisible)return;attached=true;app.Updated+=Updated;app.Lyrics.Changed+=Paint;app.Lyrics.Acquire(this);
        for(var parent=VisualTreeHelper.GetParent(this);parent!=null;parent=VisualTreeHelper.GetParent(parent))if(parent is ScrollViewer viewer){viewport=viewer;viewport.ScrollChanged+=ViewportChanged;break;}
        host=Window.GetWindow(this);if(host!=null)host.StateChanged+=HostChanged;Refresh();
    }
    private void Detach(){if(!attached)return;attached=false;app.Updated-=Updated;app.Lyrics.Changed-=Paint;if(viewport!=null)viewport.ScrollChanged-=ViewportChanged;if(host!=null)host.StateChanged-=HostChanged;viewport=null;host=null;tick.Stop();if(fixture==null)app.Lyrics.Release(this);}
    private void ViewportChanged(object sender,ScrollChangedEventArgs e)=>Refresh();
    private void HostChanged(object? sender,EventArgs e)=>Refresh();
    private void Updated(){if((app.CurrentUpdate&(RuntimeChange.Media|RuntimeChange.Settings))!=0)Refresh();}
    private void Refresh()
    {
        if(!attached)return;if(!ElementVisibility.InViewport(this)){tick.Stop();if(fixture==null)app.Lyrics.Release(this);return;}
        if(fixture!=null){Paint();return;}
        app.Lyrics.SetTextMode(app.Settings.LyricsTextMode);app.Lyrics.Acquire(this);_=app.Lyrics.Load(app.Media.Title,app.Media.Artist,app.Media.Timeline().duration,app.Settings.LyricsEnabled,app.Lyrics.CanUse(app.Media),app.Media.Selected?.SourceAppUserModelId);
        Paint();if(app.Media.Playing && app.Settings.LyricsEnabled && app.Lyrics.CanUse(app.Media))tick.Start();else tick.Stop();
    }
    private void Paint()
    {
        if(!attached || !ElementVisibility.InViewport(this)){tick.Stop();return;}var result=fixture?.Result??app.Lyrics.Result;var lines=result.Lines;var position=app.Media.Timeline();double at=(fixture?.At??position.elapsed)+app.Settings.LyricsOffset;
        int now=LyricTiming.Index(lines,at);bool change=now!=index || !ReferenceEquals(last,result) || style!=app.Settings.LyricsAnimation;index=now;last=result;style=app.Settings.LyricsAnimation;
        credit.Text=result.Status;retry.Visibility=lines.Length==0 && !result.Status.StartsWith("Finding")?Visibility.Visible:Visibility.Collapsed;
        if(change)
        {
            previous.Text=now>0?lines[now-1].Text:"";current.MaxHeight=lines.Length==0 && result.Plain.Length>0?double.PositiveInfinity:52;current.Text=activeText.Text=result.Plain.Length>0?result.Plain:now>=0?lines[now].Text:lines.Length>0?"♪":"No lyrics yet";next.Text=now+1<lines.Length?lines[now+1].Text:"";
            current.Foreground=style=="Karaoke"?UI.Muted:Brushes.White;highlight.Visibility=style=="Karaoke" && now>=0?Visibility.Visible:Visibility.Collapsed;
            if(Motion.Enabled && !app.Settings.ReduceMotion)
            {
                if(style=="Slide"){var move=new TranslateTransform(0,10);line.RenderTransform=move;Motion.To(move,TranslateTransform.YProperty,0,260);Motion.Fade(line,1,200);}
                else if(style=="Focus"){var scale=new ScaleTransform(.97,.97);line.RenderTransformOrigin=new(0,.5);line.RenderTransform=scale;Motion.To(scale,ScaleTransform.ScaleXProperty,1,300);Motion.To(scale,ScaleTransform.ScaleYProperty,1,300);line.Opacity=.5;Motion.Fade(line,1,260);}
                else{line.RenderTransform=Transform.Identity;line.Opacity=1;}
            }
            else{line.RenderTransform=Transform.Identity;line.Opacity=1;}
        }
        if(style=="Karaoke" && now>=0)
        {
            double end=now+1<lines.Length?lines[now+1].At:fixture?.Duration??position.duration;
            bool animate=Motion.Enabled && !app.Settings.ReduceMotion;
            double progress=animate?Math.Clamp((at-lines[now].At)/Math.Max(.1,end-lines[now].At),0,1):1;
            var target=new Rect(0,0,Math.Max(0,line.ActualWidth*progress),Math.Max(0,line.ActualHeight));
            completedRows.Rect=Rect.Empty;
            if(animate && lines[now].Cues.Length>0 && lines[now].Text==activeText.Text)
            {
                var positionInLine=LyricCue.CharacterAt(lines[now],at,end);
                if(TryWordClip(positionInLine,out var row,out var earlier)){target=row;completedRows.Rect=earlier;}
            }
            var before=sweep.Rect;
            sweep.BeginAnimation(RectangleGeometry.RectProperty,null);sweep.Rect=target;
            if(!change && animate && target.Y==before.Y && target.Width>=before.Width && target.Width-before.Width<line.ActualWidth*.2)
            {
                var animation=new RectAnimation(before,target,TimeSpan.FromMilliseconds(100)){FillBehavior=FillBehavior.Stop};Timeline.SetDesiredFrameRate(animation,Motion.FrameLimit);sweep.BeginAnimation(RectangleGeometry.RectProperty,animation);
            }
        }
    }
    // WPF's insertion points account for proportional fonts, kerning and word wrap.
    // Coordinates are relative to the highlighted TextBlock, including text scaling.
    private bool TryWordClip(double offset,out Rect row,out Rect earlier)
    {
        row=earlier=Rect.Empty;
        if(activeText.Text.Length==0 || !highlight.IsVisible)return false;
        if(!highlight.IsArrangeValid)highlight.UpdateLayout();
        int index=Math.Clamp((int)offset,0,activeText.Text.Length-1);
        var left=activeText.ContentStart.GetPositionAtOffset(index,LogicalDirection.Forward);
        var right=activeText.ContentStart.GetPositionAtOffset(index+1,LogicalDirection.Backward);
        if(left==null || right==null || !left.HasValidLayout || !right.HasValidLayout)return false;
        Rect start=left.GetCharacterRect(LogicalDirection.Forward),end=right.GetCharacterRect(LogicalDirection.Backward);
        if(start.IsEmpty || end.IsEmpty)return false;
        var width=highlight.ActualWidth;double top=Math.Max(0,start.Top);
        double x=Math.Clamp(start.Left+(end.Left-start.Left)*Math.Clamp(offset-index,0,1),0,width);
        earlier=new Rect(0,0,width,top);
        row=end.Left<start.Left ? new Rect(x,top,width-x,start.Height) : new Rect(0,top,x,start.Height);
        return true;
    }
}

internal static class LyricsFiles
{
    internal static string Import(App app,Window? owner)
    {
        if(!app.Lyrics.CanUse(app.Media))return "Select a music session with track details and a playback timeline first.";
        var dialog=new Microsoft.Win32.OpenFileDialog{Title="Timed lyrics for the current track",Filter="Timed lyrics (*.lrc)|*.lrc"};if(dialog.ShowDialog(owner)!=true)return "No file chosen.";
        try
        {
            if(new System.IO.FileInfo(dialog.FileName).Length>512*1024)return "Choose an LRC file under 512 KB.";
            app.Lyrics.Import(app.Media.Title,app.Media.Artist,app.Media.Timeline().duration,System.IO.File.ReadAllText(dialog.FileName));app.Settings.LyricsEnabled=true;app.ChangeSettings();return "Local timed lyrics loaded for this session.";
        }
        catch(Exception ex) when(ex is System.IO.IOException or UnauthorizedAccessException or System.Text.RegularExpressions.RegexMatchTimeoutException){return "Could not load this timed lyric file.";}
    }
}

public sealed partial class OverlayWindow
{
    private LyricsView? mediaLyrics;
    private Button? lyricsButton;
    private void ToggleLyrics(){app.Settings.LyricsEnabled=!app.Settings.LyricsEnabled;app.ChangeSettings();}
    private void SyncLyrics()
    {
        bool compatible=app.Lyrics.CanUse(app.Media);
        bool changed=false;
        if(mediaLyrics!=null){var visible=app.Settings.LyricsEnabled && compatible?Visibility.Visible:Visibility.Collapsed;changed=mediaLyrics.Visibility!=visible;mediaLyrics.Visibility=visible;}
        if(lyricsButton!=null){lyricsButton.Visibility=compatible?Visibility.Visible:Visibility.Collapsed;lyricsButton.Background=app.Settings.LyricsEnabled?UI.Brush(IslandPalette.SelectionFill(app.Settings)):Brushes.Transparent;lyricsButton.ToolTip=Localization.Text(app.Settings.LyricsEnabled?"Hide lyrics":app.Lyrics.LocalOnly?"Show local lyrics":app.Settings.LyricsFolder.Length>0?"Show lyrics · searches local files before online providers":"Show synced lyrics · uses online lyrics providers");System.Windows.Automation.AutomationProperties.SetItemStatus(lyricsButton,app.Settings.LyricsEnabled?"On":"Off");}
        if(changed && mediaLyricsLayout?.IsLoaded==true)ResizeToolPanel();
    }
}
