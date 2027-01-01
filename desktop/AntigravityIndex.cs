using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;

internal sealed class AgStatus {
    internal string Id,Status;
    internal bool Child,NotFullyIdle,Killed;
    internal long LastUserStep;
    internal DateTime Modified,LastUserAt;
}

// A read-only snapshot of the public activity columns. The index is optional.
// Missing, incompatible or changing data is "unknown", never an idle signal.
internal static class AntigravityIndex {
    const string Library="winsqlite3.dll";
    const int ReadOnly=1,UriFlag=0x40,PrivateCache=0x40000,Row=100,Done=101;
    // Project no title, preview, workspace, model transcript or binary summary.
    const string Query=
        "SELECT conversation_id,status,"+
        "(coalesce(nesting_depth,0)>0 OR length(coalesce(parent_conversation_id,''))>0),"+
        "not_fully_idle,killed,last_user_input_step_index,last_modified_time,last_user_input_time "+
        "FROM conversation_summaries LIMIT 20001";

    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    [DllImport(Library,CallingConvention=CallingConvention.Cdecl,ExactSpelling=true)]
    static extern int sqlite3_open_v2(byte[] path,out IntPtr db,int flags,IntPtr vfs);
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    [DllImport(Library,CallingConvention=CallingConvention.Cdecl,ExactSpelling=true)]
    static extern int sqlite3_prepare_v2(IntPtr db,string query,int length,out IntPtr statement,IntPtr tail);
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    [DllImport(Library,CallingConvention=CallingConvention.Cdecl,ExactSpelling=true)]
    static extern int sqlite3_step(IntPtr statement);
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    [DllImport(Library,CallingConvention=CallingConvention.Cdecl,ExactSpelling=true)]
    static extern long sqlite3_column_int64(IntPtr statement,int column);
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    [DllImport(Library,CallingConvention=CallingConvention.Cdecl,ExactSpelling=true)]
    static extern IntPtr sqlite3_column_text16(IntPtr statement,int column);
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    [DllImport(Library,CallingConvention=CallingConvention.Cdecl,ExactSpelling=true)]
    static extern int sqlite3_column_bytes16(IntPtr statement,int column);
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    [DllImport(Library,CallingConvention=CallingConvention.Cdecl,ExactSpelling=true)]
    static extern int sqlite3_finalize(IntPtr statement);
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    [DllImport(Library,CallingConvention=CallingConvention.Cdecl,ExactSpelling=true)]
    static extern int sqlite3_close(IntPtr db);

