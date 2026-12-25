using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Windows.Forms;

// Keep the Windows taskbar and system menu, with the title inside the app.
class GlassWindow:Form {
    [DllImport("dwmapi.dll")]static extern int DwmSetWindowAttribute(IntPtr hwnd,int attribute,ref int value,int size);
    [DllImport("user32.dll")]static extern bool ReleaseCapture();
    [DllImport("user32.dll")]static extern IntPtr SendMessage(IntPtr hwnd,int message,IntPtr w,IntPtr l);
    protected GlassWindow(bool minimize){
        FormBorderStyle=FormBorderStyle.None;AutoScaleMode=AutoScaleMode.None;
        DoubleBuffered=true;MaximizeBox=false;MinimizeBox=minimize;
    }
    public GlassWindow():this(false){}
    protected override CreateParams CreateParams {
        get{
            var p=base.CreateParams;
            p.Style|=0x80000; // WS_SYSMENU
            if(MinimizeBox)p.Style|=0x20000;
            return p;
        }
    }
    protected override void OnHandleCreated(EventArgs e){
        base.OnHandleCreated(e);
        int rounded=2;
        if(DwmSetWindowAttribute(Handle,33,ref rounded,4)!=0)
            using(var outline=Glass.Round(ClientRectangle,14))Region=new Region(outline);
    }
    public void FinishHeader(int right,int y){
        if(MinimizeBox)CaptionButton(right-76,y,false);
        CaptionButton(right-36,y,true);
        MouseDown+=MoveWindow;
        foreach(Control c in Controls)
            if(c.Top<y+36 && (c is Label||c is PictureBox))c.MouseDown+=MoveWindow;
    }
    void MoveWindow(object sender,MouseEventArgs e){
        if(e.Button!=MouseButtons.Left||WindowState!=FormWindowState.Normal)return;
        ReleaseCapture();
        SendMessage(Handle,0x00A1,(IntPtr)2,IntPtr.Zero); // WM_NCLBUTTONDOWN, HTCAPTION
    }
    void CaptionButton(int x,int y,bool close){
        var b=new FrostButton{Bounds=new Rectangle(x,y,36,36),Caption=close?2:1,
            AccessibleName=close?"Close":"Minimize",TabStop=true};
        b.Click+=delegate{if(close)Close();else WindowState=FormWindowState.Minimized;};
        Controls.Add(b);b.BringToFront();
    }
}

sealed class Glide:IDisposable {
    readonly Timer timer=new Timer{Interval=15};
    readonly Stopwatch clock=new Stopwatch();
    readonly Action<double> render;
    double from,to,duration;
    public double Value{get;private set;}
    public static bool Enabled{get{return !SystemInformation.HighContrast&&System.Windows.SystemParameters.ClientAreaAnimation;}}
    public Glide(Action<double> renderFrame){
        render=renderFrame;
        timer.Tick+=delegate{
            double t=Math.Min(1,clock.Elapsed.TotalMilliseconds/duration);
            if(t>=1)timer.Stop();
            Value=from+(to-from)*Ease(t);
            render(Value);
        };
    }
    public static double Ease(double t){return t*t*(3-2*t);}
    public void Move(double target,int ms){
        timer.Stop();from=Value;to=target;duration=ms;
        if(ms==0||target==from||!Enabled){Value=to;render(to);return;}
        clock.Restart();timer.Start();
    }
    public void Dispose(){timer.Dispose();}
}

