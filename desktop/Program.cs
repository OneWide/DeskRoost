using System;
using System.IO;
using System.Threading;
using System.Windows.Forms;
using System.Reflection;
[assembly:AssemblyTitle(Desktop.Brand)]
[assembly:AssemblyDescription("随工作变化的像素桌景")]
[assembly:AssemblyProduct(Desktop.Brand)]
[assembly:AssemblyVersion("1.0.0.0")]
internal static class Program {
    [STAThread]
    static void Main(string[] args){
        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);
        string key=@"Local\"+DesktopIdentity.PipeName;
        bool owner;
        using(var mutex=new Mutex(true,key+".lock",out owner))
        using(var signal=new EventWaitHandle(false,EventResetMode.AutoReset,key+".show")) {
            if(!owner){signal.Set();return;}
            try{
                string data=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"SceneTable","Codex");
                using(var window=new Desktop(data,signal)){
                    if(args.Length==1&&args[0]=="--growth")window.Shown+=delegate{
                        window.BeginInvoke((Action)window.OpenGrowth);
                    };
                    if(args.Length==1&&args[0]=="--connect-dsh")window.Shown+=delegate{
                        window.SetDsh(true);
                        window.BeginInvoke((Action)(()=>window.ImportWeek(false)));
                    };
                    if(args.Length==1&&args[0]=="--connect-antigravity")window.Shown+=delegate{
                        window.SetAntigravity(true);
                        window.BeginInvoke((Action)(()=>window.ImportWeek(false)));
                    };
                    if(args.Length==1&&args[0]=="--follow-tasks")window.Shown+=delegate{window.SetTaskFollow(true);};
                    if(args.Length==1&&args[0]=="--import-week")window.Shown+=delegate{
                        window.BeginInvoke((Action)(()=>window.ImportWeek(false)));
                    };
                    if(args.Length==1&&args[0]=="--import-history")window.Shown+=delegate{
                        window.BeginInvoke((Action)(()=>window.ImportWeek(false,true)));
                    };
                    Application.Run(window);
                }
            }catch(Exception e){
                MessageBox.Show("桌景启动失败。请确认文件已完整解压。"+Environment.NewLine+e.Message,Desktop.Brand,MessageBoxButtons.OK,MessageBoxIcon.Warning);
            }finally{mutex.ReleaseMutex();}
        }
    }
}
