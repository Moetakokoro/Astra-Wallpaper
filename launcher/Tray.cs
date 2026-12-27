using System;
using System.IO;
using System.Diagnostics;
using System.Text;
using System.Threading;
using System.Windows;
using System.Windows.Threading;
using System.Drawing;
using System.Reflection;
using Forms=System.Windows.Forms;
[assembly:System.Reflection.AssemblyVersion("1.3.0.0")]
[assembly:System.Reflection.AssemblyProduct("Astra Wallpaper")]
[assembly:System.Reflection.AssemblyTitle("Astra Wallpaper")]
[assembly:System.Reflection.AssemblyCompany(TrayHost.Authors)]
[assembly:System.Reflection.AssemblyCopyright("© 2026 萌田ひびき")]
[assembly:System.Reflection.AssemblyDescription("星と響きの物語")]
internal sealed class TrayHost : IDisposable {
    internal const string Authors="萌田ひびき & Astra";
    readonly string root;
    readonly PanelWindow panel;
    readonly Forms.NotifyIcon tray=new Forms.NotifyIcon();
    readonly TrayMenu menu=new TrayMenu();
    readonly DispatcherTimer timer=new DispatcherTimer();
    readonly Process core=new Process();
    readonly EventWaitHandle request;
    bool started,stopping;
    volatile string error,info;
    static Icon LoadTrayIcon(){
        using(var stream=Assembly.GetExecutingAssembly().GetManifestResourceStream("Astra-Trio.ico")){
            return new Icon(stream,Forms.SystemInformation.SmallIconSize);
        }
    }
    internal TrayHost(string dir,EventWaitHandle signal){
        root=dir;request=signal;
        panel=new PanelWindow(root);
        tray.Icon=LoadTrayIcon();
        tray.Text="Astra Wallpaper · 启动中";
        tray.MouseClick+=(s,e)=>{if(!stopping && e.Button==Forms.MouseButtons.Left)Safe(()=>panel.Open(false));};
        var label=menu.Items.Add("彻底退出 Codex 后，AW 也会退出");label.Enabled=false;
        menu.Items.Add(new Forms.ToolStripSeparator());
        menu.Items.Add("打开控制面板",null,(s,e)=>Safe(()=>panel.Open(false)));
        menu.Items.Add("更换壁纸…",null,(s,e)=>Safe(()=>panel.Open(true)));
        var toggle=(Forms.ToolStripMenuItem)menu.Items.Add("启用壁纸",null,(s,e)=>Safe(()=>panel.EnableWallpaper(!panel.ActiveWallpaper)));
        menu.Items.Add("恢复默认背景",null,(s,e)=>Safe(()=>panel.EnableWallpaper(false)));
        menu.Items.Add(new Forms.ToolStripSeparator());
        var exit=menu.Items.Add("退出 Astra Wallpaper",null,(s,e)=>Stop());
        exit.ToolTipText="仅退出 AW，Codex 和调试端口仍会运行。\n彻底退出 Codex 才会关闭端口。";
        menu.Opening+=(s,e)=>{if(stopping)e.Cancel=true;else Safe(()=>{toggle.Checked=panel.ActiveWallpaper;});};
        tray.ContextMenuStrip=menu;
        timer.Interval=TimeSpan.FromMilliseconds(300);
        timer.Tick+=(s,e)=>Tick();
    }
    static void Safe(Action a){try{a();}catch(Exception ex){MessageBox.Show(ex.Message,"Astra Wallpaper");}}
    internal void Start(){
        core.StartInfo=new ProcessStartInfo(Path.Combine(root,"runtime/node.exe"),@"core\launcher.mjs"){
            UseShellExecute=false,CreateNoWindow=true,WorkingDirectory=root,
            RedirectStandardInput=true,RedirectStandardOutput=true,RedirectStandardError=true,
            StandardErrorEncoding=Encoding.UTF8,StandardOutputEncoding=Encoding.UTF8};
        core.ErrorDataReceived+=(s,e)=>{if(e.Data!=null)error=e.Data;};
        core.OutputDataReceived+=(s,e)=>{if(e.Data!=null)info=e.Data;};
        core.Start();started=true;
        core.BeginErrorReadLine();core.BeginOutputReadLine();
        tray.Visible=true;timer.Start();
    }
    void Tick(){
        if(core.HasExited){
            timer.Stop();core.WaitForExit();tray.Visible=false;
            panel.Exiting=true;panel.Close();
            if(core.ExitCode!=0)MessageBox.Show((error??"核心意外退出")+"\n若调试客户端仍在运行，请从菜单彻底退出。","Astra Wallpaper");
            Application.Current.Shutdown(core.ExitCode);return;
        }
        if(stopping)return;
        string state=info;
        if(state!=null && state.Length<43)tray.Text="Astra Wallpaper · "+state;
        if(request.WaitOne(0))Safe(()=>panel.Open(false));
    }
    internal void Stop(){
        if(stopping)return;
        stopping=true;
        timer.Stop();
        panel.Hide();
        tray.Text="正在恢复外观并退出…";
        try{if(started&&!core.HasExited){core.StandardInput.WriteLine("q");core.StandardInput.Close();}}
        catch(IOException){}catch(InvalidOperationException){}
        if(started)timer.Start();
    }
    public void Dispose(){
        if(started&&!stopping&&!core.HasExited)Stop();
        timer.Stop();tray.Visible=false;
        var icon=tray.Icon;tray.Dispose();icon.Dispose();menu.Dispose();core.Dispose();
    }
    [STAThread] static int Main(){
        try{
            bool first;
            using(var signal=new EventWaitHandle(false,EventResetMode.AutoReset,@"Local\AstraWallpaper_121_Open",out first)){
                if(!first){signal.Set();return 0;}
                var app=new Application{ShutdownMode=ShutdownMode.OnExplicitShutdown};
                using(var host=new TrayHost(AppDomain.CurrentDomain.BaseDirectory,signal)){
                    host.Start();return app.Run();
                }
            }
        }catch(Exception ex){MessageBox.Show(ex.Message,"Astra Wallpaper");return 1;}
    }
}
