using System;
using System.IO;
using System.Runtime.InteropServices;

// Windows Media Foundation decodes ordinary locally stored MP3/WAV incrementally.
// Only the current compressed sample is buffered; no transcoding cache or third-party process.
sealed class FocusMediaDecoder : IDisposable {
    [ComImport,Guid("44AE0FA8-EA31-4109-8D2E-4CAE4997C555"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface MediaType {
        [PreserveSig]int GetItem();
        [PreserveSig]int GetItemType();
        [PreserveSig]int CompareItem();
        [PreserveSig]int Compare();
        [PreserveSig]int GetUINT32(ref Guid key,out uint value);
        [PreserveSig]int GetUINT64();
        [PreserveSig]int GetDouble();
        [PreserveSig]int GetGUID(ref Guid key,out Guid value);
        [PreserveSig]int GetStringLength();
        [PreserveSig]int GetString();
        [PreserveSig]int GetAllocatedString();
        [PreserveSig]int GetBlobSize();
        [PreserveSig]int GetBlob();
        [PreserveSig]int GetAllocatedBlob();
        [PreserveSig]int GetUnknown();
        [PreserveSig]int SetItem();
        [PreserveSig]int DeleteItem();
        [PreserveSig]int DeleteAllItems();
        [PreserveSig]int SetUINT32(ref Guid key,uint value);
        [PreserveSig]int SetUINT64();
        [PreserveSig]int SetDouble();
        [PreserveSig]int SetGUID(ref Guid key,ref Guid value);
        [PreserveSig]int SetString();
        [PreserveSig]int SetBlob();
        [PreserveSig]int SetUnknown();
        [PreserveSig]int LockStore();
        [PreserveSig]int UnlockStore();
        [PreserveSig]int GetCount();
        [PreserveSig]int GetItemByIndex();
        [PreserveSig]int CopyAllItems();
    }
    [ComImport,Guid("C40A00F2-B93A-4D80-AE8C-5A1C634F58E4"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface Sample {
        [PreserveSig]int GetItem();
        [PreserveSig]int GetItemType();
        [PreserveSig]int CompareItem();
        [PreserveSig]int Compare();
        [PreserveSig]int GetUINT32();
        [PreserveSig]int GetUINT64();
        [PreserveSig]int GetDouble();
        [PreserveSig]int GetGUID();
        [PreserveSig]int GetStringLength();
        [PreserveSig]int GetString();
        [PreserveSig]int GetAllocatedString();
        [PreserveSig]int GetBlobSize();
        [PreserveSig]int GetBlob();
        [PreserveSig]int GetAllocatedBlob();
        [PreserveSig]int GetUnknown();
        [PreserveSig]int SetItem();
        [PreserveSig]int DeleteItem();
        [PreserveSig]int DeleteAllItems();
        [PreserveSig]int SetUINT32();
        [PreserveSig]int SetUINT64();
        [PreserveSig]int SetDouble();
        [PreserveSig]int SetGUID();
        [PreserveSig]int SetString();
        [PreserveSig]int SetBlob();
        [PreserveSig]int SetUnknown();
        [PreserveSig]int LockStore();
        [PreserveSig]int UnlockStore();
        [PreserveSig]int GetCount();
        [PreserveSig]int GetItemByIndex();
        [PreserveSig]int CopyAllItems();
        [PreserveSig]int GetSampleFlags();[PreserveSig]int SetSampleFlags();[PreserveSig]int GetSampleTime();[PreserveSig]int SetSampleTime();[PreserveSig]int GetSampleDuration();[PreserveSig]int SetSampleDuration();[PreserveSig]int GetBufferCount();[PreserveSig]int GetBufferByIndex();
        [PreserveSig]int ConvertToContiguousBuffer(out MediaBuffer buffer);
    }
    [ComImport,Guid("045FA593-8799-42B8-BC8D-8968C6453507"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface MediaBuffer {
        [PreserveSig]int Lock(out IntPtr bytes,out uint max,out uint length);
        [PreserveSig]int Unlock();
    }
    [ComImport,Guid("70AE66F2-C809-4E4F-8915-BDCB406B7993"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface SourceReader {
        [PreserveSig]int GetStreamSelection(uint stream,[MarshalAs(UnmanagedType.Bool)]out bool selected);
        [PreserveSig]int SetStreamSelection(uint stream,[MarshalAs(UnmanagedType.Bool)]bool selected);
        [PreserveSig]int GetNativeMediaType(uint stream,uint index,out MediaType type);
        [PreserveSig]int GetCurrentMediaType(uint stream,out MediaType type);
        [PreserveSig]int SetCurrentMediaType(uint stream,IntPtr reserved,MediaType type);
        [PreserveSig]int SetCurrentPosition();
        [PreserveSig]int ReadSample(uint stream,uint control,out uint actual,out uint flags,out long timestamp,out Sample? sample);
    }
    [DllImport("mfplat.dll")]static extern int MFStartup(uint version,uint flags);
    [DllImport("mfplat.dll")]static extern int MFShutdown();
    [DllImport("mfplat.dll")]static extern int MFCreateMediaType(out MediaType mediaType);
    [DllImport("mfreadwrite.dll",CharSet=CharSet.Unicode,ExactSpelling=true)]
    static extern int MFCreateSourceReaderFromURL([MarshalAs(UnmanagedType.LPWStr)]string url,IntPtr attributes,out SourceReader reader);
    static Guid Major=new("48EBA18E-F8C9-4687-BF11-0A74C9F96A8F"),Subtype=new("F7E34C9A-42E8-4714-B74B-CB29D72C35E5"),
        Audio=new("73647561-0000-0010-8000-00AA00389B71"),Pcm=new("00000001-0000-0010-8000-00AA00389B71"),
        ChannelsKey=new("37E48BF5-645E-4C5B-89DE-ADA9E29B696A"),RateKey=new("5FAEEAE7-0290-4C31-9E8A-C534F68D9DBA"),BitsKey=new("F2DEB57F-40FA-4764-AA33-ED4F2D1FF669");
    const uint AllStreams=0xfffffffe, AudioStream=0xfffffffd;
    const uint EndOfStream=2,MediaTypeChanged=0x20;
    SourceReader? reader;bool started,ended;short[] pending=[];int offset;
    public int Rate{get;private set;}
    public int Channels{get;private set;}
    static void Check(int hr){if(hr<0)Marshal.ThrowExceptionForHR(hr);}
    static void Release(object? o){if(o!=null&&Marshal.IsComObject(o))Marshal.ReleaseComObject(o);}
    public FocusMediaDecoder(string path){
        try{
            Check(MFStartup(0x00020070,0));started=true;Check(MFCreateSourceReaderFromURL(path,IntPtr.Zero,out reader));
            Check(reader.SetStreamSelection(AllStreams,false));Check(reader.SetStreamSelection(AudioStream,true));
            MediaType? wanted=null;MediaType? actual=null;
            try{
                Check(MFCreateMediaType(out wanted));Check(wanted.SetGUID(ref Major,ref Audio));Check(wanted.SetGUID(ref Subtype,ref Pcm));Check(wanted.SetUINT32(ref BitsKey,16));
                Check(reader.SetCurrentMediaType(AudioStream,IntPtr.Zero,wanted));
                Check(reader.GetCurrentMediaType(AudioStream,out actual));Check(actual.GetGUID(ref Subtype,out Guid subtype));Check(actual.GetUINT32(ref BitsKey,out uint bits));Check(actual.GetUINT32(ref ChannelsKey,out uint channels));Check(actual.GetUINT32(ref RateKey,out uint rate));
                if(subtype!=Pcm||bits!=16||channels<1||channels>8||rate<8000||rate>192000)throw new InvalidDataException("Unsupported decoded format");
                Channels=(int)channels;Rate=(int)rate;
            }finally{Release(actual);Release(wanted);}
        }catch{Dispose();throw;}
    }
    bool Refill(){
        if(ended||reader==null)return false;
        for(int attempt=0;attempt<64;attempt++){
            Sample? sample=null;MediaBuffer? buffer=null;bool locked=false;
            try{
                Check(reader.ReadSample(AudioStream,0,out _,out uint flags,out _,out sample));
                if((flags&MediaTypeChanged)!=0){Check(reader.GetCurrentMediaType(AudioStream,out var actual));try{Check(actual.GetUINT32(ref ChannelsKey,out uint c));Check(actual.GetUINT32(ref RateKey,out uint r));Check(actual.GetUINT32(ref BitsKey,out uint b));if(c!=Channels||r!=Rate||b!=16)throw new InvalidDataException("Format changed within track");}finally{Release(actual);}}
                ended=(flags&EndOfStream)!=0;
                if(sample!=null){Check(sample.ConvertToContiguousBuffer(out buffer));Check(buffer.Lock(out var bytes,out _,out uint len));locked=true;
                    if(len>32*1024*1024||len%(2*Channels)!=0)throw new InvalidDataException("Invalid audio sample");
                    if(len>0){pending=new short[len/2];Marshal.Copy(bytes,pending,0,pending.Length);offset=0;return true;}}
                if(ended)return false;
            }finally{if(locked)buffer!.Unlock();Release(buffer);Release(sample);}
        }
        throw new InvalidDataException("No decoded audio samples");
    }
    public int ReadStereo(Span<short> dest){
        int frames=0;while(frames*2+1<dest.Length){
            if(offset>=pending.Length&&!Refill())break;
            if(offset+Channels>pending.Length)throw new InvalidDataException("Truncated decoded frame");
            if(Channels==1)dest[frames*2]=dest[frames*2+1]=pending[offset];
            else if(Channels==2){dest[frames*2]=pending[offset];dest[frames*2+1]=pending[offset+1];}
            else{double extra=0;for(int n=2;n<Channels;n++)extra+=pending[offset+n];extra/=Channels-2;dest[frames*2]=(short)Math.Clamp(.72*pending[offset]+.28*extra,short.MinValue,short.MaxValue);dest[frames*2+1]=(short)Math.Clamp(.72*pending[offset+1]+.28*extra,short.MinValue,short.MaxValue);}
            offset+=Channels;frames++;
        }return frames;
    }
    public void Dispose(){var old=reader;reader=null;Release(old);if(started){started=false;MFShutdown();}}
}
