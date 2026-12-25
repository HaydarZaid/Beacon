using System;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Net;
using System.Reflection;
using System.Security.Cryptography;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Web.Script.Serialization;
using System.Windows.Forms;

[assembly: AssemblyVersion("1.6.0.0")]

static class BeaconRelease {
    internal const string Releases="https://github.com/HaydarZaid/Beacon/releases/";
    const string Latest="https://api.github.com/repos/HaydarZaid/Beacon/releases/latest";
    internal static readonly Version Current=new Version(typeof(Beacon).Assembly.GetName().Version.ToString(3));
    internal sealed class Asset {
        public string name,state,digest,browser_download_url;
        public long size;
    }
    internal sealed class Metadata {
        public bool draft,prerelease;
        public string tag_name;
        public Asset[] assets;
    }
    internal static Asset Select(Metadata release,Version current,out Version version){
        version=null;
        if(release==null||release.draft||release.prerelease||
           !Regex.IsMatch(release.tag_name??"",@"\Av[0-9]+\.[0-9]+\.[0-9]+\z")||
           !Version.TryParse(release.tag_name.Substring(1),out version))
            throw new InvalidDataException("Unexpected release tag.");
        if(version<=current)return null;
        foreach(var asset in release.assets??new Asset[0]){
            if(asset==null||asset.name!="Beacon.exe"||asset.state!="uploaded")continue;
            if(asset.browser_download_url==Releases+"download/"+release.tag_name+"/Beacon.exe"&&
               asset.size>0&&asset.size<=150L*1024*1024&&
               Regex.IsMatch(asset.digest??"",@"\Asha256:[a-fA-F0-9]{64}\z"))return asset;
        }
        throw new InvalidDataException("No verifiable release file.");
    }
    static HttpWebResponse Request(string url,bool download){
        // The Framework compiler can default to legacy protocols without an app.config.
        ServicePointManager.SecurityProtocol=SecurityProtocolType.Tls12;
        var uri=new Uri(url);
        for(int i=0;i<4;i++){
            var req=(HttpWebRequest)WebRequest.Create(uri);
            req.UserAgent="Beacon-Windows/"+Current;
            req.Accept=download?"application/octet-stream":"application/vnd.github+json";
            req.Timeout=15000;req.ReadWriteTimeout=30000;req.AllowAutoRedirect=false;
            req.CachePolicy=new System.Net.Cache.RequestCachePolicy(System.Net.Cache.RequestCacheLevel.NoCacheNoStore);
            var response=(HttpWebResponse)req.GetResponse();
            if(response.StatusCode==HttpStatusCode.OK)return response;
            using(response){
                Uri next;
                if(!download||!Uri.TryCreate(response.Headers["Location"],UriKind.Absolute,out next)||
                   next.Scheme!="https"||!next.IsDefaultPort||next.UserInfo.Length!=0||
                   (next.Host!="release-assets.githubusercontent.com"&&next.Host!="objects.githubusercontent.com"))
                    throw new InvalidDataException("Unexpected redirect.");
                uri=next;
            }
        }
        throw new InvalidDataException("Too many redirects.");
    }
    internal static Metadata Fetch(){
        using(var response=Request(Latest,false))
        using(var reader=new StreamReader(response.GetResponseStream())){
            var json=new char[1024*1024];
            int count=reader.ReadBlock(json,0,json.Length);
            if(count==json.Length)throw new InvalidDataException();
            return new JavaScriptSerializer().Deserialize<Metadata>(new string(json,0,count));
        }
    }
    internal static void Verify(string path,Asset asset){
        using(var stream=File.OpenRead(path))
        using(var sha=SHA256.Create()){
            if(stream.Length!=asset.size)throw new InvalidDataException("Incomplete download.");
            var actual="sha256:"+BitConverter.ToString(sha.ComputeHash(stream)).Replace("-","");
            if(!string.Equals(actual,asset.digest,StringComparison.OrdinalIgnoreCase))
                throw new InvalidDataException("Download did not match GitHub.");
        }
    }
    internal static void Download(Asset asset,string stage,IProgress<int> progress,System.Threading.CancellationToken cancel=default(System.Threading.CancellationToken)){
        using(var response=Request(asset.browser_download_url,true))
        using(cancel.Register(response.Close))
        using(var stream=response.GetResponseStream())
        using(var file=new FileStream(stage,FileMode.CreateNew,FileAccess.Write,FileShare.None)){
            byte[] buffer=new byte[65536];int n,last=-1;
            while((n=stream.Read(buffer,0,buffer.Length))>0){
                cancel.ThrowIfCancellationRequested();
                if(file.Position+n>asset.size)throw new InvalidDataException();
                file.Write(buffer,0,n);
                int percent=(int)(file.Position*100/asset.size);
                if(percent!=last){progress.Report(percent);last=percent;}
            }
        }
        cancel.ThrowIfCancellationRequested();
        Verify(stage,asset);
    }
    internal static void Install(string target,string stage,Asset asset,Action<string> restart){
        var id=Guid.NewGuid().ToString("N");
        var backup=target+"."+id+".previous";
        Verify(stage,asset);
        File.Replace(stage,target,backup);
        try{
            Verify(target,asset);
            restart(id);
        }catch{
            File.Replace(backup,target,null);
            throw;
        }
    }
    internal static void Restart(string id){
        var start=new ProcessStartInfo(Application.ExecutablePath,"--updated "+id){
            WorkingDirectory=Application.StartupPath,UseShellExecute=true
        };
        using(var child=Process.Start(start)){
            if(child==null||child.WaitForExit(500))throw new IOException("Cannot launch the update.");
        }
    }
    internal static void RemoveTemp(string path){
        try{File.Delete(path);}catch(IOException){}catch(UnauthorizedAccessException){}
    }
    internal static bool Test(){
        Version v;
        var file=new Asset{name="Beacon.exe",state="uploaded",size=10,digest="sha256:"+new string('a',64),
            browser_download_url=Releases+"download/v1.10.0/Beacon.exe"};
        var release=new Metadata{tag_name="v1.10.0",draft=false,assets=new[]{file}};
        var older=new Version(1,9,0);
        if(Select(release,older,out v)!=file||Select(release,new Version(1,10,0),out v)!=null||
            Select(release,new Version(2,0,0),out v)!=null)return false;
        release.prerelease=true;
        try{Select(release,older,out v);return false;}catch(InvalidDataException){}
        release.prerelease=false;file.digest=null;
        try{Select(release,older,out v);return false;}catch(InvalidDataException){}
        file.digest="sha256:"+new string('b',64);file.browser_download_url="https://example.org/Beacon.exe";
        try{Select(release,older,out v);return false;}catch(InvalidDataException){}
        return true;
    }
}

