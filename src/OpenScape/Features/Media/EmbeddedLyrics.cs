using System;
using System.Buffers.Binary;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Threading;

namespace OpenScape;

// Read just lyric fields. Skip audio and artwork by seeking, never decode the
// media, and cap metadata sizes, loop counts and container nesting independently.
internal static class EmbeddedLyrics
{
    private const int Limit=LocalLyrics.MaxTextBytes;
    private static readonly Encoding Utf8=new UTF8Encoding(false,true);

    internal static LyricResult? Read(Stream input,string extension,CancellationToken token)
    {
        token.ThrowIfCancellationRequested();
        if(!input.CanSeek || input.Length<10)return null;
        Span<byte> start=stackalloc byte[10];input.ReadExactly(start);input.Position=0;
        if(start.StartsWith("ID3"u8))return Id3(input,start,token);
        if(start.StartsWith("fLaC"u8))return Flac(input,token);
        if(start.StartsWith("OggS"u8))return Ogg(input,token);
        if((extension is ".m4a" or ".mp4" or ".aac") && start[4..8].SequenceEqual("ftyp"u8))
        {
            int boxes=0;
            return Mp4(input,input.Length,0,ref boxes,token);
        }
        return null;
    }

    private static byte[] Take(Stream input,int size)
    {
        if(size<0 || size>Limit*2 || size>input.Length-input.Position)throw new InvalidDataException();
        var data=new byte[size];input.ReadExactly(data);return data;
    }
    private static int SyncSafe(ReadOnlySpan<byte> data)
    {
        if(data.Length!=4 || (BinaryPrimitives.ReadUInt32BigEndian(data)&0x80808080)!=0)throw new InvalidDataException();
        return (data[0]<<21)|(data[1]<<14)|(data[2]<<7)|data[3];
    }

