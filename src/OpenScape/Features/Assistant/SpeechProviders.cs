using System;
using System.Buffers.Binary;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;

namespace OpenScape;

// Only fixed HTTPS providers can receive a speech credential. The user's
// editable loopback URLs are a separate, anonymous transport.
internal static class SpeechProviders
{
    internal static bool CloudListening(AssistantLocalVoiceOptions o)=>!o.Managed && o.AsrProtocol is "Groq" or "OpenAI" or "ElevenLabs";
    internal static bool CloudVoice(AssistantLocalVoiceOptions o)=>!o.Managed && o.TtsEngine=="ElevenLabs";
    internal static bool UsesCloud(AssistantLocalVoiceOptions o)=>CloudListening(o) || CloudVoice(o);
    internal static string ListeningModel(string provider)=>provider switch
    {
        "Groq"=>"whisper-large-v3-turbo","OpenAI"=>"gpt-transcribe","ElevenLabs"=>"scribe_v2",
        _=>throw new InvalidOperationException("Unknown cloud speech provider.")
    };
    internal static string CloudRoute(AssistantLocalVoiceOptions o)=>Localization.Format("Cloud speech · {0} → {1}",o.AsrProtocol,o.TtsEngine);
    internal static string Disclosure(AssistantLocalVoiceOptions o)
    {
        string listening=CloudListening(o)?Localization.Format("Microphone audio goes to {0}.",o.AsrProtocol):Localization.Text("Speech recognition uses the service on this PC.");
        string speaking=CloudVoice(o)?Localization.Text("Reply text goes to ElevenLabs for speech."):Localization.Text("Speech synthesis stays on this PC.");
        return listening+" "+speaking+" "+Localization.Text("Your selected chat connection processes the transcript.");
    }
    internal static string ListeningStatus(AssistantLocalVoiceOptions o)=>UsesCloud(o)
        ?"Microphone on · "+Disclosure(o)
        :"Listening locally · speak, then pause. Chat uses the selected provider.";

