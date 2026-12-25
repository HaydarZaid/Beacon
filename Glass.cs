using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

static class Glass {
    // ButtonBase may skip background painting. Never blend over the contents
    // of a shared WinForms buffer, which may still contain another control.
    public static void Backdrop(Graphics g,Control control,bool night,Action<Graphics> surface=null){
        Point origin=Point.Empty;
        for(Control c=control;c!=null && !(c is Form);c=c.Parent)origin.Offset(c.Location);
        g.FillRectangle(night?Brushes.Black:Brushes.White,control.ClientRectangle);
        g.DrawImageUnscaled(Sky(night),-origin.X,-origin.Y);
        var parent=control.Parent as FrostPanel;
        if(parent!=null||surface!=null){
            var state=g.Save();
            g.TranslateTransform(-control.Left,-control.Top);
            if(parent!=null)parent.DrawSurface(g,false);
            if(surface!=null)surface(g);
            g.Restore(state);
        }
    }
    public static Color Rgb(int c){return Color.FromArgb(255,(c>>16)&255,(c>>8)&255,c&255);}
    public static Color Ink(bool night){return Rgb(night?0xeaeae9:0x1d1d1f);}
    public static Color Tone(bool night){return Rgb(night?0xbdbdbd:0x54545c);}
    public static Color Field(bool night){return night?Rgb(0x222223):Color.White;}
    public static readonly Color Blue=Rgb(0x799bff),BlueText=Rgb(0xadc2ff);
    static Bitmap[] walls=new Bitmap[3],haze=new Bitmap[2];
    public static void Frost(Graphics g,Rectangle rect,bool night,Point location,int radius){
        int k=night?1:0;
        if(haze[k]==null){
            var cached=new Bitmap(860,680);
            using(var small=new Bitmap(Sky(night),22,18))
            using(var surface=Graphics.FromImage(cached)){
                surface.InterpolationMode=InterpolationMode.HighQualityBicubic;
                surface.DrawImage(small,new Rectangle(-40,-40,940,760));
            }
            haze[k]=cached;
        }
        var state=g.Save();
        using(var p=Round(new Rectangle(rect.X+1,rect.Y+1,rect.Width-2,rect.Height-2),radius)){
            g.SetClip(p,CombineMode.Intersect);
            g.DrawImageUnscaled(haze[k],-location.X,-location.Y);
        }
        g.Restore(state);
        Pane(g,rect,night,radius);
    }
    public static GraphicsPath Round(RectangleF r,float rad){
        var path=new GraphicsPath();float d=Math.Min(2*rad,Math.Min(r.Width,r.Height));
        path.AddArc(r.Left,r.Top,d,d,180,90);path.AddArc(r.Right-d,r.Top,d,d,270,90);
        path.AddArc(r.Right-d,r.Bottom-d,d,d,0,90);path.AddArc(r.Left,r.Bottom-d,d,d,90,90);
        path.CloseFigure();return path;
    }
    // Soft, off-canvas highlights leave the centre quiet for text.
    static void Reflection(Graphics g,int x,int y,int w,int h,bool night){
        using(var p=new GraphicsPath()){
            p.AddEllipse(x-w,y-h,2*w,2*h);
            using(var b=new PathGradientBrush(p)){
                Color shadow=Color.FromArgb(night?100:21,0,0,0);
                Color light=Color.FromArgb(night?37:218,Color.White);
                b.InterpolationColors=new ColorBlend{
                    Positions=new[]{0f,.035f,.10f,.27f,.52f,1f},
                    Colors=new[]{Color.Transparent,light,Color.FromArgb(light.A/3,Color.White),
                                 Color.Transparent,shadow,Color.Transparent}
                };
                g.FillPath(b,p);
            }
        }
    }
    static void Mist(Graphics g,Rectangle area,Color tint){
        using(var path=new GraphicsPath()){
            path.AddEllipse(area);
            using(var b=new PathGradientBrush(path)){
                b.CenterColor=tint;b.SurroundColors=new[]{Color.FromArgb(0,tint)};
                b.SetSigmaBellShape(1);g.FillPath(b,path);
            }
        }
    }
    public static Bitmap Sky(bool n,bool caption=false){
        int ix=n?(caption?2:1):0;if(walls[ix]!=null)return walls[ix];
        var bmp=new Bitmap(860,caption&&n?64:680);
        using(var g=Graphics.FromImage(bmp)){
            g.SmoothingMode=SmoothingMode.AntiAlias;
            if(n&&!caption){
                g.Clear(Rgb(0x191918));
                Mist(g,new Rectangle(-63,-473,1570,921),Rgb(0x525257));
                Mist(g,new Rectangle(-310,-49,602,699),Rgb(0x343630));
                Mist(g,new Rectangle(93,197,925,653),Rgb(0x222222));
            }else{
                using(var b=new LinearGradientBrush(new Rectangle(0,0,860,680),Rgb(n?0x202023:0xf6f6f8),Rgb(n?0x09090b:0xdcdde2),55f))
                    g.FillRectangle(b,0,0,860,680);
                Reflection(g,905,-100,620,496,n);
                Reflection(g,943,-105,490,371,n);
                Reflection(g,-167,790,655,488,n);
            }
        }
        walls[ix]=bmp;return bmp;
    }
    public static void Pane(Graphics g,Rectangle bounds,bool night,int radius=20,bool selected=false,bool hot=false,bool caption=false){
        if(bounds.Width<3||bounds.Height<3)return;
        var state=g.Save();g.SmoothingMode=SmoothingMode.AntiAlias;
        var r=new RectangleF(bounds.X+1,bounds.Y+1,bounds.Width-2,bounds.Height-2);
        bool smoke=night&&!caption;
        Color a=selected?Rgb(night?0x484950:0x317dfe):Color.FromArgb(night?38:174,Color.White);
        Color b=selected?Rgb(night?0x323338:0x1556cb):Color.FromArgb(night?10:72,Color.White);
        if(smoke&&!selected){
            a=bounds.Height<=58?Color.FromArgb(85,16,16,16):Color.FromArgb(56,78,78,80);
            b=Color.FromArgb(72,22,22,21);
        }
        using(var path=Round(r,radius))
        using(var fill=new LinearGradientBrush(r,a,b,86f))
        using(var sheen=new LinearGradientBrush(r,Color.White,Color.Transparent,65f))
        using(var rim=new Pen(sheen,1.35f)){
            Color bright=Color.FromArgb(smoke?(selected?96:52):night||selected?154:255,Color.White);
            Color dim=night||selected?Color.FromArgb(smoke?14:24,Color.White):Color.FromArgb(34,65,66,78);
            sheen.InterpolationColors=new ColorBlend{
                Positions=new[]{0f,.33f,.66f,1f},
                Colors=new[]{bright,dim,dim,Color.FromArgb(smoke?43:night||selected?95:230,Color.White)}
            };
            rim.Brush=sheen;
            using(var shade=new Pen(Color.FromArgb(night?42:19,0,0,0),2.5f))g.DrawPath(shade,path);
            g.FillPath(fill,path);
            if(bounds.Height<=58){
                var inner=r;inner.Inflate(-1.4f,-1.4f);
                using(var lip=Round(inner,radius-1.4f))
                using(var light=new LinearGradientBrush(inner,Color.FromArgb(smoke?14:night?43:150,Color.White),Color.Transparent,90f))
                using(var shine=new Pen(light,1.2f))g.DrawPath(shine,lip);
            }
            if(hot)using(var h=new SolidBrush(Color.FromArgb(night?34:21,night?Color.White:Rgb(0x278aff))))g.FillPath(h,path);
            g.DrawPath(rim,path);
        }
        g.Restore(state);
    }
    public static void Icon(Graphics g,string symbol,int x,int y,int size,Color c){
        using(var font=new Font("Segoe MDL2 Assets",size,FontStyle.Regular,GraphicsUnit.Pixel))
        TextRenderer.DrawText(g,symbol,font,new Rectangle(x-size/2-2,y-size/2-2,size+4,size+4),c,TextFormatFlags.HorizontalCenter|TextFormatFlags.VerticalCenter|TextFormatFlags.NoPadding|TextFormatFlags.PreserveGraphicsClipping);
    }
    public static string Symbol(string title){
        if(title=="Updates"||title.StartsWith("Update to "))return "\uE895";
        switch(title){
           case "Tutorials":return "\uE714";case "Test alert":return "\uEA8F";case "Sound":return "\uE767";
           case "Settings":return "\uE713";case "Messages":return "\uE8BD";case "Analytics":return "\uE9D2";
           case "Keep in tray":return "\uE74A";case "Change connection":return "\uE895";
           case "Choose Beacon.txt":return "\uE8B7";case "Find it":return "\uE721";
           case "Use Bluetooth":return "\uE702";case "Use iCloud Drive":return "\uE753";
           case "Clear history":case "Clear data":return "\uE74D"; case "Back":return "\uE72B";
           default:return "";
        }
    }
}

