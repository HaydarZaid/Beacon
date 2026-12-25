using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Windows.Forms;
using System.Diagnostics;

partial class Beacon{
    readonly Color dark=Glass.Ink(false),accent=Glass.Rgb(0x005dbe),muted=Glass.Tone(false),mint=Glass.Rgb(0x10723d);
    readonly Panel board=new Canvas();
    int page,count;
    bool demoMode;
    Label info,discovery,counter;
    Button connect,btButton;
    ComboBox phones;
    readonly Timer poll=new Timer{Interval=2000};
    static readonly string prefs=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"BeaconMessages","easy-mode.txt");
    Label Txt(Control parent,string text,int x,int y,int width,int height,int size,Color c,bool bold=false){
        Label l=new Label{Text=text,Bounds=new Rectangle(x,y,width,height),ForeColor=c,Font=new Font("Segoe UI",size,bold?FontStyle.Bold:FontStyle.Regular,GraphicsUnit.Pixel),UseMnemonic=false,AutoEllipsis=true};
        l.ForeColor=Ink(c);parent.Controls.Add(l);return l;
    }
    Button Btn(Control owner,string text,int x,int y,int w,Action action,bool fill=false){
        Button b=new FrostButton{Primary=fill,Night=cfg.Night,Text=text,Bounds=new Rectangle(x,y,w,44),Font=new Font("Segoe UI",15,FontStyle.Bold,GraphicsUnit.Pixel),FlatStyle=FlatStyle.Flat,BackColor=Color.Transparent,ForeColor=fill?Color.White:accent,Cursor=Cursors.Hand};
        b.FlatAppearance.BorderSize=fill?0:1;b.FlatAppearance.BorderColor=Color.FromArgb(214,219,239);
        b.Click+=delegate{action();};PaintTheme(b);owner.Controls.Add(b);return b;
    }
    void Setup(bool demo){
        demoMode=demo;DoubleBuffered=true;BackgroundImageLayout=ImageLayout.None;AutoScaleMode=AutoScaleMode.None;
        Text="Beacon   |   iPhone alerts";Icon=Icon.ExtractAssociatedIcon(Application.ExecutablePath);
        Font=new Font("Segoe UI",16,FontStyle.Regular,GraphicsUnit.Pixel);
        ClientSize=new Size(834,609);BackColor=Color.White;StartPosition=FormStartPosition.CenterScreen;
        FormBorderStyle=FormBorderStyle.FixedSingle;MaximizeBox=false;
        Controls.Add(new PictureBox{Bounds=new Rectangle(21,9,57,57),Image=Art(),SizeMode=PictureBoxSizeMode.Zoom});Txt(this,"Beacon",81,10,170,36,25,dark,true);
        Btn(this,"Tutorials",334,17,114,()=>Watch(0));Btn(this,"Test alert",456,17,116,DemoAlert);
        Btn(this,"Sound",580,17,100,SoundDialog);Btn(this,"Settings",688,17,118,Options,true);
        status.Bounds=new Rectangle(83,43,230,23);status.Font=new Font("Segoe UI Semibold",13,GraphicsUnit.Pixel);status.TextAlign=ContentAlignment.MiddleLeft;status.ForeColor=mint;Controls.Add(status);
        board.Bounds=new Rectangle(0,125,834,484);board.BackColor=Color.FromArgb(244,246,253);Controls.Add(board);
        InitStats();poll.Tick+=delegate{TickMode();};
        Clear(-1,"Starting up");
    }
    void Clear(int id,string state){
        page=id;status.Text=state;
        while(board.Controls.Count>0)board.Controls[0].Dispose();
        info=discovery=counter=null;
    }
    Panel Card(int x,int y,int w,int h){
        var p=new FrostPanel{Bounds=new Rectangle(x,y,w,h),Night=cfg.Night};PaintTheme(p);board.Controls.Add(p);return p;
    }
    void Home(){
        Scan();
    }
    void Choices(string result,bool available){
        Clear(0,available?"Bluetooth is on":"Choose how to connect");
        Txt(board,"Where will your iPhone be?",31,24,770,53,32,dark,true);
        Txt(board,"Pick one connection. You can switch later from the tray.",34,80,750,36,18,muted);
        var left=Card(34,132,373,285);var right=Card(425,132,373,285);
        ((FrostPanel)left).Symbol="\uE702";((FrostPanel)right).Symbol="\uE753";
        Txt(left,"NEARBY    /    BLUETOOTH",22,20,324,27,15,mint,true);
        Txt(left,"At my desk",21,56,327,48,27,dark,true);
        Txt(left,"Pair once. Allow notifications. No phone app, account or Shortcut needed.",22,109,325,79,17,muted);
        btButton=Btn(left,"Use Bluetooth",22,215,326,()=>Nearby(""),available);
        Txt(right,"NO BLUETOOTH REQUIRED",22,20,324,27,15,accent,true);
        Txt(right,"Away from my PC",21,56,328,48,27,dark,true);
        Txt(right,"Follow the video guide to set up one automation in Shortcuts and sync it with iCloud Drive.",22,109,320,98,17,muted);
        Btn(right,"Use iCloud Drive",22,215,326,BeginCloudSetup,!available);
        discovery=Txt(board,"",34,435,631,45,15,muted);
        Btn(board,"Check again",668,426,130,Home);
        discovery.Text=result;
    }
    void Header(string tag,string title){
        Txt(board,tag,33,20,780,28,15,accent,true);
        Txt(board,title,31,53,779,58,30,dark,true);
    }
    void Nearby(string saved){
        Disconnect();Clear(1,"Bluetooth");Header("NEARBY    /    ENCRYPTED BLUETOOTH","Connect your iPhone");
        var card=Card(34,120,763,267);
        Txt(card,"1   Pair your iPhone with Windows",23,17,450,35,19,dark,true);
        Btn(card,"Bluetooth settings",529,12,210,()=>Open("ms-settings:bluetooth"));
        Txt(card,"On iPhone, leave Settings > Bluetooth open. In Windows, select Add device > Bluetooth and confirm the matching codes. Already paired? Skip to step 2.",24,64,707,61,16,muted);
        Txt(card,"2   Select your phone and tap Allow on the iPhone",23,130,714,35,19,dark,true);
        phones=new ComboBox{Bounds=new Rectangle(26,181,430,42),DropDownStyle=ComboBoxStyle.DropDownList,Font=new Font("Segoe UI",18,FontStyle.Regular,GraphicsUnit.Pixel),DisplayMember="Name"};
        card.Controls.Add(phones);
        connect=Btn(card,"Connect",500,173,236,()=>ConnectSelected(),true);connect.Enabled=false;
        info=Txt(card,"Checking Bluetooth...",24,224,713,40,15,muted);
        Btn(board,"Back",34,411,115,Home);
        Btn(board,"Troubleshoot",164,411,175,BtHelp);
        Btn(board,"Use iCloud instead",566,411,231,BeginCloudSetup);
        wanted=saved;lastAttempt=DateTime.MinValue;
        if(!demoMode){poll.Start();Discover();}
    }
    void BtHelp(){
        MessageBox.Show(this,"Turn Bluetooth on and keep the phone nearby. On iPhone open Settings > Bluetooth > ⓘ beside this PC and enable Share System Notifications if available. Allow Messages notifications. iOS may hide previews while locked.\n\nIf Windows cannot see the phone, check the adapter supports Bluetooth Low Energy. Some phones or drivers do not expose Apple's notification service. Try the iCloud option instead.","Bluetooth help");
    }
    void Open(string address){try{Process.Start(address);}catch(Exception){MessageBox.Show("Could not open this link. Use Settings or your browser.");}}
    bool introducedCloud;
    void BeginCloudSetup(){
        Disconnect();CloudGuide(0);
        string file=Local("icloud-intro-seen.txt");
        if(introducedCloud||(!demoMode&&File.Exists(file)))return;
        Watch(0,true);
        introducedCloud=true;
        if(!demoMode)try{File.WriteAllText(file,"1");}catch(IOException){}catch(UnauthorizedAccessException){}
    }
    void CloudGuide(int n){
        Clear(2,"iCloud Drive");
        string[] titles={"Check your privacy settings","Choose who can reach you","Build the preview","Save the latest alert"};
        string[] lines={
            "Sign in to iCloud for Windows with the Apple Account on your iPhone. Turn on iCloud Drive.",
            "On your iPhone open Shortcuts > Automation > + > Message. In Sender, select everyone you want in this one rule. Choose Run Immediately, then Next and a blank automation.",
            "Add the Text action. Insert Shortcut Input and tap the variable to choose Sender. On the next line, insert Shortcut Input again and choose Content or Message Content.",
            "Add Save File after Text. Turn off Ask Where to Save. Choose iCloud Drive > Shortcuts, enter Beacon.txt in Subpath and enable Overwrite If File Exists. Save the automation."};
        string[] hints={
            "Beacon.txt keeps the latest preview as readable text on your signed-in devices. Review your iCloud privacy settings before continuing.",
            "With senders selected, leave Message Contains empty. The space filter shown in the video skips one-word messages.",
            "Use the blue variables, not typed names. The first line becomes the banner title. The remaining lines are the message. iOS may supply a number instead of a name.",
            "Choose Start watching before a selected person texts you. If the file is elsewhere, choose it from the next screen. Sync can take time and rapid updates can overwrite each other."};
        Header("ICLOUD DRIVE   /   "+(n+1)+" OF 4",titles[n]);
        var box=Card(34,118,764,272);
        Txt(box,lines[n],23,19,707,99,19,dark);
        Txt(box,hints[n],23,111,710,96,17,muted);
        if(n==0){
            Btn(box,"Get iCloud for Windows",23,214,249,()=>Open("https://apps.microsoft.com/detail/9pktq5699m62"));
            Btn(box,"How encryption works",286,214,243,()=>Open("https://support.apple.com/en-us/102651"));
        }
        if(n==2)Txt(box,"[ Sender ]\n[ Content ]",23,205,420,65,18,accent,true);
        Btn(board,"Back",34,410,123,()=>{if(n==0)Home();else CloudGuide(n-1);});
        Btn(board,"Watch this step",176,410,195,()=>Watch(Math.Max(0,n-1),true));Btn(board,n==3?"Start watching":n==0?"I understand • Continue":"Continue",525,410,272,()=>{if(n==3)Cloud("");else CloudGuide(n+1);},true);
    }
    void Dashboard(bool bt){
        Clear(bt?3:4,bt?"Bluetooth connected":"iCloud Drive");
        Inbox(bt);
        Btn(board,"Change connection",34,406,202,Home);
        if(!bt){
            Btn(board,"Choose Beacon.txt",248,397,207,ChooseFile);
            var locate=Btn(board,"Find it",298,447,107,FindFile);
            locate.Height=29;locate.Font=new Font("Segoe UI",13,FontStyle.Bold,GraphicsUnit.Pixel);
            locate.AccessibleDescription="Show the watched file in File Explorer";
        }
        else Btn(board,"Sharing settings",248,406,207,BtHelp);
        Btn(board,"Keep in tray",560,406,237,Hide,true);
    }
    void UpdateCount(){if(counter!=null)counter.Text=count+" message"+(count==1?"":"s")+" this session";}
    void Alert(string name,string text){Remember(name,text);count++;UpdateCount();Receive(new Notice{Log=Track(0),Name=name,Text=text});}
}
