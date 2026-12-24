using System;
using System.Buffers.Binary;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Text.Json;

namespace OpenScape;

internal static class SpeechProviderTests
{
    private static void Check(bool condition)
    {
        if(!condition)throw new Exception("Speech provider fixture failed.");
    }
    private static void Reject<T>(Action action) where T:Exception
    {
        try{action();}
        catch(T){return;}
        throw new Exception("Expected speech rejection: "+typeof(T).Name);
    }

    internal static void Run(Action<string,Action> test)
    {
        test("Wake stays continuous by default and accepts lower confidence with safe bounds",()=>
        {
            var wake=JsonSerializer.Deserialize<AssistantWakeOptions>("{}")!;
            Check(!wake.SingleReply && wake.Confidence==.72);
            Check(AssistantWakeOptions.Threshold(.15)==.40 && AssistantWakeOptions.Threshold(.49)==.49);
            Check(AssistantWakeOptions.Threshold(2)==.95 && AssistantWakeOptions.Threshold(double.NaN)==.72);
            wake.SingleReply=true;
            Check(JsonSerializer.Deserialize<AssistantWakeOptions>(JsonSerializer.Serialize(wake))!.SingleReply);
        });
        test("Speech gate refuses silence, flat input, quiet tones and a click but permits sustained speech energy",()=>
        {
            byte[] pcm=new byte[32000];
            void Fill(Func<int,short> sample)
            {
                for(int i=0;i<pcm.Length/2;i++)BinaryPrimitives.WriteInt16LittleEndian(pcm.AsSpan(2*i,2),sample(i));
            }
            Check(!SpeechProviders.HasSpeech(pcm,.018));
            Fill(_=>1800);Check(!SpeechProviders.HasSpeech(pcm,.018));
            Fill(i=>i==267?(short)30000:(short)0);Check(!SpeechProviders.HasSpeech(pcm,.018));
            Fill(i=>(short)(35*Math.Sin(i*.08)));Check(!SpeechProviders.HasSpeech(pcm,.018));
            Fill(i=>(short)(1250*Math.Sin(i*.08)));Check(SpeechProviders.HasSpeech(pcm,.018));
            Check(!SpeechProviders.HasSpeech(pcm.AsSpan(0,3199),.018));
        });
        test("Anonymous loopback speech cannot inherit credentials or follow redirects to remote endpoints",()=>
        {
            var keys=new AssistantMemoryKeys();keys.Write("Groq","unrelated-key");
            var options=new AssistantLocalVoiceOptions{AsrProtocol="OpenAI-compatible",AsrLanguage="auto",CloudSpeechConsent=true};
            using var request=SpeechProviders.Recognition(options,keys,new byte[2]);
            Check(request.RequestUri!.IsLoopback && request.Headers.Authorization==null && !request.Headers.Contains("xi-api-key"));
            Check(!request.Content!.ReadAsStringAsync().GetAwaiter().GetResult().Contains("language"));
            using var handler=AssistantTransport.CreateHandler();
            Check(!handler.AllowAutoRedirect && !handler.UseCookies);
            options.AsrUrl="https://provider.example/v1/";
            Reject<InvalidOperationException>(()=>SpeechProviders.Recognition(options,keys,new byte[2]));
            options.AsrProtocol="Groq";options.TtsEngine="ElevenLabs";options.Managed=true;
            Check(!SpeechProviders.UsesCloud(options));
            Reject<InvalidOperationException>(()=>SpeechProviders.Synthesis(options,keys,"sample"));
        });
        foreach(var (provider,host,path,model,language) in new[]
        {
            ("Groq","api.groq.com","/openai/v1/audio/transcriptions","whisper-large-v3-turbo","language"),
            ("OpenAI","api.openai.com","/v1/audio/transcriptions","gpt-transcribe","languages[]"),
            ("ElevenLabs","api.elevenlabs.io","/v1/speech-to-text","scribe_v2","language_code")
        })
        test("Speech "+provider+" requires explicit consent and a dedicated key, uses fixed HTTPS and provider language fields",()=>
        {
            var keys=new AssistantMemoryKeys();
            var options=new AssistantLocalVoiceOptions{Enabled=true,AsrProtocol=provider,AsrLanguage="es-ES",AsrUrl="https://unrelated.example/"};
            Reject<InvalidOperationException>(()=>SpeechProviders.Recognition(options,keys,new byte[2]));
            options.CloudSpeechConsent=true;
            Reject<InvalidOperationException>(()=>SpeechProviders.Validate(options,keys));
            keys.Write(provider,"fixture-secret");SpeechProviders.Validate(options,keys);
            using var request=SpeechProviders.Recognition(options,keys,new byte[4]);
            Check(request.RequestUri!.AbsoluteUri=="https://"+host+path);
            Check(provider=="ElevenLabs"?request.Headers.GetValues("xi-api-key").Single()=="fixture-secret" && request.Headers.Authorization==null:
                request.Headers.Authorization?.ToString()=="Bearer fixture-secret" && !request.Headers.Contains("xi-api-key"));
            var fields=((MultipartFormDataContent)request.Content!).ToDictionary(p=>p.Headers.ContentDisposition!.Name!.Trim('"'),p=>p.ReadAsStringAsync().GetAwaiter().GetResult());
            Check(fields.Count==3 && fields[language]=="es" && fields[provider=="ElevenLabs"?"model_id":"model"]==model && fields.ContainsKey("file"));
            options.AsrLanguage="auto";
            using var automatic=SpeechProviders.Recognition(options,keys,new byte[4]);
            Check(((MultipartFormDataContent)automatic.Content!).Count()==2 && !JsonSerializer.Serialize(options).Contains("fixture-secret"));
            options.CloudSpeechConsent=false;
            Reject<InvalidOperationException>(()=>SpeechProviders.Recognition(options,keys,new byte[2]));
            options.CloudSpeechConsent=true;keys.Remove(provider);
            Reject<InvalidOperationException>(()=>SpeechProviders.Recognition(options,keys,new byte[2]));
        });
        test("ElevenLabs synthesis preserves voice ID, model and five controls and rejects invalid ranges",()=>
        {
            var keys=new AssistantMemoryKeys();keys.Write("ElevenLabs","fixture-secret");
            var o=new AssistantLocalVoiceOptions{Enabled=true,TtsEngine="ElevenLabs",ElevenVoiceId="voice_123",ElevenModel="eleven_turbo_v2_5",
                ElevenStability=.33,ElevenSimilarity=.82,ElevenStyle=.15,ElevenSpeakerBoost=false,ElevenSpeed=1.1};
            Reject<InvalidOperationException>(()=>SpeechProviders.Synthesis(o,keys,"sample"));
            o.CloudSpeechConsent=true;
            using var request=SpeechProviders.Synthesis(o,keys,"sample");
            Check(request.RequestUri!.AbsoluteUri=="https://api.elevenlabs.io/v1/text-to-speech/voice_123?output_format=pcm_24000");
            Check(request.Headers.GetValues("xi-api-key").Single()=="fixture-secret");
            using var data=JsonDocument.Parse(request.Content!.ReadAsStringAsync().GetAwaiter().GetResult());
            Check(data.RootElement.GetProperty("text").GetString()=="sample" && data.RootElement.GetProperty("model_id").GetString()==o.ElevenModel);
            var v=data.RootElement.GetProperty("voice_settings");
            Check(v.GetProperty("speed").GetDouble()==1.1 && v.GetProperty("stability").GetDouble()==.33 &&
                v.GetProperty("similarity_boost").GetDouble()==.82 && v.GetProperty("style").GetDouble()==.15 && !v.GetProperty("use_speaker_boost").GetBoolean());
            o.ElevenVoiceId="../unexpected";Reject<InvalidOperationException>(()=>SpeechProviders.Validate(o,keys));
            o.ElevenVoiceId="valid";o.ElevenSpeed=.65;Reject<InvalidOperationException>(()=>SpeechProviders.Validate(o,keys));
            o.ElevenSpeed=1;o.ElevenStyle=double.NaN;Reject<InvalidOperationException>(()=>SpeechProviders.Validate(o,keys));
        });
        test("Speech errors omit server content and reject non-PCM responses",()=>
        {
            using var message=new HttpResponseMessage(HttpStatusCode.Unauthorized){Content=new StringContent("provider-body fixture-secret")};
            var error=SpeechProviders.ServiceError("Groq",message);
            Check(error.Message.Contains("401") && !error.Message.Contains("fixture-secret") && !error.Message.Contains("provider-body"));
            Reject<IOException>(()=>SpeechProviders.RequireAudio(message));
            message.StatusCode=HttpStatusCode.OK;
            Reject<IOException>(()=>SpeechProviders.RequireAudio(message));
            message.Content.Headers.ContentType=new("audio/pcm");SpeechProviders.RequireAudio(message);
        });
    }
}
