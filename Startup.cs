using System;
using System.IO;
using System.Windows.Forms;
using System.Threading;
using System.Runtime.InteropServices;
using System.Security.Cryptography;

partial class Beacon {
    const string MenuDescription="Open Beacon for Windows";
    const string StartupDescription="Start Beacon in the system tray";
    [DllImport("shell32.dll",CharSet=CharSet.Unicode)]
    static extern void SHChangeNotify(int change,uint flags,string path,IntPtr unused);
    static void RefreshIcon(string path){
        SHChangeNotify(0x2000,0x2005,path,IntPtr.Zero); // UPDATEITEM, PATHW, FLUSHNOWAIT
    }
    // Windows can cache an EXE's old icon even after an in-place update.
    // A new filename for each icon revision keeps shortcuts in sync.
    static string ShortcutIcon(){
        try{
            using(var stream=typeof(Beacon).Assembly.GetManifestResourceStream("Beacon.ico"))
            using(var sha=SHA256.Create())
            using(var buffer=new MemoryStream()){
                if(stream==null)return Application.ExecutablePath+",0";
                stream.CopyTo(buffer);
                byte[] bytes=buffer.ToArray();
                string hash=BitConverter.ToString(sha.ComputeHash(bytes)).Replace("-","").ToLowerInvariant();
                string dir=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"BeaconMessages","Icons");
                Directory.CreateDirectory(dir);
                string icon=Path.Combine(dir,"Beacon-Lighthouse-"+hash.Substring(0,8)+".ico");
                if(!File.Exists(icon)||!System.Linq.Enumerable.SequenceEqual(bytes,File.ReadAllBytes(icon))){
                    File.WriteAllBytes(icon,bytes);
                    RefreshIcon(icon);RefreshIcon(Application.ExecutablePath);
                }
                return icon+",0";
            }
        }catch(IOException){}catch(UnauthorizedAccessException){}
        return Application.ExecutablePath+",0";
    }
    static void RefreshLoginIcon(string path){
        if(!HasStartup(path))return;
        dynamic shell=Activator.CreateInstance(Type.GetTypeFromProgID("WScript.Shell",true));
        dynamic link=shell.CreateShortcut(path);
        if((string)link.Description!=StartupDescription||(string)link.Arguments!="--tray")return;
        string icon=ShortcutIcon();
        if(string.Equals((string)link.IconLocation,icon,StringComparison.OrdinalIgnoreCase))return;
        link.IconLocation=icon;link.Save();RefreshIcon(path);
    }
    static bool RegisterMenu(string programs){
        if(String.IsNullOrEmpty(programs))return false;
        Directory.CreateDirectory(programs);
        dynamic shell=Activator.CreateInstance(Type.GetTypeFromProgID("WScript.Shell",true));
        foreach(string name in new[]{"Beacon.lnk","Beacon for Windows.lnk"}){
            string path=Path.Combine(programs,name);
            dynamic link=shell.CreateShortcut(path);
            if(File.Exists(path)){
                if((string)link.Description!=MenuDescription)continue;
            }
            string icon=ShortcutIcon();
            if(HasStartup(path)&&(string)link.Arguments=="--open"&&
                string.Equals((string)link.IconLocation,icon,StringComparison.OrdinalIgnoreCase))return true;
            link.TargetPath=Application.ExecutablePath;
            link.Arguments="--open";
            link.WorkingDirectory=Application.StartupPath;
            link.IconLocation=icon;
            link.Description=MenuDescription;
            link.Save();
            RefreshIcon(path);
            return HasStartup(path);
        }
        return false;
    }
    static string LoginLink { get { return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Startup),"Beacon.lnk"); } }
    static bool HasStartup(string path){
        if(!File.Exists(path))return false;
        dynamic shell=Activator.CreateInstance(Type.GetTypeFromProgID("WScript.Shell",true));
        dynamic link=shell.CreateShortcut(path);
        return string.Equals((string)link.TargetPath,Application.ExecutablePath,StringComparison.OrdinalIgnoreCase);
    }
    static void SetStartup(string path,bool enable){
        if(!enable){
            if(HasStartup(path))File.Delete(path);
            return;
        }
        dynamic shell=Activator.CreateInstance(Type.GetTypeFromProgID("WScript.Shell",true));
        dynamic link=shell.CreateShortcut(path);
        if(File.Exists(path)&&!HasStartup(path)&&!Path.GetFileName((string)link.TargetPath).StartsWith("Beacon",StringComparison.OrdinalIgnoreCase))
            throw new IOException("Another app already uses Beacon.lnk.");
        link.TargetPath=Application.ExecutablePath;
        link.WorkingDirectory=Application.StartupPath;
        link.Arguments="--tray";
        link.Description=StartupDescription;
        link.IconLocation=ShortcutIcon();
        link.Save();
        RefreshIcon(path);
        if(!HasStartup(path))throw new IOException("Windows could not save the shortcut.");
    }
    static void RunBeacon(bool hidden){
        try{RefreshLoginIcon(LoginLink);}
        catch(Exception ex){System.Diagnostics.Trace.WriteLine(ex.Message);}
        if(!hidden)try{RegisterMenu(Environment.GetFolderPath(Environment.SpecialFolder.Programs));}
        catch(Exception ex){System.Diagnostics.Trace.WriteLine(ex.Message);}
        using(var signal=new EventWaitHandle(false,EventResetMode.AutoReset,@"Local\BeaconMessagesReveal"))
        using(var app=new Beacon()){
            var handle=app.Handle;
            var listener=ThreadPool.RegisterWaitForSingleObject(signal,delegate(object state,bool timedOut){app.OnUI(app.Reveal);},null,Timeout.Infinite,false);
            try{
                if(!hidden)Application.Run(app);
                else {
                    app.FormClosed+=delegate{Application.ExitThread();};
                    app.BeginInvoke(new Action(app.StartConnection));
                    Application.Run();
                }
            }finally{listener.Unregister(null);}
        }
    }
    bool startedConnection;
    void StartConnection(){if(startedConnection)return;startedConnection=true;ResumeMode();StartUpdates();}
}
