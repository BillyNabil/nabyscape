using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;

namespace OpenScape;

// Absolute enhanced LRC timestamps at UTF-16 text boundaries. Repeated offsets
// represent a pause between syllables, not an extra space or a fabricated lyric.
internal readonly record struct LyricCue(double At,int Offset)
{
    private static readonly Regex marker=new(@"<(\d{1,4}):(\d{2})(?:[.:](\d{1,3}))?>",RegexOptions.CultureInvariant,TimeSpan.FromMilliseconds(100));
    internal static string Tag(double seconds)
    {
        if(!double.IsFinite(seconds) || seconds<0 || seconds>86400)return "";
        long ms=(long)Math.Round(seconds*1000);
        return FormattableString.Invariant($"<{ms/60000:00}:{ms%60000/1000:00}.{ms%1000:000}>");
    }
    internal static (string Text,LyricCue[] Cues) Parse(string raw,double offset)
    {
        var none=Array.Empty<LyricCue>();
        if(!raw.Contains('<'))return (raw.Length>500?raw[..500]:raw,none);
        var text=new StringBuilder();var cues=new List<LyricCue>();int cursor=0;bool valid=true;
        foreach(Match m in marker.Matches(raw))
        {
            text.Append(raw,cursor,m.Index-cursor);cursor=m.Index+m.Length;
            int seconds=int.Parse(m.Groups[2].Value,CultureInfo.InvariantCulture);
            var fraction=m.Groups[3].Value;
            double at=int.Parse(m.Groups[1].Value,CultureInfo.InvariantCulture)*60+seconds+offset;
            if(fraction.Length>0)at+=int.Parse(fraction,CultureInfo.InvariantCulture)/Math.Pow(10,fraction.Length);
            if(seconds>=60 || at<0 || at>86400 || cues.Count>=512 || cues.Count>0 && at<cues[^1].At)valid=false;
            if(valid)cues.Add(new(at,text.Length));
        }
        text.Append(raw,cursor,raw.Length-cursor);
        string untrimmed=text.ToString(),plain=untrimmed.Trim();
        if(plain.Length>500)return (plain[..500],none);
        if(!valid || plain.Length==0 || cues.Count<2)return (plain,none);
        int leading=untrimmed.Length-untrimmed.TrimStart().Length;
        for(int i=0;i<cues.Count;i++)
            cues[i]=cues[i] with {Offset=Math.Clamp(cues[i].Offset-leading,0,plain.Length)};
        return (plain,cues[^1].At>cues[0].At?cues.ToArray():none);
    }
    internal static double CharacterAt(LyricLine line,double seconds,double end)
    {
        var cues=line.Cues;int lo=0,hi=cues.Length;
        while(lo<hi){int mid=(lo+hi)/2;if(cues[mid].At<=seconds)lo=mid+1;else hi=mid;}
        var left=lo>0?cues[lo-1]:new LyricCue(line.At,0);
        var right=lo<cues.Length?cues[lo]:new LyricCue(end,line.Text.Length);
        double phase=Math.Clamp((seconds-left.At)/Math.Max(.001,right.At-left.At),0,1);
        return left.Offset+phase*(right.Offset-left.Offset);
    }
}
