using System.IO;
using System.Windows;
using System.Windows.Controls;
sealed partial class Island {
    void VerifyCompanionChoice(){
        if(leftEmoji.Visibility!=Visibility.Visible||rightEmoji.Visibility!=Visibility.Visible||
            petImage.Visibility!=Visibility.Collapsed||avatarButton.Visibility!=Visibility.Collapsed||
            layout.LeftMode!="Свой эмодзи"||layout.RightMode!="Свой эмодзи")
            throw new InvalidDataException("personal companions must be opt-in; initial choices must be emoji");
        if(Environment.GetEnvironmentVariable("PULSE_TEST_EXPECT_COMPANIONS")=="1"&&(!companionHost||petAtlas==null||avatarDisk==null))
            throw new InvalidDataException($"Installed package and local companions expected, got host={companionHost}, dot={avatarDisk!=null}, pet={petAtlas!=null}");
        if(Environment.GetEnvironmentVariable("PULSE_TEST_NO_COMPANIONS")=="1"&&(petAtlas!=null||avatarDisk!=null))
            throw new InvalidDataException("No app registration: personal assets must be ignored");
        if(NormalizeMode("Профиль",true,true)!="Свой эмодзи"||NormalizeMode("Профиль",false,true)!="Свой эмодзи"||
            NormalizeMode("Dot",false,false)!="Свой эмодзи"||NormalizeMode("Dot",false,true)!="Dot")
            throw new InvalidDataException("legacy and unavailable modes must not activate personal assets");
        var old=layout;
        OpenLayout();
        try {
            var target=(StackPanel)((ScrollViewer)layoutWindow!.Content).Content;
            var modes=target.Children.OfType<WrapPanel>().SelectMany(p=>p.Children.OfType<ComboBox>()).Where(c=>c.SelectedValuePath=="Tag").ToArray();
            if(modes.Length!=2)throw new InvalidDataException("companion dropdowns missing");
            for(int i=0;i<2;i++){
                bool left=i==0;
                string name=left?"Питомец BYTE":"Dot";
                var choice=modes[i].Items.OfType<ComboBoxItem>().FirstOrDefault(x=>Equals(x.Content,name));
                bool expected=left?petAtlas!=null:avatarDisk!=null;
                if((choice!=null)!=expected)throw new InvalidDataException($"wrong availability for {name}");
                if(choice==null)continue;
                modes[i].SelectedItem=choice;
                if((left?petImage:avatarButton).Visibility!=Visibility.Visible||(left?leftEmoji:rightEmoji).Visibility!=Visibility.Collapsed)
                    throw new InvalidDataException($"selection did not show {name}");
                modes[i].SelectedIndex=0;
                if((left?petImage:avatarButton).Visibility!=Visibility.Collapsed||(left?leftEmoji:rightEmoji).Visibility!=Visibility.Visible)
                    throw new InvalidDataException($"emoji did not recover after {name}");
            }
        } finally { layoutWindow?.Close();layout=old;ApplyBadges(); }
    }
}
