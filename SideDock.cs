using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
sealed partial class Island {
    static bool IsSideDock(string place)=>place is "Слева по центру" or "Справа по центру";
    bool sideHeaderActive,sideSlimMetrics;
    void PaintSideHeader(){
        if(compactCentre==null||compactArrow==null||rightHolder==null||unreadBell==null||capsuleClock==null||compactStats==null)return;
        bool vertical=IsSideDock(layout.Place)&&aperture<.54;
        if(vertical!=sideHeaderActive){
            sideHeaderActive=vertical;lastHeaderHeight=-1;
            var h=capsuleHeader;var row=(Grid)compactCentre.Children[0];
            h.ColumnDefinitions.Clear();h.RowDefinitions.Clear();row.ColumnDefinitions.Clear();row.RowDefinitions.Clear();
            void Put(FrameworkElement e,int x,int y){Grid.SetColumn(e,x);Grid.SetRow(e,y);}
            if(vertical){
                h.ColumnDefinitions.Add(new ColumnDefinition());
                h.RowDefinitions.Add(new RowDefinition{Height=GridLength.Auto});
                h.RowDefinitions.Add(new RowDefinition{Height=GridLength.Auto});h.RowDefinitions.Add(new RowDefinition{Height=new GridLength(1,GridUnitType.Star)});for(int i=0;i<3;i++)h.RowDefinitions.Add(new RowDefinition{Height=GridLength.Auto});
                h.RowDefinitions.Add(new RowDefinition{Height=GridLength.Auto});
                Put(badge,0,1);Put(compactCentre,0,2);Put(stamp,0,3);Put(rightHolder,0,4);Put(compactArrow,0,5);Put(unreadBell,0,5);
                h.Margin=new Thickness(3,6,3,6);
                badge.HorizontalAlignment=HorizontalAlignment.Center;rightHolder.HorizontalAlignment=HorizontalAlignment.Center;rightHolder.Margin=new Thickness(0,6,0,2);
                compactCentre.Margin=new Thickness(0,5,0,3);row.ColumnDefinitions.Add(new ColumnDefinition());row.RowDefinitions.Add(new RowDefinition{Height=GridLength.Auto});row.RowDefinitions.Add(new RowDefinition{Height=GridLength.Auto});Put(identity,0,0);Put(capsuleClock,0,1);
                identity.Margin=new Thickness(1,0,1,2);identity.TextAlignment=TextAlignment.Center;identity.TextWrapping=TextWrapping.NoWrap;identity.HorizontalAlignment=HorizontalAlignment.Stretch;
                capsuleClock.Margin=new Thickness(0);capsuleClock.HorizontalAlignment=HorizontalAlignment.Center;compactStats.Margin=new Thickness(0,4,0,0);compactStats.TextAlignment=TextAlignment.Center;
                stamp.Margin=new Thickness(0,1,0,1);stamp.HorizontalAlignment=HorizontalAlignment.Center;stamp.TextTrimming=TextTrimming.CharacterEllipsis;
                compactArrow.HorizontalAlignment=HorizontalAlignment.Center;unreadBell.HorizontalAlignment=HorizontalAlignment.Center;unreadBell.Margin=new Thickness(0,4,0,0);
                leftHeightScale.ScaleX=leftHeightScale.ScaleY=rightHeightScale.ScaleX=rightHeightScale.ScaleY=1;
                identity.FontSize=12;stamp.FontSize=11;capsuleClock.FontSize=11;compactStats.FontSize=10;
            } else {
                h.ColumnDefinitions.Add(new ColumnDefinition{Width=GridLength.Auto});h.ColumnDefinitions.Add(new ColumnDefinition());for(int i=0;i<3;i++)h.ColumnDefinitions.Add(new ColumnDefinition{Width=GridLength.Auto});
                Put(badge,0,0);Put(compactCentre,1,0);Put(stamp,2,0);Put(rightHolder,3,0);Put(compactArrow,4,0);Put(unreadBell,4,0);
                h.Margin=new Thickness(11,0,13,0);
                badge.HorizontalAlignment=HorizontalAlignment.Stretch;rightHolder.HorizontalAlignment=HorizontalAlignment.Stretch;rightHolder.Margin=new Thickness(0,0,6,0);
                compactCentre.Margin=new Thickness(0);row.ColumnDefinitions.Add(new ColumnDefinition());row.ColumnDefinitions.Add(new ColumnDefinition{Width=GridLength.Auto});Put(identity,0,0);Put(capsuleClock,1,0);
                identity.Margin=new Thickness(8,0,6,0);identity.TextAlignment=TextAlignment.Left;identity.HorizontalAlignment=HorizontalAlignment.Stretch;
                capsuleClock.Margin=new Thickness(1,0,2,0);capsuleClock.HorizontalAlignment=HorizontalAlignment.Stretch;compactStats.Margin=new Thickness(8,2,1,0);compactStats.TextAlignment=TextAlignment.Left;
                stamp.Margin=new Thickness(0,0,10,0);stamp.HorizontalAlignment=HorizontalAlignment.Stretch;stamp.TextTrimming=TextTrimming.None;
                compactArrow.HorizontalAlignment=HorizontalAlignment.Stretch;unreadBell.HorizontalAlignment=HorizontalAlignment.Stretch;unreadBell.Margin=new Thickness(2,0,0,0);
            }
            PaintCompactMetrics();
        }
                if(vertical){
            capsuleHeader.Height=Math.Max(1,Height-14);
            var available=Math.Max(26,layout.SideWidth-10d);
            leftHeightScale.ScaleX=leftHeightScale.ScaleY=Math.Min(1,available/Math.Max(1,badge.Width));
            rightHeightScale.ScaleX=rightHeightScale.ScaleY=Math.Min(1,available/34);
            identity.FontSize=layout.SideWidth<64?10:12;capsuleClock.FontSize=layout.SideWidth<64?10:11;compactStats.FontSize=layout.SideWidth<64?9.5:10;
            stamp.FontSize=layout.SideWidth<64?9:11;bool slim=layout.SideWidth<64;if(slim!=sideSlimMetrics){sideSlimMetrics=slim;PaintCompactMetrics();}
        } compactArrow.Text=vertical?(layout.Place=="Слева по центру"?"›":"‹"):(open?"⌃":"⌄");
    }
}
