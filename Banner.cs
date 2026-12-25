using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using System.Collections.Generic;
using System.IO;

sealed class Banner:Form {
    readonly Timer tick=new Timer{Interval=30};
    readonly Stopwatch clock=new Stopwatch();
    public Action<bool> Answer;
    public string Who,What;
    public int Delay,Seconds=5;public bool Night;public string First,Second;
    public bool ReadKey,LaterKey;
    int hover;
    float progress=1;
    Rectangle area;
    readonly Rectangle read=new Rectangle(474,11,149,36),later=new Rectangle(474,51,149,36);
    protected override bool ShowWithoutActivation {get{return true;}}
    protected override CreateParams CreateParams {get{var p=base.CreateParams;p.ExStyle|=0x08080080;return p;}}
    public Banner(){
        FormBorderStyle=FormBorderStyle.None;
        TopMost=true;ShowInTaskbar=false;StartPosition=FormStartPosition.Manual;
        AutoScaleMode=AutoScaleMode.None;ClientSize=new Size(636,98);BackColor=Color.FromArgb(20,23,37);
        
        tick.Tick+=delegate {Frame(clock.Elapsed.TotalMilliseconds);};
        MouseMove+=delegate(object o,MouseEventArgs e){int h=read.Contains(e.Location)?1:later.Contains(e.Location)?2:0;
            if(h!=hover){hover=h;Cursor=h==0?Cursors.Default:Cursors.Hand;Redraw();}};
        MouseLeave+=delegate {hover=0;Redraw();};
        MouseClick+=delegate(object o,MouseEventArgs e){if(e.Button!=MouseButtons.Left)return;
            if(read.Contains(e.Location))Answer(false);else if(later.Contains(e.Location))Answer(true);};
    }
    protected override void Dispose(bool disposing){if(disposing)tick.Dispose();base.Dispose(disposing);}
    public void Redraw(){if(Visible)RenderLayer();}
    public void Present(){
        area=Screen.PrimaryScreen.WorkingArea;
        progress=1;hover=0;Position(0);RenderLayer();clock.Restart();Show();Redraw();tick.Start();
    }
    public void Dismiss(){tick.Stop();clock.Stop();Hide();}
    void Position(double t){Location=new Point(area.Left+(area.Width-Width)/2,area.Top-Height+(int)Math.Round((Height+14)*t));}
    public static double PositionAt(double ms,int seconds=5){
        if(ms<320)return 1-Math.Pow(1-ms/320,3);
        if(ms<(320+seconds*1000))return 1;
        return Math.Max(0,1-Math.Pow((ms-(320+seconds*1000))/270,2));
    }
    public void Frame(double ms){
        if(ms>=590+Seconds*1000){Dismiss();return;}
        Position(PositionAt(ms,Seconds));progress=(float)Math.Max(0,Math.Min(1,((320+Seconds*1000)-ms)/(Seconds*1000)));Redraw();
    }
    static GraphicsPath Shape(Rectangle b,int r){
        var p=new GraphicsPath();int d=r*2;
        p.AddArc(b.Left,b.Top,d,d,180,90);p.AddArc(b.Right-d,b.Top,d,d,270,90);
        p.AddArc(b.Right-d,b.Bottom-d,d,d,0,90);p.AddArc(b.Left,b.Bottom-d,d,d,90,90);p.CloseFigure();return p;
    }
    static void Chip(Graphics g,Rectangle b,int r,Color c){
        using(var p=Shape(b,r))using(var brush=new SolidBrush(c))g.FillPath(brush,p);
    }
    static void Words(Graphics g,string s,int x,int y,int w,int h,float size,Color color,bool bold,bool center=false){
        using(var f=new Font("Segoe UI",size,bold?FontStyle.Bold:FontStyle.Regular,GraphicsUnit.Pixel))
            TextRenderer.DrawText(g,s,f,new Rectangle(x,y,w,h),color,TextFormatFlags.VerticalCenter|TextFormatFlags.SingleLine|TextFormatFlags.EndEllipsis|TextFormatFlags.NoPrefix|TextFormatFlags.NoPadding|(center?TextFormatFlags.HorizontalCenter:0));
    }
    [DllImport("user32.dll")] static extern bool UpdateLayeredWindow(IntPtr hwnd,IntPtr dst,IntPtr pos,ref Size size,IntPtr dc,ref Point origin,int key,ref int blend,int flags);
    [DllImport("gdi32.dll")] static extern IntPtr CreateCompatibleDC(IntPtr dc);
    [DllImport("gdi32.dll")] static extern IntPtr SelectObject(IntPtr dc,IntPtr bitmap);
    [DllImport("gdi32.dll")] static extern bool DeleteObject(IntPtr obj);
    [DllImport("gdi32.dll")] static extern bool DeleteDC(IntPtr dc);
    protected override void OnPaintBackground(PaintEventArgs e){}
    protected override void OnPaint(PaintEventArgs e){}
    readonly int[] pixels=new int[636*98];
    void RenderLayer(){
        var size=ClientSize;var zero=Point.Empty;int blend=0x01ff0000;
        using(var rgb=new Bitmap(size.Width,size.Height,System.Drawing.Imaging.PixelFormat.Format32bppRgb))
        using(var layer=new Bitmap(size.Width,size.Height,System.Drawing.Imaging.PixelFormat.Format32bppPArgb)){
            using(var g=Graphics.FromImage(rgb)){g.Clear(BackColor);DrawBanner(g);}
            var raw=rgb.LockBits(ClientRectangle,System.Drawing.Imaging.ImageLockMode.ReadOnly,rgb.PixelFormat);
            Marshal.Copy(raw.Scan0,pixels,0,pixels.Length);rgb.UnlockBits(raw);
            for(int i=0;i<pixels.Length;i++)pixels[i]|=unchecked((int)0xff000000);
            for(int y=0;y<23;y++)for(int x=0;x<23;x++){
                double dx=22.5-x,dy=22.5-y;
                int a=(int)(255*Math.Min(1,Math.Max(0,23.5-Math.Sqrt(dx*dx+dy*dy))));
                if(a==255)continue;
                int i=y*size.Width+x,j=(y+1)*size.Width-1-x;
                Fade(i,a);Fade(j,a);Fade(pixels.Length-1-i,a);Fade(pixels.Length-1-j,a);
            }
            raw=layer.LockBits(ClientRectangle,System.Drawing.Imaging.ImageLockMode.WriteOnly,layer.PixelFormat);
            Marshal.Copy(pixels,0,raw.Scan0,pixels.Length);layer.UnlockBits(raw);
            IntPtr dc=CreateCompatibleDC(IntPtr.Zero),bitmap=layer.GetHbitmap(Color.FromArgb(0)),old=SelectObject(dc,bitmap);
            try{UpdateLayeredWindow(Handle,IntPtr.Zero,IntPtr.Zero,ref size,dc,ref zero,0,ref blend,2);}
            finally{SelectObject(dc,old);DeleteObject(bitmap);DeleteDC(dc);}
        }
    }
    void Fade(int i,int a){
        int c=pixels[i];
        pixels[i]=(a<<24)|((((c>>16)&255)*a/255)<<16)|((((c>>8)&255)*a/255)<<8)|((c&255)*a/255);
    }
    void DrawBanner(Graphics g){
        g.SmoothingMode=SmoothingMode.AntiAlias;
        Color white=Night?Color.White:Color.FromArgb(20,30,56),mint=Night?Color.FromArgb(122,239,207):Color.Teal;
        using(var bg=new LinearGradientBrush(ClientRectangle,Night?Color.FromArgb(37,40,66):Color.White,Night?Color.FromArgb(20,23,37):Color.AliceBlue,15f))g.FillRectangle(bg,-1,-1,Width+2,Height+2);
        using(var brush=new LinearGradientBrush(new Rectangle(19,19,60,60),Color.FromArgb(156,129,255),Color.FromArgb(69,77,193),65f))g.FillEllipse(brush,19,19,60,60);
        string initial=String.IsNullOrEmpty(Who)?"B":System.Globalization.StringInfo.GetNextTextElement(Who).ToUpperInvariant();
        Words(g,initial,19,18,60,60,26,Color.White,true,true);
        g.FillEllipse(Brushes.MidnightBlue,60,61,18,18);using(var b=new SolidBrush(mint))g.FillEllipse(b,63,64,12,12);
        Words(g,Who,96,16,285,32,22,white,true);
        Words(g,What,96,49,285,29,17,Night?Color.FromArgb(202,211,234):Color.DarkSlateGray,false);
        using(var p=new Pen(Color.FromArgb(65,70,92),4))g.DrawEllipse(p,393,21,55,55);
        using(var p=new Pen(progress<.21?Color.Salmon:mint,4)){p.StartCap=p.EndCap=LineCap.Round;if(progress>0)g.DrawArc(p,393,21,55,55,-90,360*progress);}
        Words(g,Math.Ceiling(progress*Seconds).ToString()+"s",392,20,57,56,17,white,true,true);
        Chip(g,read,11,hover==1?Color.FromArgb(103,110,245):Color.FromArgb(78,85,202));
        Chip(g,later,11,hover==2?Color.FromArgb(70,76,102):Color.FromArgb(46,51,72));
        Words(g,"Mark read",474,ReadKey?11:19,149,19,14,Color.White,true,true);
        Words(g,"Later · "+Delay+" min",474,LaterKey?51:59,149,19,14,Color.White,true,true);
        if(ReadKey)Words(g,First,474,29,149,16,12,Color.White,false,true);
        if(LaterKey)Words(g,Second,474,69,149,16,12,Color.Aquamarine,false,true);
    }
}