    // ID3v2.3 and 2.4. Skip compressed, grouped, encrypted or unsynchronized frames.
    private static LyricResult? Id3(Stream input,ReadOnlySpan<byte> header,CancellationToken token)
    {
        int version=header[3];
        if(version is not (3 or 4) || (header[5]&0x80)!=0)return null;
        int end=10+SyncSafe(header[6..10]);if(end>input.Length || end>32*1024*1024)return null;
        input.Position=10;
        Span<byte> frame=stackalloc byte[10];
        if((header[5]&0x40)!=0)
        {
            input.ReadExactly(frame[..4]);
            int size=version==4?SyncSafe(frame[..4]):BinaryPrimitives.ReadInt32BigEndian(frame[..4]);
            if(size<4 || size>end-10)return null;
            input.Position=10+size+(version==3?4:0);
        }
        LyricResult? best=null;
        int remaining=Limit*2;
        for(int i=0;i<2048 && input.Position+10<=end;i++)
        {
            token.ThrowIfCancellationRequested();input.ReadExactly(frame);if(frame[0]==0)break;
            int size=version==4?SyncSafe(frame[4..8]):BinaryPrimitives.ReadInt32BigEndian(frame[4..8]);
            if(size<0 || size>end-input.Position)break;
            bool timed=frame[..4].SequenceEqual("SYLT"u8);
            // Some encoders, including FFmpeg, store a USLT-labelled TXXX value.
            bool custom=frame[..4].SequenceEqual("TXXX"u8);
            if(frame[9]!=0 || (!timed && !custom && !frame[..4].SequenceEqual("USLT"u8)) || size<6 || size>Limit || size>remaining)
            {input.Position+=size;continue;}
            remaining-=size;
            byte[] data=Take(input,size);
            if(data[0]>3 || timed && (data[4]!=2 || data[5]>1))continue; // SYLT milliseconds, lyrics or other text
            var encoding=data[0] switch{0=>Encoding.Latin1,1=>Encoding.Unicode,2=>Encoding.BigEndianUnicode,_=>Utf8};
            int offset=timed?6:custom?1:4;
            if(!Id3String(data,ref offset,ref encoding,true,out string name))continue;
            if(custom && name.ToUpperInvariant() is not ("USLT" or "LYRICS" or "UNSYNCEDLYRICS" or "SYNCEDLYRICS"))continue;
            if(!timed)
            {
                if(!Id3String(data,ref offset,ref encoding,false,out string raw))continue;
                var value=LocalLyrics.FromText(raw);
                if(value?.Lines.Length>0 || best==null)best=value;
            }
            else if(Synchronized(data,offset,encoding,token) is { } synced)return synced;
        }
        return best;
    }
    private static bool Id3String(ReadOnlySpan<byte> data,ref int offset,ref Encoding encoding,bool terminated,out string value)
    {
        value="";int start=offset;
        int width=encoding.CodePage is 1200 or 1201?2:1;
        if(width==2 && data.Length-start>=2)
        {
            if(data[start]==0xff && data[start+1]==0xfe){encoding=Encoding.Unicode;start+=2;}
            else if(data[start]==0xfe && data[start+1]==0xff){encoding=Encoding.BigEndianUnicode;start+=2;}
        }
        int end=start;
        while(end+width<=data.Length && (data[end]!=0 || width==2 && data[end+1]!=0))end+=width;
        if(terminated && end+width>data.Length)return false;
        value=encoding.GetString(data[start..end]);offset=end+width;return true;
    }
    private static LyricResult? Synchronized(byte[] data,int offset,Encoding encoding,CancellationToken token)
    {
        var parts=new List<(double At,string Text)>();bool breaks=false;
        while(offset<data.Length && parts.Count<10000)
        {
            token.ThrowIfCancellationRequested();
            if(!Id3String(data,ref offset,ref encoding,true,out string text) || data.Length-offset<4)return null;
            double at=BinaryPrimitives.ReadUInt32BigEndian(data.AsSpan(offset,4))/1000d;offset+=4;
            if(at>86400 || parts.Count>0 && at<parts[^1].At)return null;
            text=text.ReplaceLineEndings("\n");breaks|=text.Contains('\n');parts.Add((at,text));
        }
        if(offset!=data.Length)return null;
        var result=new List<LyricLine>();var line=new StringBuilder();var cues=new List<LyricCue>();
        void Flush()
        {
            if(line.Length>0 && cues.Count>0)
                result.Add(new(cues[0].At,line.ToString().TrimEnd()){Cues=cues.Count>1?cues.ToArray():Array.Empty<LyricCue>()});
            line.Clear();cues.Clear();
        }
        foreach(var part in parts)
        {
            int pos=0;
            foreach(string segment in part.Text.Split('\n'))
            {
                if(pos++>0 || !breaks)Flush();
                string phrase=line.Length==0?segment.TrimStart():segment;
                if(phrase.Length==0)continue;
                if(line.Length+phrase.Length>500 || cues.Count>=512 || result.Count>=10000)return null;
                cues.Add(new(part.At,line.Length));line.Append(phrase);
            }
        }
        Flush();return result.Count>0?new(result.ToArray(),"Embedded lyrics · synced"):null;
    }

    private static LyricResult? Flac(Stream input,CancellationToken token)
    {
        input.Position=4;Span<byte> header=stackalloc byte[4];
        for(int i=0;i<128 && input.Position+4<=input.Length;i++)
        {
            token.ThrowIfCancellationRequested();input.ReadExactly(header);
            int size=(header[1]<<16)|(header[2]<<8)|header[3];
            if(size>input.Length-input.Position)return null;
            if((header[0]&127)==4)return Comments(Take(input,size),token);
            if((header[0]&128)!=0)return null;
            input.Position+=size;
        }
        return null;
    }

