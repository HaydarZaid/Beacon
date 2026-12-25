using System;
using System.Windows.Forms;
using System.Drawing;
using System.Linq;
using System.Collections.Generic;
using System.Security.Cryptography;
using System.IO;
using System.Text;
using System.Web.Script.Serialization;

partial class Beacon {
 public class EventRow {
    public long Utc;
    public int Delay,Action;
    public double Seconds;
    [ScriptIgnore] public DateTime LocalTime { get{return new DateTime(Utc,DateTimeKind.Utc).ToLocalTime();} }
    public bool Miss(){return Action==0||Seconds>300;}
 }
 class Canvas:Panel{public Canvas(){DoubleBuffered=true;ResizeRedraw=true;}}
 readonly List<EventRow> events=new List<EventRow>();
 Canvas stats;
 PageSlide slide;
 Button inboxTab,statsTab,period,tracking,applyDelay;
 bool analytics,weekly,paused;
 string warning="";
 int recommendation;
 readonly Timer updateStats=new Timer{Interval=60000};
 void InitStats(){
    if(!demoMode){
       paused=File.Exists(Local("metrics.off"));
       try{
          if(File.Exists(Local("metrics.bin")))events.AddRange(Unpack(File.ReadAllBytes(Local("metrics.bin"))));
       }catch(Exception){paused=true;warning="Unreadable data. Clear to reset.";}
    }
    inboxTab=Btn(this,"Messages",32,79,145,()=>Tab(false,true));
    statsTab=Btn(this,"Analytics",180,79,145,()=>Tab(true,true));
    ((FrostButton)inboxTab).ParentSurface=((FrostButton)statsTab).ParentSurface=TabSurface;
    stats=new Canvas{Bounds=board.Bounds,Visible=false};Controls.Add(stats);
    slide=new PageSlide(MoveTab,tiles){Bounds=board.Bounds};Controls.Add(slide);
    period=Btn(stats,"Weekly view",384,10,139,delegate{weekly=!weekly;period.Text=weekly?"Daily view":"Weekly view";stats.Invalidate();});
    tracking=Btn(stats,paused?"Resume":"Pause",532,10,130,ToggleTracking);
    Btn(stats,"Clear data",671,10,135,delegate{
        if(MessageBox.Show(this,"Erase timing and action data on this PC? Inbox messages will stay.","Clear analytics",MessageBoxButtons.YesNo)!=DialogResult.Yes)return;
        foreach(var n in pending.Concat(snoozed))n.Log=null;
        events.Clear();
        try{if(!demoMode){writeTask.Wait();File.Delete(Local("metrics.bin"));File.Delete(Local("metrics.bin.tmp"));}warning="";saveFailed=false;}
        catch(Exception){warning="Could not delete local file.";}
        stats.Invalidate();
    });
    applyDelay=Btn(stats,"Use suggestion",616,379,170,delegate{
        if(recommendation==0)return;
        try{if(!demoMode)File.WriteAllText(preference,recommendation.ToString());SetDelay(recommendation);stats.Invalidate();}
        catch(Exception){MessageBox.Show("Could not save your reminder interval.");}
    },true);
    ((FrostButton)applyDelay).ParentSurface=DelaySurface;
    stats.Paint+=DrawStats;stats.MouseMove+=Inspect;
    updateStats.Tick+=delegate{if(analytics&&Visible)RefreshStats();};
    Disposed+=delegate{updateStats.Dispose();tips.Dispose();};
    Tab(false);
 }
 void Tab(bool show,bool animate=false){
    if(animate && show==analytics)return;
    bool moving=animate && Visible && WindowState==FormWindowState.Normal && Glide.Enabled;
    if(!moving)slide.Finish();
    analytics=show;
    if(show){RefreshStats();if(!demoMode)updateStats.Start();}
    else updateStats.Stop();
    if(moving){
        board.Visible=stats.Visible=true;
        slide.Start(board,stats,show,cfg.Night);
    }
    board.Visible=!show;stats.Visible=show;
    if(!slide.Running)MoveTab(show?1:0);
    foreach(var b in new[]{inboxTab,statsTab}){
        var tab=(FrostButton)b;tab.Segment=true;tab.Night=cfg.Night;tab.Invalidate();
    }
    Invalidate(true);
 }
 void ToggleTracking(){
    try{
        if(!demoMode){
            if(!paused)File.WriteAllText(Local("metrics.off"),"paused");
            else File.Delete(Local("metrics.off"));
        }
        paused=!paused;tracking.Text=paused?"Resume":"Pause";
        if(paused)foreach(var n in pending.Concat(snoozed))n.Log=null;
        stats.Invalidate();
    }catch(Exception){MessageBox.Show("Unable to change analytics collection.");}
 }
 static byte[] Pack(List<EventRow> data){
    return ProtectedData.Protect(Encoding.UTF8.GetBytes(new JavaScriptSerializer().Serialize(data)),null,DataProtectionScope.CurrentUser);
 }
 static List<EventRow> Unpack(byte[] data){
    return new JavaScriptSerializer().Deserialize<List<EventRow>>(Encoding.UTF8.GetString(ProtectedData.Unprotect(data,null,DataProtectionScope.CurrentUser)));
 }
 System.Threading.Tasks.Task writeTask=System.Threading.Tasks.Task.FromResult(0);
 volatile bool saveFailed;
 int[,] cells=new int[7,24];
 int[] columns=new int[14];
 DateTime first;
 readonly ToolTip tips=new ToolTip{InitialDelay=120,ReshowDelay=50};
 string lastTip="";
 void Inspect(object sender,MouseEventArgs e){
    int x=e.X,y=e.Y;
    string t="";
    if(x>=450&&x<786&&y>=196&&y<308){
        int d=(y-196)/16,h=(x-450)/14;
        t=new[]{"Monday","Tuesday","Wednesday","Thursday","Friday","Saturday","Sunday"}[d]+" "+h.ToString("00")+":00  •  "+cells[d,h]+" messages";
    }else if(x>=45&&x<45+columns.Length*(338/columns.Length)&&y>=192&&y<=312){
        int i=(x-45)/(338/columns.Length);
        t=(weekly?"Week of ":"")+first.AddDays(i*(weekly?7:1)).ToString("MMM d")+"  •  "+columns[i]+" messages";
    }else if(y>=358&&y<=441)t=x<404?"Local logistic regression uses hour and weekend. Brier error is measured on the latest 20% of eligible alerts.":"Compares read rates within 5 minutes of each reminder. Change delays in the tray menu.";
    else if(y>=70&&y<143&&x>420)t=x<611?"Median time from banner to Mark read on the PC, including reminders.":"Reminders marked read within 5 minutes, out of reminders at least 5 minutes old.";
    if(lastTip!=t){lastTip=t;tips.SetToolTip(stats,t);}
 }
 void CommitStats(){
    if(!demoMode){
       var snapshot=events.Select(v=>new EventRow{Utc=v.Utc,Delay=v.Delay,Action=v.Action,Seconds=v.Seconds}).ToList();
       writeTask=writeTask.ContinueWith(previous=>{
           try{WriteLocal("metrics.bin",Pack(snapshot));saveFailed=false;}catch(Exception){saveFailed=true;}
       },System.Threading.Tasks.TaskScheduler.Default);
    }
    if(analytics)RefreshStats();
 }
 EventRow Track(int delay){
    if(paused)return null;
    var item=new EventRow{Utc=DateTime.UtcNow.Ticks,Delay=delay};
    events.Add(item);if(events.Count>4000)events.RemoveAt(0);
    CommitStats();return item;
 }
 void Act(EventRow item,bool later){
    if(paused||item==null||!events.Contains(item))return;
    item.Seconds=Math.Max(0,TimeSpan.FromTicks(DateTime.UtcNow.Ticks-item.Utc).TotalSeconds);
    item.Action=later?2:1;CommitStats();
 }
 static double[] Features(DateTime t){
    double h=t.TimeOfDay.TotalHours*Math.PI/12;
    return new[]{1.0,Math.Sin(h),Math.Cos(h),Math.Sin(2*h),Math.Cos(2*h),t.DayOfWeek==DayOfWeek.Saturday||t.DayOfWeek==DayOfWeek.Sunday?1.0:0.0};
 }
 static double Predict(double[] w,double[] x){
    double z=0;for(int j=0;j<w.Length;j++)z+=w[j]*x[j];return 1/(1+Math.Exp(-z));
 }
 static double[] Fit(EventRow[] a,int n){
    var x=a.Take(n).Select(v=>Features(v.LocalTime)).ToArray();
    var w=new double[6];
    for(int k=0;k<65;k++){
       var g=new double[6];
       for(int i=0;i<n;i++){
          double err=(a[i].Miss()?1:0)-Predict(w,x[i]);
          for(int j=0;j<6;j++)g[j]+=err*x[i][j];
       }
       for(int j=0;j<6;j++)w[j]+=0.85*(g[j]/n-(j==0?0:.04*w[j]));
    }
    return w;
 }
 string forecast,quality,advice;
 static bool Hit(EventRow r){return r.Action==1&&r.Seconds<=300;}
 void RefreshStats(){
    long cutoff=DateTime.UtcNow.AddMinutes(-5).Ticks;
    var mature=events.Where(r=>r.Utc<=cutoff).ToArray();
    var a=mature.Where(v=>v.Delay==0).ToArray();
    int misses=a.Count(v=>v.Miss());
    forecast="Learning   ·   "+a.Length+" / 40 alerts";
    quality="Needs 5 misses and 5 actions across 3 days.";
    if(a.Length>=40&&misses>=5&&a.Length-misses>=5&&a.Select(v=>v.LocalTime.Date).Distinct().Count()>=3){
        int n=a.Length*4/5;var test=Fit(a,n);double loss=0,baseline=0,mean=a.Take(n).Average(v=>v.Miss()?1.0:0.0);
        for(int i=n;i<a.Length;i++){
           double y=a[i].Miss()?1:0;
           loss+=Math.Pow(Predict(test,Features(a[i].LocalTime))-y,2);baseline+=Math.Pow(mean-y,2);
        }
        forecast="Miss risk now   "+Predict(Fit(a,a.Length),Features(DateTime.Now)).ToString("P0");
        quality="Test Brier "+(loss/(a.Length-n)).ToString("0.00")+" vs "+(baseline/(a.Length-n)).ToString("0.00")+" baseline · lower wins";
    }else if(a.Length>=40)forecast="Learning your patterns";
    var ranked=mature.Where(v=>v.Delay>0).GroupBy(v=>v.Delay).Where(g=>g.Count()>=3)
       .OrderByDescending(g=>(g.Count(Hit)+1.0)/(g.Count()+2)).ThenBy(g=>g.Key).ToList();
    recommendation=ranked.Count<2?0:ranked[0].Key;
    advice=recommendation==0?"Try 2 delays at least 3 times each in the tray menu.":recommendation+" min   ·   "+ranked[0].Count(Hit)+" of "+ranked[0].Count()+" read within 5 min";
    applyDelay.Visible=recommendation!=0&&recommendation!=minutes;
    applyDelay.Text=recommendation==0?"Learning":recommendation==minutes?"Already set":"Use "+recommendation+" min";
    stats.Invalidate();
 }
 static void LabelAt(Graphics g,string t,int x,int y,int w,int size,Color c,bool bold=false){
    using(var font=new Font("Segoe UI",size,bold?FontStyle.Bold:FontStyle.Regular,GraphicsUnit.Pixel))
      TextRenderer.DrawText(g,t,font,new Rectangle(x,y,w,size+10),c,TextFormatFlags.NoPadding|TextFormatFlags.NoPrefix|TextFormatFlags.SingleLine|TextFormatFlags.EndEllipsis);
 }
 static void Box(Graphics g,Color c,int x,int y,int w,int h){using(var b=new SolidBrush(c))using(var p=Glass.Round(new Rectangle(x,y,w,h),w>12?5:3))g.FillPath(b,p);}
 static readonly Rectangle[] tiles={
    new Rectangle(28,70,187,73),new Rectangle(225,70,187,73),new Rectangle(422,70,187,73),new Rectangle(619,70,187,73),
    new Rectangle(28,155,371,191),new Rectangle(410,155,396,191),new Rectangle(28,358,371,83),new Rectangle(410,358,396,83)
 };
 void DelaySurface(Graphics g){Glass.Frost(g,tiles[7],cfg.Night,stats.Location,18);}
 void DrawStats(object sender,PaintEventArgs e){
    var g=e.Graphics;var now=DateTime.Now;var today=now.Date;
    var ink=Ink(dark);var subtle=Ink(muted);var teal=Ink(mint);var violet=Ink(accent);
    g.SmoothingMode=System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
    LabelAt(g,"Analytics",28,6,150,24,ink,true);
    LabelAt(g,saveFailed?"Storage error • memory only":warning!=""?warning:paused?"Paused":"Local only  /  "+events.Count+" events",28,36,350,13,teal,true);
    var original=events.Where(v=>v.Delay==0).ToArray();
    var dates=original.Select(v=>v.LocalTime).ToArray();
    int bins=weekly?12:14,step=weekly?7:1;
    DateTime start=today.AddDays(-(bins-1)*step-(weekly?((int)today.DayOfWeek+6)%7:0));
    int[] amounts=new int[bins],hours=new int[24];int[,] heat=new int[7,24];int peak=1;cells=heat;columns=amounts;first=start;
    foreach(var d in dates){
        if(d<start||d>now)continue;
        amounts[(d.Date-start).Days/step]++;hours[d.Hour]++;
        peak=Math.Max(peak,++heat[((int)d.DayOfWeek+6)%7,d.Hour]);
    }
    var reads=events.Where(v=>v.Action==1).Select(v=>v.Seconds).OrderBy(v=>v).ToArray();
    var reminders=events.Where(v=>v.Delay>0&&v.Utc<=DateTime.UtcNow.AddMinutes(-5).Ticks).ToArray();
    string median="—";
    if(reads.Length>0){double m=(reads[(reads.Length-1)/2]+reads[reads.Length/2])/2;median=m<60?m.ToString("0")+" sec":m<3600?(m/60).ToString("0.#")+" min":(m/3600).ToString("0.#")+" hr";}
    string[] titles={weekly?"12 weeks":"14 days","Peak hour","Median to read","Reminder reads ≤5m"};
    string[] values={amounts.Sum()+" messages",hours.Max()==0?"—":today.AddHours(Array.IndexOf(hours,hours.Max())).ToString("h tt"),median,reminders.Length==0?"—":reminders.Count(Hit)+" / "+reminders.Length};
    for(int i=0;i<4;i++){
       int x=tiles[i].Left;Glass.Frost(g,tiles[i],cfg.Night,stats.Location,18);
       LabelAt(g,titles[i],x+12,77,167,14,subtle);LabelAt(g,values[i],x+12,99,166,21,ink,true);
    }
    Glass.Frost(g,tiles[4],cfg.Night,stats.Location,18);Glass.Frost(g,tiles[5],cfg.Night,stats.Location,18);
    LabelAt(g,weekly?"Messages by week  ·  Mon start":"Messages by day",42,164,344,16,ink,true);
    int max=Math.Max(1,amounts.Max());
    for(int i=0;i<bins;i++){
       int width=338/bins,x=45+i*width,h=amounts[i]*86/max;
       Box(g,h==0?subtle:i==bins-1?teal:violet,x,306-Math.Max(1,h),width-6,Math.Max(1,h));
       if(h>0)LabelAt(g,amounts[i].ToString(),x-2,285-h,width+2,11,subtle);
       if(i%3==0)LabelAt(g,start.AddDays(step*i).ToString("MMM d"),x-1,313,64,12,subtle);
    }
    LabelAt(g,"Activity by hour",425,164,240,16,ink,true);
    LabelAt(g,"Less",674,167,36,12,subtle);LabelAt(g,"More",757,167,40,12,subtle);
    Color cold=Glass.Rgb(cfg.Night?0x424246:0xe6e6eb);
    for(int d=0;d<7;d++){
       LabelAt(g,"MTWTFSS"[d].ToString(),426,192+d*16,21,12,subtle);
       for(int h=0;h<24;h++){
          double t=heat[d,h]==0?0:.27+.73*heat[d,h]/peak;
          Box(g,Mix(cold,teal,t),450+14*h,196+d*16,12,13);
          if(d==0&&h%4==0)LabelAt(g,h.ToString("00"),450+h*14,313,33,12,subtle);
       }
    }
    for(int j=0;j<4;j++)Box(g,Mix(cold,teal,j/3.0),706+j*12,173,10,10);
    Glass.Frost(g,tiles[6],cfg.Night,stats.Location,18);DelaySurface(g);
    LabelAt(g,forecast,42,369,345,18,violet,true);LabelAt(g,quality,42,403,345,14,subtle);
    LabelAt(g,"Suggested delay",425,369,186,16,ink,true);LabelAt(g,advice,425,400,applyDelay.Visible?188:366,applyDelay.Visible?12:14,subtle);
    LabelAt(g,"Miss = no PC action in 5 min. Read times, reminders and predictions use all retained events.",28,451,787,14,subtle);
 }
 static Color Mix(Color a,Color b,double t){return Color.FromArgb((int)(a.R+(b.R-a.R)*t),(int)(a.G+(b.G-a.G)*t),(int)(a.B+(b.B-a.B)*t));}
 static bool StatsTest(){
    using(var f=new Beacon(true)){
       f.Cloud("sample");f.Tab(true);f.DemoAlert();f.Resolve(false);if(f.events.Count!=0)return false;
       f.Alert("Example","Example");f.Resolve(true);f.CheckDue(DateTime.UtcNow.AddMinutes(6));f.Resolve(false);
       if(f.events.Count!=2||f.events[0].Action!=2||!Hit(f.events[1]))return false;
       f.events.Clear();
       for(int i=0;i<80;i++)f.events.Add(new EventRow{Utc=DateTime.UtcNow.AddHours(i-82).Ticks,Action=i%2});
       for(int i=0;i<6;i++)f.events.Add(new EventRow{Utc=DateTime.UtcNow.AddHours(-1).Ticks,Delay=i<3?5:10,Action=i<3?1:0});
       f.RefreshStats();
       if(f.recommendation!=5||!f.forecast.Contains("risk")||Unpack(Pack(f.events)).Count!=86)return false;
       f.ToggleTracking();f.Alert("Test","Test");if(f.events.Count!=86)return false;
       f.Tab(false);return true;
    }
 }
}