partial class Beacon {
    readonly Timer updateClock=new Timer{Interval=24*60*60*1000};
    readonly MenuItem updateMenu=new MenuItem("Check for updates...");
    FrostButton updateButton;
    GlassWindow updateWindow;
    Label updateMessage;
    Button updateAction;
    BeaconRelease.Asset candidate;
    Version offered;
    bool checking,installing,automatic;
    System.Threading.CancellationTokenSource downloadCancel;
    string updateStatus="Check GitHub for a new version.";
    void InitUpdates(){
        updateButton=(FrostButton)Btn(this,"Updates",634,79,172,ShowUpdates);
        updateMenu.Click+=delegate{Reveal();ShowUpdates();};
        tray.BalloonTipClicked+=delegate{if(candidate!=null&&!stopped){Reveal();ShowUpdates();}};
        automatic=demoMode||!File.Exists(Local("updates.off"));
        updateClock.Tick+=delegate{CheckRelease();};
        Disposed+=delegate{updateClock.Dispose();};
    }
    void StartUpdates(){
        if(automatic&&!demoMode){updateClock.Start();CheckRelease();}
    }
    void UpdateDisplay(){
        if(stopped||IsDisposed)return;
        updateButton.Text=candidate==null?"Updates":"Update to "+offered;
        updateButton.Primary=candidate!=null;
        updateButton.Invalidate();
        updateMenu.Text=candidate==null?"Check for updates...":"Update to "+offered+"...";
        if(updateWindow==null||updateWindow.IsDisposed)return;
        updateMessage.Text=updateStatus;
        updateAction.Enabled=!checking&&(!installing||(downloadCancel!=null&&!downloadCancel.IsCancellationRequested));
        updateAction.Text=installing?"Cancel download":checking?"Checking…":candidate==null?"Check now":"Update & restart";
    }
    async void CheckRelease(){
        if(checking||installing||stopped||demoMode)return;
        checking=true;updateStatus="Checking GitHub…";UpdateDisplay();
        try{
            var release=await Task.Run(()=>BeaconRelease.Fetch());
            if(stopped||IsDisposed)return;
            bool notify=candidate==null||release.tag_name!="v"+offered;
            candidate=BeaconRelease.Select(release,BeaconRelease.Current,out offered);
            updateStatus=candidate==null?"You’re up to date.":"Beacon "+offered+" is available. The app will restart after the download.";
            if(notify&&candidate!=null&&updateWindow==null)
                tray.ShowBalloonTip(6000,"Beacon "+offered+" is available","Open Beacon and select Update to install it.",ToolTipIcon.Info);
        }catch(Exception){
            candidate=null;updateStatus="Couldn’t check GitHub. Try again later or open Releases.";
        }finally{checking=false;UpdateDisplay();}
    }
    void ShowUpdates(){
        if(updateWindow!=null){updateWindow.Activate();return;}
        var window=Dialog("Beacon   /   Updates",492,302);
        updateWindow=window;
        Txt(window,"Updates",24,14,368,40,25,dark,true);
        Txt(window,"Installed   ·   Beacon "+BeaconRelease.Current,26,61,436,25,15,muted);
        updateMessage=Txt(window,"",25,91,441,62,17,dark,true);
        var toggle=new FrostSwitch{Text="Check GitHub on startup and daily",Checked=automatic,Bounds=new Rectangle(26,165,436,32)};
        window.Controls.Add(toggle);
        toggle.CheckedChanged+=delegate{
            if(automatic==toggle.Checked)return;
            try{
                if(!demoMode){
                    if(toggle.Checked)File.Delete(Local("updates.off"));
                    else File.WriteAllText(Local("updates.off"),"off");
                }
                automatic=toggle.Checked;updateClock.Enabled=automatic&&!demoMode;
            }catch(Exception){toggle.Checked=automatic;MessageBox.Show(window,"Could not save the update preference.");}
        };
        Btn(window,"Releases",24,231,141,()=>Open(BeaconRelease.Releases+"latest"));
        updateAction=Btn(window,"Check now",260,231,207,delegate{
            if(installing){CancelDownload();return;}
            if(candidate==null)CheckRelease();else InstallRelease();
        },true);
        window.FormClosing+=delegate(object sender,FormClosingEventArgs e){
            if(installing&&e.CloseReason==CloseReason.UserClosing){e.Cancel=true;CancelDownload();}
        };
        window.FormClosed+=delegate{updateWindow=null;};
        window.FinishHeader(470,15);PaintTheme(window);UpdateDisplay();
        window.Show(this);
        if(!checking&&candidate==null)CheckRelease();
    }
    void CancelDownload(){
        if(downloadCancel==null)return;
        downloadCancel.Cancel();
        updateStatus="Cancelling the download…";UpdateDisplay();
    }
    async void InstallRelease(){
        if(installing||checking||candidate==null||demoMode)return;
        string exe=Application.ExecutablePath;
        string stage=exe+"."+Guid.NewGuid().ToString("N")+".download";
        downloadCancel=new System.Threading.CancellationTokenSource();
        var cancel=downloadCancel.Token;
        installing=true;updateStatus="Starting download…";UpdateDisplay();
        try{
            var progress=new Progress<int>(p=>{
                if(!installing||stopped||cancel.IsCancellationRequested)return;
                updateStatus=p==100?"Verifying download…":"Downloading Beacon "+offered+"   ·   "+p+"%";
                UpdateDisplay();
            });
            await Task.Run(()=>BeaconRelease.Download(candidate,stage,progress,cancel));
            cancel.ThrowIfCancellationRequested();
            if(stopped||IsDisposed)return;
            if((pending.Count+snoozed.Count>0||(!cfg.Save&&messages.Count>0))&&
               MessageBox.Show(updateWindow,"Restarting clears pending alerts, snoozed reminders and any unsaved message history. Restart now?",
                   "Update Beacon",MessageBoxButtons.YesNo,MessageBoxIcon.Warning,MessageBoxDefaultButton.Button2)!=DialogResult.Yes){
                updateStatus="Update postponed. You can try again anytime.";return;
            }
            BeaconRelease.Install(exe,stage,candidate,BeaconRelease.Restart);
            stopped=true;installing=false;updateWindow.Close();Close();
        }catch(InvalidDataException){updateStatus="Download verification failed. Try again or open Releases.";}
        catch(UnauthorizedAccessException){updateStatus="This folder is read-only. Open Releases to download manually.";}
        catch(Exception){updateStatus="Couldn’t install the update. Try again or open Releases.";}
        finally{
            if(cancel.IsCancellationRequested)updateStatus="Download cancelled. You can try again anytime.";
            downloadCancel.Dispose();downloadCancel=null;
            BeaconRelease.RemoveTemp(stage);installing=false;UpdateDisplay();
        }
    }
}
