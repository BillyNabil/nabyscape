using System;
using System.Linq;
namespace OpenScape;
internal static class WaveformMotionTests
{
    internal static void Run(Action<string,bool> test)
    {
        var wave=new ActivityVisual();
        for(int i=0;i<100;i++)wave.Sample(i%13<4?.85:.015,1/60d,0,false,false,true,i/60d,i%2==0);
        var levels=Enumerable.Range(0,25).Select(wave.WaveLevel).ToArray();
        test("Waveform levels stay bounded with varied audio",levels.All(v=>double.IsFinite(v) && v>=0 && v<=1));
        test("Waveform bars have independent asymmetric responses",Enumerable.Range(0,12).Count(i=>Math.Abs(levels[i]-levels[24-i])>.025)>=6);
        wave.Sample(0,.016,0,false,false,false,2,true,true);
        test("Waveform pause and reduced motion clear every bar",Enumerable.Range(0,25).All(i=>wave.WaveLevel(i)==0) && wave.Envelope==0);
        for(int i=0;i<60;i++)wave.Sample(0,1/60d,0,false,false,true,i/60d,i%2==0,false);
        test("Waveform silence stays quiet without decorative fallback",Enumerable.Range(0,25).All(i=>wave.WaveLevel(i)==0));
        var slow=new ActivityVisual();var fast=new ActivityVisual();
        for(int i=0;i<90;i++)slow.Sample(.5,1/30d,0,false,false,true,i/30d,true);
        for(int i=0;i<360;i++)fast.Sample(.5,1/120d,0,false,false,true,i/120d,i%4==0);
        test("Waveform response converges consistently across render rates",Enumerable.Range(0,25).All(i=>Math.Abs(slow.WaveLevel(i)-fast.WaveLevel(i))<.015));
        var release=new ActivityVisual();
        for(int i=0;i<90;i++)release.Sample(.9,1/30d,0,false,false,true,i/30d);
        double before=release.WaveLevel(0);release.Sample(0,1/60d,0,false,false,true,3);
        bool smooth=release.WaveLevel(0)>0 && release.WaveLevel(0)<before;
        for(int i=0;i<240;i++)release.Sample(0,1/60d,0,false,false,true,3+i/60d,i%2==0);
        test("Waveform releases smoothly and settles after audio stops",smooth && Enumerable.Range(0,25).All(i=>release.WaveLevel(i)<.001));
        var mastered=new ActivityVisual();double low=1,high=0;
        for(int i=0;i<600;i++)
        {mastered.Sample(.455+.028*Math.Sin(i*.19),1/60d,0,false,false,true,i/60d,i%2==0);if(i>300){low=Math.Min(low,mastered.Envelope);high=Math.Max(high,mastered.Envelope);}}
        test("Narrow mastered-music peaks retain visible measured dynamics",high-low>.16);
        mastered.Sample(double.NaN,.016,0,false,false,true,11);
        test("Invalid audio samples never produce invalid bar geometry",double.IsFinite(mastered.Envelope) && Enumerable.Range(0,25).All(i=>double.IsFinite(mastered.WaveLevel(i))));
        var quietReal=new ActivityVisual();var quietFallback=new ActivityVisual();
        for(int i=0;i<360;i++){quietReal.Sample(.02,1/60d,0,false,false,true,i/60d,true,false);quietFallback.Sample(.02,1/60d,0,false,false,true,i/60d,true,true);}
        test("Quiet audible levels remain measured even with decorative fallback enabled",Math.Abs(quietReal.Envelope-quietFallback.Envelope)<.0001);
        var fallback=new ActivityVisual();var flat=new float[25];
        for(int i=0;i<18;i++)fallback.Sample(.42,.016,0,false,false,true,i*.016,true,false,flat);
        test("Silent loopback frames retain the audible session envelope",Enumerable.Range(0,25).Max(fallback.WaveLevel)>.15);
        fallback.Sample(0,.1,0,false,false,false,1);
        for(int i=0;i<140;i++)fallback.Sample(0,.016,0,false,false,true,i*.016,true,true,flat);
        test("Optional gentle motion survives an all-zero spectrum",Enumerable.Range(0,25).Max(fallback.WaveLevel)>.1);
        fallback.Sample(0,.1,0,false,false,false,1,true,true,flat);
        test("Pause and mute silence the optional waveform",Enumerable.Range(0,25).All(i=>fallback.WaveLevel(i)==0));
        var compact=new ActivityVisual{Slender=true,WaveOnly=true};var bands=new float[25];bands[3]=.3f;bands[12]=.65f;bands[19]=1;
        for(int i=0;i<12;i++)compact.Sample(.3,1/60d,0,false,false,true,i/60d,true,false,bands,1.35);
        double quiet=compact.WaveBarHeight(3,22),mid=compact.WaveBarHeight(12,22),loud=compact.WaveBarHeight(19,22);
        test("Closed waveform makes quiet measured bands legible while preserving contrast",quiet>8 && mid>quiet+4 && loud>mid+3 && loud<=22);
        test("Closed waveform does not amplify silent frequency bands",compact.WaveBarHeight(0,22)==1.4);
        compact.Sample(0,.1,0,false,false,false,1);
        test("Closed waveform pause returns to its baseline without exceeding minimum dock height",Enumerable.Range(0,25).All(i=>compact.WaveBarHeight(i,22)==1.4));
    }
}
