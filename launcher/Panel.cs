using System;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;
using System.Collections.Generic;
using System.Web.Script.Serialization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Markup;
using System.Reflection;
using System.Windows.Input;
using Microsoft.Win32;

internal sealed class PanelWindow : Window {
    readonly Border view;
    readonly string root, settings, folder, preference;
    readonly JavaScriptSerializer json = new JavaScriptSerializer();
    Dictionary<string,object> config;
    string original, selected;
    bool night, loading;
    T Get<T>(string id) where T:class {return (T)view.FindName(id);}
    Slider Art {get{return Get<Slider>("Art");}}
    Slider Chat {get{return Get<Slider>("Chat");}}
    CheckBox Enabled {get{return Get<CheckBox>("Enabled");}}
    CheckBox Usage {get{return Get<CheckBox>("Usage");}}
    public bool ActiveWallpaper {get{return (bool)Read()["enabled"];}}
    Dictionary<string,object> Read(){return json.Deserialize<Dictionary<string,object>>(File.ReadAllText(settings));}
    public PanelWindow(string dir){
        root=dir; folder=Path.Combine(dir,"wallpapers");
        settings=Path.Combine(dir,"config.json"); preference=Path.Combine(dir,"theme.txt");
        using(var stream=Assembly.GetExecutingAssembly().GetManifestResourceStream("twinkle.xaml"))
            view=(Border)XamlReader.Load(stream);
        // WPF selects the size it needs from the original multi-frame ICO.
        using(var stream=Assembly.GetExecutingAssembly().GetManifestResourceStream("Twinkle-Knot.ico")){
            var icons=new IconBitmapDecoder(stream,BitmapCreateOptions.PreservePixelFormat,BitmapCacheOption.OnLoad);
            Icon=icons.Frames[0];
        }
        var assembly=Assembly.GetExecutingAssembly();
        var info=System.Diagnostics.FileVersionInfo.GetVersionInfo(assembly.Location);
        var credits=(ToolTip)Get<Border>("Stars").ToolTip;
        credits.Resources=view.Resources;
        credits.DataContext=new { info.ProductName, Version="v"+assembly.GetName().Version.ToString(3),
            Authors=info.CompanyName, Motto=info.Comments };
        Title=info.ProductName; WindowStyle=WindowStyle.None; AllowsTransparency=true;
        Background=Brushes.Transparent; ResizeMode=ResizeMode.NoResize;
        SizeToContent=SizeToContent.WidthAndHeight; WindowStartupLocation=WindowStartupLocation.CenterScreen;
        Content=view;
        Get<Image>("Dragon").Source=Bitmap("assets/characters/Astra-Twinkle.png");
        SetTheme(!File.Exists(preference)||File.ReadAllText(preference).Trim()!="Dawn");
        Get<Button>("Mode").Click+=(s,e)=>Safe(delegate{
            SetTheme(!night); Atomic(preference,night?"Night":"Dawn");
        });
        Get<Grid>("Title").MouseLeftButtonDown+=(s,e)=>{if(e.LeftButton==MouseButtonState.Pressed) DragMove();};
        Get<Button>("Close").Click+=(s,e)=>Hide();
        Closing+=(s,e)=>{if(!Exiting){e.Cancel=true;Hide();}};
        PanelIdentity.Attach(this,root);
        KeyDown+=(s,e)=>{if(e.Key==Key.Escape)Hide();};
        Art.ValueChanged+=(s,e)=>Changed();
        Chat.ValueChanged+=(s,e)=>Changed();
        Enabled.Click+=(s,e)=>Changed();
        Usage.Click+=(s,e)=>Changed();
        Get<Button>("Choose").Click+=(s,e)=>Safe(Choose);
        Get<Button>("EmptyPreview").Click+=(s,e)=>Safe(Choose);
        Get<Button>("Save").Click+=(s,e)=>Safe(Save);
        Reload();
    }
    internal bool Exiting;
    void Safe(Action action){
        try{action();}catch(Exception ex){MessageBox.Show(this,ex.Message,Title);}
    }
    BitmapImage Bitmap(string rel){
        var b=new BitmapImage();
        b.BeginInit();b.CacheOption=BitmapCacheOption.OnLoad;
        b.UriSource=new Uri(Path.Combine(root,rel));b.EndInit();b.Freeze();return b;
    }
    void SetTheme(bool dark){
        var keys="Ink Sub Chip Accent TrackBg Fill Thumb Logo Line Toggle Action SaveText Edge TipSurface".Split();
        var colors=(dark?"FAFAFF D0D5F3 DB36355E E3DDFF 424166 B6A4FF A792FF F5D599 45DAD7FF 9075DC C8BDFF 221947 454676 151733":
            "322647 5E5079 DCF9F6FF 59418F D7CFEB 9377CF 7956B5 7954AB 3D9975B8 8960CA 7045A4 FFFFFF D6C6F0 FCFBFF").Split();
        Get<ImageBrush>("Sky").ImageSource=Bitmap("assets/skies/"+(dark?"Night":"Dawn")+".png");
        for(int i=0;i<keys.Length;i++)view.Resources[keys[i]]=new BrushConverter().ConvertFromString("#"+colors[i]);
        Get<System.Windows.Shapes.Path>("Moon").Visibility=dark?Visibility.Collapsed:Visibility.Visible;
        Get<System.Windows.Shapes.Path>("Sun").Visibility=dark?Visibility.Visible:Visibility.Collapsed;
        Get<Button>("Mode").ToolTip=dark?"切换到浅紫星云":"切换到深蓝星空";
        night=dark;
    }
    static void Atomic(string path,string data,string backup=null){
        string tmp=path+"."+Guid.NewGuid().ToString("N");
        try{
            File.WriteAllText(tmp,data,new UTF8Encoding(false));
            if(File.Exists(path)) File.Replace(tmp,path,backup); else File.Move(tmp,path);
        }finally{if(File.Exists(tmp))File.Delete(tmp);}
    }
    void Changed(){
        Get<TextBlock>("ArtValue").Text=Art.Value+"%";
        Get<TextBlock>("ChatValue").Text=Chat.Value+"%";
        Get<TextBlock>("Status").Text=loading?"保存后生效":"有未保存的更改";
    }
    void Artwork(string path){
        var f=new FileInfo(path);
        string ext=f.Extension.ToLowerInvariant();
        if(f.Length>10485760 || (ext!=".png"&&ext!=".jpg"&&ext!=".jpeg"))throw new FileFormatException("请选择 10 MiB 以内的 PNG 或 JPEG。");
        BitmapFrame frame;
        using(var stream=f.OpenRead()){
            var decoder=BitmapDecoder.Create(stream,BitmapCreateOptions.PreservePixelFormat,BitmapCacheOption.OnLoad);
            if(ext==".png"?!(decoder is PngBitmapDecoder):!(decoder is JpegBitmapDecoder))throw new FileFormatException("文件格式与扩展名不一致。");
            frame=decoder.Frames[0];frame.Freeze();
        }
        string sibling=Path.Combine(folder,"Astra Select",f.Name);
        bool curated=f.DirectoryName==Path.GetDirectoryName(sibling);
        if(!curated && f.DirectoryName==folder && File.Exists(sibling) && new FileInfo(sibling).Length==f.Length){
            using(var sha=System.Security.Cryptography.SHA256.Create())
            using(var a=f.OpenRead())
            using(var b=File.OpenRead(sibling))
                curated=Convert.ToBase64String(sha.ComputeHash(a))==Convert.ToBase64String(sha.ComputeHash(b));
        }
        string label=curated?"Astra Select":ext.Substring(1).ToUpperInvariant();
        Get<ImageBrush>("Picture").ImageSource=frame;
        Get<StackPanel>("ArtworkPreview").Visibility=Visibility.Visible;
        Get<Button>("EmptyPreview").Visibility=Visibility.Collapsed;
        Get<TextBlock>("NameLabel").Text=Path.GetFileNameWithoutExtension(path);
        Get<TextBlock>("Info").Text=label+"    ·    "+frame.PixelWidth+" × "+frame.PixelHeight;
        Enabled.IsEnabled=true;
        selected=f.FullName;
    }
    static bool Fraction(object value){
        if(!(value is int || value is decimal || value is double))return false;
        double n=Convert.ToDouble(value);
        return n>=0 && n<=1;
    }
    Dictionary<string,object> ParseSettings(string text){
        if(String.IsNullOrWhiteSpace(text))return null;
        try{
            // JavaScriptSerializer also accepts single quotes and bare keys. JSON.parse does not.
            // Ignore quoted strings first so apostrophes in filenames stay valid.
            string syntax=Regex.Replace(text,"\"(?:[^\"\\\\]|\\\\.)*\"","\"\"");
            if(Regex.IsMatch(syntax,@"'|[\w$-]\s*:"))return null;
            var c=json.Deserialize<Dictionary<string,object>>(text);
            object v;
            if(c!=null && c.TryGetValue("enabled",out v) && v is bool &&
                c.TryGetValue("opacity",out v) && Fraction(v) &&
                c.TryGetValue("chatTransparency",out v) && Fraction(v) &&
                (!c.TryGetValue("showUsage",out v) || v is bool))return c;
        }catch(Exception e){
            if(!(e is ArgumentException || e is InvalidOperationException || e is FormatException || e is OverflowException))throw;
        }
        return null;
    }
    bool TryArtwork(string relative){
        if(String.IsNullOrWhiteSpace(relative))return false;
        string file=relative.StartsWith("Astra Select/",StringComparison.Ordinal)?relative.Substring("Astra Select/".Length):relative;
        if(file.IndexOfAny(Path.GetInvalidFileNameChars())>=0 || file.Length==0)return false;
        try{
            var path=Path.Combine(folder,relative);
            if(!File.Exists(path) || (File.GetAttributes(path)&FileAttributes.ReparsePoint)!=0)return false;
            Artwork(path);
            return true;
        }catch(Exception e){
            if(e is IOException || e is UnauthorizedAccessException || e is NotSupportedException ||
               e is ArgumentException || e is FileFormatException || e is System.Runtime.InteropServices.COMException)return false;
            throw;
        }
    }
    bool DefaultArtwork(){
        const string first="Astra Select/Echoes of Starlight.png";
        const string legacy="Astra Select/Detective.png";
        if(TryArtwork(first) || TryArtwork(legacy))return true;
        foreach(string path in Directory.EnumerateFiles(Path.Combine(folder,"Astra Select"))){
            string name="Astra Select/"+Path.GetFileName(path);
            if(name!=first && name!=legacy && TryArtwork(name))return true;
        }
        return TryArtwork("Detective.png");
    }
    // The panel is created before the core starts. Give both the same usable settings.
    void LoadSettings(){
        Directory.CreateDirectory(Path.Combine(folder,"Astra Select"));
        original=File.Exists(settings)?File.ReadAllText(settings):null;
        config=ParseSettings(original);
        if(config==null)config=new Dictionary<string,object>{
            {"enabled",true},{"opacity",1},{"chatTransparency",1},{"showUsage",true}
        };
        object image;
        bool hasImage=config.TryGetValue("image",out image) && image is string;
        if(TryArtwork(image as string))return;
        if(!DefaultArtwork()){
            selected=null;
            Get<ImageBrush>("Picture").ImageSource=null;
            Get<StackPanel>("ArtworkPreview").Visibility=Visibility.Hidden;
            Get<Button>("EmptyPreview").Visibility=Visibility.Visible;
            Enabled.IsEnabled=false;
            if(hasImage && (string)image=="" && !(bool)config["enabled"])return;
            config["enabled"]=false;
        }
        config["image"]=RelativeImage();
        string backup=original!=null && !hasImage ? settings+"."+Guid.NewGuid().ToString("N")+".bak" : null;
        Commit(config,backup);
    }
    void Reload(){
        LoadSettings();
        loading=true;
        Art.Value=Math.Round(100*Convert.ToDouble(config["opacity"]));
        Chat.Value=Math.Round(100*Convert.ToDouble(config["chatTransparency"]));
        Enabled.IsChecked=(bool)config["enabled"];
        Usage.IsChecked=config.ContainsKey("showUsage") && true.Equals(config["showUsage"]);
        Changed();loading=false;
    }
    string RelativeImage(){return selected==null?"":selected.Substring(folder.Length+1).Replace('\\','/');}
    bool Inside(string path){
        string dir=Path.GetDirectoryName(path);
        return String.Equals(dir,folder,StringComparison.OrdinalIgnoreCase)||String.Equals(dir,Path.Combine(folder,"Astra Select"),StringComparison.OrdinalIgnoreCase);
    }
    public void Open(bool choose){
        if(!IsVisible){Reload();Show();}
        Activate();
        if(choose)Safe(Choose);
    }
    void Choose(){
        var d=new OpenFileDialog{InitialDirectory=folder,Filter="壁纸|*.jpg;*.jpeg;*.png"};
        if(d.ShowDialog(this)==true)SelectImage(d.FileName);
    }
    void SelectImage(string path){
        bool first=selected==null;
        Artwork(path);
        if(first)Enabled.IsChecked=true;
        Changed();
    }
    void Commit(Dictionary<string,object> data,string backup=null){
        var text=json.Serialize(data);
        Atomic(settings,text,backup);
        original=text;
    }
    public void EnableWallpaper(bool value){
        if(File.ReadAllText(settings)!=original){
            if(IsVisible)throw new Exception("配置已被修改，请重新打开面板。");
            Reload();
        }
        var data=Read();
        if(value && String.IsNullOrEmpty((string)data["image"])){Open(true);return;}
        data["enabled"]=value;Commit(data);
        config["enabled"]=value;Enabled.IsChecked=value;
    }
    void Save(){
        if(File.ReadAllText(settings)!=original)throw new Exception("配置已被修改，请重新打开面板。");
        if(selected==null && Enabled.IsChecked==true)throw new Exception("请先选择图片，或关闭壁纸。");
        if(selected!=null && !Inside(selected)){
            Directory.CreateDirectory(folder);
            string dest=Path.Combine(folder,Path.GetFileName(selected));
            if(File.Exists(dest))dest=Path.Combine(folder,Guid.NewGuid().ToString("N")+Path.GetExtension(selected));
            File.Copy(selected,dest);selected=dest;
        }
        config["image"]=RelativeImage();
        config["enabled"]=Enabled.IsChecked==true;
        config["showUsage"]=Usage.IsChecked==true;
        config["opacity"]=Art.Value/100;
        config["chatTransparency"]=Chat.Value/100;
        Commit(config);Get<TextBlock>("Status").Text="设置已保存";
    }
}
