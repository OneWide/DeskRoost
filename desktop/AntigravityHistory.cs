using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;

internal static class AntigravityHistory {
    internal const string Id="antigravity";
    internal const string IndexFile="conversation_summaries.db";
    internal static string[] Roots {
        get{
            string home=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),".gemini");
            return new[]{"antigravity","antigravity-cli","antigravity-ide"}.Select(x=>Path.Combine(home,x)).ToArray();
        }
    }
    internal static bool Local(DirectoryInfo d){
        if(d.FullName.StartsWith(@"\\",StringComparison.Ordinal)||new DriveInfo(d.Root.FullName).DriveType!=DriveType.Fixed)return false;
        for(;d!=null;d=d.Parent)if(!d.Exists||(d.Attributes&FileAttributes.ReparsePoint)!=0)return false;
        return true;
    }
    internal static FileInfo Transcript(string root,string id){
        Guid parsed;
        if(!Guid.TryParseExact(id,"D",out parsed))return null;
        var f=new FileInfo(Path.Combine(root,"brain",id,".system_generated","logs","transcript.jsonl"));
        if(!f.Exists||(f.Attributes&FileAttributes.ReparsePoint)!=0||!Local(f.Directory))return null;
        return f;
    }
    internal static HistoryResult Read(string[] roots,DateTime now,CancellationToken token){
        return Read(roots,now,token,false);
    }
    internal static HistoryResult ReadArchive(string[] roots,DateTime now,CancellationToken token){
        return Read(roots,now,token,true);
    }
    static HistoryResult Read(string[] roots,DateTime now,CancellationToken token,bool archive){
        token.ThrowIfCancellationRequested();
        var scan=new HistoryScan(Id,now,archive);
        var result=scan.Result;
        result.Missing=true;
        foreach(var root in roots){
            token.ThrowIfCancellationRequested();
            try{
                var brain=new DirectoryInfo(Path.Combine(root,"brain"));
                if(!Local(brain))continue;
                result.Missing=false;
                var db=Path.Combine(root,IndexFile);
                var index=AntigravityIndex.Read(db);
                // A busy index must not silently let delegated work through.
                if(index==null && File.Exists(db)){
                    for(int retry=0;retry<3&&index==null;retry++){
                        if(token.WaitHandle.WaitOne(160))token.ThrowIfCancellationRequested();
                        index=AntigravityIndex.Read(db);
                    }
                    if(index==null){result.Skipped++;continue;}
                }
                foreach(var directory in brain.GetDirectories()){
                    token.ThrowIfCancellationRequested();
                    try{
                        var id=directory.Name;
                        AgStatus status;
                        if(index!=null&&index.TryGetValue(id,out status)&&status.Child)continue;
                        var file=Transcript(root,id);
                        if(file==null||(!archive && file.LastWriteTime<scan.From))continue;
                        scan.ResetFile();
                        var reader=new AntigravityReader(file.FullName,id);
                        reader.Read(token,false,scan);
                        scan.CommitFile(token);
                        result.Skipped+=reader.Skipped;
                    }catch(IOException){result.Skipped++;}
                    catch(UnauthorizedAccessException){result.Skipped++;}
                }
            }catch(IOException){result.Skipped++;}
            catch(UnauthorizedAccessException){result.Skipped++;}
        }
        return scan.Finish(token);
    }
}
