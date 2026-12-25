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
    public bool Night=true,Private=false,Audio=true,Save=true;
    public int Seconds=5;
    public Keys Read=Keys.F1,Later=Keys.F2;
 }
 public class Entry {public string Sender,Body,Time;}
 Config cfg=new Config();
 List<Entry> messages=new List<Entry>();
 static readonly Color Surface=Color.FromArgb(37,40,66),Base=Color.FromArgb(20,23,37),Soft=Color.FromArgb(202,211,234),Green=Color.FromArgb(122,239,207),Lilac=Color.FromArgb(175,183,255);
 Color Ink(Color c){
    if(c==Green||c==mint)return cfg.Night?Green:mint;
    if(c==Soft||c==muted)return cfg.Night?Soft:muted;
    if(c==accent||c==Lilac)return cfg.Night?Lilac:accent;
    return cfg.Night?Color.White:dark;
 }
 void PaintTheme(Control c){
    bool primary=c is Button&&c.BackColor==accent;
    if(c is Label||c is CheckBox)c.BackColor=Color.Transparent;
    else c.BackColor=primary?accent:c==board?(cfg.Night?Base:Color.FromArgb(244,246,253)):cfg.Night?Surface:Color.White;
    c.ForeColor=primary?Color.White:Ink(c.ForeColor);
    if(c is Button)((Button)c).FlatAppearance.BorderColor=cfg.Night?Color.FromArgb(88,94,133):Color.FromArgb(214,219,239);
    foreach(Control child in c.Controls)PaintTheme(child);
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
 ListView rows;TextBox search;Label empty;
 void RefreshInbox(){
    if(rows==null||rows.IsDisposed)return;
    rows.BeginUpdate();try{rows.Items.Clear();
    foreach(var m in messages)if((m.Sender+" "+m.Body).IndexOf(search.Text.Trim(),StringComparison.OrdinalIgnoreCase)>=0)
       rows.Items.Add(new ListViewItem(new[]{m.Sender,m.Body,m.Time}){Tag=m});
    }finally{rows.EndUpdate();}empty.Visible=rows.Items.Count==0;
    empty.Text=messages.Count==0?"Your next message will appear here.":"No matching messages";
 }
 void Inbox(bool bt){
    Txt(board,"Inbox",31,13,120,47,30,dark,true);
    counter=Txt(board,"",156,25,299,32,15,muted);UpdateCount();
    Txt(board,"Search",474,27,70,30,15,muted,true);
    search=new TextBox{Bounds=new Rectangle(546,23,251,31)};board.Controls.Add(search);
    info=Txt(board,bt?"Listening for iPhone notifications.":"Looking for Beacon.txt in iCloud Drive > Shortcuts.",34,65,764,40,15,mint);
    rows=new ListView{Bounds=new Rectangle(34,108,763,223),View=View.Details,FullRowSelect=true,MultiSelect=false,HeaderStyle=ColumnHeaderStyle.Nonclickable,BorderStyle=BorderStyle.None,Font=new Font("Segoe UI",11)};
    rows.Columns.Add("From",165);rows.Columns.Add("Message",371);rows.Columns.Add("Received",202);
    var spacing=new ImageList{ImageSize=new Size(1,36)};rows.SmallImageList=spacing;
    rows.Disposed+=delegate{spacing.Dispose();};
    rows.OwnerDraw=true;
    rows.DrawColumnHeader+=delegate(object sender,DrawListViewColumnHeaderEventArgs e){
       using(var brush=new SolidBrush(cfg.Night?Color.FromArgb(52,57,90):Color.FromArgb(228,234,249)))e.Graphics.FillRectangle(brush,e.Bounds);
       var r=e.Bounds;r.Inflate(-8,0);TextRenderer.DrawText(e.Graphics,e.Header.Text,rows.Font,r,Ink(muted),TextFormatFlags.VerticalCenter|TextFormatFlags.SingleLine);
    };
    rows.DrawSubItem+=delegate(object sender,DrawListViewSubItemEventArgs e){
       bool selected=e.Item.Selected;
       using(var brush=new SolidBrush(selected?accent:rows.BackColor))e.Graphics.FillRectangle(brush,e.Bounds);
       var r=e.Bounds;r.Inflate(-8,0);
       TextRenderer.DrawText(e.Graphics,e.SubItem.Text,rows.Font,r,selected?Color.White:Ink(e.ColumnIndex==0?mint:e.ColumnIndex==1?dark:muted),TextFormatFlags.VerticalCenter|TextFormatFlags.SingleLine|TextFormatFlags.EndEllipsis|TextFormatFlags.NoPrefix);
    };
    board.Controls.Add(rows);
    empty=Txt(rows,"",20,93,713,42,18,muted);empty.TextAlign=ContentAlignment.MiddleCenter;
    rows.ItemActivate+=delegate{if(rows.SelectedItems.Count>0){var m=(Entry)rows.SelectedItems[0].Tag;
       using(var d=Dialog(m.Sender+"   /   "+m.Time,530,280)){
          d.Controls.Add(new TextBox{Text=m.Body,Multiline=true,ReadOnly=true,ScrollBars=ScrollBars.Vertical,Dock=DockStyle.Fill,Font=Font});PaintTheme(d);d.ShowDialog(this);
       }}};
    search.TextChanged+=delegate{RefreshInbox();};
    Txt(board,"Double-click to open   /   Latest 250 messages on this PC",34,350,580,37,15,muted);
    Btn(board,"Clear history",642,344,155,delegate{
      if(MessageBox.Show(this,"Delete local history? Pending alerts and Beacon.txt will remain.","Clear history",MessageBoxButtons.YesNo)==DialogResult.Yes){
        messages.Clear();RefreshInbox();try{SaveHistory();}catch(Exception){MessageBox.Show("Unable to remove saved history.");}
      }
    });
    PaintTheme(board);RefreshInbox();
 }
 Form Dialog(string title,int width,int height){return new Form{Text=title,Icon=Icon,Font=Font,ClientSize=new Size(width,height),StartPosition=FormStartPosition.CenterParent,FormBorderStyle=FormBorderStyle.FixedDialog,MaximizeBox=false,MinimizeBox=false};}
 bool Bind(int id,Keys k){
    uint mod=0x4000u;
    if((k&Keys.Control)!=0)mod|=2;if((k&Keys.Alt)!=0)mod|=1;if((k&Keys.Shift)!=0)mod|=4;
    return k!=Keys.None&&RegisterHotKey(Handle,id,mod,(uint)(k&Keys.KeyCode));
 }
 string KeyName(Keys k){return k==Keys.None?"Off":new KeysConverter().ConvertToString(k);}
 TextBox KeyBox(Form d,Keys key,int x){
    var b=new TextBox{ReadOnly=true,Text=KeyName(key),Tag=key,Bounds=new Rectangle(x,274,224,32),ShortcutsEnabled=false};
    b.KeyDown+=delegate(object o,KeyEventArgs e){
        e.SuppressKeyPress=true;
        if(e.KeyCode==Keys.ControlKey||e.KeyCode==Keys.Menu||e.KeyCode==Keys.ShiftKey)return;
        if(e.KeyCode==Keys.Delete)b.Tag=Keys.None;
        else if(e.Control||e.Alt||(e.KeyCode>=Keys.F1&&e.KeyCode<=Keys.F24))b.Tag=e.KeyData;
        else {System.Media.SystemSounds.Beep.Play();return;}
        b.Text=KeyName((Keys)b.Tag);
    };d.Controls.Add(b);return b;
 }
 CheckBox Switch(Form d,string title,bool val,int y){
    var b=new CheckBox{Bounds=new Rectangle(28,y,480,32),Text=title,Checked=val};d.Controls.Add(b);return b;
 }
 void Options(){
    using(var d=Dialog("Beacon   /   Settings",536,516)){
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
      Btn(d,"Cancel",28,447,130,d.Close);
      Btn(d,"Save changes",322,447,185,delegate{
        Keys first=(Keys)a.Tag,second=(Keys)b.Tag;
        if(first==second&&first!=Keys.None){MessageBox.Show("Choose two different shortcuts.");return;}
        if(cfg.Save&&!keep.Checked&&MessageBox.Show(d,"Delete saved history and keep this session in memory only?","History",MessageBoxButtons.YesNo)!=DialogResult.Yes)return;
        if(available && login.Checked!=enabled)try{SetStartup(LoginLink,login.Checked);enabled=login.Checked;}catch(Exception ex){MessageBox.Show(d,"Could not change startup. "+ex.Message);return;}
        var next=new Config{Night=night.Checked,Audio=audio.Checked,Private=privacy.Checked,Save=keep.Checked,Read=first,Later=second,Seconds=(int)duration.Value};
        try{if(!demoMode)WriteLocal("options.json",Encoding.UTF8.GetBytes(new JavaScriptSerializer().Serialize(next)));cfg=next;SaveHistory();}
        catch(Exception){MessageBox.Show("Could not update all files. Check your local storage.");return;}
        PaintTheme(this);Tab(analytics);if(lessonWindow!=null&&!lessonWindow.IsDisposed)lessonWindow.Theme(cfg.Night);
        if(!demoMode){if(toast.Visible&&pending.Count>0)Present(pending[pending.Count-1],false);if(!cfg.Audio)StopAudio();}
        d.Close();
      },true);
      PaintTheme(d);
      if(!demoMode){if(toast.ReadKey)UnregisterHotKey(Handle,101);if(toast.LaterKey)UnregisterHotKey(Handle,102);toast.ReadKey=toast.LaterKey=false;}
      editing=true;try{d.ShowDialog(this);}finally{editing=false;SyncActions();if(!demoMode)toast.Redraw();}
    }
 }
 bool editing;
}

