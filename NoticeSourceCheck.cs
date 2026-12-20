using System.IO;
using System.Windows;
using System.Windows.Controls;

sealed partial class Island {
    const string QaNoticeApp="Pulse.NotificationQA_0123456789abc!Sender";
    Func<string,uint>? qaNoticeLauncher;
    void VerifyNotificationSource(){
        void Need(bool value,string reason){if(!value)throw new InvalidDataException(reason);}
        void Emit(string source,string? app){
            var extended=GetType().GetMethod("ShowNotice",System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Instance,null,new[]{typeof(string),typeof(string),typeof(string)},null);
            if(extended==null)ShowNotice(source,"");
            else extended.Invoke(this,new object?[]{source,"",app});
        }
        void Click()=>unreadBell!.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        var oldOpen=open;int calls=0;bool okay=true;
        qaNoticeLauncher=id=>{Need(id==QaNoticeApp,"must only launch exact validated app identity");calls++;return okay?123u:0u;};
        try{
            open=false;FinishMorph();MarkRead();
            Emit("QA Sender",QaNoticeApp);Click();
            Need(calls==1&&!open&&unread==0,"bell did not launch last Windows sender");
            Emit("QA Sender",QaNoticeApp);Emit("Pulse timer",null);Click();
            Need(calls==1&&open&&unread==0&&notice.Text=="Pulse timer","older app must never open for newer local event");
            open=false;FinishMorph();okay=false;
            Emit("QA Sender",QaNoticeApp);Click();
            Need(calls==2&&open&&unread==0&&notice.Text.Contains("QA Sender",StringComparison.Ordinal),"unavailable source must fall back to Pulse");
            open=false;FinishMorph();
            Emit("QA malformed","https://example.invalid");Click();
            Need(calls==2&&open&&unread==0,"malformed identity must not launch anything");
        }finally{
            qaNoticeLauncher=null;MarkRead();open=oldOpen;FinishMorph();
        }
    }
}
