using System.IO;
using System.Text.Json;
using System.Windows.Controls;

sealed partial class Island {
    async Task VerifyCustomAlarm(){
        void Need(bool ok,string why){if(!ok)throw new InvalidDataException(why);}
        var old=layout;
        string file=Path.Combine(AppContext.BaseDirectory,"countdown-choice.wav");
        string mp3=Path.Combine(AppContext.BaseDirectory,"countdown-choice.mp3");
        string bad=Path.Combine(AppContext.BaseDirectory,"countdown-damaged.mp3");
        try{
            using(var tone=BuildCountdownChime())File.WriteAllBytes(file,tone.ToArray());
            File.WriteAllText(bad,"not audio");
            Need(LocalAlarmFile(@"\\example.invalid\file.wav")==null&&LocalAlarmFile(@"https://example.invalid/alert.mp3")==null&&LocalAlarmFile(@"C:\fake\file.exe")==null,"only local MP3 and WAV files");
            layout=old with{CountdownTrack=file};
            var decoded=JsonSerializer.Deserialize<LayoutPrefs>(JsonSerializer.Serialize(layout));
            Need(decoded?.CountdownTrack==file&&JsonSerializer.Deserialize<LayoutPrefs>("{}")?.CountdownSound==true,"save choice and keep defaults on upgrade");
            foreach(var clip in new[]{file,mp3}.Where(File.Exists)){
                layout=layout with{CountdownTrack=clip};int n=customAlarmOpens;
                StartSelectedAlarm(true);
                for(var until=DateTime.UtcNow.AddSeconds(4);customAlarmOpens==n&&DateTime.UtcNow<until;)await Task.Delay(35);
                Need(customAlarmOpens==n+1,"Audio engine could not open "+Path.GetExtension(clip));
                StopAlarmAudio();Need(alarmMedia==null&&alarmCutoff==null,"preview stops immediately");
            }
            foreach(var clip in new[]{bad,Path.Combine(AppContext.BaseDirectory,"missing-alert.wav")}){
                layout=layout with{CountdownTrack=clip};int n=builtInAlarmPlays;
                StartSelectedAlarm(true);
                for(var until=DateTime.UtcNow.AddSeconds(4);builtInAlarmPlays==n&&DateTime.UtcNow<until;)await Task.Delay(35);
                Need(builtInAlarmPlays==n+1&&alarmMedia==null,"bad or missing file must fall back exactly once");
            }
            if(File.Exists(mp3)){
                layout=old with{CountdownTrack=mp3,CountdownSound=true};
                testingAlarmPlayback=true;lastChimeUtc=default;
                int n=customAlarmOpens;watch.Set(0);watch.Toggle();PaintTimer();
                for(var until=DateTime.UtcNow.AddSeconds(4);customAlarmOpens==n&&DateTime.UtcNow<until;)await Task.Delay(35);
                Need(customAlarmOpens==n+1&&!alarmPreview,"timer completion plays the selected track");
                var sw=System.Diagnostics.Stopwatch.StartNew();
                while(alarmMedia!=null&&sw.Elapsed.TotalSeconds<9.5)await Task.Delay(40);
                Need(alarmMedia==null&&sw.Elapsed.TotalSeconds is >=7.5 and <9.2,"long file must stop around eight seconds");
                watch.Set(5);alarm=false;MarkRead();
            }
            OpenAlarmOptions();var w=alarmOptions!;
            Need(w.Content is StackPanel p&&p.Children.OfType<WrapPanel>().SelectMany(x=>x.Children.OfType<Button>()).Any(b=>Equals(b.Content,"Прослушать")),"theme window and preview control");
            w.Close();
        }finally{testingAlarmPlayback=false;StopAlarmAudio();watch.Set(5);alarm=false;layout=old;}
    }
}
