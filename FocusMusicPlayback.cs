using System;

// Built-in and local user tracks share the Windows PCM output path.
// User tracks use their own bass/transients; no separate percussion is added.
sealed class FocusMusicPlayback:IDisposable{
    public enum PlaybackStatus{Silent,Loading,BuiltIn,Custom,Unavailable}
    PlaybackStatus state;
    FocusPcmOutput? pcm;
    FocusCustomOutput? custom;
    public PlaybackStatus Status=>pcm!=null?pcm.Failed?PlaybackStatus.Unavailable:pcm.Ready?PlaybackStatus.BuiltIn:PlaybackStatus.Loading:custom!=null?custom.Failed?PlaybackStatus.Unavailable:custom.Ready?PlaybackStatus.Custom:PlaybackStatus.Loading:state;
    public bool CustomFallback{get;private set;}
    public string? CurrentTrack=>custom?.CurrentTrack;
    public long CompletedFrames=>pcm?.CompletedFrames??custom?.CompletedFrames??0;
    public double MainGain=>pcm?.HarmonyGain??custom?.MasterGain??0;
    public double BeatGain=>pcm?.RhythmGain??custom?.RhythmLevel??0;
    readonly bool muted;
    double volume=.35,level;
    bool adaptive=true;
    public FocusMusicPlayback(bool muted=false){this.muted=muted;}
    public void Start(string cacheDir,IReadOnlyList<string> playlist){
        Stop();CustomFallback=false;
        if(playlist.Count==0){StartBuiltIn();return;}
        custom=new FocusCustomOutput(playlist.Take(12).ToArray(),muted);custom.Mix(volume,level,adaptive);custom.Start();state=PlaybackStatus.Loading;
    }
    public void Mix(double master,double intensity,bool adapt){
        volume=double.IsFinite(master)?Math.Clamp(master,0,1):0;
        level=double.IsFinite(intensity)?Math.Clamp(intensity,0,1):0;adaptive=adapt;
        if(custom!=null){if(custom.Failed){CustomFallback=true;StartBuiltIn();}else custom.Mix(volume,level,adaptive);}
        pcm?.Mix(volume,level,adaptive);
    }
    void StartBuiltIn(){
        CloseOutputs();state=PlaybackStatus.Loading;
        try{pcm=new FocusPcmOutput(muted);pcm.Mix(volume,level,adaptive);pcm.Start();}
        catch{CloseOutputs();state=PlaybackStatus.Unavailable;}
    }
    void CloseOutputs(){var x=pcm;pcm=null;x?.Dispose();var y=custom;custom=null;y?.Dispose();}
    public void Stop(){CloseOutputs();state=PlaybackStatus.Silent;CustomFallback=false;level=0;}
    public void Dispose()=>Stop();
}