    internal static void Validate(AssistantLocalVoiceOptions o,IAssistantKeys keys)
    {
        if(o.Managed)return;
        if(CloudListening(o))RequireKey(o,keys,o.AsrProtocol);
        else LocalAssistantVoice.Endpoint(o.AsrUrl);
        if(CloudVoice(o))
        {
            RequireKey(o,keys,"ElevenLabs");
            if(string.IsNullOrEmpty(o.ElevenVoiceId) || o.ElevenVoiceId.Length>100 ||
                !o.ElevenVoiceId.All(c=>char.IsAsciiLetterOrDigit(c) || c is '-' or '_'))
                throw new InvalidOperationException("Enter a valid ElevenLabs voice ID.");
            if(o.ElevenModel is not ("eleven_multilingual_v2" or "eleven_turbo_v2_5" or "eleven_flash_v2_5"))
                throw new InvalidOperationException("Choose an ElevenLabs speech model.");
            static bool InRange(double d,double min=0,double max=1)=>double.IsFinite(d) && d>=min && d<=max;
            if(!InRange(o.ElevenStability) || !InRange(o.ElevenSimilarity) || !InRange(o.ElevenStyle) || !InRange(o.ElevenSpeed,.7,1.2))
                throw new InvalidOperationException("Check the ElevenLabs voice settings.");
        }
        else if(o.TtsEngine!="Windows voice")LocalAssistantVoice.Endpoint(o.TtsUrl);
    }
    private static void RequireKey(AssistantLocalVoiceOptions o,IAssistantKeys keys,string provider)
    {
        if(!o.CloudSpeechConsent)throw new InvalidOperationException(Localization.Text("Confirm cloud speech processing and save voice setup first."));
        if(!keys.Exists(provider))throw new InvalidOperationException(Localization.Format("Save a {0} speech key in Voice setup first.",provider));
    }
    private static void Authorize(HttpRequestMessage request,IAssistantKeys keys,string provider)
    {
        string? key=keys.Read(provider);
        if(string.IsNullOrWhiteSpace(key) || key.Length>2560 || key.Any(c=>c<33 || c>126))
            throw new InvalidOperationException("Save a valid "+provider+" speech key in Voice setup.");
        if(provider=="ElevenLabs")request.Headers.Add("xi-api-key",key);
        else request.Headers.Authorization=new AuthenticationHeaderValue("Bearer",key);
    }
    internal static HttpRequestMessage Recognition(AssistantLocalVoiceOptions o,IAssistantKeys keys,byte[] wav)
    {
        bool cloud=CloudListening(o);
        if(cloud)RequireKey(o,keys,o.AsrProtocol);
        Uri endpoint=!cloud?new Uri(LocalAssistantVoice.Endpoint(o.AsrUrl),o.AsrProtocol=="WhisperCpp"?"inference":"audio/transcriptions")
            :o.AsrProtocol switch
            {
                "Groq"=>new Uri("https://api.groq.com/openai/v1/audio/transcriptions"),
                "OpenAI"=>new Uri("https://api.openai.com/v1/audio/transcriptions"),
                "ElevenLabs"=>new Uri("https://api.elevenlabs.io/v1/speech-to-text"),
                _=>throw new InvalidOperationException("Unknown speech provider.")
            };
        var form=new MultipartFormDataContent();
        var request=new HttpRequestMessage(HttpMethod.Post,endpoint){Content=form};
        try
        {
            var file=new ByteArrayContent(wav);
            file.Headers.ContentType=new MediaTypeHeaderValue("audio/wav");form.Add(file,"file","voice.wav");
            if(!cloud)
            {
                form.Add(new StringContent("json"),"response_format");
                LocalAssistantVoice.AddRecognitionFields(form,o);
            }
            else
            {
                Authorize(request,keys,o.AsrProtocol);
                string model=ListeningModel(o.AsrProtocol);
                form.Add(new StringContent(model),o.AsrProtocol=="ElevenLabs"?"model_id":"model");
                string hint=Language(o.AsrLanguage);
                if(hint.Length>0)form.Add(new StringContent(hint),o.AsrProtocol switch
                    {"OpenAI"=>"languages[]","ElevenLabs"=>"language_code",_=>"language"});
            }
            return request;
        }
        catch{request.Dispose();throw;}
    }
    internal static string Language(string? value)
    {
        string language=(value??"").Trim().Split('-','_')[0].ToLowerInvariant();
        return language.Length==2 && language.All(char.IsAsciiLetter)?language:"";
    }
    internal static HttpRequestMessage Synthesis(AssistantLocalVoiceOptions o,IAssistantKeys keys,string text)
    {
        if(!CloudVoice(o))throw new InvalidOperationException("Select ElevenLabs for speaking first.");
        Validate(o,keys);
        var body=new
        {
            text,model_id=o.ElevenModel,
            voice_settings=new{stability=o.ElevenStability,similarity_boost=o.ElevenSimilarity,style=o.ElevenStyle,
                                use_speaker_boost=o.ElevenSpeakerBoost,speed=o.ElevenSpeed}
        };
        var request=new HttpRequestMessage(HttpMethod.Post,"https://api.elevenlabs.io/v1/text-to-speech/"+o.ElevenVoiceId+"?output_format=pcm_24000")
        {Content=new StringContent(JsonSerializer.Serialize(body),Encoding.UTF8,"application/json")};
        try{Authorize(request,keys,"ElevenLabs");return request;}catch{request.Dispose();throw;}
    }
    internal static IOException ServiceError(string provider,HttpResponseMessage response)=>
        new(provider+" speech request failed (HTTP "+(int)response.StatusCode+"). Check the speech key, model access and quota in Voice setup.");
    internal static void RequireAudio(HttpResponseMessage response)
    {
        if(!response.IsSuccessStatusCode)throw ServiceError("ElevenLabs",response);
        string type=response.Content.Headers.ContentType?.MediaType?.ToLowerInvariant()??"";
        if(type is not ("audio/pcm" or "audio/x-pcm" or "audio/l16" or "application/octet-stream"))
            throw new IOException("Expected 24 kHz PCM speech from ElevenLabs.");
    }
    // 16 kHz mono PCM. Removing the DC component prevents constant flat input or
    // a single short click from starting a billed transcription request.
    internal static bool HasSpeech(ReadOnlySpan<byte> pcm,double sensitivity)
    {
        int active=0;
        double floor=32768*Math.Clamp(sensitivity,.003,.008);
        const int window=1600; // 100 ms
        for(int offset=0;offset+320<=pcm.Length;offset+=window*2)
        {
            int count=Math.Min(window,(pcm.Length-offset)/2);double sum=0,squares=0,peak=0;
            for(int i=0;i<count;i++)
            {
                double v=BinaryPrimitives.ReadInt16LittleEndian(pcm.Slice(offset+2*i,2));
                sum+=v;squares+=v*v;peak=Math.Max(peak,Math.Abs(v));
            }
            double mean=sum/count,energy=Math.Max(0,squares/count-mean*mean);
            if(peak>=floor && energy>=floor*floor*.025 && ++active>=2)return true;
        }
        return false;
    }
}
