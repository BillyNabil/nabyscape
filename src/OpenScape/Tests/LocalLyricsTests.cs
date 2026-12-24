using System;
using System.Buffers.Binary;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace OpenScape;

internal static class LocalLyricsTests
{
    private static void Check(bool ok){if(!ok)throw new Exception("Local lyrics fixture failed.");}
    private sealed class Catalog : HttpMessageHandler
    {
        internal int Requests;
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request,CancellationToken token)
        {
            Interlocked.Increment(ref Requests);
            string response=request.RequestUri?.Host=="lrclib.net"
                ?"""[{"trackName":"Sample","artistName":"Artist","duration":60,"syncedLyrics":"[00:01]Online fixture"}]""":"{}";
            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK){Content=new StringContent(response)});
        }
    }
    private static byte[] Bytes(string text)=>Encoding.UTF8.GetBytes(text);
    private static byte[] Big(int value)
    {var b=new byte[4];BinaryPrimitives.WriteInt32BigEndian(b,value);return b;}
    private static byte[] Small(int value)
    {var b=new byte[4];BinaryPrimitives.WriteInt32LittleEndian(b,value);return b;}
    private static byte[] Join(params byte[][] data)=>data.SelectMany(d=>d).ToArray();
    private static byte[] Box(string type,params byte[][] contents)
    {
        var data=Join(contents);return Join(Big(8+data.Length),Encoding.Latin1.GetBytes(type),data);
    }
    private static byte[] Frame(string type,byte[] payload)=>Join(Bytes(type),Big(payload.Length),new byte[2],payload);
    private static byte[] Id3(params byte[][] data)
    {
        var frames=Join(data);Check(frames.Length<128);
        return Join(Bytes("ID3"),new byte[]{3,0,0},Big(frames.Length),frames);
    }
    private static byte[] Comments(string field)
    {
        var value=Bytes(field);return Join(Small(0),Small(1),Small(value.Length),value);
    }
    private static byte[] Page(byte[] sizes,byte[] data)=>Join(Bytes("OggS"),new byte[22],new byte[]{(byte)sizes.Length},sizes,data);
    private static LyricResult? Read(byte[] data,string extension=".mp3")
    {using var input=new MemoryStream(data);return EmbeddedLyrics.Read(input,extension,CancellationToken.None);}

    internal static void Run(Action<string,Action> test)
    {
        void Folder(string name,Func<string,Task> run)=>test(name,()=>Task.Run(async()=>
        {
            var root=Directory.CreateTempSubdirectory("OpenScape-lyrics-");
            try{await run(root.FullName);}finally{root.Delete(true);}
        }).GetAwaiter().GetResult());
        Folder("Local lyric precedence: sidecar, embedded, then online with cache reset on folder changes",async root=>
        {
            var fake=new Catalog();using var service=new LyricsService(fake,new AssistantMemoryKeys()){AllLanguages=true};
            var album=Directory.CreateDirectory(Path.Combine(root,"Artist","Album")).FullName;
            string stem=Path.Combine(album,"01 - Sample");
            File.WriteAllText(stem+".lrc","[00:01.25]<00:01.25>Local <00:01.85>sample",Encoding.Unicode);
            File.WriteAllBytes(stem+".mp3",Id3(Frame("USLT",Bytes("\u0003eng\0[00:02]Embedded"))));
            service.ConfigureLocal(root,false);
            Task Load()=>service.Load("Sample","Artist",60,true,true);
            await Load();
            Check(service.Result.Lines is [{At:1.25,Text:"Local sample",Cues.Length:2}] && fake.Requests==0);
            File.WriteAllText(stem+".lrc","malformed");service.Retry();await Load();
            Check(service.Result.Lines is [{At:2,Text:"Embedded"}] && fake.Requests==0);
            File.Delete(stem+".mp3");service.Retry();await Load();
            Check(service.Result.Lines is [{Text:"Online fixture"}] && fake.Requests>0);
            int requests=fake.Requests;
            File.WriteAllText(stem+".lrc","[00:04]Offline");
            service.ConfigureLocal(album,true);await Load();
            Check(service.Result.Lines is [{Text:"Offline"}] && requests==fake.Requests);
        });
        Folder("Local-only cannot send track details on a miss, with a stale manual source or after forgetting the folder",async root=>
        {
            var fake=new Catalog();using var service=new LyricsService(fake,new AssistantMemoryKeys());
            service.ConfigureLocal(root,true);service.SelectedSource="LRCLIB";
            await service.Load("Sample","Artist",60,true,true);
            Check(service.Result.Lines.Length==0 && service.Result.Status.Contains("local") && service.SelectedSource=="Automatic");
            service.ConfigureLocal("",true);await service.Load("Sample","Artist",60,true,true);
            Check(service.Result.Status.Contains("folder"));
            try{await service.Search("Sample","Artist",CancellationToken.None);}catch(HttpRequestException){}
            try{await service.FetchProvider("BiniLyrics","Sample","Artist",60,CancellationToken.None);}catch(HttpRequestException){}
            Check(fake.Requests==0);
        });
        Folder("Local lyric filenames handle accents, absent artists, duplicates and specific artist matches",root=>
        {
            void Write(string dir,string name,string text)
            {
                var folder=Directory.CreateDirectory(Path.Combine(root,dir));
                File.WriteAllText(Path.Combine(folder.FullName,name+".lrc"),"[00:01]"+text);
            }
            LyricResult? Find(string artist)=>LocalLyrics.Find(root,"Cafe",artist,default);
            Write("A","Café","first");Check(Find("")?.Lines.Single().Text=="first");
            Write("B","Cafe","second");Check(Find("Singer")==null);
            Write("B","Singer - Café","exact");Check(Find("Singer")?.Lines.Single().Text=="exact");
            Check(LocalLyrics.Find(root,"Cafe (Live)","Singer",default)==null);
            return Task.CompletedTask;
        });
        Folder("Local lyrics reject paths from media metadata, invalid folders, oversized files and cancellation",root=>
        {
            Check(!LocalLyrics.ValidFolder(@"\\example.invalid\share") && !LocalLyrics.ValidFolder(".") && !LocalLyrics.ValidFolder(Path.GetPathRoot(root)!));
            var child=Directory.CreateDirectory(Path.Combine(root,"selected"));
            File.WriteAllText(Path.Combine(root,"Outside.lrc"),"[00:00]Outside");
            Check(LocalLyrics.Find(child.FullName,"../Outside","Artist",default)==null);
            File.WriteAllText(Path.Combine(child.FullName,"Sample.lrc"),"[00:01]"+new string('x',LocalLyrics.MaxTextBytes));
            Check(LocalLyrics.Find(child.FullName,"Sample","Artist",default)==null);
            using var cancel=new CancellationTokenSource();cancel.Cancel();
            bool stopped=false;try{LocalLyrics.Find(root,"Sample","Artist",cancel.Token);}catch(OperationCanceledException){stopped=true;}
            Check(stopped);return Task.CompletedTask;
        });
        test("Embedded ID3 supports SYLT milliseconds, UTF-16 USLT, plain text and FFmpeg TXXX lyrics",()=>
        {
            var text=Frame("USLT",Bytes("\u0003eng\0Plain example"));
            Check(Read(Id3(text)) is {Plain:"Plain example",Lines.Length:0});
            var utf16=Frame("USLT",Join(Bytes("\u0001eng"),Encoding.Unicode.GetPreamble(),Encoding.Unicode.GetBytes("\0[00:02]東京")));
            Check(Read(Id3(utf16))?.Lines is [{At:2,Text:"東京"}]);
            var timed=Frame("SYLT",Join(Bytes("\u0003eng\u0002\u0001\0One \0"),Big(1000),Bytes("two\0"),Big(1650),Bytes("\nNext\0"),Big(3000)));
            var result=Read(Id3(text,timed));
            Check(result?.Lines is [{At:1,Text:"One two",Cues.Length:2},{At:3,Text:"Next"}] && result.Lines[0].Cues[1]==new LyricCue(1.65,4));
            Check(Read(Id3(Frame("TXXX",Bytes("\u0003USLT\0[00:01]Example"))))?.Lines is [{Text:"Example"}]);
            Check(Read(Id3(Frame("TXXX",Bytes("\u0003Other\0private"))))==null);
        });
        test("Embedded FLAC, Ogg Vorbis, multi-page Opus and MP4 tags retain timing and plain lyrics",()=>
        {
            byte[] field=Comments("LYRICS=[00:01]From tag");
            var flac=Join(Bytes("fLaC"),new byte[]{132,0,0,(byte)field.Length},field);
            Check(Read(flac,".flac")?.Lines is [{Text:"From tag"}]);
            var vorbis=Join(Bytes("\u0003vorbis"),field);
            Check(Read(Page(new byte[]{(byte)vorbis.Length},vorbis),".ogg")?.Lines is [{Text:"From tag"}]);
            var longText=new string('a',320);
            var opus=Join(Bytes("OpusTags"),Comments("unsyncedlyrics="+longText));
            var pages=Join(Page(new byte[]{8,255},Join(Bytes("OpusHead"),opus[..255])),Page(new byte[]{(byte)(opus.Length-255)},opus[255..]));
            Check(Read(pages,".opus")?.Plain==longText);
            var mp4=Join(Box("ftyp",Bytes("M4A ")),Box("mdat",new byte[4000]),Box("moov",Box("udta",Box("meta",Big(0),Box("ilst",Box("©lyr",Box("data",Big(1),Big(0),Bytes("[00:02]Movie"))))))));
            Check(Read(mp4,".m4a")?.Lines is [{At:2,Text:"Movie"}]);
            Check(Read(mp4,".aac")?.Lines is [{Text:"Movie"}]);
        });
        Folder("Truncated tags and hostile metadata lengths fail closed without decoding audio",root=>
        {
            foreach(var data in new[]{
                Join(Bytes("ID3"),new byte[]{4,0,0,255,255,255,255}),
                Join(Bytes("fLaC"),new byte[]{132,0,0,4},Small(int.MaxValue)),
                Join(Bytes("OggS"),new byte[22],new byte[]{1,255,0}),
                Join(Box("ftyp",Bytes("M4A ")),Big(1),Bytes("moov"),Big(-1),Big(-1)),
                Id3(Frame("SYLT",Bytes("\u0003eng\u0002\u0001\0truncated"))),
                Id3(Frame("USLT",Join(Bytes("\u0003eng\0"),new byte[]{0xff,0xff})))})
            {
                File.WriteAllBytes(Path.Combine(root,"Sample.m4a"),data);
                Check(LocalLyrics.Find(root,"Sample","Artist",default)==null);
            }
            return Task.CompletedTask;
        });
    }
}
