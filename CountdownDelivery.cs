using System.IO;
using System.Media;
using System.Windows.Controls;

sealed partial class Island {
    SoundPlayer? countdownChime;
    DateTime lastChimeUtc;
    int countdownSoundRequests;
    void SetupCountdownSounds(ContextMenu menu){
        var item=new MenuItem{Header="Звук таймера и фокуса",IsCheckable=true,IsChecked=layout.CountdownSound,
            ToolTip="Короткий сигнал в конце таймера, работы и перерыва."};
        countdownEnableMenu=item;
        item.Click+=(_,_)=>SetCountdownEnabled(item.IsChecked);
        menu.Items.Add(item);
        var options=new MenuItem{Header="Выбрать звук таймера…"};
        options.Click+=(_,_)=>OpenAlarmOptions();
        menu.Items.Add(options);
        Closed+=(_,_)=>{StopAlarmAudio();countdownChime?.Dispose();};
    }

    void EndCountdown(string source,string detail){
        RecordNotice(source,detail,null,true,true);
        if(!layout.CountdownSound)return;
        var now=DateTime.UtcNow;
        if(now-lastChimeUtc<TimeSpan.FromSeconds(1))return; // One chime when two clocks finish together.
        lastChimeUtc=now;
        countdownSoundRequests++;
        if(!test||testingAlarmPlayback)StartSelectedAlarm(false);
    }

    static MemoryStream BuildCountdownChime(){
        const int rate=24000, note=4400, gap=1400, count=3*note+2*gap;
        double[] pitch=[660,880,990];
        var stream=new MemoryStream(44+2*count);
        using(var writer=new BinaryWriter(stream,System.Text.Encoding.ASCII,true)){
            writer.Write("RIFF"u8);writer.Write(36+2*count);writer.Write("WAVEfmt "u8);writer.Write(16);
            writer.Write((short)1);writer.Write((short)1);writer.Write(rate);writer.Write(2*rate);
            writer.Write((short)2);writer.Write((short)16);writer.Write("data"u8);writer.Write(2*count);
            for(int i=0;i<count;i++){
                int n=i/(note+gap), j=i%(note+gap);
                double envelope=Math.Min(1,Math.Min(j/230d,(note-j)/1000d));
                writer.Write(j>=note?(short)0:(short)(8200*envelope*Math.Sin(2*Math.PI*pitch[n]*j/rate)));
            }
        }
        stream.Position=0;
        return stream;
    }

    (string? Primary,string? Secondary) CompactCountdownText(){
        var timer=watch.Remaining>TimeSpan.Zero&&(watch.Running||watch.Remaining<TimeSpan.FromMinutes(watch.Minutes));
        var focus=focusReady&&focusClock.Remaining>TimeSpan.Zero&&(focusClock.Running||focusClock.Remaining<TimeSpan.FromMinutes(focusClock.Minutes));
        if(timer&&focus){
            var first=$"{(watch.Running?PulseLocale.T("Т"):"Ⅱ")} {watch.Display}";
            var second=$"{(focusClock.Running?(isBreak?PulseLocale.T("П"):PulseLocale.T("Ф")):"Ⅱ")} {focusClock.Display}";
            return (IsSideDock(layout.Place)||layout.Compact<240)?(first,second):($"{first}   {second}",null);
        }
        if(timer)return ($"{(watch.Running?((IsSideDock(layout.Place)||layout.Compact<240)?PulseLocale.T("Т"):PulseLocale.T("Таймер")):"Ⅱ")} {watch.Display}",null);
        if(focus)return ($"{(focusClock.Running?(isBreak?((IsSideDock(layout.Place)||layout.Compact<240)?PulseLocale.T("П"):PulseLocale.T("Перерыв")):((IsSideDock(layout.Place)||layout.Compact<240)?PulseLocale.T("Ф"):PulseLocale.T("Фокус"))):"Ⅱ")} {focusClock.Display}",null);
        return (null,null);
    }
}
