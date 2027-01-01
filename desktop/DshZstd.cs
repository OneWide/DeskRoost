using System;
using System.IO;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Threading;

// dsh v4 appends independent Zstandard frames. Never publish a partial frame:
// its JSON can appear complete before the writer flushes the checksum.
internal static class DshZstd {
    const int BlockSize=65536, MaxFrame=32*1024*1024;
    const string Digest="4471399971E1947668A42988AF3AD64A5D8A8202312D263755FEA5C28ECFEEDD";
    const uint SearchSystem32=0x00000800;
    [DllImport("kernel32.dll", CharSet=CharSet.Unicode, SetLastError=true)]
    static extern IntPtr LoadLibraryEx(string path,IntPtr file,uint flags);
    [DllImport("kernel32.dll", ExactSpelling=true, CharSet=CharSet.Ansi)]
    static extern IntPtr GetProcAddress(IntPtr module,string name);

    // The packaged DLL is x64 only. In this ABI size_t is 64 bits.
    [StructLayout(LayoutKind.Sequential)]
    struct Buffer { internal IntPtr Data; internal ulong Size,Position; }
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)] delegate IntPtr CreateStream();
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)] delegate ulong StreamOperation(IntPtr stream);
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)] delegate uint CheckError(ulong status);
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)] delegate ulong SetParameter(IntPtr stream,int parameter,int value);
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)] delegate ulong Decompress(IntPtr stream,ref Buffer output,ref Buffer input);

    sealed class Api {
        internal readonly CreateStream Create;
        internal readonly StreamOperation Init,Free;
        internal readonly CheckError Error;
        internal readonly SetParameter Set;
        internal readonly Decompress Decode;
        static T Export<T>(IntPtr module,string name) where T:class {
            IntPtr address=GetProcAddress(module,"ZSTD_"+name);
            if(address==IntPtr.Zero)throw new EntryPointNotFoundException(name);
            return (T)(object)Marshal.GetDelegateForFunctionPointer(address,typeof(T));
        }
        internal Api() {
            if(IntPtr.Size!=8)throw new PlatformNotSupportedException("The bundled Zstandard decoder requires Windows x64.");
            var root=new DirectoryInfo(AppDomain.CurrentDomain.BaseDirectory);
            string path=Path.Combine(root.FullName,"vendor","zstd","libzstd.dll");
            IntPtr module;
            using(var file=new FileStream(path,FileMode.Open,FileAccess.Read,FileShare.Read))
            using(var sha=SHA256.Create()){
                if(BitConverter.ToString(sha.ComputeHash(file)).Replace("-","")!=Digest)
                    throw new BadImageFormatException("Unexpected Zstandard decoder.");
                // Keep the verified file open through load. Never look in a
                // working directory or PATH for this DLL or its dependencies.
                module=LoadLibraryEx(path,IntPtr.Zero,SearchSystem32);
                if(module==IntPtr.Zero)throw new DllNotFoundException("Zstandard decoder unavailable.");
            }
            // The same module is used for the lifetime of the application.
            Create=Export<CreateStream>(module,"createDStream");
            Init=Export<StreamOperation>(module,"initDStream");
            Free=Export<StreamOperation>(module,"freeDStream");
            Error=Export<CheckError>(module,"isError");
            Set=Export<SetParameter>(module,"DCtx_setParameter");
            Decode=Export<Decompress>(module,"decompressStream");
        }
    }
    static readonly Lazy<Api> Library=new Lazy<Api>(()=>new Api());
    internal static bool Available {
        get {
            try{return Library.Value!=null;}
            catch(IOException){}catch(UnauthorizedAccessException){}catch(BadImageFormatException){}
            catch(TypeLoadException){}catch(PlatformNotSupportedException){}catch(System.Security.SecurityException){}
            return false;
        }
    }

    // The callback receives a borrowed buffer for each complete nonempty frame.
    // False means no frame, damaged data, a frame beyond the cap, or a short
    // tail. All previously emitted frames remain valid. The caller owns source.
    internal static unsafe bool Read(Stream source,Action<byte[],int> consume,CancellationToken token) {
        if(source==null)throw new ArgumentNullException("source");
        if(consume==null)throw new ArgumentNullException("consume");
        token.ThrowIfCancellationRequested();
        var api=Library.Value;
        IntPtr stream=api.Create();
        if(stream==IntPtr.Zero)throw new OutOfMemoryException();
        try{
            const int WindowLogMax=100; // ZSTD_d_windowLogMax, 2^25 bytes
            if(api.Error(api.Init(stream))!=0 || api.Error(api.Set(stream,WindowLogMax,25))!=0)
                throw new InvalidOperationException("Zstandard initialization failed.");
            var input=new byte[BlockSize];
            var output=new byte[BlockSize];
            using(var frame=new MemoryStream()){
                bool complete=false;
                for(;;){
                    token.ThrowIfCancellationRequested();
                    int n=source.Read(input,0,input.Length);
                    if(n==0)return complete;
                    Buffer src=new Buffer{Size=(ulong)n};
                    bool flush;
                    do{
                        token.ThrowIfCancellationRequested();
                        Buffer dest=new Buffer{Size=(ulong)output.Length};
                        ulong before=src.Position,status;
                        fixed(byte* from=input,to=output){
                            src.Data=(IntPtr)from;
                            dest.Data=(IntPtr)to;
                            status=api.Decode(stream,ref dest,ref src);
                        }
                        if(api.Error(status)!=0 || dest.Position>dest.Size || src.Position>src.Size)return false;
                        if(src.Position==before && dest.Position==0 && before<src.Size)return false;
                        if(frame.Length+(long)dest.Position>MaxFrame)return false;
                        frame.Write(output,0,(int)dest.Position);
                        complete=status==0;
                        if(complete && frame.Length!=0){
                            token.ThrowIfCancellationRequested();
                            consume(frame.GetBuffer(),(int)frame.Length);
                            frame.SetLength(0);
                        }
                        // A full destination can leave bytes buffered in the
                        // decoder even when all input was consumed.
                        flush=!complete && dest.Position==dest.Size;
                    }while(src.Position<src.Size || flush);
                }
            }
        }finally{api.Free(stream);}
    }
}
