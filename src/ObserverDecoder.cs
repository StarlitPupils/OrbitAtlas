using System;
using System.IO;
using System.Runtime.InteropServices;

namespace Orbit {
// A single silent, fixed-rate clip. Decode directly from the embedded stream,
// without invoking a video renderer, writing a file or changing display settings.
// Construct, read and dispose on the same background thread.
internal sealed class ObserverDecoder : IDisposable {
    const int Video=-4; // MF_SOURCE_READER_FIRST_VIDEO_STREAM
    const int EndOfStream=2;
    IReader reader;
    bool started;
    readonly int width,height;
    internal ObserverDecoder(Stream input,int w,int h){
        width=w;height=h;
        IntPtr bytes=IntPtr.Zero,stream=IntPtr.Zero;
        IAttrs options=null;
        IFormat format=null,actual=null;
        try{
            MFStartup(0x20070,0);
            started=true;
            using(var binary=new BinaryReader(input)){
                var data=binary.ReadBytes(checked((int)input.Length));
                bytes=SHCreateMemStream(data,data.Length);
            }
            if(bytes==IntPtr.Zero)throw new OutOfMemoryException();
            MFCreateMFByteStreamOnStream(bytes,out stream);
            MFCreateAttributes(out options,1);
            var processing=new Guid("0F81DA2C-B537-4672-A8B2-A681B17307A3");
            options.SetUINT32(ref processing,1); // Enable advanced colour conversion
            MFCreateSourceReaderFromByteStream(stream,options,out reader);
            MFCreateMediaType(out format);
            var major=new Guid("48EBA18E-F8C9-4687-BF11-0A74C9F96A8F");
            var subtype=new Guid("F7E34C9A-42E8-4714-B74B-CB29D72C35E5");
            var video=new Guid("73646976-0000-0010-8000-00AA00389B71");
            var rgb=new Guid("00000016-0000-0010-8000-00AA00389B71");
            ((IAttrs)format).SetGUID(ref major,ref video);
            ((IAttrs)format).SetGUID(ref subtype,ref rgb);
            reader.SetCurrentMediaType(Video,IntPtr.Zero,format);
            reader.GetCurrentMediaType(Video,out actual);
            var size=new Guid("1652C33D-D6B2-4012-B834-72030849A37D");
            long pixels;
            ((IAttrs)actual).GetUINT64(ref size,out pixels);
            if((pixels>>32)!=w||(uint)pixels!=h)throw new InvalidDataException("Unexpected scene dimensions");
        }catch{
            Dispose();
            throw;
        }finally{
            if(actual!=null)Marshal.ReleaseComObject(actual);
            if(format!=null)Marshal.ReleaseComObject(format);
            if(options!=null)Marshal.ReleaseComObject(options);
            if(stream!=IntPtr.Zero)Marshal.Release(stream);
            if(bytes!=IntPtr.Zero)Marshal.Release(bytes);
        }
    }
    internal void Seek(long ticks){
        Guid format=Guid.Empty;
        var value=new Position{Type=20,Time=ticks}; // VT_I8, 100 ns
        reader.SetCurrentPosition(ref format,ref value);
    }
    // The pointer is valid only inside present. Keep padded and bottom-up
    // surfaces in their native order and flip the drawing when necessary.
    internal void Read(Action<long,IntPtr,int,bool> present){
        for(int i=0;i<10;i++){
            int stream,flags;
            long time;
            ISample sample;
            reader.ReadSample(Video,0,out stream,out flags,out time,out sample);
            if(sample==null){
                if((flags&EndOfStream)!=0)Seek(0);
                continue;
            }
            IBuffer buffer=null;
            try{
                sample.ConvertToContiguousBuffer(out buffer);
                var surface=buffer as ISurface;
                IntPtr bits;
                if(surface!=null){
                    int stride;
                    surface.Lock2D(out bits,out stride);
                    try{
                        if(Math.Abs(stride)<width*4)throw new InvalidDataException("Unexpected pitch");
                        if(stride<0)bits=IntPtr.Add(bits,stride*(height-1));
                        present(time,bits,Math.Abs(stride),stride<0);
                    }finally{surface.Unlock2D();}
                }else{
                    int capacity,length;
                    buffer.Lock(out bits,out capacity,out length);
                    try{
                        if(length!=width*height*4)throw new InvalidDataException("Unexpected frame size");
                        present(time,bits,width*4,true);
                    }finally{buffer.Unlock();}
                }
                return;
            }finally{
                if(buffer!=null)Marshal.ReleaseComObject(buffer);
                Marshal.ReleaseComObject(sample);
            }
        }
        throw new InvalidDataException("No frames in computing scene");
    }
    public void Dispose(){
        if(reader!=null){Marshal.ReleaseComObject(reader);reader=null;}
        if(started){MFShutdown();started=false;}
    }
    [StructLayout(LayoutKind.Explicit,Size=24)]
    struct Position {
        [FieldOffset(0)] public ushort Type;
        [FieldOffset(8)] public long Time;
    }
    [DllImport("mfplat.dll",PreserveSig=false)]static extern void MFStartup(int version,int flags);
    [DllImport("mfplat.dll",PreserveSig=false)]static extern void MFShutdown();
    [DllImport("shlwapi.dll")]static extern IntPtr SHCreateMemStream(byte[] data,int count);
    [DllImport("mfplat.dll",PreserveSig=false)]static extern void MFCreateMFByteStreamOnStream(IntPtr source,out IntPtr stream);
    [DllImport("mfplat.dll",PreserveSig=false)]static extern void MFCreateAttributes(out IAttrs attrs,int count);
    [DllImport("mfplat.dll",PreserveSig=false)]static extern void MFCreateMediaType(out IFormat media);
    [DllImport("mfreadwrite.dll",PreserveSig=false)]static extern void MFCreateSourceReaderFromByteStream(IntPtr stream,IAttrs options,out IReader reader);

