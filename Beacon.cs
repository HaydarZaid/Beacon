using System;
using System.Drawing;
using System.Windows.Forms;
using System.Net;
using System.IO;
using System.Threading;
using System.Web.Script.Serialization;
using System.Collections.Generic;

partial class Beacon : GlassWindow {
    readonly NotifyIcon tray = new NotifyIcon();
    readonly Label status = new Label();
    volatile bool stopped;

    readonly MenuItem ack=new MenuItem();
    readonly MenuItem repeat=new MenuItem("Remind later after");
    int minutes=5;
    readonly string preference=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"BeaconMessages","delay.txt");
    public Beacon(bool demo=false):base(true){
        if(!demo)Directory.CreateDirectory(Path.GetDirectoryName(preference));
        if(!demo)Restore();Setup(demo);InitUpdates();PaintTheme(this);
        VisibleChanged+=delegate{if(!Visible)slide.Finish();};
        if(demo)return;
        tray.Icon=Icon; tray.Text="Beacon"; tray.Visible=true;
        tray.DoubleClick+=delegate {Reveal();};
        InitAlerts();
        tray.ContextMenu=new ContextMenu(new MenuItem[] {
            unseen,ack,laterItem,keyStatus,repeat,
            new MenuItem("Settings",delegate {Reveal();Options();}),new MenuItem("Sound and clip...",delegate {Reveal();SoundDialog();}),
            new MenuItem("Change connection",delegate {Reveal();Tab(false);Home();}),
            new MenuItem("Video tutorials",delegate {Reveal();Watch(0);}),updateMenu,
            new MenuItem("Test banner",delegate {DemoAlert();}),
new MenuItem("Open Beacon",delegate {Reveal();}),
            new MenuItem("Exit",delegate {if(installing){Reveal();ShowUpdates();return;}stopped=true;Close();})
        });
        FormClosing+=delegate(object sender,FormClosingEventArgs e) {
            if(!stopped && e.CloseReason==CloseReason.UserClosing){e.Cancel=true;Hide();}
            else {stopped=true;Disconnect();pending.Clear();SyncActions();scheduler.Stop();writeTask.Wait();StopAudio();toast.Dispose();tray.Dispose();}
        };
        Shown+=delegate {StartConnection();};
    }
    void Reveal(){WindowState=FormWindowState.Normal;Show();Activate();Repair();}
    protected override void OnActivated(EventArgs e){base.OnActivated(e);Repair();}
    protected override void OnResize(EventArgs e){base.OnResize(e);if(WindowState==FormWindowState.Normal)Repair();}
    void Repair(){
        if(!IsHandleCreated||IsDisposed||stopped||!Visible||stats==null)return;
        if(!Controls.Contains(board))return;
        board.Visible=!analytics;stats.Visible=analytics;
        PerformLayout();Invalidate(true);
    }

    [STAThread] static int Main(string[] args){
        if(args.Length>0 && args[0]=="--test"){
            Application.EnableVisualStyles();
            if(!StatsTest()||!GuideTest()||!IPhoneLink.Check())return 5;
            if(!FrostButton.RepaintTest())return 8;
            if(!BeaconRelease.Test())return 9;
            if(!ValidClip(0,1,1)||!ValidClip(3,33,60)||ValidClip(0,30.01,60)||ValidClip(0,0.5,5)||ValidClip(2,6,5))return 6;
            if(Banner.PositionAt(0)!=0||Banner.PositionAt(320)!=1||Banner.PositionAt(5320)!=1||Banner.PositionAt(5590)!=0)return 7;
            using(var audio=new System.Media.SoundPlayer(typeof(Beacon).Assembly.GetManifestResourceStream("Pop.wav")))audio.Load();
            return 0;
        }
        bool hidden=Array.IndexOf(args,"--tray")>=0;using(var mutex=new Mutex(false,"Local\\BeaconMessagesPublic")){
            Guid id=Guid.Empty;
            bool replacing=args.Length==2&&args[0]=="--updated"&&Guid.TryParseExact(args[1],"N",out id);
            bool owned;try{owned=mutex.WaitOne(replacing?30000:0);}catch(AbandonedMutexException){owned=true;} if(!owned){if(!hidden)try{using(var ev=EventWaitHandle.OpenExisting(@"Local\BeaconMessagesReveal"))ev.Set();}catch(WaitHandleCannotBeOpenedException){MessageBox.Show("Exit the older Beacon from the tray first.");}return 0;}
            try{
                if(replacing)BeaconRelease.RemoveTemp(Application.ExecutablePath+"."+id.ToString("N")+".previous");
                Application.EnableVisualStyles();RunBeacon(hidden);
            }finally{mutex.ReleaseMutex();}
        }
        return 0;
    }
}

