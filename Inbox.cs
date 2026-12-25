using System;
using System.IO;
using System.Drawing;
using System.Text;
using System.Windows.Forms;
using System.Collections.Generic;
using System.Security.Cryptography;
using System.Web.Script.Serialization;

partial class Beacon {
 public class Config {
    public bool Night=true,ClearGlass=true,Private=false,Audio=true,Save=true;
    public int Seconds=5;
    public Keys Read=Keys.F1,Later=Keys.F2;
 }
 public class Entry {public string Sender,Body,Time;}
 Config cfg=new Config();
 List<Entry> messages=new List<Entry>();
 static readonly Color Surface=Glass.Field(true),Soft=Glass.Tone(true);
 Color Ink(Color c){
    if(c==Glass.BlueText||c==mint)return cfg.Night?Glass.BlueText:mint;
    if(c==Soft||c==muted)return cfg.Night?Soft:muted;
    if(c==accent||c==Glass.Blue)return cfg.Night?Glass.Blue:accent;
    return Glass.Ink(cfg.Night);
 }
 double tabPosition;
 Rectangle TabBounds(){
    int stretch=(int)Math.Round(9*Math.Sin(Math.PI*tabPosition));
    int left=33+(int)Math.Round(148*tabPosition);
    return new Rectangle(left-stretch,80,143+stretch*2,42);
 }
 void MoveTab(double position){
    tabPosition=position;
    ((FrostButton)inboxTab).Highlight=((FrostButton)statsTab).Highlight=TabBounds();
    ((FrostButton)inboxTab).Primary=position<.5;
    ((FrostButton)statsTab).Primary=position>=.5;
    Invalidate(new Rectangle(28,75,301,52),true);
 }
 void TabSurface(Graphics g){
    Glass.Pane(g,new Rectangle(28,75,301,52),cfg.Night,26);
    Glass.Pane(g,TabBounds(),cfg.Night,21,true);
 }
 protected override void OnPaint(PaintEventArgs e){
    base.OnPaint(e);
    TabSurface(e.Graphics);
 }
 void PaintTheme(Control c){
    if(c is Form){
        c.BackgroundImageLayout=ImageLayout.None;c.BackgroundImage=Glass.Sky(cfg.Night);
        if(!demoMode)((Form)c).Opacity=cfg.ClearGlass&&!SystemInformation.HighContrast?.94:1;
    }
    if(c is FrostButton)((FrostButton)c).Night=cfg.Night;
    if(c is FrostPanel)((FrostPanel)c).Night=cfg.Night;
    if(c is FrostSwitch)((FrostSwitch)c).Night=cfg.Night;
    if(c is ScanRing)((ScanRing)c).Night=cfg.Night;
    if(c is PageSlide)return;
    if(c is Label||c is Panel||c is PictureBox||c is FrostScroll||c is ScanRing||c is CheckBox||c is FrostButton)c.BackColor=Color.Transparent;
    else c.BackColor=cfg.Night?Surface:Color.White;
    c.ForeColor=Ink(c.ForeColor);
    foreach(Control child in c.Controls)PaintTheme(child);
    c.Invalidate();
 }
 string Local(string name){return Path.Combine(Path.GetDirectoryName(preference),name);}
 static byte[] Encode(List<Entry> items){return ProtectedData.Protect(Encoding.UTF8.GetBytes(new JavaScriptSerializer().Serialize(items)),null,DataProtectionScope.CurrentUser);}
 static List<Entry> DecodeHistory(byte[] b){return new JavaScriptSerializer().Deserialize<List<Entry>>(Encoding.UTF8.GetString(ProtectedData.Unprotect(b,null,DataProtectionScope.CurrentUser)));}
 void Restore(){
    try{
        if(File.Exists(Local("options.json")))cfg=new JavaScriptSerializer().Deserialize<Config>(File.ReadAllText(Local("options.json")))??new Config();
        if(cfg.Seconds<2||cfg.Seconds>60)cfg.Seconds=5;
        if(cfg.Save&&File.Exists(Local("history.bin")))messages=DecodeHistory(File.ReadAllBytes(Local("history.bin")));
    }catch(Exception){MessageBox.Show("Beacon couldn't load local settings or history. New messages will stay in memory until you enable saving.");cfg.Save=false;}
 }
 void WriteLocal(string name,byte[] bytes){
    string path=Local(name);File.WriteAllBytes(path+".tmp",bytes);
    if(File.Exists(path))File.Replace(path+".tmp",path,null);else File.Move(path+".tmp",path);
 }
 void SaveHistory(){
    if(demoMode)return;
    if(!cfg.Save||messages.Count==0){File.Delete(Local("history.bin"));File.Delete(Local("history.bin.tmp"));}
    else WriteLocal("history.bin",Encode(messages));
 }
 void Remember(string name,string text){
    messages.Insert(0,new Entry{Sender=name,Body=text,Time=DateTime.Now.ToString("g")});
    if(messages.Count>250)messages.RemoveAt(250);
    if(cfg.Save)try{SaveHistory();}catch(Exception){cfg.Save=false;MessageBox.Show("History could not be saved. New messages will stay in memory.");}
    RefreshInbox();
 }
 FrostPanel rows;
 TextBox search;
 FrostScroll feedScroll;
 List<Entry> matches=new List<Entry>();
 int selectedRow=-1;
 void RefreshInbox(){
    if(rows==null||rows.IsDisposed)return;
    matches=messages.FindAll(m=>(m.Sender+" "+m.Body).IndexOf(search.Text.Trim(),StringComparison.OrdinalIgnoreCase)>=0);
    selectedRow=-1;
    feedScroll.Value=0;feedScroll.Maximum=Math.Max(3,matches.Count-1);feedScroll.Visible=matches.Count>4;
    rows.Invalidate();
 }
 void OpenRow(){
    if(selectedRow<0||selectedRow>=matches.Count)return;
    var m=matches[selectedRow];
    using(var d=Dialog(m.Sender+"   /   "+m.Time,530,320)){
       Txt(d,d.Text,20,12,440,34,17,dark,true);
       d.Controls.Add(new TextBox{Text=m.Body,Multiline=true,ReadOnly=true,ScrollBars=ScrollBars.Vertical,Bounds=new Rectangle(20,60,490,240),BorderStyle=BorderStyle.None,Font=Font});
       d.FinishHeader(515,11);PaintTheme(d);d.ShowDialog(this);
    }
 }
 void DrawRows(object source,PaintEventArgs e){
    var g=e.Graphics;
    g.SmoothingMode=System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
    if(matches.Count==0){
        Glass.Icon(g,"\uE8BD",382,91,36,Ink(accent));
        TextRenderer.DrawText(g,messages.Count==0?"Your next message will appear here.":"No matching messages",Font,new Rectangle(0,123,764,40),Ink(muted),TextFormatFlags.HorizontalCenter|TextFormatFlags.VerticalCenter);
        return;
    }
    for(int i=0;i<4&&i+feedScroll.Value<matches.Count;i++){
        int k=i+feedScroll.Value,top=6+56*i;var m=matches[k];
        if(selectedRow==k)Glass.Pane(g,new Rectangle(7,top,730,55),cfg.Night,15,false,true);
        if(i>0)using(var p=new Pen(Color.FromArgb(50,Ink(muted))))g.DrawLine(p,75,top,724,top);
        string name=String.IsNullOrWhiteSpace(m.Sender)?"Messages":m.Sender;
        Color[] colors={Glass.Rgb(0x4164dd),Glass.Rgb(0x7355d2),Glass.Rgb(0x087b9b),Glass.Rgb(0x2568b9),Glass.Rgb(0x137c71)};
        var circle=new Rectangle(20,top+9,39,39);
        using(var b=new System.Drawing.Drawing2D.LinearGradientBrush(circle,cfg.Night?Glass.Blue:Glass.Rgb(0x76dbff),cfg.Night?Glass.Rgb(0x4766bd):colors[name[0]%colors.Length],65f))g.FillEllipse(b,circle);
        using(var p=new Pen(Color.FromArgb(115,Color.White)))g.DrawEllipse(p,circle);
        TextRenderer.DrawText(g,System.Globalization.StringInfo.GetNextTextElement(name).ToUpperInvariant(),Font,circle,Color.White,TextFormatFlags.HorizontalCenter|TextFormatFlags.VerticalCenter|TextFormatFlags.NoPrefix);
        LabelAt(g,name,74,top+3,445,16,Ink(dark),true);
        LabelAt(g,m.Body,74,top+26,641,15,Ink(muted));
        TextRenderer.DrawText(g,m.Time,feedScroll.Font,new Rectangle(514,top+6,206,22),Ink(muted),TextFormatFlags.Right|TextFormatFlags.VerticalCenter|TextFormatFlags.NoPadding);
        Glass.Icon(g,"\uE76C",734,top+28,12,Ink(muted));
    }
 }
 void Inbox(bool bt){
    Txt(board,"Inbox",31,8,109,47,30,dark,true);
    counter=Txt(board,"",143,20,285,32,15,muted);UpdateCount();
    Txt(board,"Search",460,20,70,30,15,muted,true);
    var field=(FrostPanel)Card(527,10,272,39);field.Field=true;
    search=new TextBox{Bounds=new Rectangle(39,9,210,23),BorderStyle=BorderStyle.None,AccessibleName="Search messages"};
    field.Controls.Add(search);
    info=Txt(board,bt?"Listening for iPhone notifications.":"Looking for Beacon.txt in iCloud Drive > Shortcuts.",34,53,764,40,15,mint);
    rows=(FrostPanel)Card(30,94,774,236);
    rows.TabStop=true;rows.Cursor=Cursors.Hand;rows.AccessibleName="Message list";rows.AccessibleRole=AccessibleRole.List;
    feedScroll=new FrostScroll{Bounds=new Rectangle(750,17,16,202),Font=new Font("Segoe UI",13,GraphicsUnit.Pixel)};
    rows.Controls.Add(feedScroll);
    feedScroll.ValueChanged+=delegate{rows.Invalidate();};
    rows.Paint+=DrawRows;
    rows.MouseWheel+=delegate(object o,MouseEventArgs ev){feedScroll.Value=Math.Max(0,Math.Min(matches.Count-4,feedScroll.Value-Math.Sign(ev.Delta)*2));};
    rows.MouseDown+=delegate(object o,MouseEventArgs ev){
        rows.Focus();int index=(ev.Y-6)/56+feedScroll.Value;
        selectedRow=ev.Y<6||ev.Y>=230||index>=matches.Count?-1:index;rows.Invalidate();
    };
    rows.MouseClick+=delegate(object o,MouseEventArgs ev){if(ev.X>=720&&ev.Button==MouseButtons.Left)OpenRow();};
    rows.MouseDoubleClick+=delegate(object o,MouseEventArgs ev){if(ev.X<720&&ev.Button==MouseButtons.Left)OpenRow();};
    rows.PreviewKeyDown+=delegate(object o,PreviewKeyDownEventArgs ev){if(ev.KeyCode==Keys.Down||ev.KeyCode==Keys.Up)ev.IsInputKey=true;};
    rows.KeyDown+=delegate(object o,KeyEventArgs ev){
        if(ev.KeyCode==Keys.Enter){OpenRow();return;}
        if(matches.Count==0||(ev.KeyCode!=Keys.Up&&ev.KeyCode!=Keys.Down))return;
        selectedRow=selectedRow<0?feedScroll.Value:Math.Max(0,Math.Min(matches.Count-1,selectedRow+(ev.KeyCode==Keys.Up?-1:1)));
        if(selectedRow<feedScroll.Value)feedScroll.Value=selectedRow;
        if(selectedRow>feedScroll.Value+3)feedScroll.Value=selectedRow-3;
        rows.Invalidate();ev.Handled=true;
    };
    search.TextChanged+=delegate{RefreshInbox();};
    Txt(board,"Double-click to open   ·   Up to 250 previews on this PC",34,350,580,37,15,muted);
    Btn(board,"Clear history",642,344,155,delegate{
      if(MessageBox.Show(this,"Delete local history? Pending alerts and Beacon.txt will remain.","Clear history",MessageBoxButtons.YesNo)==DialogResult.Yes){
        messages.Clear();RefreshInbox();try{SaveHistory();}catch(Exception){MessageBox.Show("Unable to remove saved history.");}
      }
    });
    PaintTheme(board);RefreshInbox();
 }
 GlassWindow Dialog(string title,int width,int height){return new GlassWindow{Text=title,Icon=Icon,Font=Font,ClientSize=new Size(width,height),StartPosition=FormStartPosition.CenterParent};}
 bool Bind(int id,Keys k){
    uint mod=0x4000u;
    if((k&Keys.Control)!=0)mod|=2;if((k&Keys.Alt)!=0)mod|=1;if((k&Keys.Shift)!=0)mod|=4;
    return k!=Keys.None&&RegisterHotKey(Handle,id,mod,(uint)(k&Keys.KeyCode));
 }
 string KeyName(Keys k){return k==Keys.None?"Off":new KeysConverter().ConvertToString(k);}
 TextBox KeyBox(Form d,Keys key,int x){
    var b=new TextBox{ReadOnly=true,Text=KeyName(key),Tag=key,BorderStyle=BorderStyle.None,TextAlign=HorizontalAlignment.Center,Bounds=new Rectangle(x+16,282,192,21),ShortcutsEnabled=false};
    b.KeyDown+=delegate(object o,KeyEventArgs e){
        e.SuppressKeyPress=true;
        if(e.KeyCode==Keys.ControlKey||e.KeyCode==Keys.Menu||e.KeyCode==Keys.ShiftKey)return;
        if(e.KeyCode==Keys.Delete)b.Tag=Keys.None;
        else if(e.Control||e.Alt||(e.KeyCode>=Keys.F1&&e.KeyCode<=Keys.F24))b.Tag=e.KeyData;
        else {System.Media.SystemSounds.Beep.Play();return;}
        b.Text=KeyName((Keys)b.Tag);
    };
    d.Paint+=delegate(object sender,PaintEventArgs e){
        var g=e.Graphics;g.SmoothingMode=System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
        using(var p=Glass.Round(new Rectangle(x,273,224,38),17))
        using(var brush=new SolidBrush(cfg.Night?Surface:Color.White))
        using(var pen=new Pen(Color.FromArgb(125,Ink(accent)))){g.FillPath(brush,p);g.DrawPath(pen,p);}
    };
    d.Controls.Add(b);return b;
 }
 void SwitchSurface(Graphics g){Glass.Frost(g,new Rectangle(14,54,508,146),cfg.Night,Point.Empty,22);}
 CheckBox Switch(Form d,string title,bool val,int y){
    var b=new FrostSwitch{Bounds=new Rectangle(28,y,480,32),Text=title,Checked=val};
    if(y<200)b.ParentSurface=SwitchSurface;
    d.Controls.Add(b);return b;
 }
 void Options(){
    using(var d=Dialog("Beacon   /   Settings",536,552)){
      d.Paint+=delegate(object o,PaintEventArgs ev){SwitchSurface(ev.Graphics);};
      Txt(d,"Notifications",25,15,400,42,25,dark,true);
      var night=Switch(d,"Dark mode",cfg.Night,62);
      var audio=Switch(d,"Play alert sounds",cfg.Audio,95);
      var privacy=Switch(d,"Hide message text in banners",cfg.Private,128);
      var keep=Switch(d,"Save encrypted history on this PC",cfg.Save,161);
      Txt(d,"Banner duration in seconds (2–60)",26,201,361,32,16,muted);
      var duration=new NumericUpDown{Minimum=2,Maximum=60,Value=cfg.Seconds,Bounds=new Rectangle(401,200,106,31)};d.Controls.Add(duration);
      Txt(d,"Mark read on PC",26,243,221,30,16,dark,true);Txt(d,"Remind later",283,243,220,30,16,dark,true);
      var a=KeyBox(d,cfg.Read,28);var b=KeyBox(d,cfg.Later,283);
      Txt(d,"Click a field and press a function key or a Ctrl / Alt combination. Delete disables it. Keys work while alerts are pending.",26,319,485,71,15,muted);
      bool enabled=false,available=!demoMode;try{if(available)enabled=HasStartup(LoginLink);}catch(Exception){available=false;}
      var login=Switch(d,"Start Beacon in the system tray when I sign in",enabled,390);
      login.Enabled=available;
      var clearGlass=Switch(d,"Clear glass  ·  Show a hint of the desktop",cfg.ClearGlass,428);
      clearGlass.Enabled=!SystemInformation.HighContrast;
      Btn(d,"Cancel",28,483,130,d.Close);
      Btn(d,"Save changes",322,483,185,delegate{
        Keys first=(Keys)a.Tag,second=(Keys)b.Tag;
        if(first==second&&first!=Keys.None){MessageBox.Show("Choose two different shortcuts.");return;}
        if(cfg.Save&&!keep.Checked&&MessageBox.Show(d,"Delete saved history and keep this session in memory only?","History",MessageBoxButtons.YesNo)!=DialogResult.Yes)return;
        if(available && login.Checked!=enabled)try{SetStartup(LoginLink,login.Checked);enabled=login.Checked;}catch(Exception ex){MessageBox.Show(d,"Could not change startup. "+ex.Message);return;}
        var next=new Config{Night=night.Checked,ClearGlass=clearGlass.Checked,Audio=audio.Checked,Private=privacy.Checked,Save=keep.Checked,Read=first,Later=second,Seconds=(int)duration.Value};
        try{if(!demoMode)WriteLocal("options.json",Encoding.UTF8.GetBytes(new JavaScriptSerializer().Serialize(next)));cfg=next;SaveHistory();}
        catch(Exception){MessageBox.Show("Could not update all files. Check your local storage.");return;}
        PaintTheme(this);Tab(analytics);if(lessonWindow!=null&&!lessonWindow.IsDisposed)lessonWindow.Theme(cfg.Night);
        if(!demoMode){if(toast.Visible&&pending.Count>0)Present(pending[pending.Count-1],false);if(!cfg.Audio)StopAudio();}
        d.Close();
      },true);
      d.FinishHeader(512,17);PaintTheme(d);
      if(!demoMode){if(toast.ReadKey)UnregisterHotKey(Handle,101);if(toast.LaterKey)UnregisterHotKey(Handle,102);toast.ReadKey=toast.LaterKey=false;}
      editing=true;try{d.ShowDialog(this);}finally{editing=false;SyncActions();if(!demoMode)toast.Redraw();}
    }
 }
 bool editing;
}
