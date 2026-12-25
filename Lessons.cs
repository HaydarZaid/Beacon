using System;
using System.Drawing;
using System.IO;
using System.Windows.Forms;
using System.Windows.Forms.Integration;
using Video=System.Windows.Controls.MediaElement;
using Behavior=System.Windows.Controls.MediaState;

partial class Beacon {
    static Image Art(){using(var s=typeof(Beacon).Assembly.GetManifestResourceStream("Beacon.png"))using(var img=Image.FromStream(s))return new Bitmap(img);}
    Lessons lessonWindow;
    void Watch(int i,bool start=false){
        if(lessonWindow==null||lessonWindow.IsDisposed){lessonWindow=new Lessons();lessonWindow.Theme(cfg.Night);lessonWindow.Show(this);}
        if(lessonWindow.WindowState==FormWindowState.Minimized)lessonWindow.WindowState=FormWindowState.Normal;lessonWindow.ReturnToSetup(page==2);lessonWindow.Activate();if(start||i>0)lessonWindow.LoadLesson(i);
    }
    sealed class Lessons:GlassWindow{
        readonly string cache=Path.Combine(Path.GetTempPath(),"Beacon-"+Guid.NewGuid().ToString("N"));
        readonly string[] titles={"Choose a message trigger","Add sender and content","Save to iCloud Drive","Look up the phone number","Move Find Contacts","Display the full name","Check for a match","Handle unknown senders","Save the final result"};
        readonly string[] tips={
            "Choose Message and Run Immediately. A space matches multiword texts only. For every text from selected contacts, use Sender instead.",
            "Add two lines in Text. Choose Sender on the first line and Content on the second.",
            "Save to iCloud Drive > Shortcuts as Beacon.txt. Turn on Overwrite. Your latest preview stays readable in the synced file.",
            "Filter Phone Numbers by Sender. Set Limit to one contact. Fix the Saved File input in the next clip.",
            "Move the lookup above Text. Tap the red Saved File variable and clear it to search your contacts.",
            "Choose the Contacts result for the first line of Text. Check that Full Name is selected.",
            "Place If after Find Contacts. Set Contacts to has any value.",
            "Use the full name inside If. Use Shortcut Input > Sender inside Otherwise.",
            "In the last Text action, place If Result above Content. Save and test with a harmless incoming message."};
        readonly Video video=new Video{LoadedBehavior=Behavior.Manual,UnloadedBehavior=Behavior.Manual,ScrubbingEnabled=true,IsMuted=true,Stretch=System.Windows.Media.Stretch.Uniform};
        readonly ElementHost host=new ElementHost();
        readonly Timer timer=new Timer{Interval=120};
        readonly Label hint=new Label(),clock=new Label();
        readonly TrackBar bar=new TrackBar();
        readonly Button[] menu=new Button[9];
        readonly Glide chapterSlide;
        readonly Button toggle, backStep, nextStep, finish;
        readonly Label heading=new Label();
        public void ReturnToSetup(bool visible){
            finish.Visible=visible;heading.Left=visible?68:24;
        }
        readonly Label stepCount=new Label();
        readonly Color navy=Glass.Rgb(0x101012);
        readonly PictureBox cover=new PictureBox();
        readonly Label welcome=new Label();
        bool playing,ready,opening;
        int current;
        double duration,at;
        Button ButtonAt(string label,int x,int y,int w,int h,Action click){
            var b=new FrostButton{Bounds=new Rectangle(x,y,w,h),FlatStyle=FlatStyle.Flat,ForeColor=navy,Text=label,Cursor=Cursors.Hand,BackColor=Color.Transparent,Font=new Font("Segoe UI",15,FontStyle.Bold,GraphicsUnit.Pixel)};
            b.FlatAppearance.BorderSize=0;b.Click+=delegate{click();};Controls.Add(b);return b;
        }
        public Lessons():base(true){
            DoubleBuffered=true;Text="Beacon   /   iPhone tutorials";Icon=Icon.ExtractAssociatedIcon(Application.ExecutablePath);
            ClientSize=new Size(838,664);StartPosition=FormStartPosition.CenterScreen;BackColor=Color.White;
            Font=new Font("Segoe UI",16,FontStyle.Regular,GraphicsUnit.Pixel);
            heading.Bounds=new Rectangle(24,15,290,49);heading.Text="Set up iCloud alerts";
            heading.Font=new Font("Segoe UI",25,FontStyle.Bold,GraphicsUnit.Pixel);Controls.Add(heading);
            finish=ButtonAt("‹",23,20,37,37,Close);finish.Font=new Font("Segoe UI",24,GraphicsUnit.Pixel);
            finish.AccessibleName="Back to setup";finish.Visible=false;
            FinishHeader(445,20);
            chapterSlide=new Glide(delegate(double value){
                for(int j=0;j<menu.Length;j++){
                    var item=(FrostButton)menu[j];
                    item.Primary=j==(int)Math.Round(value);item.Highlight=ChapterBounds();
                }
                Invalidate(new Rectangle(24,75,422,378),true);
            });
            Disposed+=delegate{chapterSlide.Dispose();};
            Paint+=delegate(object o,PaintEventArgs e){ChapterSurface(e.Graphics);};
            for(int j=0;j<9;j++){
                int k=j;var b=(FrostButton)ButtonAt((j+1).ToString("00")+"     "+titles[j],24,75+42*j,422,39,()=>LoadLesson(k));
                b.Chapter=true;b.ParentSurface=ChapterSurface;b.TextAlign=ContentAlignment.MiddleLeft;b.Padding=new Padding(11,0,0,0);menu[j]=b;
            }
            hint.Bounds=new Rectangle(30,459,412,67);hint.ForeColor=Color.FromArgb(69,83,109);Controls.Add(hint);
            backStep=ButtonAt("‹  Back a step",24,528,137,32,()=>Step(-1));
            nextStep=ButtonAt("Next step  ›",308,528,137,32,()=>Step(1));
            stepCount.Bounds=new Rectangle(162,528,144,32);
            stepCount.TextAlign=ContentAlignment.MiddleCenter;
            stepCount.Font=new Font("Segoe UI",14,FontStyle.Bold,GraphicsUnit.Pixel);
            Controls.Add(stepCount);
            var panel=new Panel{Bounds=new Rectangle(468,0,370,664),BackColor=navy};Controls.Add(panel);
            cover.Bounds=new Rectangle(43,120,284,284);cover.Image=Art();cover.SizeMode=PictureBoxSizeMode.Zoom;cover.Cursor=Cursors.Hand;cover.Click+=delegate{Toggle();};panel.Controls.Add(cover);
            welcome.Bounds=new Rectangle(16,418,338,170);welcome.TextAlign=ContentAlignment.TopCenter;welcome.ForeColor=Color.White;welcome.Text="Choose a chapter or press Play.\n\nFollow the blue circle. Use Next step to pause at the next action while you try it on your phone.";panel.Controls.Add(welcome);
            host.Bounds=new Rectangle(26,14,318,636);host.Visible=false;host.Child=video;panel.Controls.Add(host);
            bar.AutoSize=false;bar.Bounds=new Rectangle(24,568,288,30);bar.TickStyle=TickStyle.None;bar.Maximum=1000;
            using(var shape=Glass.Round(bar.ClientRectangle,15))bar.Region=new Region(shape);
            bar.Scroll+=delegate{Seek(duration*bar.Value/1000);};Controls.Add(bar);
            clock.Bounds=new Rectangle(315,563,146,37);clock.TextAlign=ContentAlignment.MiddleCenter;clock.ForeColor=navy;Controls.Add(clock);
            ButtonAt("−5 s",22,603,99,44,()=>Seek(at-5));
            toggle=ButtonAt("Play",128,603,118,44,Toggle);((FrostButton)toggle).Primary=true;toggle.ForeColor=Color.White;
            ButtonAt("+5 s",252,603,91,44,()=>Seek(at+5));
            ButtonAt("Chapter ›",348,603,96,44,()=>LoadLesson((current+1)%9));
            video.MediaOpened+=delegate{opening=false;if(!video.NaturalDuration.HasTimeSpan){Fail();return;}duration=video.NaturalDuration.TimeSpan.TotalSeconds;ready=true;playing=true;video.Play();UpdateBar();};
            video.MediaEnded+=delegate{playing=false;at=duration;UpdateBar();};
            video.MediaFailed+=delegate{Fail();};
            timer.Tick+=delegate{if(ready&&playing){at=video.Position.TotalSeconds;UpdateBar();}};timer.Start();
            FormClosed+=delegate{timer.Dispose();video.Close();host.Child=null;cover.Image.Dispose();try{for(int j=1;j<=9;j++)File.Delete(Path.Combine(cache,j.ToString("00")+".mp4"));Directory.Delete(cache);}catch(IOException){}catch(UnauthorizedAccessException){}};
            SelectChapter(0);UpdateBar();
        }
        bool night;
        public void Theme(bool value){
            night=value;BackgroundImageLayout=ImageLayout.None;BackgroundImage=Glass.Sky(value);
            foreach(Control c in Controls){
                if(c is Panel)continue;
                if(c is FrostButton)((FrostButton)c).Night=value;
                c.BackColor=c is TrackBar?Glass.Field(value):Color.Transparent;
                c.ForeColor=Glass.Ink(night);
            }
            SelectChapter(current);UpdateBar();Invalidate(true);
        }
        Rectangle ChapterBounds(){return new Rectangle(25,76+(int)Math.Round(42*chapterSlide.Value),420,37);}
        void ChapterSurface(Graphics g){Glass.Pane(g,ChapterBounds(),night,13,true);}
        void SelectChapter(int i){
            current=i;hint.Text=tips[i];
            chapterSlide.Move(i,Visible?215:0);
        }
        void Fail(){ready=opening=playing=false;host.Visible=false;cover.Visible=welcome.Visible=true;welcome.Text="Could not play this chapter.\nCheck temporary storage.\nWindows needs H.264 playback.";UpdateBar();}
        public void LoadLesson(int i){
            SelectChapter(i);ready=playing=false;opening=true;video.Close();at=duration=0;UpdateBar();
            string name=(i+1).ToString("00")+".mp4",path=Path.Combine(cache,name);
            try{Directory.CreateDirectory(cache);if(!File.Exists(path))using(var src=typeof(Beacon).Assembly.GetManifestResourceStream(name))using(var dst=File.Create(path))src.CopyTo(dst);}catch(Exception){Fail();return;}
            cover.Visible=welcome.Visible=false;host.Visible=true;host.BringToFront();video.Source=new Uri(path);video.Play();
        }
        void Toggle(){
            if(!ready){if(!opening)LoadLesson(current);return;}
            if(playing){video.Pause();at=video.Position.TotalSeconds;playing=false;}
            else{if(at>=duration-.04)Seek(0);video.Play();playing=true;}UpdateBar();
        }
        void Seek(double target){
            if(!ready)return;at=Math.Max(0,Math.Min(duration,target));video.Position=TimeSpan.FromSeconds(at);
            if(at>=duration){video.Pause();playing=false;}UpdateBar();
        }
        static string Time(double t){int seconds=(int)t;return seconds/60+":"+(seconds%60).ToString("00");}
        int StepIndex(){
            var times=GuideSteps.Starts[current];
            int i=0;
            while(i+1<times.Length&&at>=times[i+1])i++;
            return i;
        }
        void Step(int delta){
            if(!ready)return;
            var times=GuideSteps.Starts[current];
            int i=Math.Max(0,Math.Min(times.Length-1,StepIndex()+delta));
            video.Pause();playing=false;
            Seek(times[i]+.36);
        }
        void UpdateBar(){
            bar.Enabled=ready;bar.Value=duration>0?(int)Math.Min(1000,1000*at/duration):0;clock.Text=Time(at)+" / "+Time(duration);toggle.Text=opening?"Loading…":playing?"Pause":ready&&at>=duration?"Replay":"Play";
            int index=StepIndex(),total=GuideSteps.Starts[current].Length;
            backStep.Enabled=ready&&index>0;
            nextStep.Enabled=ready&&index+1<total;
            stepCount.Text=ready?"Step "+(index+1)+" of "+total:"Guided steps";
            hint.Text=ready?GuideSteps.Labels[current][index]:tips[current];
        }
        protected override bool ProcessCmdKey(ref Message m,Keys key){
            if(key==Keys.Space){Toggle();return true;}
            if(key==Keys.Left||key==Keys.Right){Seek(at+(key==Keys.Left?-5:5));return true;}
            return base.ProcessCmdKey(ref m,key);
        }
    }
}
