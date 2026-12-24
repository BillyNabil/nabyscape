using System;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;

namespace OpenScape;

// Marks the hover progress hit area so carousel swipes and click-to-open ignore it.
internal sealed class PeekSeekStrip : Border {}

public sealed partial class OverlayWindow
{
    private readonly TextBlock timelineNotice=UI.Caption("This player doesn't share its position",11,UI.Muted);
    private readonly PeekSeekStrip peekSeek=new(){Background=Brushes.Transparent,Cursor=Cursors.Hand,IsHitTestVisible=false};
    private bool peekSeeking,panelSeeking;
    private object? seekSession;
    private string seekTitle="";
    private void SetPreviewTimelineRow(bool showProgress)
    {
        // Reuse the empty progress row for unavailable positions, above the waveform.
        peekProgress.Visibility=showProgress?Visibility.Visible:Visibility.Collapsed;
        Grid.SetRow(peekTimes,showProgress?2:1);
        peekTimes.Margin=showProgress?new Thickness(0,6,0,0):new Thickness(0);
    }
    private void BeginSeek()
    {
        seekDelay.Stop();seekSession=app.Media.Selected;seekTitle=app.Media.Title;
    }
    private bool SameTrack=>ReferenceEquals(seekSession,app.Media.Selected) && seekTitle==app.Media.Title && app.Media.CanSeek;
    private double PreviewPanelSeek(MouseEventArgs e)
    {
        var track=seekSlider.Template.FindName("PART_Track",seekSlider) as System.Windows.Controls.Primitives.Track;
        FrameworkElement surface=(FrameworkElement?)track??seekSlider;
        double fraction=MediaTimelinePolicy.Fraction(e.GetPosition(surface).X,surface.ActualWidth,track?.Thumb?.ActualWidth??0);
        seekSlider.SetCurrentValue(System.Windows.Controls.Primitives.RangeBase.ValueProperty,fraction);
        return fraction;
    }
    private void InitializeMediaTimeline()
    {
        // Match the preview: paint on press/drag, send one seek immediately on release.
        // Keyboard repeats still coalesce. Focus alone must never stop the progress clock.
        seekSlider.PreviewMouseLeftButtonDown+=(_,e)=>
        {
            if(updating || !seekSlider.IsEnabled || !app.Media.CanSeek || !seekSlider.CaptureMouse())return;
            BeginSeek();panelSeeking=true;seekSlider.Focus();PreviewPanelSeek(e);e.Handled=true;
        };
        seekSlider.PreviewMouseMove+=(_,e)=>{if(panelSeeking){PreviewPanelSeek(e);e.Handled=true;}};
        seekSlider.PreviewMouseLeftButtonUp+=(_,e)=>
        {
            if(!panelSeeking)return;
            double target=PreviewPanelSeek(e);panelSeeking=false;seekSlider.ReleaseMouseCapture();
            if(SameTrack)_=CommitSeek(target);
            e.Handled=true;
        };
        seekSlider.LostMouseCapture+=(_,_)=>panelSeeking=false;
        seekSlider.ValueChanged+=(_,_)=>
        {
            if(!updating && !panelSeeking && seekSlider.IsKeyboardFocusWithin && app.Media.CanSeek)
            {BeginSeek();seekDelay.Start();}
        };
        seekDelay.Tick+=(_,_)=>{seekDelay.Stop();if(SameTrack)_=CommitSeek(seekSlider.Value);};
        // The notice takes the place of the labels and slider so the panel height never jumps.
        timelineNotice.TextWrapping=TextWrapping.NoWrap;timelineNotice.TextTrimming=TextTrimming.CharacterEllipsis;timelineNotice.VerticalAlignment=VerticalAlignment.Center;timelineNotice.Visibility=Visibility.Collapsed;
        Grid.SetRowSpan(timelineNotice,2);timelinePanel.Children.Add(timelineNotice);
        peekSeek.ToolTip=Localization.Text("Click or drag to seek");UI.LocalizedName(peekSeek,"Seek in the hover preview");
        Grid.SetRow(peekSeek,1);Grid.SetColumnSpan(peekSeek,3);peekMedia.Children.Add(peekSeek);
        peekSeek.MouseLeftButtonDown+=(_,e)=>{if(!peekSeek.CaptureMouse())return;BeginSeek();peekSeeking=true;PreviewPeekSeek(e);e.Handled=true;};
        peekSeek.MouseMove+=(_,e)=>{if(peekSeeking)PreviewPeekSeek(e);};
        peekSeek.MouseLeftButtonUp+=(_,e)=>{if(!peekSeeking)return;double target=PreviewPeekSeek(e);peekSeeking=false;peekSeek.ReleaseMouseCapture();if(SameTrack)_=CommitSeek(target);e.Handled=true;};
        peekSeek.LostMouseCapture+=(_,_)=>peekSeeking=false;
    }
    private double PreviewPeekSeek(MouseEventArgs e)
    {
        double target=MediaTimelinePolicy.Fraction(e.GetPosition(peekProgress).X,peekProgress.ActualWidth);
        peekProgress.Value=target;return target;
    }
    private async Task CommitSeek(double fraction)
    {
        // Continue interpolating from the requested point until the player publishes its new position.
        if(timelineDuration>0){timelineAt=DateTimeOffset.UtcNow;timelineElapsed=fraction*timelineDuration;}
        await app.Media.Seek(fraction);
    }
    // None: no dead 0:00 slider. ReadOnly: progress at full contrast without seeking. Seekable: both.
    private void ApplyTimelineState(MediaTimelineState state,bool media)
    {
        bool shown=state!=MediaTimelineState.None,seekable=state==MediaTimelineState.Seekable;
        if(!seekable || !SameTrack)
        {
            seekDelay.Stop();
            if(panelSeeking){panelSeeking=false;seekSlider.ReleaseMouseCapture();}
        }
        var visibility=shown?Visibility.Visible:Visibility.Hidden;
        foreach(var labels in timelinePanel.Children.OfType<DockPanel>())labels.Visibility=visibility;
        seekSlider.Visibility=visibility;seekSlider.IsEnabled=shown;seekSlider.IsHitTestVisible=seekSlider.Focusable=seekable;
        timelineNotice.Visibility=!shown && media?Visibility.Visible:Visibility.Collapsed;
        string help=state==MediaTimelineState.ReadOnly?Localization.Text("This player doesn't allow seeking"):"";
        timelinePanel.ToolTip=help.Length>0?help:null;AutomationProperties.SetHelpText(seekSlider,help);
    }
    private void ApplyPeekSeek(bool media,double duration)
    {
        bool seekable=media && duration>0 && app.Media.CanSeek;
        peekSeek.IsHitTestVisible=seekable;if(!seekable && peekSeeking){peekSeeking=false;peekSeek.ReleaseMouseCapture();}
    }
}