    // Reassemble the comment packet across lacing segments and Ogg pages.
    private static LyricResult? Ogg(Stream input,CancellationToken token)
    {
        using var packet=new MemoryStream();int packetNumber=0;uint serial=0;
        Span<byte> header=stackalloc byte[27];Span<byte> sizes=stackalloc byte[255];
        for(int page=0;page<32 && input.Position+27<=input.Length;page++)
        {
            token.ThrowIfCancellationRequested();input.ReadExactly(header);
            if(!header.StartsWith("OggS"u8) || header[4]!=0)return null;
            uint id=BinaryPrimitives.ReadUInt32LittleEndian(header[14..]);
            if(page==0)serial=id;else if(serial!=id)return null;
            var lacing=sizes[..header[26]];input.ReadExactly(lacing);
            foreach(byte size in lacing)
            {
                if(packet.Length+size>Limit*2)return null;
                long start=packet.Length;packet.SetLength(start+size);
                input.ReadExactly(packet.GetBuffer().AsSpan((int)start,size));
                if(size==255)continue;
                var bytes=packet.GetBuffer().AsSpan(0,(int)packet.Length);
                if(bytes.StartsWith("OpusTags"u8))return Comments(bytes[8..],token);
                if(bytes.StartsWith("\u0003vorbis"u8))return Comments(bytes[7..],token);
                if(++packetNumber>1)return null;
                packet.SetLength(0);
            }
        }
        return null;
    }
    private static int Count(ref ReadOnlySpan<byte> data)
    {
        if(data.Length<4)throw new InvalidDataException();
        int n=BinaryPrimitives.ReadInt32LittleEndian(data);data=data[4..];
        if(n<0 || n>data.Length)throw new InvalidDataException();
        return n;
    }
    private static LyricResult? Comments(ReadOnlySpan<byte> data,CancellationToken token)
    {
        int vendor=Count(ref data);data=data[vendor..];int fields=Count(ref data);
        LyricResult? plain=null;
        for(int i=0;i<fields && i<4096;i++)
        {
            token.ThrowIfCancellationRequested();
            int size=Count(ref data);var item=data[..size];data=data[size..];
            int separator=item.IndexOf((byte)'=');if(separator<1 || separator>24 || size>Limit)continue;
            string name=Encoding.ASCII.GetString(item[..separator]).ToUpperInvariant();
            if(name is not ("LYRICS" or "UNSYNCEDLYRICS" or "SYNCEDLYRICS"))continue;
            var value=LocalLyrics.FromText(Utf8.GetString(item[(separator+1)..]));
            if(value?.Lines.Length>0)return value;
            plain??=value;
        }
        return plain;
    }

    // ISO BMFF: moov / [udta] / meta / ilst / ©lyr / data. Seek over mdat.
    private static LyricResult? Mp4(Stream input,long end,int depth,ref int boxes,CancellationToken token)
    {
        Span<byte> header=stackalloc byte[8];
        while(end-input.Position>=8 && ++boxes<=2048)
        {
            token.ThrowIfCancellationRequested();long start=input.Position;input.ReadExactly(header);
            long size=BinaryPrimitives.ReadUInt32BigEndian(header);
            string type=Encoding.Latin1.GetString(header[4..]);
            if(size==1)
            {
                if(end-input.Position<8)return null;
                input.ReadExactly(header);size=BinaryPrimitives.ReadInt64BigEndian(header);
            }
            else if(size==0)size=end-start;
            if(size<input.Position-start || size>end-start)return null;
            long next=start+size;
            if(type=="data" && depth==5 && next-input.Position>=8)
            {
                input.ReadExactly(header);
                int encoding=BinaryPrimitives.ReadInt32BigEndian(header)&0xffffff;
                if(encoding is not (0 or 1 or 2) || next-input.Position>Limit)return null;
                return LocalLyrics.FromText((encoding==2?Encoding.BigEndianUnicode:Utf8).GetString(Take(input,(int)(next-input.Position))));
            }
            int child=(depth,type) switch
            {
                (0,"moov")=>1,(1,"udta")=>2,(1 or 2,"meta")=>3,(3,"ilst")=>4,(4,"©lyr")=>5,_=>0
            };
            if(child>0)
            {
                if(type=="meta"){if(next-input.Position<4)return null;input.Position+=4;}
                if(Mp4(input,next,child,ref boxes,token) is { } found)return found;
            }
            input.Position=next;
        }
        return null;
    }
}
