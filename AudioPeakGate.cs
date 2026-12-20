using System;
using System.Collections.Generic;

internal sealed class AudioPeakGate {
    readonly Dictionary<string,DateTime> saturated=new(StringComparer.Ordinal);
    public float Candidate(string id,float v,DateTime now){
        if(!float.IsFinite(v)){saturated.Remove(id);return 0;}
        v=Math.Clamp(v,0,1);
        if(v<.995f){saturated.Remove(id);return v;}
        if(!saturated.TryGetValue(id,out var since)){if(saturated.Count>=64)saturated.Clear();saturated[id]=since=now;}
        return (now-since).TotalMilliseconds>=850?0:v;
    }
    public static void Verify(){
        var source=new AudioPeakGate();var t=DateTime.UtcNow;
        if(source.Candidate("stuck",1,t)!=1||source.Candidate("stuck",1,t.AddMilliseconds(300))!=1||
           source.Candidate("stuck",1,t.AddMilliseconds(1100))!=0||
           source.Candidate("music",.12f,t.AddMilliseconds(1100))!=.12f||
           source.Candidate("stuck",.32f,t.AddMilliseconds(1400))!=.32f||
           source.Candidate("stuck",1,t.AddMilliseconds(1700))!=1)
            throw new System.IO.InvalidDataException("Frozen numeric render endpoint masked real output");
    }
}