sealed class FrostButton:Button{
    public bool Primary, Night, Segment, Chapter;
    public Rectangle Highlight;
    public int Caption;
    public Action<Graphics> ParentSurface;
    bool over,down;
    public FrostButton(){
        SetStyle(ControlStyles.Opaque|ControlStyles.SupportsTransparentBackColor|ControlStyles.UserPaint|ControlStyles.OptimizedDoubleBuffer,true);
        FlatStyle=FlatStyle.Flat;FlatAppearance.BorderSize=0;BackColor=Color.Transparent;UseVisualStyleBackColor=false;
        Cursor=Cursors.Hand;
    }
    // Simulate a shared drawing buffer reused for two different chapter buttons.
    internal static bool RepaintTest(){
        foreach(bool night in new[]{true,false})
        using(var button=new FrostButton{Chapter=true,Night=night,Bounds=new Rectangle(24,75,422,39)})
        using(var canvas=new Bitmap(button.Width,button.Height))
        using(var g=Graphics.FromImage(canvas))
        using(var paint=new PaintEventArgs(g,button.ClientRectangle)){
            button.Text="01     Choose a message trigger";
            button.OnPaint(paint);
            using(var clean=(Bitmap)canvas.Clone()){
                button.Text="05     Move Find Contacts";button.Primary=true;button.OnPaint(paint);
                button.Text="01     Choose a message trigger";button.Primary=false;button.OnPaint(paint);
                for(int y=0;y<canvas.Height;y++)for(int x=0;x<canvas.Width;x++)
                    if(clean.GetPixel(x,y)!=canvas.GetPixel(x,y))return false;
            }
        }
        return true;
    }
    protected override void OnMouseEnter(EventArgs e){over=true;base.OnMouseEnter(e);Invalidate();}
    protected override void OnMouseLeave(EventArgs e){over=down=false;base.OnMouseLeave(e);Invalidate();}
    protected override void OnMouseDown(MouseEventArgs e){down=true;base.OnMouseDown(e);Invalidate();}
    protected override void OnMouseUp(MouseEventArgs e){down=false;base.OnMouseUp(e);Invalidate();}
    protected override void OnPaint(PaintEventArgs e){
        var g=e.Graphics;
        Glass.Backdrop(g,this,Night,ParentSurface);
        Rectangle box=ClientRectangle;box.Inflate(down?-3:-1,down?-3:-1);
        bool shared=Segment||(Chapter&&ParentSurface!=null);
        // The window buttons keep their original glass, including the tint
        // underneath the translucent fill. Only the outside follows the theme.
        if(Caption!=0&&Night){
            var state=g.Save();
            using(var tint=new TextureBrush(Glass.Sky(true,true))){
                tint.TranslateTransform(-Left,-Top);
                g.SmoothingMode=SmoothingMode.AntiAlias;
                g.FillEllipse(tint,box.X+1,box.Y+1,box.Width-2,box.Height-2);
            }
            g.Restore(state);
        }
        if(!shared&&(Primary||over||!Chapter))Glass.Pane(g,box,Night,Chapter?13:box.Height/2,Primary,over,Caption!=0);
        if(shared&&over&&!Primary)Glass.Pane(g,box,Night,Chapter?13:box.Height/2,false,true);
        Color fg=!Enabled?(Night?Glass.Rgb(0x97979c):Glass.Rgb(0x737378)):Primary?Color.White:Glass.Ink(Night);
        if(Caption!=0){
            fg=Glass.Rgb(Night?0xf5f5f7:0x1d1d1f);
            g.SmoothingMode=SmoothingMode.AntiAlias;
            int x=Width/2,y=Height/2+(down?1:0);
            if(over&&Caption==2){g.FillEllipse(Brushes.Crimson,box);fg=Color.White;}
            using(var p=new Pen(fg,1.6f)){
                p.StartCap=p.EndCap=LineCap.Round;
                if(Caption==1)g.DrawLine(p,x-5,y,x+5,y);
                else{g.DrawLine(p,x-4,y-4,x+4,y+4);g.DrawLine(p,x+4,y-4,x-4,y+4);}
            }
            if(Focused&&ShowFocusCues)using(var p=new Pen(fg))g.DrawEllipse(p,4,4,Width-9,Height-9);
            return;
        }
        string s=Glass.Symbol(Text);
        int tw=TextRenderer.MeasureText(g,Text,Font,Size.Empty,TextFormatFlags.NoPadding).Width;
        int icon=s!=""&&Width>=tw+34?22:0;
        int left=Chapter?18:Math.Max(4,(Width-tw-icon)/2);
        var rect=new Rectangle(left+icon,down?1:0,Width-left-icon-4,Height);
        if(shared&&!Night){
            // The moving highlight can cross a word. Keep its two halves
            // legible independently until the slide comes to rest.
            DrawLabel(g,s,icon,left,rect,Glass.Ink(false));
            var state=g.Save();
            var mask=Highlight;mask.Offset(-Left,-Top);
            g.SetClip(mask,CombineMode.Intersect);
            DrawLabel(g,s,icon,left,rect,Color.White);
            g.Restore(state);
        }else DrawLabel(g,s,icon,left,rect,fg);
        if(Focused&&ShowFocusCues)using(var p=new Pen(fg,1.4f))using(var path=Glass.Round(new Rectangle(4,4,Width-9,Height-9),Height/2))g.DrawPath(p,path);
    }
    void DrawLabel(Graphics g,string symbol,int icon,int left,Rectangle rect,Color fg){
        if(icon>0)Glass.Icon(g,symbol,left+8,Height/2,15,Night&&Primary?Glass.BlueText:fg);
        TextRenderer.DrawText(g,Text,Font,rect,fg,TextFormatFlags.NoPrefix|TextFormatFlags.VerticalCenter|TextFormatFlags.EndEllipsis|TextFormatFlags.SingleLine|TextFormatFlags.NoPadding|TextFormatFlags.PreserveGraphicsClipping);
        if(Chapter&&Primary)Glass.Icon(g,"\uE768",Width-22,Height/2,13,fg);
    }
}

