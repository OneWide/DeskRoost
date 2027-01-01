using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading;

internal static class DshZstdTests {
    // zstd -3 --check on two synthetic JSON lines and 250001 'a' + LF.
    static readonly byte[] Start=Convert.FromBase64String("KLUv/QRYiQAAeyJ0eXBlIjoic3RhcnQifQo0GnqG");
    static readonly byte[] End=Convert.FromBase64String("KLUv/QRYeQAAeyJ0eXBlIjoiZW5kIn0KkSrUjA==");
    static readonly byte[] Large=Convert.FromBase64String("KLUv/QRYVAAAEGFhAQD7/znAAlUAABBhCgEAjdA5EAL6Zf+H");
    sealed class Fragmented : MemoryStream {
        readonly int chunk;
        internal Fragmented(byte[] bytes,int size):base(bytes){chunk=size;}
        public override int Read(byte[] b,int offset,int count){
            return base.Read(b,offset,Math.Min(count,chunk));
        }
    }
    static void Check(bool condition,string message){
        if(!condition)throw new Exception(message);
    }
    static void Decode(byte[] bytes,int chunk,bool expected,string text){
        using(var source=new Fragmented(bytes,chunk))
        using(var actual=new MemoryStream()){
            bool ok=DshZstd.Read(source,(b,n)=>actual.Write(b,0,n),CancellationToken.None);
            Check(source.CanRead,"decoder disposed the caller's stream");
            Check(ok==expected,"unexpected frame completion");
            Check(Encoding.UTF8.GetString(actual.ToArray())==text,"unexpected output or partial frame");
        }
    }
    static void Cancel(byte[] bytes,bool upfront){
        using(var token=new CancellationTokenSource())
        using(var stream=new MemoryStream(bytes)){
            if(upfront)token.Cancel();
            int frames=0;
            try{
                DshZstd.Read(stream,(b,n)=>{frames++;token.Cancel();},token.Token);
                throw new Exception("cancelled read returned normally");
            }catch(OperationCanceledException){
                Check(frames==(upfront?0:1),"delivered data after cancellation");
            }
        }
    }
    static int Main(){
        try{
            if(IntPtr.Size!=8){
                Check(!DshZstd.Available,"64-bit library must not load in a 32-bit process");
                Console.WriteLine("Zstandard: x86 fallback passed.");
                return 0;
            }
            Check(DshZstd.Available,"missing or invalid packaged x64 decoder");
            const string first="{\"type\":\"start\"}\n",last="{\"type\":\"end\"}\n";
            var pair=Start.Concat(End).ToArray();
            foreach(int chunk in new[]{1,2,23,65536}){
                Decode(pair,chunk,true,first+last);
                Decode(Start.Concat(Large).Concat(End).ToArray(),chunk,true,first+new string('a',250001)+"\n"+last);
            }
            for(int i=0;i<=pair.Length;i++){
                Decode(pair.Take(i).ToArray(),7,i==Start.Length||i==pair.Length,
                       i<Start.Length?"":i<pair.Length?first:first+last);
            }
            var broken=pair.ToArray();
            broken[broken.Length-1]^=1;
            Decode(broken,1,false,first);
            Decode(new byte[]{255,254,253,252,251,250},99,false,"");
            Decode(Start.Concat(new byte[]{0,0,0,0,0}).ToArray(),99,false,first);
            Cancel(pair,true);
            Cancel(pair,false);
            Decode(pair,2,true,first+last);
            Console.WriteLine("Zstandard: concatenated, split, large, truncated, corrupt, cancelled and resumed frames passed.");
            return 0;
        }catch(Exception ex){Console.Error.WriteLine(ex);return 1;}
    }
}