partial class Beacon {
    [DllImport("user32.dll")]static extern bool RegisterHotKey(IntPtr hwnd,int id,uint modifiers,uint key);
    [DllImport("user32.dll")]static extern bool UnregisterHotKey(IntPtr hwnd,int id);
    class Notice {public EventRow Log;public int Delay;public string Name,Text; public DateTime Due;}
    readonly List<Notice> pending=new List<Notice>(),snoozed=new List<Notice>();
    readonly System.Windows.Forms.Timer scheduler=new System.Windows.Forms.Timer{Interval=500};
    readonly MenuItem laterItem=new MenuItem(),unseen=new MenuItem(),keyStatus=new MenuItem();
    Banner toast;
    void InitAlerts(){
        toast=new Banner{Answer=Resolve};
        ack.Text="Mark latest read on PC";ack.Click+=delegate {Resolve(false);};
        laterItem.Click+=delegate {Resolve(true);};
        unseen.Click+=delegate {if(pending.Count>0)Present(pending[pending.Count-1],false);};
        keyStatus.Enabled=false;
        foreach(int delay in new int[]{1,2,5,10,15,30,60}){
            int d=delay;
            repeat.MenuItems.Add(new MenuItem(d+" min",delegate {
                SetDelay(d);try{File.WriteAllText(preference,d.ToString());}catch(Exception){MessageBox.Show("Could not save your reminder preference.");}
            }));
        }
        int saved;
        if(File.Exists(preference)&&int.TryParse(File.ReadAllText(preference),out saved)&&Array.IndexOf(new int[]{1,2,5,10,15,30,60},saved)>=0)minutes=saved;
        SetDelay(minutes);
        scheduler.Tick+=delegate {CheckDue(DateTime.UtcNow);};scheduler.Start();InitSound();
    }
    void CheckDue(DateTime now){
        for(int i=0;i<snoozed.Count;i++){
            if(snoozed[i].Due>now)continue;
            var msg=snoozed[i];snoozed.RemoveAt(i);if(msg.Log!=null)msg.Log=Track(msg.Delay);Receive(msg);break;
        }
    }
    void SetDelay(int value){
        minutes=value;
        foreach(MenuItem item in repeat.MenuItems)item.Checked=item.Text==value+" min";
        if(toast!=null){toast.Delay=minutes;toast.Redraw();SyncActions();}
    }
    void SyncActions(){
        bool has=pending.Count>0;
        ack.Enabled=laterItem.Enabled=unseen.Enabled=has;
        unseen.Text="Show latest  ("+pending.Count+" unread, "+snoozed.Count+" later)";
        laterItem.Text="Remind in "+minutes+" min";
        if(demoMode)return;
        if(has&&!editing){
            if(!toast.ReadKey)toast.ReadKey=Bind(101,cfg.Read);
            if(!toast.LaterKey)toast.LaterKey=Bind(102,cfg.Later);
        }else{
            if(toast.ReadKey)UnregisterHotKey(Handle,101);
            if(toast.LaterKey)UnregisterHotKey(Handle,102);
            toast.ReadKey=toast.LaterKey=false;
        }
        toast.First=KeyName(cfg.Read);toast.Second=KeyName(cfg.Later);
        keyStatus.Text=toast.First+(has&&!toast.ReadKey?" unavailable":" read")+"   /   "+toast.Second+(has&&!toast.LaterKey?" unavailable":" later");
    }
    protected override void WndProc(ref Message m){
        if(m.Msg==0x312 && (m.WParam.ToInt32()==101||m.WParam.ToInt32()==102)){Resolve(m.WParam.ToInt32()==102);return;}
        base.WndProc(ref m);
    }
    void Receive(Notice n){
        pending.Add(n);SyncActions();if(!demoMode)Present(n,true);
    }
    void Present(Notice n,bool sound){
        toast.Night=cfg.Night;toast.Seconds=cfg.Seconds;toast.Who=n.Name;toast.What=cfg.Private?"New message":n.Text;toast.Delay=minutes;toast.Present();if(sound&&cfg.Audio)PlayAlert();
    }
    void Resolve(bool later){
        if(pending.Count==0)return;
        int i=pending.Count-1;Notice n=pending[i];pending.RemoveAt(i);
        Act(n.Log,later);if(later){n.Delay=minutes;n.Due=DateTime.UtcNow.AddMinutes(minutes);snoozed.Add(n);}
        if(!demoMode){toast.Dismiss();StopAudio();}
        SyncActions();
        if(!demoMode&&pending.Count>0)Present(pending[pending.Count-1],false);
    }
    void DemoAlert(){Receive(new Notice{Name="Alex",Text="What's for lunch?"});}
}
