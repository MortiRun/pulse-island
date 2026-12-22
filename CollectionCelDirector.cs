using System.Windows.Media;

// Run each character through a shared neutral cel before starting a new action.
// Release is composed only of authentic adjacent cels; no geometric blending/morphing.
internal sealed class CollectionCelDirector {
    static readonly (int Row,int Col) Neutral=(0,0);
    string id="";
    CollectionAction active=CollectionAction.Idle,pending=CollectionAction.Idle;
    double start,releaseAt,releaseStep;
    (int Row,int Col) last=Neutral;
    List<(int Row,int Col)>? release;
    bool initialized;
    void Begin(CollectionAction action,double now){active=action;start=now;release=null;last=Neutral;}
    internal void Reset(){initialized=false;id="";release=null;last=Neutral;}
    internal (int Row,int Col)? Step(string character,CollectionAction request,double now,double musicPhase,bool animate){
        if(!animate){Reset();return Neutral;}
        if(CollectionFrameAtlas.Cell(request,0,true)==null){Reset();return null;}
        if(!double.IsFinite(now))now=0;
        if(!initialized||id!=character){id=character;initialized=true;Begin(request,now);}
        if(release!=null){
            pending=request;int idx=(int)Math.Max(0,Math.Floor((now-releaseAt)/releaseStep));
            if(idx<release.Count){last=release[idx];return last;}
            Begin(pending,now);
        }
        if(request!=active){
            pending=request;
            if(last==Neutral)Begin(pending,now);
            else{
                release=new(){last};releaseAt=now;releaseStep=last.Row==4?.085:.055;
                if(last.Row==4||(last.Row!=0&&last.Col<=2)){
                    for(int c=last.Col-1;c>=1;c--)release.Add((last.Row,c));
                }else{
                    int limit=last.Row==0?4:4;
                    for(int c=last.Col+1;c<=limit;c++)release.Add((last.Row,c));
                }
                release.Add(Neutral);return last;
            }
        }
        double elapsed=Math.Max(0,now-start);
        last=CollectionFrameAtlas.Cell(active,active==CollectionAction.Music?musicPhase:elapsed,true)??Neutral;
        return last;
    }
    internal DrawingImage? Render(CollectionArt.Entry entry,CollectionAction request,double now,double musicPhase,bool animate){
        if(!CollectionFrameAtlas.Has(entry)){Reset();return null;}
        var selected=Step(entry.Id,request,now,musicPhase,animate);
        return selected is {} f?CollectionFrameAtlas.Frame(entry,f):null;
    }
}
