using System;

// Activity changes only the track's own low-frequency rhythm and transient accents.
// No extra beat, BPM change, voice removal, microphone, or audio upload.
sealed class FocusTrackFilter {
    readonly double lowAlpha,subAlpha,fastAlpha,slowAlpha,smooth;
    readonly double[] low=new double[2],sub=new double[2],fast=new double[2],slow=new double[2];
    double level,master;readonly int rate;readonly double priorAudioSeconds;long renderedFrames;
    public FocusTrackFilter(int sampleRate,double priorAudioSeconds=0){rate=sampleRate;this.priorAudioSeconds=Math.Max(0,priorAudioSeconds);
        if(sampleRate<8000||sampleRate>192000)throw new ArgumentOutOfRangeException(nameof(sampleRate));
        lowAlpha=1-Math.Exp(-2*Math.PI*180/sampleRate);subAlpha=1-Math.Exp(-2*Math.PI*38/sampleRate);
        fastAlpha=1-Math.Exp(-1/(sampleRate*.013));slowAlpha=1-Math.Exp(-1/(sampleRate*.20));smooth=1-Math.Exp(-1/(sampleRate*.045));
    }
    static double Limit(double x){double a=Math.Abs(x);return a<=.86?x:Math.CopySign(.86+.135*Math.Tanh((a-.86)/.135),x);}
    public void Process(Span<short> stereo,double activity,double volume,bool muted){
        activity=Math.Clamp(activity,0,1);volume=muted?0:Math.Clamp(volume,0,1);
        for(int i=0;i+1<stereo.Length;i+=2){
            level+=(activity-level)*smooth;master+=(volume-master)*smooth;double fade=FocusFadeIn.Factor(priorAudioSeconds+renderedFrames/(double)rate);renderedFrames++;
            for(int ch=0;ch<2;ch++){
                double x=stereo[i+ch]/32768d;
                low[ch]+=(x-low[ch])*lowAlpha;sub[ch]+=(x-sub[ch])*subAlpha;
                double bass=low[ch]-sub[ch],e=Math.Abs(bass);
                fast[ch]+=(e-fast[ch])*fastAlpha;slow[ch]+=(e-slow[ch])*slowAlpha;
                double attack=Math.Clamp((fast[ch]-slow[ch])/(slow[ch]+.012),0,1);
                double y=Limit(x+level*(1.05+.48*attack)*bass);
                stereo[i+ch]=(short)Math.Clamp(Math.Round(y*master*fade*32767),short.MinValue,short.MaxValue);
            }
        }
    }
}
