using System.Windows;
using System.Windows.Controls;
sealed partial class Island {
    bool portraitRows;
    // Keep the same buttons, commands, live values and theme: only change the layout.
    void PaintPortraitRows(bool side){
        if(musicWidget==null||timerWidget==null||portraitRows==side)return;
        portraitRows=side;
        void Put(UIElement e,int column,int row,int span=1){Grid.SetColumn(e,column);Grid.SetRow(e,row);Grid.SetColumnSpan(e,span);}
        var music=musicWidget;var timer=timerWidget;
        var art=music.Children[0];var labels=music.Children[1];var controls=(StackPanel)music.Children[2];
        var timerLabel=timer.Children[0];var timerValue=timer.Children[1];var timerControls=(StackPanel)timer.Children[2];
        music.ColumnDefinitions.Clear();music.RowDefinitions.Clear();timer.ColumnDefinitions.Clear();timer.RowDefinitions.Clear();
        music.ColumnDefinitions.Add(new ColumnDefinition{Width=new GridLength(47)});music.ColumnDefinitions.Add(new ColumnDefinition());
        timer.ColumnDefinitions.Add(new ColumnDefinition{Width=new GridLength(53)});timer.ColumnDefinitions.Add(new ColumnDefinition());
        if(side){
            music.Height=86;timer.Height=69;
            music.RowDefinitions.Add(new RowDefinition{Height=new GridLength(49)});music.RowDefinitions.Add(new RowDefinition{Height=new GridLength(37)});
            timer.RowDefinitions.Add(new RowDefinition{Height=new GridLength(34)});timer.RowDefinitions.Add(new RowDefinition{Height=new GridLength(35)});
            Put(art,0,0);Put(labels,1,0);Put(controls,0,1,2);controls.HorizontalAlignment=HorizontalAlignment.Center;
            Put(timerLabel,0,0);Put(timerValue,1,0);Put(timerControls,0,1,2);timerControls.HorizontalAlignment=HorizontalAlignment.Center;
        }else{
            music.Height=49;timer.Height=34;music.ColumnDefinitions.Add(new ColumnDefinition{Width=GridLength.Auto});timer.ColumnDefinitions.Add(new ColumnDefinition{Width=GridLength.Auto});
            Put(art,0,0);Put(labels,1,0);Put(controls,2,0);controls.HorizontalAlignment=HorizontalAlignment.Stretch;
            Put(timerLabel,0,0);Put(timerValue,1,0);Put(timerControls,2,0);timerControls.HorizontalAlignment=HorizontalAlignment.Stretch;
        }
    }
}
