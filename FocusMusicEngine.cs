using System;
using System.IO;

// Only the duration since the last system interaction enters this controller.
// Neither key codes, text, window titles, nor input history are retained.
sealed class FocusIntensity {
    public double Level{get;private set;}
    double lastIdle=double.NaN,confidence,activeSeconds;
    // Four soft phases: 30s 15%, 60s 35%, 90s 65%, 120s 100%.
    static double Ease(double x){x=Math.Clamp(x,0,1);return x*x*(3-2*x);}
    static double Curve(double t){
        if(t<=5)return 0;
        if(t<=30)return .15*Ease((t-5)/25);
        if(t<=60)return .15+.20*Ease((t-30)/30);
        if(t<=90)return .35+.30*Ease((t-60)/30);
        return .65+.35*Ease((t-90)/30);
    }
    public double Tick(bool working,double idleSeconds,double elapsedSeconds){
        if(!working){Level=0;confidence=0;activeSeconds=0;lastIdle=double.NaN;return Level;}
        if(!double.IsFinite(elapsedSeconds)||elapsedSeconds<=0)return Level;
        double dt=Math.Min(elapsedSeconds,.5);
        double idle=double.IsFinite(idleSeconds)?Math.Max(0,idleSeconds):120;
        bool fresh=elapsedSeconds<1.5&&double.IsFinite(lastIdle)&&idle<1.6&&idle<lastIdle+elapsedSeconds-.06;
        lastIdle=idle;
        if(fresh)confidence=Math.Min(1,confidence+dt/3.5);
        else if(idle>1.0||elapsedSeconds>=1.5)confidence=Math.Max(0,confidence-dt*.85);
        // Count sustained work, including normal gaps between inputs, never a lone click.
        // Hold briefly during pauses; release over roughly forty seconds at complete idle.
        if(confidence>=.12&&idle<=1.0&&elapsedSeconds<1.5)activeSeconds=Math.Min(120,activeSeconds+dt);
        else if(idle>3||elapsedSeconds>=1.5)activeSeconds=Math.Max(0,activeSeconds-3*dt);
        Level=Curve(activeSeconds);
        return Level;
    }
}
static class FocusFadeIn{
    public const double Duration=3.5;
    public static double Factor(double seconds){double t=Math.Clamp(seconds/Duration,0,1);return t*t*(3-2*t);}
}

sealed record FocusMusicPrefs(bool Enabled=false,bool Adaptive=true,int Volume=35,string[]? Tracks=null,bool? UseBuiltIn=null){
    public bool BuiltInSelected()=>UseBuiltIn==true||(Tracks?.Length??0)==0;
    public string[] SelectedTracks()=>BuiltInSelected()?[]:Tracks??[];
}
static class FocusMix {
    public static (double Harmony,double Rhythm) BuiltIn(double master,double level,bool adapt){
        master=Math.Clamp(master,0,1);level=Math.Clamp(level,0,1);
        return (master*(adapt?.70-.18*level:.62),master*(adapt?.84*Math.Pow(level,1.10):.38));
    }
}
// Original two-stem instrumental, composed and rendered offline.
// A softly voiced chord progression remains steady while rhythmic layers fade in.
static class FocusScore {
    public const int SampleRate=24000,Frames=SampleRate*12;
    const double Beat=.75,Bar=3;
    static readonly int[][] Notes=[[45,52,55,60],[41,48,52,57],[48,55,59,64],[43,50,55,59]];
    static double Hz(int note)=>440*Math.Pow(2,(note-69)/12d);
    static double Sine(double f,double t)=>Math.Sin(2*Math.PI*f*t);
    static double Envelope(double t,double span,double a,double r)=>t<0||t>=span?0:Math.Min(1,Math.Min(t/a,(span-t)/r));
    static double Pan(double phase,int channel)=>channel==0?(.87+.13*Math.Sin(phase)):(.87-.13*Math.Sin(phase));
    public static byte[] BuildLayer(bool rhythmic){
        using var stream=new MemoryStream(44+Frames*4);
        using var writer=new BinaryWriter(stream,System.Text.Encoding.ASCII,true);
        writer.Write("RIFF"u8);writer.Write(36+Frames*4);writer.Write("WAVEfmt "u8);writer.Write(16);
        writer.Write((short)1);writer.Write((short)2);writer.Write(SampleRate);writer.Write(SampleRate*4);
        writer.Write((short)4);writer.Write((short)16);writer.Write("data"u8);writer.Write(Frames*4);
        uint noise=0x734b16a1; double previousNoise=0;
        double[] hz=Notes.SelectMany(x=>x.Select(Hz)).ToArray();
        for(int i=0;i<Frames;i++){
            var t=i/(double)SampleRate;int bar=(int)(t/Bar), beat=(int)(t/Beat)%4;
            var inBar=t%Bar;var inBeat=t%Beat;var half=t%(Beat/2);
            noise^=noise<<13;noise^=noise>>17;noise^=noise<<5;
            double white=noise/(double)uint.MaxValue*2-1,high=white-previousNoise;previousNoise=white;
            double boundary=Math.Min(1,Math.Min(t/.06,(12-t)/.08));
            for(int channel=0;channel<2;channel++){
                double x=0;
                if(!rhythmic){
                    var padEnv=Envelope(inBar,Bar,.38,.48);
                    for(int j=0;j<4;j++){
                        var f=hz[bar*4+j];var phase=.7*j+.3*bar;var amp=Pan(phase,channel);
                        x+=padEnv*amp*(.14*Sine(f,inBar)+.027*Sine(f*2,inBar)+.018*Sine(f*1.003,inBar));
                    }
                    // A soft bell answers the chords on alternate half beats.
                    int step=(int)(inBar/(Beat/2));
                    if(step%2==1){
                        var note=hz[bar*4+(step/2)%4]*2;
                        var e=Envelope(half,Beat/2,.025,.095)*Math.Exp(-half*6.0);
                        x+=.11*e*(Sine(note,half)+.22*Sine(note*3,half))*Pan(step*.9,channel);
                    }
                }else{
                    // Subtle kick, warm bass and brushed percussion, no samples.
                    double kick=Envelope(inBeat,.31,.008,.05)*Math.Exp(-inBeat*13);
                    double kickPhase=2*Math.PI*(43*inBeat+48*(1-Math.Exp(-inBeat*18))/18);
                    x+=(beat%2==0?.47:.29)*kick*(Math.Sin(kickPhase)+.27*Math.Sin(2*kickPhase)+.13*Math.Sin(3*kickPhase));
                    var bass=hz[bar*4];
                    x+=.33*Envelope(inBeat,.67,.024,.13)*(Sine(bass,inBeat)+.22*Sine(bass*2,inBeat)+.12*Sine(bass*3,inBeat));
                    double hat=Envelope(half,.095,.003,.025)*Math.Exp(-half*20);
                    x+=high*hat*(channel==0?.092:.11);
                    if(beat%2==1){
                        var snare=Envelope(inBeat,.19,.004,.065)*Math.Exp(-inBeat*9);
                        x+=snare*(.14*high+.09*Sine(154,inBeat)+.035*Sine(310,inBeat));
                    }
                }
                writer.Write((short)Math.Round(Math.Clamp(x*boundary,-.92,.92)*26000));
            }
        }
        writer.Flush();return stream.ToArray();
    }
}