    // The slots preceding a used method must follow the Windows SDK vtable.
    [ComImport,Guid("2CD2D921-C447-44A7-A13C-4ADABFC247E3"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IAttrs {
        void GetItem();void GetItemType();void CompareItem();void Compare();
        void GetUINT32();void GetUINT64(ref Guid key,out long value);void GetDouble();void GetGUID();void GetStringLength();void GetString();
        void GetAllocatedString();void GetBlobSize();void GetBlob();void GetAllocatedBlob();void GetUnknown();
        void SetItem();void DeleteItem();void DeleteAllItems();
        void SetUINT32(ref Guid key,int value);
        void SetUINT64();void SetDouble();
        void SetGUID(ref Guid key,ref Guid value);
    }
    [ComImport,Guid("44AE0FA8-EA31-4109-8D2E-4CAE4997C555"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IFormat {}
    [ComImport,Guid("70AE66F2-C809-4E4F-8915-BDCB406B7993"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IReader {
        void GetStreamSelection();void SetStreamSelection();void GetNativeMediaType();
        void GetCurrentMediaType(int index,out IFormat format);
        void SetCurrentMediaType(int index,IntPtr reserved,IFormat format);
        void SetCurrentPosition(ref Guid format,ref Position time);
        void ReadSample(int index,int control,out int stream,out int flags,out long time,out ISample sample);
    }
    [ComImport,Guid("C40A00F2-B93A-4D80-AE8C-5A1C634F58E4"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface ISample {
        void GetItem();void GetItemType();void CompareItem();void Compare();
        void GetUINT32();void GetUINT64();void GetDouble();void GetGUID();void GetStringLength();void GetString();
        void GetAllocatedString();void GetBlobSize();void GetBlob();void GetAllocatedBlob();void GetUnknown();
        void SetItem();void DeleteItem();void DeleteAllItems();void SetUINT32();void SetUINT64();void SetDouble();
        void SetGUID();void SetString();void SetBlob();void SetUnknown();void LockStore();void UnlockStore();
        void GetCount();void GetItemByIndex();void CopyAllItems();
        void GetSampleFlags();void SetSampleFlags();void GetSampleTime();void SetSampleTime();
        void GetSampleDuration();void SetSampleDuration();void GetBufferCount();void GetBufferByIndex();
        void ConvertToContiguousBuffer(out IBuffer buffer);
    }
    [ComImport,Guid("045FA593-8799-42B8-BC8D-8968C6453507"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IBuffer {
        void Lock(out IntPtr data,out int max,out int length);
        void Unlock();
    }
    [ComImport,Guid("7DC9D5F9-9ED9-44EC-9BBF-0600BB589FBB"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface ISurface {
        void Lock2D(out IntPtr first,out int pitch);
        void Unlock2D();
    }
}
}