sealed class FrostSwitch:CheckBox{
    public bool Night;
    public Action<Graphics> ParentSurface;
    readonly Glide thumb;
    public FrostSwitch(){
        SetStyle(ControlStyles.Opaque|ControlStyles.SupportsTransparentBackColor|ControlStyles.OptimizedDoubleBuffer|ControlStyles.UserPaint,true);
        BackColor=Color.Transparent;Cursor=Cursors.Hand;
        thumb=new Glide(delegate{Invalidate();});
        CheckedChanged+=delegate{thumb.Move(Checked?1:0,IsHandleCreated&&Visible?155:0);};
        Disposed+=delegate{thumb.Dispose();};
    }
    protected override void OnPaint(PaintEventArgs e){
        var g=e.Graphics;
        Glass.Backdrop(g,this,Night,ParentSurface);
        g.SmoothingMode=SmoothingMode.AntiAlias;
        var box=new Rectangle(Width-52,3,50,26);
        using(var p=Glass.Round(box,13))using(var fill=new SolidBrush(Glass.Rgb(!Enabled?0x848489:Checked?(Night?0x6388ed:0x28b455):Night?0x5e5e63:0xb3b3b9)))g.FillPath(fill,p);
        float x=box.Left+3+(float)thumb.Value*24;
        float swell=(float)Math.Sin(thumb.Value*Math.PI)*2;
        g.FillEllipse(Brushes.White,x-swell,6,20+2*swell,20);
        TextRenderer.DrawText(g,Text,Font,new Rectangle(0,0,Width-60,Height),Enabled?Glass.Ink(Night):Glass.Tone(Night),TextFormatFlags.NoPadding|TextFormatFlags.VerticalCenter|TextFormatFlags.SingleLine|TextFormatFlags.EndEllipsis);
        if(Focused&&ShowFocusCues)ControlPaint.DrawFocusRectangle(g,ClientRectangle);
    }
}

