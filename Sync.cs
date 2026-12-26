using System;
using System.Text;
using System.IO;
using System.Threading.Tasks;
using System.Windows.Forms;
using Windows.Devices.Bluetooth;
using Windows.Devices.Enumeration;
using Windows.Devices.Radios;

partial class Beacon {
    string wanted="",cloudPath="";
    IPhoneLink link;
    int generation;
    bool finding,connecting,reading,initial;
    DateTime lastAttempt,started;
    string stamp="",waiting="";
    void SaveMode(string mode,string target){
        if(demoMode)return;
        try{File.WriteAllLines(prefs,new[]{mode,target});}catch(Exception){}
    }
    void ResumeMode(){
        try{
            if(File.Exists(prefs)){
                var args=File.ReadAllLines(prefs);
                if(args.Length==2&&args[0]=="near"&&args[1].Length>0){Nearby(args[1]);return;}
                if(args.Length==2&&args[0]=="cloud"){Cloud(args[1]);return;}
            }
        }catch(Exception){}
        Home();
    }
    void Disconnect(){
        generation++;poll.Stop();finding=connecting=reading=false;
        if(link!=null){link.Dispose();link=null;}
        wanted="";cloudPath="";
    }
    void TickMode(){
        if(page==1)Discover();
        if(page==4)ReadCloud();
    }
    async void Discover(){
        if(finding||connecting||page!=1)return;
        int g=generation;finding=true;
        try{
            var a=await BluetoothAdapter.GetDefaultAsync().AsTask();
            if(g!=generation)return;
            if(a==null||!a.IsLowEnergySupported){info.Text="Turn on Bluetooth LE or connect a compatible USB adapter. Checking again automatically.";connect.Enabled=false;return;}
            var radio=await a.GetRadioAsync().AsTask();
            if(g!=generation)return;
            if(radio!=null&&radio.State==RadioState.Off){info.Text="Turn on Bluetooth in Windows settings.";connect.Enabled=false;return;}
            var list=await DeviceInformation.FindAllAsync(BluetoothLEDevice.GetDeviceSelectorFromPairingState(true),new string[0],DeviceInformationKind.AssociationEndpoint).AsTask();
            if(g!=generation||phones.DroppedDown||connecting)return;
            var previous=phones.SelectedItem as DeviceInformation;
            string selected=previous==null?wanted:previous.Id;
            phones.BeginUpdate();phones.Items.Clear();int preferred=-1;
            foreach(var item in list){
                if(!item.Pairing.IsPaired||String.IsNullOrWhiteSpace(item.Name))continue;
                int index=phones.Items.Add(item);
                if(item.Id==selected)preferred=index;
                else if(preferred==-1&&item.Name.IndexOf("iPhone",StringComparison.OrdinalIgnoreCase)>=0)preferred=index;
            }
            phones.SelectedIndex=preferred;phones.EndUpdate();
            connect.Enabled=phones.Items.Count>0;
            if(phones.Items.Count==0)info.Text="No paired devices yet. Open Bluetooth settings above.";
            else if(lastAttempt==DateTime.MinValue)info.Text="Choose only your iPhone. This list can include other paired devices.";
            var choice=phones.SelectedItem as DeviceInformation;
            if(choice!=null&&choice.Id==wanted&&DateTime.UtcNow-lastAttempt>TimeSpan.FromSeconds(15))ConnectSelected();
        }catch(Exception){if(g==generation)info.Text="Windows cannot access Bluetooth. Check your settings or try iCloud.";}
        finally{if(g==generation)finding=false;}
    }
    async void ConnectSelected(){
        if(connecting||page!=1)return;
        var item=phones.SelectedItem as DeviceInformation;
        if(item==null){phones.DroppedDown=true;return;}
        int g=generation;connecting=true;lastAttempt=DateTime.UtcNow;
        connect.Enabled=phones.Enabled=false;
        info.Text="Connecting… Approve notification sharing on your iPhone.";
        var candidate=new IPhoneLink();link=candidate;
        candidate.Message=(sender,body)=>OnUI(delegate{if(candidate==link)Alert(sender,body);});
        candidate.Lost=()=>OnUI(delegate{
            if(candidate!=link)return;
            if(page==3){Nearby(item.Id);lastAttempt=DateTime.UtcNow;info.Text="Phone disconnected. Beacon will try again while it is nearby.";}
        });
        try{
            var attempt=candidate.Connect(item.Id);
            if(await Task.WhenAny(attempt,Task.Delay(35000))!=attempt){
                WatchLate(attempt);throw new TimeoutException();
            }
            await attempt;
            if(g!=generation)return;
            if(!candidate.Connected)throw new InvalidOperationException();
            poll.Stop();SaveMode("near",item.Id);Dashboard(true);
        }catch(Exception){
            if(g!=generation)return;
            candidate.Dispose();link=null;
            info.Text="Could not connect. Check Share System Notifications on iPhone and retry.";
        }finally{if(g==generation){connecting=false;if(page==1)connect.Enabled=phones.Enabled=true;}}
    }
    static async void WatchLate(Task t){try{await t;}catch(Exception){}}
    void OnUI(Action act){if(!stopped&&IsHandleCreated)try{BeginInvoke(act);}catch(InvalidOperationException){}}
    string SavedFile(){
        if(!demoMode)try{
            string remembered=File.ReadAllText(Local("last-cloud-path.txt"));
            if(Path.IsPathRooted(remembered))return remembered;
        }catch(Exception){}
        return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),"iCloudDrive","Shortcuts","Beacon.txt");
    }
    string PickerFolder(){
        foreach(string p in new[]{cloudPath,SavedFile()}){
            if(String.IsNullOrEmpty(p))continue;
            var folder=Path.GetDirectoryName(p);
            if(Directory.Exists(folder))return folder;
        }
        return Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
    }
    void FindFile(){
        try{
            string path=cloudPath;
            if(!File.Exists(path)&&File.Exists(path+".txt"))path+=".txt";
            if(File.Exists(path))System.Diagnostics.Process.Start("explorer.exe","/select,\""+path+"\"");
            else if(Directory.Exists(Path.GetDirectoryName(path)))System.Diagnostics.Process.Start("explorer.exe","\""+Path.GetDirectoryName(path)+"\"");
            else ChooseFile();
        }catch(Exception){MessageBox.Show(this,"Couldn't open File Explorer. Use Choose Beacon.txt to select the synced file.");}
    }
    void ChooseFile(){
        string file=PickCloudFile(this);
        if(file!=null)Cloud(file);
    }
    string PickCloudFile(IWin32Window owner){
        using(var dlg=new OpenFileDialog{Title="Choose your synced Beacon.txt",InitialDirectory=PickerFolder(),RestoreDirectory=true,Filter="Beacon messages|Beacon.txt;Beacon.txt.txt",CheckFileExists=true}){
            return dlg.ShowDialog(owner)==DialogResult.OK?dlg.FileName:null;
        }
    }
    void Cloud(string file){
        Disconnect();Dashboard(false);started=DateTime.UtcNow;
        if(file=="")file=SavedFile();
        if(!demoMode)try{WriteLocal("last-cloud-path.txt",Encoding.UTF8.GetBytes(file));}catch(Exception){MessageBox.Show("Beacon could not remember this file location.");}
        cloudPath=file;stamp=waiting="";initial=true;
        SaveMode("cloud",file);if(!demoMode){poll.Start();ReadCloud();}
    }
    static Notice Decode(string data){
        if(String.IsNullOrWhiteSpace(data))return null;
        string[] lines=data.TrimStart('\uFEFF').Replace("\r\n","\n").Replace('\r','\n').Split(new[]{'\n'},2);
        if(lines.Length<2)return null;
        string name=Clean(lines[0],90),body=Clean(lines[1],500);
        return new Notice{Name=name.Length>0?name:"Messages",Text=body.Length>0?body:"New message"};
    }
    static string Clean(string value,int max){
        string s=System.Text.RegularExpressions.Regex.Replace(value,@"[\p{Cc}\p{Cf}]+"," ").Trim();
        return s.Length>max?s.Substring(0,max):s;
    }
    class Snapshot {public string Key,Raw; public DateTime Time; }
    static Snapshot SnapshotOf(string path,string old,string candidate){
        var f=new FileInfo(path);
        if(!f.Exists){if(!path.EndsWith(".txt.txt",StringComparison.OrdinalIgnoreCase))f=new FileInfo(path+".txt");if(!f.Exists)return null;}
        if(f.Length>131072)throw new InvalidDataException();
        var s=new Snapshot{Key=f.LastWriteTimeUtc.Ticks+"-"+f.Length,Time=f.LastWriteTimeUtc};
        if(s.Key==old||s.Key!=candidate)return s;
        using(var stream=new FileStream(f.FullName,FileMode.Open,FileAccess.Read,FileShare.Read|FileShare.Delete)){
            using(var reader=new StreamReader(stream,Encoding.UTF8,true)){var buf=new char[4096];int n=reader.ReadBlock(buf,0,buf.Length);s.Raw=new string(buf,0,n);}
        }
        return s;
    }
    async void ReadCloud(){
        if(page!=4||reading)return;
        int g=generation;reading=true;
        try{
            string p=cloudPath,old=stamp,candidate=waiting;
            Snapshot s=await Task.Run(()=>SnapshotOf(p,old,candidate));
            if(g!=generation)return;
            if(s==null){initial=false;waiting="";info.Text="Waiting for Beacon.txt. If it already exists, click Choose Beacon.txt.";status.Text="Waiting for a file";return;}
            if(s.Key==stamp){if(status.Text=="Waiting for a file"){status.Text="Watching iCloud Drive";info.Text="Waiting for the next message.";}return;}
            if(s.Key!=waiting){waiting=s.Key;return;}
            var notice=Decode(s.Raw);
            if(notice==null){info.Text="Use two lines in the Text action. Put Sender first and Content below it.";return;}
            bool display=!initial||s.Time>started;
            stamp=s.Key;initial=false;status.Text="Watching iCloud Drive";
            info.Text=display?"Last update at "+DateTime.Now.ToShortTimeString():"Ready. Waiting for the next message. Existing previews are skipped.";
            if(display)Alert(notice.Name,notice.Text);
        }catch(Exception){if(g==generation)info.Text="Cannot read Beacon.txt. Check that iCloud Drive is signed in and the file is downloaded.";}
        finally{if(g==generation)reading=false;}
    }
    static bool GuideTest(){
        using(var f=new Beacon(true)){
            f.Home();if(f.page!=-1)return false;
            foreach(string radio in new[]{"on","off","missing","unknown"}){
                f.ScanResult(radio);
                if(f.page!=0||!f.btButton.Enabled||f.discovery.Text.Length<10)return false;
            }
            f.Nearby("");
            using(var lessons=new Lessons(f)){
                if(!lessons.SetupTest())return false;
            }
            f.Cloud("sample");f.Alert("Test","Message");f.Resolve(true);f.CheckDue(DateTime.UtcNow.AddMinutes(6));
            if(f.pending.Count!=1)return false;f.Resolve(false);
            f.Dashboard(true);f.Home();
            var m=Decode("Alex\r\nLunch? 🍜\r\nToday");
            return m!=null&&m.Name=="Alex"&&m.Text=="Lunch? 🍜 Today"&&Decode("missing")==null;
        }
    }
}