// Render each view once per transition. The live target stays underneath,
// so message delivery and interaction state do not depend on the animation.
sealed class PageSlide:Control {
    readonly Timer timer=new Timer{Interval=15};
    readonly Stopwatch clock=new Stopwatch();
    readonly Action<double> positionChanged;
    readonly Rectangle[] tiles;
    Bitmap messages,analytics;
    double from,to,duration,position;
    bool night;
    public bool Running{get{return timer.Enabled;}}
    public PageSlide(Action<double> changed,Rectangle[] protectedTiles){
        tiles=protectedTiles;
        positionChanged=changed;Visible=false;TabStop=false;
        SetStyle(ControlStyles.Opaque|ControlStyles.UserPaint|ControlStyles.AllPaintingInWmPaint|ControlStyles.OptimizedDoubleBuffer,true);
        timer.Tick+=delegate{
            double t=Math.Min(1,clock.Elapsed.TotalMilliseconds/duration);
            if(t>=1){Finish();return;}
            position=from+(to-from)*Glide.Ease(t);
            positionChanged(position);Invalidate();
        };
    }
    Bitmap CapturePage(Control page,params Rectangle[] panels){
        var frame=new Bitmap(Width,Height,PixelFormat.Format32bppPArgb);
        try{
            page.DrawToBitmap(frame,ClientRectangle);
            var cards=new List<Rectangle>(panels);
            foreach(Control c in page.Controls)
                if(c.Visible&&(c is FrostPanel||c is FrostButton))cards.Add(c.Bounds);
            // Leave the wallpaper anchored to the window as the views move.
            var wallpaper=Glass.Sky(night);
            var pixels=frame.LockBits(ClientRectangle,ImageLockMode.ReadWrite,frame.PixelFormat);
            try{
                var sky=wallpaper.LockBits(Bounds,ImageLockMode.ReadOnly,wallpaper.PixelFormat);
                try{
                    int[] row=new int[Width],background=new int[Width];
                    for(int y=0;y<Height;y++){
                        var dst=IntPtr.Add(pixels.Scan0,y*pixels.Stride);
                        Marshal.Copy(dst,row,0,Width);
                        Marshal.Copy(IntPtr.Add(sky.Scan0,y*sky.Stride),background,0,Width);
                        for(int x=0;x<Width;x++)
                            if(((row[x]^background[x])&0xffffff)==0)row[x]=0;
                        // A reflection may match the wallpaper exactly. Keep
                        // the interior of each rounded card intact.
                        foreach(var card in cards){
                            int edge=Math.Min(y-card.Top,card.Bottom-1-y);
                            if(edge<2)continue;
                            int inset=Math.Max(3,16-edge);
                            int left=Math.Max(0,card.Left+inset),right=Math.Min(Width,card.Right-inset);
                            if(right>left)Marshal.Copy(IntPtr.Add(dst,left*4),row,left,right-left);
                        }
                        Array.Clear(row,0,12);Array.Clear(row,Width-12,12);
                        Marshal.Copy(row,0,dst,Width);
                    }
                }finally{wallpaper.UnlockBits(sky);}
            }finally{frame.UnlockBits(pixels);}
            return frame;
        }
        catch{frame.Dispose();throw;}
    }
    public void Start(Control inbox,Control stats,bool forward,bool dark){
        night=dark;
        if(!Running){
            position=forward?0:1;
            try{
                messages=CapturePage(inbox);
                analytics=CapturePage(stats,tiles);
            }catch(ArgumentException){ReleaseFrames();return;}
            catch(ExternalException){ReleaseFrames();return;}
        }
        from=position;to=forward?1:0;
        duration=290*Math.Max(.4,Math.Abs(to-from));
        BringToFront();Visible=true;clock.Restart();timer.Start();
        positionChanged(position);Invalidate();
    }
    protected override void OnPaint(PaintEventArgs e){
        var g=e.Graphics;
        g.DrawImageUnscaled(Glass.Sky(night),-Left,-Top);
        if(messages==null||analytics==null)return;
        int offset=(int)Math.Round(Width*position);
        g.DrawImageUnscaled(messages,-offset,0);
        g.DrawImageUnscaled(analytics,Width-offset,0);
    }
    public void Finish(){
        if(!Running)return;
        timer.Stop();clock.Stop();position=to;
        Visible=false;ReleaseFrames();positionChanged(to);
    }
    void ReleaseFrames(){
        if(messages!=null)messages.Dispose();
        if(analytics!=null)analytics.Dispose();
        messages=analytics=null;
    }
    protected override void Dispose(bool disposing){
        if(disposing){timer.Dispose();ReleaseFrames();}
        base.Dispose(disposing);
    }
}