sealed class FrostPanel:Panel{
    public bool Night;
    public string Symbol;
    public bool Field;
    public FrostPanel(){SetStyle(ControlStyles.Selectable,true);TabStop=false;DoubleBuffered=true;BackColor=Color.Transparent;}
    protected override void OnPaint(PaintEventArgs e){
        DrawSurface(e.Graphics);
        base.OnPaint(e);
    }
    public void DrawSurface(Graphics g,bool decorations=true){
        var point=Location;
        if(Parent!=null&&Parent.Parent!=null)point.Offset(Parent.Location);
        if(Field){
            g.SmoothingMode=SmoothingMode.AntiAlias;
            using(var path=Glass.Round(new Rectangle(1,1,Width-2,Height-2),Height/2))
            using(var b=new SolidBrush(Glass.Field(Night)))
            using(var p=new Pen(Color.FromArgb(104,Glass.Tone(Night)))){
                g.FillPath(b,path);g.DrawPath(p,path);
            }
            Glass.Icon(g,"\uE721",21,Height/2,16,Glass.Tone(Night));
        }else Glass.Frost(g,ClientRectangle,Night,point,25);
        if(decorations&&!string.IsNullOrEmpty(Symbol)){
            Glass.Pane(g,new Rectangle(Width-66,14,49,49),Night,24);
            Glass.Icon(g,Symbol,Width-42,38,22,Glass.Ink(Night));
        }
    }
}


