using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

sealed partial class Island {
    readonly TranslateTransform byteBeatLift=new(),dotBeatLift=new();
    readonly RotateTransform dotBeatLean=new();
    DateTime nextDotMusic;
    void ArrangeProfileMusic(){
        petImage.RenderTransformOrigin=new Point(.5,.94);
        petImage.RenderTransform=new TransformGroup{Children=new TransformCollection{nodScale,byteBeatLift}};
        avatarButton.RenderTransformOrigin=new Point(.5,.8);
        avatarButton.RenderTransform=new TransformGroup{Children=new TransformCollection{dotBeatLean,dotBeatLift}};
    }
    void PaintProfileMusic(double beat,bool audible){
        bool allow=audible&&audioMotion&&layout.React&&SystemParameters.ClientAreaAnimation;
        var left=allow&&!collectionLeft&&petImage.Visibility==Visibility.Visible&&layout.LeftMusic!=""?beat:0;
        var right=allow&&layout.RightMode=="Dot"&&avatarButton.Visibility==Visibility.Visible&&layout.RightMusic!=""?beat:0;
        byteBeatLift.Y=1.5*left;
        dotBeatLift.Y=-2.1*right;
        dotBeatLean.Angle=4*right;
    }
    void ReactMusicProfile(){
        if(!audioMotion||!layout.React||layout.RightMusic==""||avatarButton.Visibility!=Visibility.Visible)return;
        var now=DateTime.UtcNow;
        if(now<nextDotMusic||dotManual||dotFace.StartsWith("thinking-",StringComparison.Ordinal))return;
        nextDotMusic=now.AddSeconds(3);
        StartDotFace("look-up-and-nod");
    }
    void VerifyProfileMusic(){
        if(petAtlas==null||avatarDisk==null||!SystemParameters.ClientAreaAnimation)return;
        var old=layout;
        layout=layout with{LeftMode="Питомец BYTE",RightMode="Dot",React=true,LeftMusic="auto-eq",RightMusic="cool"};ApplyBadges();
        try{
            if(leftHolder?.Children.Count!=4||((Grid)rightHolder!.Child).Children.Count!=3)
               throw new System.IO.InvalidDataException("Extra profile overlay still attached");
            PaintProfileMusic(NodAmount(0),true);
            if(byteBeatLift.Y!=0||dotBeatLift.Y!=0)throw new System.IO.InvalidDataException("Motion did not start at neutral");
            PaintProfileMusic(NodAmount(105),true);
            if(byteBeatLift.Y<1||dotBeatLift.Y>-1.5||dotBeatLean.Angle<=0||!petImage.IsVisible||!avatarButton.IsVisible)
                throw new System.IO.InvalidDataException("Character poses did not arrive together on the detected accent");
            PaintProfileMusic(NodAmount(190),true);
            if(byteBeatLift.Y>=1.5||dotBeatLift.Y<=-2.1)throw new System.IO.InvalidDataException("Beat motion did not release");
            nextDotMusic=default;dotFace="";dotManual=false;ReactMusicProfile();
            if(dotFace!="look-up-and-nod")throw new System.IO.InvalidDataException("Native Dot music clip was lost");
            PaintProfileMusic(1,false);
            if(byteBeatLift.Y!=0||dotBeatLift.Y!=0||dotBeatLean.Angle!=0)throw new System.IO.InvalidDataException("Movement in silence");
            layout=layout with{LeftMusic=""};PaintProfileMusic(1,true);
            if(byteBeatLift.Y!=0||dotBeatLift.Y>=0)throw new System.IO.InvalidDataException("Off stopped the wrong character");
        }finally{PaintProfileMusic(0,false);layout=old;ApplyBadges();}
    }
}
