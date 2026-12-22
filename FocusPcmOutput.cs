using System;
using System.Runtime.InteropServices;
using System.Threading;

// Two synchronized PCM stems are mixed on one Windows audio stream.
// No microphone, device volume changes, global audio capture or text input.
sealed class FocusPcmOutput : IDisposable {
    [StructLayout(LayoutKind.Sequential,Pack=2)]
    struct WaveFormat {public ushort Tag,Channels;public uint SamplesPerSec,AvgBytesPerSec;public ushort BlockAlign,Bits,Extra;}
    [StructLayout(LayoutKind.Sequential)]
    struct WaveHeader {public IntPtr Data;public uint BufferLength,BytesRecorded;public IntPtr User;public uint Flags,Loops;public IntPtr Next,Reserved;}
    [DllImport("winmm.dll")]static extern uint waveOutOpen(out IntPtr device,uint id,ref WaveFormat format,IntPtr callback,IntPtr data,uint flags);
    [DllImport("winmm.dll")]static extern uint waveOutPrepareHeader(IntPtr device,IntPtr header,uint size);
    [DllImport("winmm.dll")]static extern uint waveOutWrite(IntPtr device,IntPtr header,uint size);
    [DllImport("winmm.dll")]static extern uint waveOutUnprepareHeader(IntPtr device,IntPtr header,uint size);
    [DllImport("winmm.dll")]static extern uint waveOutReset(IntPtr device);
    [DllImport("winmm.dll")]static extern uint waveOutClose(IntPtr device);
    const uint Done=1;
    const int BufferFrames=1200, BufferSamples=BufferFrames*2;
    readonly bool muted;
    volatile bool stop,ready,failed;
    double harmony,rhythm;long completed;
    Thread? worker;
    public FocusPcmOutput(bool muted){this.muted=muted;}
    public bool Ready=>ready;
    public bool Failed=>failed;
    public long CompletedFrames=>Interlocked.Read(ref completed);
    public double HarmonyGain=>Volatile.Read(ref harmony);
    public double RhythmGain=>Volatile.Read(ref rhythm);
    public void Mix(double master,double intensity,bool adaptive){
        var mix=FocusMix.BuiltIn(master,intensity,adaptive);
        Volatile.Write(ref harmony,mix.Harmony);Volatile.Write(ref rhythm,mix.Rhythm);
    }
    public void Start(){if(worker!=null)return;worker=new Thread(Run){IsBackground=true,Name="Pulse focus PCM"};worker.Start();}
    static short[] Decode(bool beat){var wav=FocusScore.BuildLayer(beat);var result=new short[(wav.Length-44)/2];Buffer.BlockCopy(wav,44,result,0,wav.Length-44);return result;}
    internal static short Sample(short a,short b,double gainA,double gainB)=> (short)Math.Clamp(Math.Round(a*gainA+b*gainB),short.MinValue,short.MaxValue);
    void Run(){
        IntPtr device=IntPtr.Zero;var buffers=new List<(IntPtr Data,IntPtr Header,bool Prepared)>();uint size=(uint)Marshal.SizeOf<WaveHeader>();
        try{
            var pad=Decode(false);var beat=Decode(true);if(stop)return;
            var fmt=new WaveFormat{Tag=1,Channels=2,SamplesPerSec=FocusScore.SampleRate,AvgBytesPerSec=FocusScore.SampleRate*4,BlockAlign=4,Bits=16};
            if(waveOutOpen(out device,uint.MaxValue,ref fmt,IntPtr.Zero,IntPtr.Zero,0)!=0||device==IntPtr.Zero)throw new InvalidOperationException("Audio output unavailable");
            int pos=0;long writtenFrames=0;double oldA=0,oldB=0;var pcm=new short[BufferSamples];
            void Queue((IntPtr Data,IntPtr Header,bool Prepared) slot){
                var a=muted?0:HarmonyGain;var b=muted?0:RhythmGain;
                for(int i=0;i<BufferSamples;i+=2){double t=(i+2d)/BufferSamples;double fade=FocusFadeIn.Factor(writtenFrames++/(double)FocusScore.SampleRate);double ga=(oldA+(a-oldA)*t)*fade,gb=(oldB+(b-oldB)*t)*fade;
                    pcm[i]=Sample(pad[pos],beat[pos],ga,gb);pcm[i+1]=Sample(pad[pos+1],beat[pos+1],ga,gb);pos=(pos+2)%pad.Length;}
                oldA=a;oldB=b;Marshal.Copy(pcm,0,slot.Data,pcm.Length);
                if(waveOutWrite(device,slot.Header,size)!=0)throw new InvalidOperationException("Audio write failed");
            }
            for(int k=0;k<3;k++){var data=Marshal.AllocHGlobal(BufferSamples*2);var header=Marshal.AllocHGlobal((int)size);buffers.Add((data,header,false));
                Marshal.StructureToPtr(new WaveHeader{Data=data,BufferLength=BufferSamples*2},header,false);
                if(waveOutPrepareHeader(device,header,size)!=0)throw new InvalidOperationException("Audio prepare failed");
                buffers[k]=(data,header,true);Queue(buffers[k]);
            }
            ready=true;
            var progress=System.Diagnostics.Stopwatch.StartNew();
            while(!stop){
                bool progressed=false;
                foreach(var b in buffers){if(stop)break;if((Marshal.PtrToStructure<WaveHeader>(b.Header).Flags&Done)==0)continue;
                    Interlocked.Add(ref completed,BufferFrames);Queue(b);progressed=true;}
                if(progressed)progress.Restart();else if(progress.Elapsed.TotalSeconds>4)throw new InvalidOperationException("Audio buffers stalled");
                Thread.Sleep(4);
            }
        }catch{if(!stop)failed=true;}
        finally{
            ready=false;
            if(device!=IntPtr.Zero){try{waveOutReset(device);}catch{}
                foreach(var b in buffers)if(b.Prepared)try{waveOutUnprepareHeader(device,b.Header,size);}catch{}
                try{waveOutClose(device);}catch{}}
            foreach(var b in buffers){Marshal.FreeHGlobal(b.Data);Marshal.FreeHGlobal(b.Header);}
        }
    }
    public void Dispose(){stop=true;try{worker?.Join(1500);}catch{}}
}
