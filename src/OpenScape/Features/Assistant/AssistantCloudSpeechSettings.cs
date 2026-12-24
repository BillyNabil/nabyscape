using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;

namespace OpenScape;

internal sealed partial class AssistantProviderSettings
{
    private readonly List<PasswordBox> speechPasswords=new();
    private Action<AssistantLocalVoiceOptions> CloudSpeechFields(Panel parent,AssistantLocalVoiceOptions saved,ComboBox listening,ComboBox speaking)
    {
        var section=new StackPanel{Margin=new(0,10,0,8)};
        parent.Children.Add(section);
        var summary=UI.Text("",12);
        var consent=new CheckBox{Content=UI.Caption("Allow the selected cloud speech services",12),Margin=new(0,10,0,6)};
        UI.LocalizedName(consent,"Allow the selected cloud speech services");
        section.Children.Add(summary);section.Children.Add(consent);
        section.Children.Add(UI.Caption("Cloud usage may cost money. Save voice setup to apply. To stop sending speech, select local services and save. A change of provider requires fresh confirmation.",11,UI.Muted));

        var editors=new Dictionary<string,StackPanel>();
        foreach(string provider in new[]{"Groq","OpenAI","ElevenLabs"})
        {
            var panel=new StackPanel();editors.Add(provider,panel);section.Children.Add(panel);
            var password=new PasswordBox{MaxLength=2000};speechPasswords.Add(password);
            Label(panel,Localization.Format("{0} speech API key",provider),password);
            var state=UI.Text("",11,UI.Muted);Accessibility.Live(state);panel.Children.Add(state);
            void State()=>state.Text=ai.SpeechKeys.Exists(provider)?Localization.Text("Saved in Windows Credential Manager. Leave blank to keep it."):Localization.Text("No saved speech key.");
            State();
            void Change(bool clear)
            {
                try
                {
                    if(clear)ai.SpeechKeys.Remove(provider);
                    else
                    {
                        var value=password.Password.Trim();
                        if(value.Length==0 || System.Linq.Enumerable.Any(value,c=>c<33 || c>126))
                        {state.Text=Localization.Text("Enter a valid API key.");return;}
                        ai.SpeechKeys.Write(provider,value);
                    }
                    ai.SpeechCredentialChanged();State();
                }
                catch(Exception){state.Text="Could not update the speech key. Check Windows Credential Manager.";}
                finally{password.Clear();}
            }
            var actions=new WrapPanel{Margin=new(0,6,0,6)};
            Button KeyButton(string format,bool remove)
            {
                string text=Localization.Format(format,provider);
                var button=AssistantWindow.Pill(text,()=>Change(remove));
                System.Windows.Automation.AutomationProperties.SetAutomationId(button,string.Format(System.Globalization.CultureInfo.InvariantCulture,format,provider));
                return button;
            }
            actions.Children.Add(KeyButton("Save {0} key",false));
            actions.Children.Add(KeyButton("Remove {0} key",true));
            panel.Children.Add(actions);
            panel.IsVisibleChanged+=(_,_)=>{if(!panel.IsVisible)password.Clear();};
        }

        var voice=new StackPanel();section.Children.Add(voice);
        var id=UI.Input("ElevenLabs voice ID",saved.ElevenVoiceId);id.MaxLength=100;
        Label(voice,Localization.Text("ElevenLabs voice ID"),id);
        var model=new ComboBox{ItemsSource=new[]{"eleven_multilingual_v2","eleven_turbo_v2_5","eleven_flash_v2_5"},SelectedItem=saved.ElevenModel};
        Label(voice,Localization.Text("ElevenLabs voice model"),model);
        Slider Parameter(string name,double value,double min=0,double max=1)
        {
            var level=new Slider{Minimum=min,Maximum=max,Value=Math.Clamp(value,min,max),TickFrequency=.01,IsSnapToTickEnabled=true,MinHeight=26};
            var label=UI.Text("",12,UI.Muted);label.Margin=new(0,8,0,0);
            void Show()=>label.Text=Localization.Text(name)+" · "+level.Value.ToString("0.00");
            Show();level.ValueChanged+=(_,_)=>Show();UI.LocalizedName(level,name);voice.Children.Add(label);voice.Children.Add(level);return level;
        }
        var stability=Parameter("Stability",saved.ElevenStability);
        var similarity=Parameter("Similarity boost",saved.ElevenSimilarity);
        var style=Parameter("Style",saved.ElevenStyle);
        var speed=Parameter("Speed",saved.ElevenSpeed,.7,1.2);
        var boost=new CheckBox{Content=Localization.Text("Speaker boost"),IsChecked=saved.ElevenSpeakerBoost,Margin=new(0,6,0,6)};UI.LocalizedName(boost,"Speaker boost");voice.Children.Add(boost);
        void Update(bool initial)
        {
            var picked=new AssistantLocalVoiceOptions{AsrProtocol=listening.SelectedItem as string??"WhisperCpp",TtsEngine=speaking.SelectedItem as string??"Windows voice"};
            section.Visibility=SpeechProviders.UsesCloud(picked)?Visibility.Visible:Visibility.Collapsed;
            consent.IsChecked=initial && saved.Enabled && !saved.Managed && saved.CloudSpeechConsent && saved.AsrProtocol==picked.AsrProtocol && saved.TtsEngine==picked.TtsEngine;
            summary.Text=SpeechProviders.Disclosure(picked);
            if(SpeechProviders.CloudListening(picked))summary.Text+=" "+Localization.Format("Listening model · {0}",SpeechProviders.ListeningModel(picked.AsrProtocol));
            foreach(var pair in editors)pair.Value.Visibility=pair.Key==picked.AsrProtocol || pair.Key==picked.TtsEngine?Visibility.Visible:Visibility.Collapsed;
            voice.Visibility=SpeechProviders.CloudVoice(picked)?Visibility.Visible:Visibility.Collapsed;
        }
        listening.SelectionChanged+=(_,_)=>Update(false);
        speaking.SelectionChanged+=(_,_)=>Update(false);
        Update(true);
        return next=>
        {
            next.CloudSpeechConsent=next.Enabled && SpeechProviders.UsesCloud(next) && consent.IsChecked==true;
            next.ElevenVoiceId=id.Text.Trim();next.ElevenModel=model.SelectedItem as string??"eleven_multilingual_v2";
            next.ElevenStability=stability.Value;next.ElevenSimilarity=similarity.Value;next.ElevenStyle=style.Value;
            next.ElevenSpeakerBoost=boost.IsChecked==true;next.ElevenSpeed=speed.Value;
        };
    }
}
