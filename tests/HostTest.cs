using System;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Reflection;
using System.Threading;
using System.Diagnostics;
using Forms=System.Windows.Forms;

class TestHost {
    [System.Runtime.InteropServices.DllImport("user32.dll", EntryPoint="SendMessageW")]
    static extern IntPtr SendMessage(IntPtr hwnd, uint msg, IntPtr wparam, IntPtr lparam);
    static T Field<T>(object o,string name){return (T)o.GetType().GetField(name,BindingFlags.NonPublic|BindingFlags.Instance).GetValue(o);}
    static void Assert(bool b,string name){if(!b)throw new Exception(name);Console.WriteLine("OK "+name);}
    static void Click(Border v,string id){((Button)v.FindName(id)).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));}
    static void Preview(Border view,string path){
        var bmp=new RenderTargetBitmap((int)Math.Ceiling(view.ActualWidth*1.5),(int)Math.Ceiling(view.ActualHeight*1.5),144,144,PixelFormats.Pbgra32);
        bmp.Render(view);
        var png=new PngBitmapEncoder();png.Frames.Add(BitmapFrame.Create(bmp));
        using(var file=File.Create(path))png.Save(file);
    }
    static void CheckCredits(Border view,string dir,string theme){
        view.UpdateLayout();
        var stars=(Border)view.FindName("Stars");
        var title=(Grid)view.FindName("Title");
        var tip=(ToolTip)ToolTipService.GetToolTip(stars);
        var hit=title.InputHitTest(stars.TranslatePoint(new Point(1,1),title)) as DependencyObject;
        Assert(hit==stars && title.IsAncestorOf(stars) && !stars.Focusable,"stars hover within draggable title");
        Assert(!tip.IsOpen && ToolTipService.GetIsEnabled(stars),"credits hidden by default");
        tip.PlacementTarget=stars;
        tip.Opacity=0;
        tip.IsOpen=true;
        try{
            tip.UpdateLayout();
            var stack=(StackPanel)tip.Content;
            var row=(StackPanel)stack.Children[0];
            var asm=Assembly.GetExecutingAssembly();
            var info=FileVersionInfo.GetVersionInfo(asm.Location);
            Assert(((TextBlock)row.Children[0]).Text=="Astra Wallpaper" &&
                ((TextBlock)row.Children[1]).Text=="v"+asm.GetName().Version.ToString(3),"product and version");
            var byline=((TextBlock)stack.Children[1]).Text;
            Assert(info.CompanyName=="萌田ひびき & Astra" && byline=="by "+info.CompanyName && info.LegalCopyright=="© 2026 萌田ひびき" &&
                ((TextBlock)stack.Children[2]).Text=="星と響きの物語","credits match EXE metadata");
            var content=(Border)VisualTreeHelper.GetChild(tip,0);
            Assert(content.Background==view.Resources["TipSurface"] && content.ActualHeight>50,theme+" tooltip");
            Preview(content,Path.Combine(dir,"Credits-"+theme+".png"));
        }finally{tip.IsOpen=false;}
    }
    static void CheckFirstUse(string dir){
        var root=Path.Combine(dir,"first");
        var settings=Path.Combine(root,"config.json");
        var gallery=Path.Combine(root,"wallpapers","Astra Select");
        const string title="Echoes of Starlight.png";
        var sample=Path.Combine(dir,"wallpapers","Astra Select",title);
        var panel=new PanelWindow(root);
        var view=(Border)panel.Content;
        var empty=(Button)view.FindName("EmptyPreview");
        var enabled=(CheckBox)view.FindName("Enabled");
        var usage=(CheckBox)view.FindName("Usage");
        Action<string,string> invoke=(method,arg)=>typeof(PanelWindow).GetMethod(method,BindingFlags.NonPublic|BindingFlags.Instance)
            .Invoke(panel,arg==null?null:new object[]{arg});
        Assert(Directory.Exists(gallery) && File.Exists(settings),"first run creates gallery and settings");
        Assert(empty.Visibility==Visibility.Visible && !enabled.IsEnabled && !panel.ActiveWallpaper && usage.IsChecked==true,"empty gallery keeps usage");
        view.Measure(new Size(420,1000));
        view.Arrange(new Rect(view.DesiredSize));view.UpdateLayout();
        Preview(view,Path.Combine(dir,"Empty.png"));
        usage.IsChecked=false;
        invoke("Save",null);
        invoke("Reload",null);
        Assert(usage.IsChecked==false && !panel.ActiveWallpaper,"save usage without a wallpaper");
        invoke("SelectImage",sample);
        Assert(enabled.IsEnabled && enabled.IsChecked==true && empty.Visibility==Visibility.Collapsed,"first selection enables wallpaper");
        invoke("Save",null);
        var saved=File.ReadAllText(settings);
        invoke("Reload",null);
        Assert(panel.ActiveWallpaper && usage.IsChecked==false && saved==File.ReadAllText(settings),"preserve saved preferences");
        File.WriteAllText(Path.Combine(gallery,title),"broken image");
        File.Copy(sample,Path.Combine(gallery,"Other.png"));
        File.WriteAllText(settings,saved.Replace(title,"missing.jpg"));
        invoke("Reload",null);
        Assert(usage.IsChecked==false && File.ReadAllText(settings).Contains("Astra Select/Other.png"),"missing selection skips unreadable default");
        File.Copy(sample,Path.Combine(gallery,"Detective.png"));
        File.Copy(sample,Path.Combine(gallery,title),true);
        invoke("Reload",null);
        Assert(File.ReadAllText(settings).Contains("Astra Select/Other.png"),"preserve valid choice over new default");
        File.Delete(settings);
        invoke("Reload",null);
        Assert(File.ReadAllText(settings).Contains("Astra Select/"+title) && panel.ActiveWallpaper &&
            usage.IsChecked==true && Field<bool>(panel,"night") &&
            ((Slider)view.FindName("Art")).Value==100 && ((Slider)view.FindName("Chat")).Value==100,"fresh install defaults");
        foreach(string bad in new[]{"{","{}",saved.Replace('"','\''),saved.Replace("\"enabled\"","enabled"),
            @"{""enabled"":true,""opacity"":-1,""chatTransparency"":1}"}){
            File.WriteAllText(settings,bad);
            invoke("Reload",null);
            Assert(Array.Exists(Directory.GetFiles(root,"config.json.*.bak"),f=>File.ReadAllText(f)==bad),"backup retained");
            Assert(File.ReadAllText(settings).Contains("Astra Select/"+title),"prefer curated default");
        }
        panel.Exiting=true;panel.Close();
    }
    static void CheckMenu(Forms.ContextMenuStrip menu,string dir){
        Assert(!menu.Items[0].Enabled && menu.Items[0].Text.Contains("AW 也会退出"),"automatic exit hint");
        Assert(menu.Items[7].ToolTipText.Contains("调试端口"),"exit tooltip");
        menu.PerformLayout();
        menu.Size=menu.GetPreferredSize(System.Drawing.Size.Empty);
        menu.PerformLayout();
        if(Forms.SystemInformation.HighContrast)return;
        Assert(menu.Handle!=IntPtr.Zero && !menu.Visible,"created hidden tray menu");
        var r=menu.Region;
        int w=menu.Width-1,h=menu.Height-1;
        Assert(r!=null && !r.IsVisible(0,0) && !r.IsVisible(0,h) && !r.IsVisible(w,0) &&
            !r.IsVisible(w,h) && r.IsVisible(w/2,h/2),"four rounded corners");
        var toggle=(Forms.ToolStripMenuItem)menu.Items[4];
        toggle.Checked=true;
        menu.Items[2].Select();
        using(var bmp=new System.Drawing.Bitmap(menu.Width,menu.Height)){
            menu.DrawToBitmap(bmp,menu.ClientRectangle);
            bool green=false;
            for(int y=toggle.Bounds.Top;y<toggle.Bounds.Bottom;y++)
                for(int x=0;x<menu.Width/10;x++){
                    var pixel=bmp.GetPixel(x,y);
                    if(pixel.G-pixel.R>45 && pixel.G>pixel.B)green=true;
                }
            Assert(green,"peacock green checkmark");
            using(var g=System.Drawing.Graphics.FromImage(bmp)){
                g.CompositingMode=System.Drawing.Drawing2D.CompositingMode.SourceCopy;
                g.ExcludeClip(r);
                g.FillRectangle(System.Drawing.Brushes.Transparent,menu.ClientRectangle);
            }
            bmp.Save(Path.Combine(dir,"Tray.png"),System.Drawing.Imaging.ImageFormat.Png);
        }
    }
    static void CheckIcon(System.Drawing.Icon icon, string resource, string surfaceName, string dir){
        using(var bitmap=System.Drawing.Icon.FromHandle(icon.Handle).ToBitmap())
        using(var expected=new System.Drawing.Icon(Path.Combine(dir,"assets","icons",resource),bitmap.Size))
        using(var reference=System.Drawing.Icon.FromHandle(expected.Handle).ToBitmap()){
            bitmap.Save(Path.Combine(dir,surfaceName+".png"),System.Drawing.Imaging.ImageFormat.Png);
            int mismatch=0;
            for(int y=0;y<bitmap.Height;y++)for(int x=0;x<bitmap.Width;x++){
                var a=bitmap.GetPixel(x,y);var b=reference.GetPixel(x,y);
                if(Math.Abs(a.A-b.A)>24 || Math.Abs(a.G*a.A-b.G*b.A)>6144) mismatch++;
            }
            Assert(mismatch<bitmap.Width*bitmap.Height*0.05,surfaceName+" matches "+resource);
        }
    }
    [STAThread] static int Main(string[] args){
        string dir=AppDomain.CurrentDomain.BaseDirectory;
        if(!File.Exists(Path.Combine(dir,"mock-only")))return 2;
        var app=new Application{ShutdownMode=ShutdownMode.OnExplicitShutdown};
        if(args.Length==0)CheckFirstUse(dir);
        using(var signal=new EventWaitHandle(false,EventResetMode.AutoReset))
        using(var host=new TrayHost(dir,signal)){
            host.Start();
            var p=Field<PanelWindow>(host,"panel");
            var view=(Border)p.Content;
            var menu=Field<Forms.ContextMenuStrip>(host,"menu");
            var core=Field<Process>(host,"core");
            var timer=new DispatcherTimer{Interval=TimeSpan.FromMilliseconds(800)};
            int step=0;
            timer.Tick+=(s,e)=>{
                try{
                    if(step==0){
                        Assert(!p.IsVisible&&!core.HasExited&&Field<Forms.NotifyIcon>(host,"tray").Visible,"tray started");
                        var iconFrame=p.Icon as BitmapFrame;
                        Assert(iconFrame!=null && iconFrame.Decoder.Frames.Count==10,"window icon has ten sizes");
                        var trayIcon=Field<Forms.NotifyIcon>(host,"tray").Icon;
                        Assert(trayIcon!=null && trayIcon.Handle!=IntPtr.Zero && trayIcon.Size==Forms.SystemInformation.SmallIconSize,"tray icon matches system size");
                        CheckIcon(trayIcon,"Astra-Trio.ico","tray",dir);
                        using(var exeIcon=System.Drawing.Icon.ExtractAssociatedIcon(Assembly.GetExecutingAssembly().Location))
                            CheckIcon(exeIcon,"Astra-Trio.ico","exe",dir);
                        Assert(Field<bool>(p,"night"),"night default");
                        CheckMenu(menu,dir);
                        p.ShowActivated=false;p.Opacity=0;p.ShowInTaskbar=false;
                        signal.Set();
                    }else if(step==1){
                        Assert(p.IsVisible && p.ActualWidth>400,"show via signal");
                        var handle=new System.Windows.Interop.WindowInteropHelper(p).Handle;
                        foreach(int kind in new[]{0,1}){
                            var hIcon=SendMessage(handle,0x007F,(IntPtr)kind,IntPtr.Zero);
                            Assert(hIcon!=IntPtr.Zero,"WM_GETICON "+kind);
                            CheckIcon(System.Drawing.Icon.FromHandle(hIcon),"Twinkle-Knot.ico","window"+kind,dir);
                        }
                        var usage=(CheckBox)view.FindName("Usage");
                        var wallpaper=(CheckBox)view.FindName("Enabled");
                        Assert(usage.IsChecked==false,"legacy config does not start queries");
                        usage.IsChecked=true;
                        usage.RaiseEvent(new RoutedEventArgs(CheckBox.ClickEvent));
                        Click(view,"Save");
                        view.UpdateLayout();
                        Assert(usage.ActualHeight>=22 && usage.TranslatePoint(new Point(),view).Y>wallpaper.TranslatePoint(new Point(),view).Y+24,"usage switch spacing");
                        Preview(view,Path.Combine(dir,"preview.png"));
                        CheckCredits(view,dir,"Night");
                        ((Slider)view.FindName("Art")).Value=72;
                        Click(view,"Mode");
                        CheckCredits(view,dir,"Dawn");
                        Assert(!Field<bool>(p,"night") && ((Slider)view.FindName("Art")).Value==72,"switch theme without losing pending settings");
                        Click(view,"Save");
                        var path=Path.Combine(dir,"config.json");
                        Assert(File.ReadAllText(path).Contains("0.72") && File.ReadAllText(path).Contains("\"showUsage\":true"),"save both switches");
                        Click(view,"Close");
                        Assert(!p.IsVisible&&!core.HasExited,"hide keeps core");
                        menu.Items[4].PerformClick();Assert(!p.ActiveWallpaper,"disable");
                        menu.Items[4].PerformClick();Assert(p.ActiveWallpaper,"enable");
                        menu.Items[5].PerformClick();Assert(!p.ActiveWallpaper,"restore");
                        menu.Items[2].PerformClick();Assert(p.IsVisible,"reopen");
                        Assert(usage.IsChecked==true && wallpaper.IsChecked==false,"usage independent of tray wallpaper toggle");
                        usage.IsChecked=false;
                        Click(view,"Save");
                        Assert(File.ReadAllText(path).Contains("\"showUsage\":false") && !p.ActiveWallpaper,"both off");
                        wallpaper.IsChecked=true;
                        Click(view,"Save");
                        Assert(File.ReadAllText(path).Contains("\"showUsage\":false") && p.ActiveWallpaper,"wallpaper alone");
                        var other=new PanelWindow(dir);
                        Assert(!Field<bool>(other,"night"),"remember dawn");
                        other.Exiting=true;other.Close();
                        if(args.Length>0)File.WriteAllText(Path.Combine(dir,"end"),"1");
                        else menu.Items[7].PerformClick();
                    }else if(step>6)throw new Exception("host did not stop");
                    step++;
                }catch(Exception err){Console.Error.WriteLine(err);timer.Stop();host.Stop();app.Shutdown(1);}
            };
            timer.Start();
            int result=app.Run();
            if(result!=0)return result;
            Assert(step>=2 && core.HasExited && File.Exists(Path.Combine(dir,args.Length>0?"auto":"quit")),"clean shutdown");
        }
        return 0;
    }
}
