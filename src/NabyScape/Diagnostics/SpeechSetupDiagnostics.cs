using System;
using System.Linq;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;

namespace NabyScape;

// Real WPF controls, isolated settings and throwaway in-memory credentials.
// Deliberately avoids activating any microphone, paid service or recognizer.
internal static class SpeechSetupDiagnostics
{
    internal static void Run(App app,Action<string,bool> check)
    {
        var ai=app.Assistant;
        if(ai.SpeechKeys is not AssistantMemoryKeys)throw new InvalidOperationException("Requires isolated diagnostics.");
        ai.Options.LocalVoice=new(){Enabled=true};
        var editor=new AssistantProviderSettings(app,false);editor.OpenVoiceSetup();
        var controls=Diagnostics.LogicalDescendants(editor).ToArray();
        T Named<T>(string label) where T:Control=>controls.OfType<T>().Single(c=>AutomationProperties.GetName(c)==label);
        CheckBox Box(string label)=>controls.OfType<CheckBox>().Single(c=>Equals(c.Content,label));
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
        check("All five ElevenLabs voice settings survive a save and reload",saved.ElevenStability==.45 && saved.ElevenSimilarity==.60 &&
            saved.ElevenStyle==.2 && saved.ElevenSpeed==1.05 && !saved.ElevenSpeakerBoost);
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
