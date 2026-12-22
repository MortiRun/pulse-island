using System;
using System.IO;
using System.Runtime.InteropServices;
using System.Threading;
using System.Diagnostics;

// Native device consumes processed, local decoded stereo PCM. No system-level EQ or volume changes.
sealed class FocusCustomOutput : IDisposable {
    [StructLayout(LayoutKind.Sequential,Pack=2)]
    struct WaveFormat{public ushort Tag,Channels;public uint SamplesPerSec,AvgBytesPerSec;public ushort BlockAlign,Bits,Extra;}
    [StructLayout(LayoutKind.Sequential)]
    struct WaveHeader{public IntPtr Data;public uint BufferLength,BytesRecorded;public IntPtr User;public uint Flags,Loops;public IntPtr Next,Reserved;}
    [DllImport("winmm.dll")]static extern uint waveOutOpen(out IntPtr device,uint id,ref WaveFormat format,IntPtr callback,IntPtr data,uint flags);
    [DllImport("winmm.dll")]static extern uint waveOutPrepareHeader(IntPtr device,IntPtr header,uint size);
    [DllImport("winmm.dll")]static extern uint waveOutWrite(IntPtr device,IntPtr header,uint size);
    [DllImport("winmm.dll")]static extern uint waveOutUnprepareHeader(IntPtr device,IntPtr header,uint size);
    [DllImport("winmm.dll")]static extern uint waveOutReset(IntPtr device);
    [DllImport("winmm.dll")]static extern uint waveOutClose(IntPtr device);
    sealed class Slot{public IntPtr Data,Header;public bool Prepared,Queued;public int Frames;}
    readonly string[] playlist;readonly bool muted;
    volatile bool stop,ready,failed;
    volatile string? track;
    double volume,activity;long completed;double writtenSeconds;
    Thread? worker;
    public FocusCustomOutput(string[] traces,bool muted){playlist=traces.Take(12).ToArray();this.muted=muted;}
    public bool Ready=>ready;
    public bool Failed=>failed;
    public string? CurrentTrack=>track;
    public long CompletedFrames=>Interlocked.Read(ref completed);
    public double MasterGain=>Volatile.Read(ref volume);
    public double RhythmLevel=>Volatile.Read(ref activity);
    public void Mix(double master,double intensity,bool adaptive){Volatile.Write(ref volume,Math.Clamp(master,0,1));Volatile.Write(ref activity,adaptive?Math.Clamp(intensity,0,1):0);}
    public void Start(){if(worker!=null)return;worker=new Thread(Run){IsBackground=true,Name="Pulse local track PCM"};worker.Start();}
    static bool Local(string path){
        if(string.IsNullOrWhiteSpace(path)||path.Length<4||path.Length>1024||!char.IsAsciiLetter(path[0])||path[1]!=':'||path[2]!='\\')return false;
        try{return Path.GetExtension(path).ToLowerInvariant() is ".mp3" or ".wav" && new DriveInfo(Path.GetPathRoot(path)!).DriveType is DriveType.Fixed or DriveType.Removable &&File.Exists(path);}
        catch{return false;}
    }
    void Run(){
        try{
            var broken=new HashSet<int>();int index=0;
            while(!stop&&broken.Count<playlist.Length){
                int n=index++%playlist.Length;if(broken.Contains(n))continue;
                if(!Local(playlist[n])){broken.Add(n);continue;}
                ready=false;track=playlist[n];
                try{PlayTrack(playlist[n]);}
                catch{broken.Add(n);}
                finally{ready=false;track=null;}
            }
            if(!stop)failed=true;
        }catch{if(!stop)failed=true;}
    }
    void PlayTrack(string path){
        using var dec=new FocusMediaDecoder(path);
        var filter=new FocusTrackFilter(dec.Rate,writtenSeconds);int framesPerBuffer=Math.Max(400,dec.Rate/20);var buffer=new short[framesPerBuffer*2];
        IntPtr device=IntPtr.Zero;var slots=new List<Slot>();uint size=(uint)Marshal.SizeOf<WaveHeader>();
        int lenOffset=Marshal.OffsetOf<WaveHeader>(nameof(WaveHeader.BufferLength)).ToInt32();bool eos=false;bool any=false;
        try{
            if(stop)return;var fmt=new WaveFormat{Tag=1,Channels=2,SamplesPerSec=(uint)dec.Rate,AvgBytesPerSec=(uint)dec.Rate*4,BlockAlign=4,Bits=16};
            if(waveOutOpen(out device,uint.MaxValue,ref fmt,IntPtr.Zero,IntPtr.Zero,0)!=0||device==IntPtr.Zero)throw new IOException("Audio output unavailable");
            void Queue(Slot s){
                if(eos||stop)return;int n=dec.ReadStereo(buffer);if(n<=0){eos=true;return;}if(stop)return;
                filter.Process(buffer.AsSpan(0,n*2),RhythmLevel,MasterGain,muted);
                Marshal.Copy(buffer,0,s.Data,n*2);Marshal.WriteInt32(s.Header,lenOffset,n*4);
                if(waveOutWrite(device,s.Header,size)!=0)throw new IOException("Audio buffer refused");
                writtenSeconds+=n/(double)dec.Rate;s.Queued=true;s.Frames=n;any=true;ready=true;
            }
            for(int k=0;k<3&&!stop;k++){
                var s=new Slot();slots.Add(s);s.Data=Marshal.AllocHGlobal(buffer.Length*2);s.Header=Marshal.AllocHGlobal((int)size);
                Marshal.StructureToPtr(new WaveHeader{Data=s.Data,BufferLength=(uint)buffer.Length*2},s.Header,false);
                if(waveOutPrepareHeader(device,s.Header,size)!=0)throw new IOException("Audio buffer prepare failed");s.Prepared=true;Queue(s);
            }
            if(!any&&!stop)throw new InvalidDataException("Empty track");
            var progress=Stopwatch.StartNew();
            while(!stop&&(!eos||slots.Any(s=>s.Queued))){
                bool advanced=false;
                foreach(var s in slots){if(stop)break;if(!s.Queued||(Marshal.PtrToStructure<WaveHeader>(s.Header).Flags&1)==0)continue;Interlocked.Add(ref completed,s.Frames);s.Queued=false;advanced=true;Queue(s);}
                if(advanced)progress.Restart();else if(progress.Elapsed.TotalSeconds>4)throw new IOException("Audio device stopped consuming buffers");
                Thread.Sleep(4);
            }
        }finally{
            ready=false;
            if(device!=IntPtr.Zero){try{waveOutReset(device);}catch{}foreach(var s in slots)if(s.Prepared){try{if(waveOutUnprepareHeader(device,s.Header,size)==0)s.Prepared=false;}catch{}}
                try{waveOutClose(device);}catch{}}
            foreach(var s in slots)if(!s.Prepared){if(s.Data!=IntPtr.Zero)Marshal.FreeHGlobal(s.Data);if(s.Header!=IntPtr.Zero)Marshal.FreeHGlobal(s.Header);}
        }
    }
    public void Dispose(){stop=true;try{worker?.Join(1500);}catch{}}
}
