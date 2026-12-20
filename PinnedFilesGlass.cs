using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

sealed partial class Island {
    void VerifyPinnedFilesGlass(){
        var saved=pinned;
        var orig=look;
        try{
            foreach(bool populated in new[]{false,true}){
                pinned=populated?new List<string>{@"C:\Pulse-QA\Заметка.txt",@"C:\Pulse-QA\Отчёт.pdf"}:new();
                look=orig with{Alpha=55};ApplyTheme();
                OpenFiles();var w=filesWindow??throw new InvalidDataException("Missing Files window");
                w.UpdateLayout();
                var children=((Panel)w.Content).Children;
                var list=children.OfType<ListBox>().Single();
                var hint=children.OfType<TextBlock>().Single(x=>x.Name=="FilesEmptyNotice");
                var buttons=children.OfType<WrapPanel>().Single().Children.OfType<Button>().ToArray();
                if(list.IsVisible!=populated||hint.IsVisible==populated||list.Items.Count!=(populated?2:0)||buttons[1].IsEnabled||buttons[2].IsEnabled||CompositeAlpha(list.Background)!=0)
                    throw new InvalidDataException("Empty overlay or populated glass list mismatch");
                if(populated){list.SelectedIndex=0;if(!buttons[1].IsEnabled||!buttons[2].IsEnabled)throw new InvalidDataException("Selection controls disabled");}
                if(w.Template.FindName("PanelSurface",w) is FrameworkElement panel)CaptureWindowGlass(panel,populated?"files-two-test-rows.png":"files-empty.png");
                w.Close();
            }
        }finally{filesWindow?.Close();pinned=saved;look=orig;ApplyTheme();}
    }
}
