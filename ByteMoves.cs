using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media.Imaging;

sealed partial class Island {
    // Codex hatch-pet animation-rows.md: use original image cells and their dwell times.
    static readonly int[][] ByteDurations = [
        [280,110,110,140,140,320],
        [120,120,120,120,120,120,120,220],
        [120,120,120,120,120,120,120,220],
        [140,140,140,280],
        [140,140,140,140,280],
        [140,140,140,140,140,140,140,240],
        [150,150,150,150,150,260],
        [120,120,120,120,120,220],
        [150,150,150,150,150,280]
    ];
    static readonly string[] ByteLabels=["Покой","Бег вправо","Бег влево","Приветствие","Прыжок","Ошибка","Ожидание","Работа","Проверка результата"];
    static readonly DateTime ByteEpoch=DateTime.UtcNow;
    DateTime byteStateStart,byteStateUntil,bytePreviewStart,bytePreviewUntil,byteDragStart,byteHoverAfter;
    int byteState,bytePreview=-1,byteDragRow=1,bytePreviewDir=-1;
    double byteDragX;
    bool byteNeutralAvailable;
    int bytePreviewChecks;
    static int ByteColumn(int row,double elapsed){
        var seq=ByteDurations[row];
        var t=Math.Max(0,elapsed)%seq.Sum();
        for(int i=0;i<seq.Length;i++){if(t<seq[i])return i;t-=seq[i];}
        return 0;
    }
    void PlayByte(int row,int loops=1){
        if(petAtlas==null||!layout.React)return;
        var now=DateTime.UtcNow;
        if(byteState==row&&now<byteStateUntil){byteStateUntil=now.AddMilliseconds(ByteDurations[row].Sum()*loops);return;}
        byteState=row;byteStateStart=now;byteStateUntil=now.AddMilliseconds(ByteDurations[row].Sum()*loops);
        DrawPet();
    }
    void PreviewByte(int row,int direction=-1){
        bytePreview=row;bytePreviewDir=direction;bytePreviewStart=DateTime.UtcNow;
        bytePreviewUntil=bytePreviewStart.AddMilliseconds(row<9?ByteDurations[row].Sum()*2:1600);
        DrawPet();
    }
    void SetupByteMoves(ContextMenu menu,Border pet){
        byteNeutralAvailable=ByteCellHasInk(0,6);
        // A followed pet can arrive after initialization.
        pet.MouseEnter+=(_,_)=>{
            var now=DateTime.UtcNow;
            if(now<byteHoverAfter||now<byteStateUntil)return;
            byteHoverAfter=now.AddSeconds(5);PlayByte(4);
        };
        var album=new MenuItem{Header="BYTE · анимации Codex"};
        for(int row=0;row<ByteLabels.Length;row++){
            var state=row;
            var it=new MenuItem{Header=ByteLabels[row]};
            it.Click+=(_,_)=>PreviewByte(state);
            album.Items.Add(it);
        }
        var look=new MenuItem{Header="Поворот взгляда · 16 направлений"};
        for(int k=0;k<16;k++){
            var d=k;
            var it=new MenuItem{Header=$"{k+1}/16"};
            it.Click+=(_,_)=>PreviewByte(9+d/8,d%8);
            look.Items.Add(it);
        }
        album.Items.Add(look); look.SubmenuOpened+=(_,_)=>{foreach(var it in look.Items.OfType<MenuItem>())it.IsEnabled=petAtlas?.PixelHeight==2288;};
        album.SubmenuOpened+=(_,_)=>{foreach(var item in album.Items.OfType<MenuItem>())item.IsEnabled=layout.LeftMode=="Питомец BYTE"&&SystemParameters.ClientAreaAnimation;};
        menu.Items.Add(album);
    }
    (int row,int col) ByteFrame(DateTime now,bool animate,bool realPet,bool playing){
        if(!animate)return (0,byteNeutralAvailable?6:0);
        if(now<bytePreviewUntil&&bytePreview>=0)return (bytePreview,bytePreviewDir>=0?bytePreviewDir:ByteColumn(bytePreview,(now-bytePreviewStart).TotalMilliseconds));
        if(dragging){
            if(byteDragStart==default){byteDragStart=now;byteDragX=Left;}
            if(Math.Abs(Left-byteDragX)>.5){byteDragRow=Left>byteDragX?1:2;byteDragX=Left;}
            return (byteDragRow,ByteColumn(byteDragRow,(now-byteDragStart).TotalMilliseconds));
        }
        byteDragStart=default;
        if(now<byteStateUntil)return (byteState,ByteColumn(byteState,(now-byteStateStart).TotalMilliseconds));
        if(realPet&&layout.React&&IsMouseOver&&!badge.IsMouseOver&&!playing){
            if(petAtlas?.PixelHeight!=2288)return (0,ByteColumn(0,(now-ByteEpoch).TotalMilliseconds)); var v=Mouse.GetPosition(badge)-new Point(badge.ActualWidth/2,badge.ActualHeight/2);
            if(v.Length>16){
                var d=(16+(int)Math.Round(Math.Atan2(v.Y,v.X)*8/Math.PI))%16;
                return (9+d/8,d%8);
            }
        }
        return (0,playing?0:ByteColumn(0,(now-ByteEpoch).TotalMilliseconds));
    }
    bool ByteCellHasInk(int row,int col){
        if(petAtlas is not { } atlas)return false;
        var cell=new CroppedBitmap(atlas,new Int32Rect(col*192,row*208,192,208));
        var bgra=new FormatConvertedBitmap(cell,System.Windows.Media.PixelFormats.Bgra32,null,0);
        var bytes=new byte[192*208*4];
        bgra.CopyPixels(bytes,192*4,0);
        for(int i=3;i<bytes.Length;i+=4)if(bytes[i]>24)return true;
        return false;
    }
    void VerifyByteMoves(){
        if(petAtlas==null)return;
        for(int row=0;row<11;row++){
            var count=row<9?ByteDurations[row].Length:8;
            var elapsed=0;
            for(int col=0;col<count;col++){
                if(!ByteCellHasInk(row,col))throw new System.IO.InvalidDataException($"Empty BYTE atlas cell {row}:{col}");
                for(int t=0;row<9&&t<ByteDurations[row][col];t++)
                    if(ByteColumn(row,elapsed+t)!=col)throw new System.IO.InvalidDataException($"BYTE frame timing {row}:{col}");
                VerifyByteFrameInWindow(row,col,elapsed);
                if(row<9)elapsed+=ByteDurations[row][col];
            }
        }
        bytePreview=-1;bytePreviewUntil=default;bytePreviewDir=-1;DrawPet();
    }
    void VerifyByteFrameInWindow(int row,int col,int elapsed){
        var n=DateTime.UtcNow;
        bytePreview=row;bytePreviewDir=row>=9?col:-1;
        bytePreviewStart=n.AddMilliseconds(-(elapsed+12));bytePreviewUntil=n.AddSeconds(1);
        var actual=ByteFrame(n,true,true,false);
        if(actual!=(row,col))throw new System.IO.InvalidDataException($"BYTE playback selected {actual} instead of {row}:{col}");
        if(SystemParameters.ClientAreaAnimation){
            DrawPet();
            if(lastFrameKey!=row*8+col||petImage.Source is not CroppedBitmap cb||cb.SourceRect.X!=col*192||cb.SourceRect.Y!=row*208)
                throw new System.IO.InvalidDataException($"BYTE WPF displayed wrong image {row}:{col}");
        }
        bytePreviewChecks++;
    }
}
