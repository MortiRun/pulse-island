using System.Windows;

sealed partial class Island {
    void PaintCapsuleHeader(){
        if(sideHeaderActive)return; // Apply compact sizing only to the header and interpolate to its original expanded dimensions.
        double h=layout.CompactHeight+(NormalCapsuleHeight-layout.CompactHeight)*aperture;
        if(Math.Abs(h-lastHeaderHeight)<.05)return;
        lastHeaderHeight=h;
        capsuleHeader.Height=h-2;
        var proportional=Math.Clamp(h/NormalCapsuleHeight,.68,1.10);
        leftHeightScale.ScaleX=leftHeightScale.ScaleY=proportional;
        rightHeightScale.ScaleX=rightHeightScale.ScaleY=proportional;
        var textFactor=Math.Clamp(h/NormalCapsuleHeight,.91,1.08);
        identity.FontSize=12*textFactor;
        stamp.FontSize=11*textFactor;
        if(capsuleClock!=null)capsuleClock.FontSize=11*textFactor;
        if(compactStats!=null){
            compactStats.FontSize=10*textFactor;
            compactStats.Margin=new Thickness(8,h<49?1:2,1,0);
        }
    }
}
