using System;
using System.IO;
using System.Windows.Forms;
using System.Threading;

partial class Beacon {
    const string MenuDescription="Open Beacon for Windows";
    static bool RegisterMenu(string programs){
        if(String.IsNullOrEmpty(programs))return false;
        Directory.CreateDirectory(programs);
        dynamic shell=Activator.CreateInstance(Type.GetTypeFromProgID("WScript.Shell",true));
        foreach(string name in new[]{"Beacon.lnk","Beacon for Windows.lnk"}){
            string path=Path.Combine(programs,name);
            dynamic link=shell.CreateShortcut(path);
            if(File.Exists(path)){
                if((string)link.Description!=MenuDescription)continue;
                if(HasStartup(path)&&(string)link.Arguments=="--open")return true;
            }
            link.TargetPath=Application.ExecutablePath;
            link.Arguments="--open";
            link.WorkingDirectory=Application.StartupPath;
            link.IconLocation=Application.ExecutablePath+",0";
            link.Description=MenuDescription;
            link.Save();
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
        link.Description="Start Beacon in the system tray";
        link.Save();
        if(!HasStartup(path))throw new IOException("Windows could not save the shortcut.");
    }
    static void RunBeacon(bool hidden){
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
