using System;
using System.Windows;
using System.Windows.Controls;

namespace OpenScape;

public sealed partial class SettingsWindow
{
    private void MediaExperienceSettings()
    {
        var s=app.Settings;var mode=new ComboBox{ItemsSource=new[]{"Frequency spectrum","Amplitude history"},SelectedIndex=s.WaveformSource=="Spectrum"?0:1};UI.Named(mode,"Visualizer input");
        mode.SelectionChanged+=(_,_)=>{s.WaveformSource=mode.SelectedIndex==0?"Spectrum":"Envelope";Save();};
        var sensitivity=new StackPanel();AddSlider(sensitivity,"Visualizer sensitivity",s.WaveformSensitivity,.5,3,v=>s.WaveformSensitivity=v,"×",.05);
        page.Children.Add(Section("Visualizer",mode,sensitivity,UI.Text("Spectrum separates real bass, midrange and treble from the selected media app's active output. Other apps sharing that output can influence the bands. Muting the selected app silences the display. Output samples stay in memory; microphone capture is never used. Amplitude history remains the fallback for unsupported output formats.",11,UI.Muted)));
        var presets=new ComboBox{ItemsSource=new[]{"Slide · flowing lines","Focus · soft emphasis","Karaoke · timed fill"},SelectedIndex=Array.IndexOf(new[]{"Slide","Focus","Karaoke"},s.LyricsAnimation)};UI.Named(presets,"Lyrics animation preset");presets.SelectionChanged+=(_,_)=>{if(presets.SelectedIndex<0)return;s.LyricsAnimation=new[]{"Slide","Focus","Karaoke"}[presets.SelectedIndex];Save();};
        var timing=new StackPanel();AddSlider(timing,"Lyrics timing offset",s.LyricsOffset,-10,10,v=>s.LyricsOffset=v," s",.1);var local=UI.Text("Local LRC files can supply timings when the service is unavailable. Imports last for this app session.",11,UI.Muted);timing.Children.Add(UI.Button("Load local timed lyrics…",()=>local.Text=LyricsFiles.Import(app,this)));timing.Children.Add(local);
        var textMode=new ComboBox{ItemsSource=new[]{"Original script","Japanese Romaji · Latin letters"},SelectedIndex=s.LyricsTextMode=="Romaji"?1:0};UI.Named(textMode,"Lyrics writing system");
        textMode.SelectionChanged+=(_,_)=>{s.LyricsTextMode=textMode.SelectedIndex==1?"Romaji":"Original";app.Lyrics.SetTextMode(s.LyricsTextMode);Save();};
        timing.Children.Insert(0,UI.Text("Lyric text",11,UI.Muted));timing.Children.Insert(1,textMode);
        page.Children.Add(Section("Lyrics",LyricsAnimationExample(),Check("Show synced lyrics in the media panel",s.LyricsEnabled,v=>s.LyricsEnabled=v),
            Check("Search all languages automatically",s.LyricsAllLanguages,v=>s.LyricsAllLanguages=v),
            UI.Text("Leave this off to limit automatic results to English, Japanese and Korean. Automatic finds timed lyrics across public catalogues using the current title, artist and duration. Choose a source from the Lyrics menu. Romaji is generated offline; availability varies by track.",11,UI.Muted),LocalLyricsSettings(),presets,timing,UI.Text("The lyrics icon beside playback controls toggles this preference. Slide follows each line. Focus emphasizes it. Karaoke follows timed words or syllables when available and otherwise fills the line. Reduce Motion keeps the text static. Tab to the lyrics button and press Space to show or hide.",11,UI.Muted)));
    }
    private FrameworkElement LocalLyricsSettings()
    {
        var s=app.Settings;
        var panel=new StackPanel{Margin=new(0,8,0,12)};
        var path=UI.Text("",12);path.TextWrapping=TextWrapping.Wrap;Accessibility.Live(path);
        var clear=UI.CaptionButton("Forget lyrics folder",()=>{});
        clear.Click+=(_,_)=>{s.LyricsFolder="";Update();Save();};
        void Update()
        {
            path.Text=s.LyricsFolder.Length==0?Localization.Text("No local lyrics folder selected"):s.LyricsFolder;
            clear.IsEnabled=s.LyricsFolder.Length>0;
            app.Lyrics.ConfigureLocal(s.LyricsFolder,s.LyricsLocalOnly);
        }
        var choose=UI.CaptionButton("Choose lyrics folder…",()=>
        {
            var dialog=new Microsoft.Win32.OpenFolderDialog{Title=Localization.Text("Choose a local music or lyrics folder")};
            if(dialog.ShowDialog(this)!=true)return;
            if(!LocalLyrics.ValidFolder(dialog.FolderName))
            {Accessibility.Announce(path,Localization.Text("Choose an accessible local folder, not a drive root, link or online-only folder."));return;}
            s.LyricsFolder=dialog.FolderName;Update();Save();
        });
        panel.Children.Add(UI.Caption("Local lyrics",13));panel.Children.Add(path);
        var buttons=new WrapPanel{Margin=new(0,6,0,0)};buttons.Children.Add(choose);buttons.Children.Add(clear);
        panel.Children.Add(buttons);
        panel.Children.Add(Check("Use local lyrics only",s.LyricsLocalOnly,v=>{s.LyricsLocalOnly=v;Update();}));
        panel.Children.Add(UI.Caption("Automatic looks in this folder and subfolders for a matching .lrc or embedded lyrics before searching online. Local only keeps song details off lyric services even if no file matches. Forgetting the folder leaves your files untouched.",11,UI.Muted));
        Update();return panel;
    }
    private FrameworkElement LyricsAnimationExample()
    {
        var sample=new LyricResult(new[]{new LyricLine(0,"A little closer to the music"),new LyricLine(4,"One line, right on time"),new LyricLine(8,"Let the next moment arrive")},"Animation preview · original sample text");
        var view=new LyricsView(app){Height=124,Margin=new(0,0,0,14)};view.SetFixture(sample,5.5,12);
        var timer=new System.Windows.Threading.DispatcherTimer{Interval=TimeSpan.FromMilliseconds(100)};var clock=System.Diagnostics.Stopwatch.StartNew();
        void Sync(){if(ElementVisibility.InViewport(view) && !app.Settings.ReduceMotion && Motion.Enabled)timer.Start();else timer.Stop();view.SetFixture(sample,5.5,12);}
        ScrollChangedEventHandler scrolled=(_,_)=>Sync();EventHandler state=(_,_)=>Sync();
        timer.Tick+=(_,_)=>{if(!ElementVisibility.InViewport(view)){timer.Stop();return;}view.SetFixture(sample,clock.Elapsed.TotalSeconds%12,12);};view.Loaded+=(_,_)=>{app.SettingsChanged+=Sync;settingsScroll.ScrollChanged+=scrolled;StateChanged+=state;Sync();};view.Unloaded+=(_,_)=>{app.SettingsChanged-=Sync;settingsScroll.ScrollChanged-=scrolled;StateChanged-=state;timer.Stop();};view.IsVisibleChanged+=(_,_)=>Sync();view.SizeChanged+=(_,_)=>Sync();return view;
    }
    private void DockEditingSettings()
    {
        page.Children.Add(Section("Move & resize",new DockPositionEditor(app,Save),Check("Show island move and resize handles",app.Settings.DockUnlocked,value=>app.Settings.DockUnlocked=value),UI.Text("Drag the top grip to reposition the island. Drag either lower corner to resize the current state: closed, hover or open panel. Position and each size are saved separately. Hold Alt while the island is focused to reveal handles temporarily; Esc cancels a drag. Dragging down detaches a notch into a pill; a drag that begins as a notch can snap back to the top edge.",11,UI.Muted)));
    }
    private void CompletionSoundSettings()
    {
        var s=app.Settings;var sounds=new ComboBox{ItemsSource=new[]{"Chime","Bell","Custom","Off"},SelectedItem=s.CountdownSound};UI.Named(sounds,"Timer and Focus completion sound");
        var path=UI.Text(s.CountdownSoundFile.Length>0?System.IO.Path.GetFileName(s.CountdownSoundFile):"No custom sound chosen",11,UI.Muted);
        var volume=new StackPanel();AddSlider(volume,"Completion sound volume",s.CountdownSoundVolume*100,0,100,value=>s.CountdownSoundVolume=value/100,"%");
        sounds.SelectionChanged+=(_,_)=>{s.CountdownSound=sounds.SelectedItem?.ToString()??"Chime";Save();};
        var feedback=UI.Text("",11,UI.Muted);
        var choose=UI.Button("Choose WAV…",()=>{var dialog=new Microsoft.Win32.OpenFileDialog{Filter="Wave audio (*.wav)|*.wav",Title="Choose a completion sound (up to 15 seconds)"};if(dialog.ShowDialog(this)!=true)return;s.CountdownSoundFile=dialog.FileName;s.CountdownSound="Custom";sounds.SelectedItem="Custom";path.Text=System.IO.Path.GetFileName(dialog.FileName);Save();});
        page.Children.Add(Section("Completion sound",sounds,volume,path,choose,UI.Button("Preview sound",()=>{app.CountdownAudio.Play(s);feedback.Text=app.CountdownAudio.LastError??"Played through your Windows output. Sound does not depend on Windows notifications.";}),feedback,UI.Text("Timer and Focus play this sound directly when their per-type notification toggle is on. It uses the current Windows output; Off silences it. Custom WAV files must be under 10 MB and at most 15 seconds. File paths are kept locally and excluded from layout exports.",11,UI.Muted)));
    }
}
