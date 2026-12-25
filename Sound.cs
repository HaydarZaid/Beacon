using System;
using System.IO;
using System.Windows.Forms;
using System.Drawing;
using System.Media;
using Player=System.Windows.Media.MediaPlayer;
using System.Globalization;

partial class Beacon {
    static readonly CultureInfo inv=CultureInfo.InvariantCulture;
    readonly string soundFile=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"BeaconMessages","sound.txt");
    string clip="";
    double startTime,endTime;
    Player playback;
    SoundPlayer pop;
    readonly Timer cutoff=new Timer();
    static bool ValidClip(double a,double b,double duration){return a>=0&&b<=duration&&b-a>=0.999999&&b-a<=30;}
    void InitSound(){
        pop=new SoundPlayer(typeof(Beacon).Assembly.GetManifestResourceStream("Pop.wav"));pop.Load();
        cutoff.Tick+=delegate {StopAudio();};
        if(!File.Exists(soundFile))return;
        try{
            var parts=File.ReadAllLines(soundFile);
            if(parts[0]=="mute"){clip="mute";return;}
            double a=double.Parse(parts[1],inv),b=double.Parse(parts[2],inv);
            if(ValidClip(a,b,TimeSpan.MaxValue.TotalSeconds)&&LocalFile(parts[0])){clip=parts[0];startTime=a;endTime=b;}
        }catch(Exception){clip="";}
    }
    static bool LocalFile(string path){
        return !string.IsNullOrEmpty(path)&&path.Length>3&&path[1]==':'&&path[2]=='\\'&&File.Exists(path);
    }
    void StopAudio(){
        cutoff.Stop();if(pop!=null)pop.Stop();
        if(playback!=null){var player=playback;playback=null;player.Close();}
    }
    void PlayAlert(){PlayPart(clip,startTime,endTime,false);}
    void PlayPart(string file,double a,double b,bool previewing){
        StopAudio();if(file=="mute")return;
        if(!LocalFile(file)){pop.Play();return;}
        var player=new Player();playback=player;
        player.MediaFailed+=delegate {if(player!=playback)return;StopAudio();if(previewing)MessageBox.Show("Windows could not play this file. Try WAV or MP3.");else pop.Play();};
        player.MediaOpened+=delegate {
            if(player!=playback)return;
            if(!player.NaturalDuration.HasTimeSpan || !ValidClip(a,b,player.NaturalDuration.TimeSpan.TotalSeconds)){
                StopAudio();pop.Play();return;
            }
            player.Position=TimeSpan.FromSeconds(a);player.Volume=1;player.Play();
            cutoff.Interval=(int)Math.Min(30000,Math.Round(1000*(b-a)));cutoff.Start();
        };
        player.MediaEnded+=delegate {if(playback==player)StopAudio();};
        player.Open(new Uri(file));
    }
    void SoundDialog(){
        using(var window=Dialog("Beacon  /  Alert sound",505,402)){
            window.Font=new Font("Segoe UI",10);
            var info=new Label{Text="Use a file you own. Pick 1 to 30 seconds of audio.",Bounds=new Rectangle(22,15,468,30)};
            var source=new ComboBox{Bounds=new Rectangle(23,53,290,35),DropDownStyle=ComboBoxStyle.DropDownList};
            source.Items.AddRange(new object[]{"Beacon pop","Silent","My audio or video"});
            var pick=new FrostButton{Bounds=new Rectangle(325,50,155,35),Text="Choose file..."};
            var filename=new Label{Bounds=new Rectangle(22,97,458,40),AutoEllipsis=true};
            var left=new Label{Bounds=new Rectangle(22,146,210,25),Text="Start (seconds)"};
            var right=new Label{Bounds=new Rectangle(257,146,210,25),Text="End (seconds)"};
            var a=new NumericUpDown{Bounds=new Rectangle(24,174,207,36),DecimalPlaces=2,Increment=.1m};
            var b=new NumericUpDown{Bounds=new Rectangle(259,174,215,36),DecimalPlaces=2,Increment=.1m};
            var warning=new Label{Bounds=new Rectangle(22,218,461,53),ForeColor=accent};
            var play=new FrostButton{Bounds=new Rectangle(23,287,126,43),Text="Preview"};
            var stop=new FrostButton{Bounds=new Rectangle(161,287,94,43),Text="Stop"};
            var save=new FrostButton{Primary=true,Bounds=new Rectangle(324,287,155,43),Text="Save sound",FlatStyle=FlatStyle.Flat,BackColor=accent,ForeColor=Color.White};
            window.Controls.AddRange(new Control[]{info,source,pick,filename,left,right,a,b,warning,play,stop,save});
            foreach(Control c in window.Controls)c.Top+=45;
            Txt(window,"Alert sound",22,13,360,40,24,dark,true);
            window.FinishHeader(484,15);
            string candidate=clip=="mute"?"":clip;
            double duration=0;
            Player probe=null;
            Action validate=delegate {
                bool custom=source.SelectedIndex==2;
                a.Enabled=b.Enabled=custom&&duration>=1;
                bool ok=!custom||ValidClip((double)a.Value,(double)b.Value,duration);
                play.Enabled=ok&&source.SelectedIndex!=1;save.Enabled=ok;
                warning.ForeColor=ok?Ink(accent):cfg.Night?Color.LightSalmon:Color.Firebrick;
                warning.Text=custom?"Selection "+(b.Value-a.Value).ToString("0.00")+" s     •     30 seconds maximum"+(ok?"":"\nChoose a playable file and a range of 1 to 30 seconds."):"30 seconds maximum for custom clips.";
                if(!custom)filename.Text=source.SelectedIndex==0?"Default   /   1.1 seconds":"No notification audio";
            };
            Action load=delegate {
                if(probe!=null)probe.Close();duration=0;filename.Text="Choose a local audio or video file.";validate();
                if(source.SelectedIndex!=2||!LocalFile(candidate))return;
                var reader=new Player();probe=reader;filename.Text="Reading file...";
                reader.MediaFailed+=delegate {if(probe==reader&&!window.IsDisposed)filename.Text="Unsupported file. Try MP3 or WAV.";};
                reader.MediaOpened+=delegate {
                    if(reader!=probe||window.IsDisposed||source.SelectedIndex!=2)return;
                    if(!reader.NaturalDuration.HasTimeSpan){filename.Text="Unknown length. Try another file.";return;}
                    duration=reader.NaturalDuration.TimeSpan.TotalSeconds;
                    decimal max=Math.Floor((decimal)duration*100)/100;
                    a.Maximum=b.Maximum=max;
                    bool reuse=candidate==clip&&ValidClip(startTime,endTime,duration);
                    a.Value=reuse?Math.Min(max,(decimal)startTime):0;
                    b.Value=reuse?Math.Min(max,(decimal)endTime):Math.Min(12m,max);
                    filename.Text=max.ToString()+" s   /   "+Path.GetFileName(candidate);validate();
                };
                reader.Open(new Uri(candidate));
            };
            source.SelectedIndexChanged+=delegate {StopAudio();load();};
            a.ValueChanged+=delegate {validate();};b.ValueChanged+=delegate {validate();};
            pick.Click+=delegate {
                using(var dlg=new OpenFileDialog{Filter="Audio or video|*.wav;*.mp3;*.mp4;*.m4a;*.mov;*.wma;*.wmv;*.aac"}){
                    if(dlg.ShowDialog(window)!=DialogResult.OK)return;
                    candidate=dlg.FileName;if(source.SelectedIndex==2)load();else source.SelectedIndex=2;
                }
            };
            Func<string> selected=delegate {return source.SelectedIndex==0?"":source.SelectedIndex==1?"mute":candidate;};
            play.Click+=delegate {PlayPart(selected(),(double)a.Value,(double)b.Value,true);};
            stop.Click+=delegate {StopAudio();};
            save.Click+=delegate {
                try{File.WriteAllLines(soundFile,new[]{selected(),a.Value.ToString(inv),b.Value.ToString(inv)});}
                catch(IOException){MessageBox.Show("Could not save this setting.");return;}
                clip=selected();startTime=(double)a.Value;endTime=(double)b.Value;window.Close();
            };
            source.SelectedIndex=clip==""?0:clip=="mute"?1:2;
            PaintTheme(window);window.ShowDialog(this);StopAudio();if(probe!=null)probe.Close();
        }
    }
}
