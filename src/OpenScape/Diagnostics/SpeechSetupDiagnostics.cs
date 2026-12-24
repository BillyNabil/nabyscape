using System;
using System.Linq;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;

namespace OpenScape;

// Real WPF controls, isolated settings and throwaway in-memory credentials.
// Deliberately avoids activating any microphone, paid service or recognizer.
internal static class SpeechSetupDiagnostics
{
    internal static void Run(App app,Action<string,bool> check)
    {
        var ai=app.Assistant;
        if(ai.SpeechKeys is not AssistantMemoryKeys)throw new InvalidOperationException("Requires isolated diagnostics.");
        // The diagnostics output folder can contain settings from a previous run.
        ai.Options.WakeWord=new();
        ai.Options.LocalVoice=new(){Enabled=true};
        var editor=new AssistantProviderSettings(app,false);editor.OpenVoiceSetup();
        var controls=Diagnostics.LogicalDescendants(editor).ToArray();
        T Named<T>(string label) where T:Control=>controls.OfType<T>().Single(c=>AutomationProperties.GetName(c)==label);
        CheckBox Box(string label)=>controls.OfType<CheckBox>().Single(c=>AutomationProperties.GetAutomationId(c)==label || Equals(c.Content,label));
        void Click(string label)=>controls.OfType<Button>().Single(b=>AutomationProperties.GetAutomationId(b)==label)
            .RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        var listening=Named<ComboBox>("Listening service");
        var speaking=Named<ComboBox>("Text-to-speech engine");
        var consent=Box("Allow the selected cloud speech services");
        check("Cloud speech is off on existing local setups",!SpeechProviders.UsesCloud(ai.Options.LocalVoice) && consent.IsChecked==false);
        listening.SelectedItem="Groq";speaking.SelectedItem="ElevenLabs";
        Click("Save voice setup");
        check("Unconfirmed changes leave the saved voice setup intact",ai.Options.LocalVoice.AsrProtocol=="WhisperCpp" && !ai.Options.LocalVoice.CloudSpeechConsent);
        var groq=Named<PasswordBox>("Groq speech API key");var eleven=Named<PasswordBox>("ElevenLabs speech API key");
        groq.Password="temporary";eleven.Password="temporary";editor.ClearSecrets();
        check("Clearing provider secrets clears speech password fields",groq.Password=="" && eleven.Password=="");
        groq.Password="test-groq";Click("Save Groq key");
        eleven.Password="test-eleven";Click("Save ElevenLabs key");
        check("Speech keys save independently and clear both password boxes",groq.Password=="" && eleven.Password=="" &&
            ai.SpeechKeys.Read("Groq")=="test-groq" && ai.SpeechKeys.Read("ElevenLabs")=="test-eleven");
        Named<TextBox>("ElevenLabs voice ID").Text="sample_voice";
        Named<Slider>("Stability").Value=.45;Named<Slider>("Similarity boost").Value=.60;
        Named<Slider>("Style").Value=.2;Named<Slider>("Speed").Value=1.05;Box("Speaker boost").IsChecked=false;
        consent.IsChecked=true;Click("Save voice setup");
        var saved=app.Store.Load<AssistantOptions>("assistant").LocalVoice;
        check("Saved voice setup uses the selected providers with consent",saved.Enabled && !saved.Managed && saved.CloudSpeechConsent &&
            saved.AsrProtocol=="Groq" && saved.TtsEngine=="ElevenLabs" && saved.ElevenVoiceId=="sample_voice");
        var route=new TextBlock();AssistantControls.RefreshConnection(route,ai,true);
        check("Voice view names both cloud recipients and does not claim processing is local",route.Text.Contains("Groq") && route.Text.Contains("ElevenLabs") &&
            route.ToolTip?.ToString()?.Contains("Groq")==true && !route.Text.Contains("Local ASR"));
        check("Setup summary shows the deployed models rather than the loopback defaults",ai.SetupSummary.Contains("whisper-large-v3-turbo") && ai.SetupSummary.Contains(saved.ElevenModel));
        check("All five ElevenLabs voice settings survive a save and reload",saved.ElevenStability==.45 && saved.ElevenSimilarity==.60 &&
            saved.ElevenStyle==.2 && saved.ElevenSpeed==1.05 && !saved.ElevenSpeakerBoost);
        try
        {
            foreach(var (code,_,_) in LocalizationCatalog.Languages)
            {
                Localization.Configure(new Settings{UiLanguage=code});
                var localized=new AssistantProviderSettings(app,false);
                localized.OpenVoiceSetup();
                var tree=Diagnostics.LogicalDescendants(localized).ToArray();
                AssistantControls.RefreshConnection(route,ai,true);
                bool Caption(string key)=>tree.OfType<CheckBox>().Any(box=>AutomationProperties.GetAutomationId(box)==key &&
                    box.Content is TextBlock text && text.Text==Localization.Text(key) && (code=="en" || text.Text!=key));
                string disclosure=SpeechProviders.Disclosure(saved);
                check("Speech recipients, consent, wake option and key actions use the selected language · "+code,
                    Caption("Allow the selected cloud speech services") && Caption("Return to wake listening after one reply") &&
                    tree.OfType<Button>().Any(b=>AutomationProperties.GetAutomationId(b)=="Save Groq key" && AutomationProperties.GetName(b)==Localization.Format("Save {0} key","Groq")) &&
                    route.Text.Contains("Groq") && route.Text.Contains("ElevenLabs") && Equals(route.ToolTip,disclosure) &&
                    disclosure.Contains("Groq") && disclosure.Contains("ElevenLabs") && (code=="en" || !disclosure.Contains("Microphone audio goes to")));
                localized.ClearSecrets();
            }
        }
        finally{Localization.Configure(app.Settings);}
        listening.SelectedItem="OpenAI";
        check("Changing a cloud recipient requires fresh confirmation",consent.IsChecked==false && ai.Options.LocalVoice.AsrProtocol=="Groq");
        listening.SelectedItem="Groq";Click("Remove Groq key");
        check("Removing a speech key leaves other services intact",!ai.SpeechKeys.Exists("Groq") && ai.SpeechKeys.Exists("ElevenLabs") && !ai.Setup.Voice.Configured);
        Click("Remove ElevenLabs key");listening.SelectedItem="WhisperCpp";speaking.SelectedItem="Windows voice";Click("Save voice setup");
        check("Returning to local speech revokes consent",!ai.Options.LocalVoice.CloudSpeechConsent && !SpeechProviders.UsesCloud(ai.Options.LocalVoice));
        var once=Box("Return to wake listening after one reply");
        var confidence=Named<Slider>("Wake word activation confidence");
        check("Wake word remains continuous by default",once.IsChecked==false && confidence.Minimum==.40 && confidence.Value==.72);
        once.IsChecked=true;confidence.Value=.48;
        check("Lower wake confidence shows false activation warning",controls.OfType<TextBlock>().Any(t=>t.Text.Contains("unintended conversations")));
        Click("Save & apply wake word");
        var wake=app.Store.Load<AssistantOptions>("assistant").WakeWord;
        check("One reply and low confidence persist without activating the microphone",wake.SingleReply && wake.Confidence==.48 && !wake.Enabled && !ai.WakeListening && !ai.VoiceConnected);
    }
}