    static string Text(IntPtr stmt,int col){
        IntPtr p=sqlite3_column_text16(stmt,col);
        if(p==IntPtr.Zero)return "";
        int size=sqlite3_column_bytes16(stmt,col);
        return size>0 && size<=256 ? Marshal.PtrToStringUni(p,size/2) : "";
    }
    static DateTime LocalTime(string text){
        // Go sometimes persists nanoseconds. DateTime has seven fractional digits.
        int dot=text.IndexOf('.');
        if(dot>=0){
            int end=dot+1;
            while(end<text.Length&&text[end]>='0'&&text[end]<='9')end++;
            if(end>dot+8)text=text.Remove(dot+8,end-dot-8);
        }
        DateTimeOffset t;
        if(!DateTimeOffset.TryParse(text,CultureInfo.InvariantCulture,DateTimeStyles.AssumeUniversal,out t)
            || t.Year==1)return DateTime.MinValue;
        return t.LocalDateTime;
    }
    static Dictionary<string,AgStatus> Snapshot(string path,bool liveWal){
        string[] parts=path.Substring(3).Split('\\');
        for(int i=0;i<parts.Length;i++)parts[i]=Uri.EscapeDataString(parts[i]);
        // A live writer keeps recent state in the WAL. Let SQLite read the
        // latest committed transaction, including the existing WAL index.
        // Only a standalone snapshot may skip locking and sidecar access.
        string uri="file:///"+path.Substring(0,3).Replace('\\','/')+String.Join("/",parts)
            +"?mode=ro"+(liveWal?"":"&immutable=1");
        IntPtr db=IntPtr.Zero,stmt=IntPtr.Zero;
        try{
            if(sqlite3_open_v2(Encoding.UTF8.GetBytes(uri+"\0"),out db,ReadOnly|UriFlag|PrivateCache,IntPtr.Zero)!=0)return null;
            if(sqlite3_prepare_v2(db,Query,-1,out stmt,IntPtr.Zero)!=0)return null;
            var result=new Dictionary<string,AgStatus>(StringComparer.OrdinalIgnoreCase);
            int rc;
            while((rc=sqlite3_step(stmt))==Row){
                string id=Text(stmt,0),status=Text(stmt,1);
                Guid uuid;
                if(result.Count>=20000 || !Guid.TryParseExact(id,"D",out uuid) ||
                   String.IsNullOrWhiteSpace(status) || result.ContainsKey(id))return null;
                var row=new AgStatus{Id=id,Status=status,Child=sqlite3_column_int64(stmt,2)!=0,
                    NotFullyIdle=sqlite3_column_int64(stmt,3)!=0,Killed=sqlite3_column_int64(stmt,4)!=0,
                    LastUserStep=sqlite3_column_int64(stmt,5),Modified=LocalTime(Text(stmt,6)),LastUserAt=LocalTime(Text(stmt,7))};
                if(row.Modified==DateTime.MinValue)return null;
                result.Add(id,row);
            }
            return rc==Done?result:null;
        }finally{
            if(stmt!=IntPtr.Zero)sqlite3_finalize(stmt);
            if(db!=IntPtr.Zero)sqlite3_close(db);
        }
    }
    static bool? HasWal(string path){
        if(File.Exists(path+"-journal"))return null;
        var wal=new FileInfo(path+"-wal");
        var shm=new FileInfo(path+"-shm");
        if(!wal.Exists&&!shm.Exists)return false;
        // Do not create a missing companion file or follow links. A writer
        // can be starting up or checkpointing. Retry on a subsequent poll.
        if(!wal.Exists||!shm.Exists||((wal.Attributes|shm.Attributes)&FileAttributes.ReparsePoint)!=0||
            shm.Length<32768||(wal.Length>0&&wal.Length<32))return null;
        return true;
    }
    internal static Dictionary<string,AgStatus> Read(string dbPath){
        try{
            if(String.IsNullOrWhiteSpace(dbPath)||dbPath.Length<4||dbPath[1]!=':'||
               dbPath[2]!='\\'||dbPath.IndexOf(':',2)>=0)return null;
            var info=new FileInfo(dbPath);
            if(new DriveInfo(info.Directory.Root.FullName).DriveType!=DriveType.Fixed)return null;
            for(var d=info.Directory;d!=null;d=d.Parent)
                if(!d.Exists||(d.Attributes&FileAttributes.ReparsePoint)!=0)return null;
            string path=info.FullName;
            if(!info.Exists||(info.Attributes&FileAttributes.ReparsePoint)!=0)return null;
            var wal=HasWal(path);
            if(!wal.HasValue)return null;
            var stamp=info.LastWriteTimeUtc;
            long length=info.Length;
            if(length<100)return null;
            // Compare the SQLite page header before and after the query,
            // including its change counter. Do not retain any page data.
            using(var file=new FileStream(path,FileMode.Open,FileAccess.Read,FileShare.ReadWrite|FileShare.Delete,1)){
                var header=new byte[100];
                if(file.Read(header,0,100)!=100||Encoding.ASCII.GetString(header,0,16)!="SQLite format 3\0")return null;
                if(wal.Value){
                    if(header[18]!=2||header[19]!=2)return null;
                    // SQLite, not a file timestamp, establishes consistency
                    // during concurrent commits. Never checkpoint the writer.
                    return Snapshot(path,true);
                }
                var result=Snapshot(path,false);
                file.Position=0;
                var after=new byte[100];
                if(file.Read(after,0,100)!=100)return null;
                for(int i=0;i<100;i++)if(header[i]!=after[i])return null;
                info.Refresh();
                return info.Exists && info.Length==length && info.LastWriteTimeUtc==stamp && HasWal(path)==false ? result : null;
            }
        }catch(IOException){}catch(UnauthorizedAccessException){}catch(ArgumentException){}
        catch(NotSupportedException){}catch(System.Security.SecurityException){}catch(FormatException){}
        catch(DllNotFoundException){}catch(EntryPointNotFoundException){}catch(BadImageFormatException){}
        return null;
    }
}
