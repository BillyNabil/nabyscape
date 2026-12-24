using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;

namespace OpenScape;

// SMTC supplies a media title, not a trusted path. Only names returned from
// enumeration of a user-chosen local folder can become files to open.
internal static class LocalLyrics
{
    internal const int MaxTextBytes=512*1024;
    private const FileAttributes Skip=FileAttributes.ReparsePoint|FileAttributes.Offline|FileAttributes.System|
        FileAttributes.Hidden|(FileAttributes)0x40000|(FileAttributes)0x400000; // recall on open/data access
    private static readonly HashSet<string> Extensions=new(StringComparer.OrdinalIgnoreCase)
        {".lrc",".mp3",".flac",".ogg",".oga",".opus",".m4a",".aac",".mp4"};
    private static readonly Regex TrackNumber=new(@"^\s*\d{1,3}(?:[.\-_]\s*|\s+(?:[-–—]\s+)?)",RegexOptions.CultureInvariant,TimeSpan.FromMilliseconds(100));

    internal static bool ValidFolder(string path)
    {
        try
        {
            if(string.IsNullOrWhiteSpace(path) || path.Length>4096 || !Path.IsPathFullyQualified(path) ||
               !char.IsAsciiLetter(path[0]) || path[1]!=':' || path.AsSpan(2).Contains(':'))return false;
            var dir=new DirectoryInfo(path);
            if(dir.Parent==null || new DriveInfo(dir.Root.FullName).DriveType is not (DriveType.Fixed or DriveType.Removable))return false;
            var ancestors=new Stack<DirectoryInfo>();
            for(var d=dir;d?.Parent!=null;d=d.Parent)ancestors.Push(d);
            foreach(var parent in ancestors)if(!parent.Exists || (parent.Attributes&(Skip&~FileAttributes.Hidden))!=0)return false;
            return true;
        }
        catch(Exception ex) when(Unreadable(ex)){return false;}
    }

    private static bool Unreadable(Exception ex)=>ex is IOException or UnauthorizedAccessException or ArgumentException
        or NotSupportedException or System.Security.SecurityException or InvalidDataException or RegexMatchTimeoutException or OverflowException;

    internal static LyricResult? Find(string folder,string title,string artist,CancellationToken token)
    {
        token.ThrowIfCancellationRequested();
        if(!ValidFolder(folder) || string.IsNullOrWhiteSpace(title) || title.Length>512 || artist.Length>512)return null;
        try
        {
            var names=new Dictionary<string,int>();
            void Add(string value,int rank)
            {
                var key=LyricsMetadata.Key(value);
                if(key.Length>0)names[key]=Math.Max(rank,names.GetValueOrDefault(key));
            }
            Add(LyricsMetadata.CleanTitle(title),1);
            string performer=LyricsMetadata.Key(LyricsMetadata.CleanArtist(artist));
            foreach(var query in LyricsMetadata.Queries(title,artist))
            {
                if(performer.Length>0 && LyricsMetadata.Key(query.Artist)!=performer)continue;
                Add(query.Artist+" - "+query.Title,3);Add(query.Title,1);
            }
            if(names.Count==0)return null;
            // A sidecar and the same-stem audio file are one candidate. If two
            // different tracks tie we cannot safely infer the current album.
            int best=0,entries=0,folders=0;string? stem=null;bool ambiguous=false;
            FileInfo? sidecar=null,audio=null;bool multipleAudio=false;
            var queue=new Queue<(DirectoryInfo Dir,int Depth,bool Artist)>();
            queue.Enqueue((new DirectoryInfo(folder),0,false));
            var options=new EnumerationOptions{AttributesToSkip=Skip,IgnoreInaccessible=true,RecurseSubdirectories=false};
            while(queue.Count>0)
            {
                token.ThrowIfCancellationRequested();
                var (dir,depth,hasArtist)=queue.Dequeue();
                if(++folders>1024)return null;
                if(!dir.Exists || (dir.Attributes&Skip)!=0)continue;
                hasArtist|=performer.Length>0 && LyricsMetadata.Key(dir.Name)==performer;
                foreach(var entry in dir.EnumerateFileSystemInfos("*",options))
                {
                    token.ThrowIfCancellationRequested();if(++entries>25000)return null;
                    if(entry is DirectoryInfo sub){if(depth<8)queue.Enqueue((sub,depth+1,hasArtist));continue;}
                    if(entry is not FileInfo file || !Extensions.Contains(file.Extension))continue;
                    string name=Path.GetFileNameWithoutExtension(file.Name);
                    int rank=names.GetValueOrDefault(LyricsMetadata.Key(name));
                    if(rank==0 && name.Length>0 && char.IsAsciiDigit(name[0]))
                        rank=names.GetValueOrDefault(LyricsMetadata.Key(TrackNumber.Replace(name,"")));
                    if(rank==1 && hasArtist)rank++;
                    if(rank==0 || rank<best)continue;
                    string id=Path.Combine(dir.FullName,name);
                    if(rank>best)
                    {
                        best=rank;stem=id;ambiguous=false;sidecar=audio=null;multipleAudio=false;
                    }
                    else if(!string.Equals(id,stem,StringComparison.OrdinalIgnoreCase)){ambiguous=true;continue;}
                    if(file.Extension.Equals(".lrc",StringComparison.OrdinalIgnoreCase))sidecar=file;
                    else{multipleAudio|=audio!=null;audio=file;}
                }
            }
            if(ambiguous || !ValidFolder(folder))return null;
            if(sidecar!=null && Read(sidecar,true,token) is { } timed)return timed;
            return !multipleAudio && audio!=null?Read(audio,false,token):null;
        }
        catch(Exception ex) when(Unreadable(ex)){return null;}
    }
    private static LyricResult? Read(FileInfo file,bool sidecar,CancellationToken token)
    {
        try
        {
            token.ThrowIfCancellationRequested();
            if(file.Directory==null || !ValidFolder(file.Directory.FullName))return null;
            file.Refresh();
            if(!file.Exists || (file.Attributes&Skip)!=0 || file.Length==0)return null;
            using var stream=new FileStream(file.FullName,FileMode.Open,FileAccess.Read,FileShare.ReadWrite|FileShare.Delete);
            if(!sidecar)return EmbeddedLyrics.Read(stream,file.Extension.ToLowerInvariant(),token);
            if(stream.Length>MaxTextBytes)return null;
            var bytes=new byte[(int)stream.Length];stream.ReadExactly(bytes);
            token.ThrowIfCancellationRequested();
            using var reader=new StreamReader(new MemoryStream(bytes),new UTF8Encoding(false,true),true);
            return FromText(reader.ReadToEnd(),"Local LRC",false);
        }
        catch(Exception ex) when(Unreadable(ex)){return null;}
    }
    internal static LyricResult? FromText(string raw,string origin="Embedded lyrics",bool allowPlain=true)
    {
        string text=raw.Trim('\0','\uFEFF',' ','\r','\n','\t');
        if(text.Length==0 || text.Length>MaxTextBytes || text.Contains('\0'))return null;
        var lines=LyricTiming.Parse(text);
        if(lines.Any(l=>l.Text.Length>0))return new(lines,origin+" · synced");
        return allowPlain && text.Length<=100000 && lines.Length==0?new(Array.Empty<LyricLine>(),origin+" · plain",text):null;
    }
}
