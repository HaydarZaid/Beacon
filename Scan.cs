using System;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using System.Threading.Tasks;
using Windows.Devices.Bluetooth;
using Windows.Devices.Radios;

sealed class ScanRing : Control {
    public bool Night;
    readonly Timer animator=new Timer {Interval=16};
    readonly Stopwatch clock=Stopwatch.StartNew();
    public ScanRing(){
        SetStyle(ControlStyles.SupportsTransparentBackColor,true);DoubleBuffered=true;TabStop=false;AccessibleName="Checking Bluetooth availability";
        animator.Tick+=delegate{Invalidate();};animator.Start();
    }
    protected override void Dispose(bool disposing){if(disposing)animator.Dispose();base.Dispose(disposing);}
    protected override void OnPaint(PaintEventArgs e){
        var g=e.Graphics;g.SmoothingMode=SmoothingMode.AntiAlias;
        double t=clock.Elapsed.TotalSeconds;
        var rect=new Rectangle(12,12,178,178);
        using(var circle=new Pen(Night?Glass.Rgb(0x444447):Color.FromArgb(218,225,252),7))g.DrawEllipse(circle,rect);
        using(var pen=new Pen(Night?Glass.Blue:Color.FromArgb(62,76,211),7)){
            pen.StartCap=pen.EndCap=LineCap.Round;
            g.DrawArc(pen,rect,(float)(t*290-90),(float)(96+42*Math.Sin(t*4)));
        }
        using(var b=new SolidBrush(Night?Glass.Field(true):Color.FromArgb(228,233,255)))g.FillEllipse(b,34,34,134,134);
        using(var pen=new Pen(Night?Glass.BlueText:Color.FromArgb(55,71,197),6)){
            pen.StartCap=pen.EndCap=LineCap.Round;pen.LineJoin=LineJoin.Round;
            g.DrawLines(pen,new Point[]{new Point(77,78),new Point(126,125),new Point(100,146),new Point(100,56),new Point(126,77),new Point(77,124)});
        }
    }
}
partial class Beacon {
    static async Task<string> RadioStateText(){
        try{
            var adapter=await BluetoothAdapter.GetDefaultAsync().AsTask();
            if(adapter==null||!adapter.IsLowEnergySupported)return "missing";
            var radio=await adapter.GetRadioAsync().AsTask();
            if(radio==null)return "unknown";
            if(radio.State==RadioState.On)return "on";
            if(radio.State==RadioState.Off||radio.State==RadioState.Disabled)return "off";
        }catch(Exception){}
        return "unknown";
    }
    void ShowScan(){
        Clear(-1,"Setup");
        var title=Txt(board,"Checking for Bluetooth",0,37,834,62,34,dark,true);
        title.TextAlign=ContentAlignment.MiddleCenter;
        var sub=Txt(board,"Looking for a compatible adapter on this PC…",0,104,834,36,17,muted);
        sub.TextAlign=ContentAlignment.MiddleCenter;
        board.Controls.Add(new ScanRing{Night=cfg.Night,Bounds=new Rectangle(316,158,202,202),BackColor=board.BackColor});
        Btn(board,"Skip and choose manually",288,401,258,()=>Choices("Choose the connection that works for you.",false));
    }
    async void Scan(){
        Disconnect();ShowScan();if(demoMode)return;
        int run=generation;
        var minimum=Task.Delay(1250);
        var check=RadioStateText();
        var winner=await Task.WhenAny(check,Task.Delay(5500));
        await minimum;
        if(stopped||run!=generation||page!=-1||IsDisposed)return;
        ScanResult(winner==check?await check:"unknown");
    }
    void ScanResult(string state){
        string line=state=="on"?"Bluetooth LE is on. Choose Bluetooth for nearby alerts.":
                    state=="off"?"Bluetooth is off. Turn it on and check again, or use iCloud Drive.":
                    state=="missing"?"No active Bluetooth LE adapter found. You can use iCloud Drive.":
                    "Windows could not confirm Bluetooth availability. Choose either option.";
        Choices(line,state=="on");
    }
}