sealed class FrostScroll:Control {
    public int Maximum=3;
    int index,grab=-1;
    public event EventHandler ValueChanged;
    public int Value{
        get{return index;}
        set{int next=Math.Min(Math.Max(0,Maximum-3),Math.Max(0,value));if(next==index)return;
            index=next;Invalidate();if(ValueChanged!=null)ValueChanged(this,EventArgs.Empty);}
    }
    public FrostScroll(){
        SetStyle(ControlStyles.SupportsTransparentBackColor|ControlStyles.OptimizedDoubleBuffer|ControlStyles.UserPaint,true);
        BackColor=Color.Transparent;TabStop=false;Cursor=Cursors.Hand;
    }
    int Thumb{get{return Math.Max(23,Height*4/(Maximum+1));}}
    int Y{get{return (Height-Thumb)*index/Math.Max(1,Maximum-3);}}
    void Drag(int y){Value=(int)Math.Round((double)(y-grab)*(Maximum-3)/Math.Max(1,Height-Thumb));}
    protected override void OnMouseDown(MouseEventArgs e){Capture=true;grab=e.Y>=Y&&e.Y<Y+Thumb?e.Y-Y:Thumb/2;Drag(e.Y);}
    protected override void OnMouseMove(MouseEventArgs e){if(Capture&&grab>=0)Drag(e.Y);}
    protected override void OnMouseUp(MouseEventArgs e){grab=-1;Capture=false;}
    protected override void OnPaint(PaintEventArgs e){
        if(Parent is FrostPanel)Glass.Backdrop(e.Graphics,this,((FrostPanel)Parent).Night);
        e.Graphics.SmoothingMode=SmoothingMode.AntiAlias;
        using(var brush=new SolidBrush(Color.FromArgb(115,ForeColor)))
        using(var path=Glass.Round(new Rectangle(6,Y,5,Thumb),2.5f))e.Graphics.FillPath(brush,path);
    }
}
