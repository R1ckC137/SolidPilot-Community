using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Drawing;
using System.Drawing.Imaging;
using System.Drawing.Drawing2D;
using System.Linq;
using System.Windows.Forms;

internal sealed class OutlineButton : Button
{
    internal static readonly Color Bar=Color.FromArgb(29,32,36);
    internal string Role="";
    private bool hover;
    protected override void OnMouseEnter(EventArgs e){base.OnMouseEnter(e); hover=true;Invalidate();}
    protected override void OnMouseLeave(EventArgs e){base.OnMouseLeave(e);hover=false;Invalidate();}
    protected override void OnPaint(PaintEventArgs e)
    {
        var g=e.Graphics; g.SmoothingMode=SmoothingMode.AntiAlias; g.Clear(Bar);
        bool send=Role=="send";
        if(send||hover) using(var b=new SolidBrush(send?(hover?Color.FromArgb(210,228,255):Color.White):Color.FromArgb(51,55,61))) {
            if(Role=="model")g.FillRectangle(b,ClientRectangle);
            else g.FillEllipse(b,1,1,Width-2,Height-2);
        }
        var col=!Enabled?Color.Gray:send?Bar:Color.FromArgb(229,233,239);
        g.TranslateTransform(Width/2f,Height/2f);
        using(var p=new Pen(col,1.8f)) using(var b=new SolidBrush(col)) {
            p.StartCap=p.EndCap=LineCap.Round;p.LineJoin=LineJoin.Round;
            switch(Role){
                case "send":
                    if(Text=="■") g.FillRectangle(b,-6,-6,12,12);
                    else {p.Width=2.3f;g.DrawLine(p,0,8,0,-8);g.DrawLines(p,new[]{new Point(-7,-1),new Point(0,-8),new Point(7,-1)});}
                    break;
                case "files":
                    g.DrawLine(p,-8,0,8,0);g.DrawLine(p,0,-8,0,8);
                    if(Text.Length>1)using(var dot=new SolidBrush(Color.FromArgb(119,172,255)))g.FillEllipse(dot,5,-13,7,7);
                    break;
                case "voice":
                    if(Text=="■"){g.FillRectangle(Brushes.OrangeRed,-6,-6,12,12);break;}
                    using(var r=GradientView.Rounded(-3.8f,-10,7.6f,13.5f,3.8f)) g.DrawPath(p,r);
                    g.DrawArc(p,-7.5f,-7,15,14,0,180);g.DrawLine(p,0,7,0,10);g.DrawLine(p,-3,10,3,10);break;
                case "history":
                    g.DrawArc(p,-9,-9,18,18,-158,300);g.DrawLines(p,new[]{new Point(-9,-9),new Point(-9,-3),new Point(-4,-3)});
                    g.DrawLines(p,new[]{new Point(0,-5),new Point(0,0),new Point(4,2)});break;
                case "fold":
                    if(Text=="open") {g.DrawEllipse(p,-10,-10,20,20);g.DrawEllipse(p,-3,-3,6,6);g.FillEllipse(b,4,-10,6,6);}
                    else g.DrawLine(p,-7,0,7,0);break;
                case "model":
                    g.ResetTransform();int y=Height/2;
                    g.DrawEllipse(p,4,y-11,22,22);g.DrawEllipse(p,11,y-4,8,8);
                    g.FillEllipse(b,19,y-12,7,7);g.FillEllipse(b,4,y+5,6,6);
                    using(var font=new Font("Segoe UI Semibold",16,FontStyle.Regular,GraphicsUnit.Pixel))
                    using(var fmt=new StringFormat{Alignment=StringAlignment.Near,LineAlignment=StringAlignment.Center,FormatFlags=StringFormatFlags.NoWrap,Trimming=StringTrimming.EllipsisCharacter})
                        g.DrawString(Text,font,b,new RectangleF(33,0,Width-55,Height),fmt);
                    g.DrawLines(p,new[]{new Point(Width-18,y-2),new Point(Width-14,y+2),new Point(Width-10,y-2)});
                    break;
            }
        }
    }
}

// Direct per-pixel alpha. The gradient never receives mouse input, even where text is opaque.
internal sealed class GradientView : Form
{
    [StructLayout(LayoutKind.Sequential,Pack=1)] struct Blend {public byte op,flags,alpha,format;}
    [DllImport("user32.dll", SetLastError=true)] static extern bool UpdateLayeredWindow(IntPtr hwnd, IntPtr dest,ref Point origin,ref Size sz,IntPtr src,ref Point pt,uint key,ref Blend blend,uint flags);
    [DllImport("gdi32.dll")] static extern IntPtr CreateCompatibleDC(IntPtr dc);
    [DllImport("gdi32.dll")] static extern IntPtr SelectObject(IntPtr dc,IntPtr target);
    [DllImport("gdi32.dll")] static extern bool DeleteDC(IntPtr dc);
    [DllImport("gdi32.dll")] static extern bool DeleteObject(IntPtr o);
    protected override bool ShowWithoutActivation {get{return true;}}
    protected override CreateParams CreateParams {get{var p=base.CreateParams;p.ExStyle|=fallback?0x080800A0:0x082800A0;return p;}}
    internal GradientView(){
        FormBorderStyle=FormBorderStyle.None;ShowInTaskbar=false;StartPosition=FormStartPosition.Manual;
        AutoScaleMode=AutoScaleMode.None;
    }
    internal static GraphicsPath Rounded(float x,float y,float w,float h,float r) {
        var p=new GraphicsPath();float d=Math.Min(2*r,Math.Min(w,h));
        p.AddArc(x,y,d,d,180,90);p.AddArc(x+w-d,y,d,d,270,90);p.AddArc(x+w-d,y+h-d,d,d,0,90);p.AddArc(x,y+h-d,d,d,90,90);p.CloseFigure();return p;
    }
    internal const int VisibleRows=4;
    static readonly float[] VisibilityByAge=new float[VisibleRows]{1f,.98f,.83f,.46f};
    static readonly float[] BlurByAge=new float[VisibleRows]{0,0,.24f,.91f};
    struct Row {public string who,line;public bool me;}
    static List<Row> LinesStatic(Graphics g,Font font,int width,List<ChatMessage> log) {
        var lines=new List<Row>();
        foreach(var item in log.AsEnumerable().Reverse().Take(12)) {
            string text=item.content??"";
            if(text.Length>4500)text=text.Substring(text.Length-4500);
            bool user=item.role=="user";
            string role=user?"Ти":"Codex";
            var rows=new List<Row>();
            foreach(var raw in text.Replace("\r","").Replace("**","").Replace("\u0060","").Split('\n')){
                var str=raw.Trim();
                while(str.Length>0) {
                    int count,number;
                    g.MeasureString(str,font,new SizeF(width,32),StringFormat.GenericTypographic,out count,out number);
                    if(count<=0)count=Math.Min(str.Length,Math.Max(1,width/12));
                    if(count<str.Length && Char.IsHighSurrogate(str[count-1])) count++;
                    rows.Add(new Row{who=role,line=str.Substring(0,count).TrimEnd(),me=user});
                    str=str.Substring(count).TrimStart();role="";
                }
            }
            rows.Reverse();lines.AddRange(rows);if(lines.Count>=VisibleRows) break;
        }
        return lines.Take(VisibleRows).ToList();
    }
    // Scale only the backdrop. Text contrast and the input stay independent.
    const double BackgroundStrength=.92;
    static readonly int[] alpha={0,40,121,206,239};
    static readonly float[] pos={0,.18f,.46f,.77f,1};
    static int ReferenceOpacity(double t){
        t=Math.Max(0,Math.Min(1,t));int n=1;
        while(n<pos.Length-1 && pos[n]<t)n++;
        double u=(t-pos[n-1])/(pos[n]-pos[n-1]);
        double a=(alpha[n-1]+u*(alpha[n]-alpha[n-1]))/255.0;
        return (int)Math.Round(255.0*a*(2.0-a));
    }
    static int BaseOpacity(double t){
        return (int)Math.Round(ReferenceOpacity(t)*BackgroundStrength);
    }
    // Match the value and slope of the original ramp at stop 20 of 64.
    // A zero slope at the clear edge lets the image behind it move smoothly.
    const int Steps=64, Join=20;
    const double FeatherEnd=(double)Join/Steps;
    static readonly double EndAlpha=BaseOpacity(FeatherEnd);
    static readonly double EndSlope=Join*(BaseOpacity(FeatherEnd+1.0/Steps)-EndAlpha);
    static double FeatherAlpha(double t){
        double u=Math.Max(0,t)/FeatherEnd;
        return u*u*((3-2*u)*EndAlpha+(u-1)*EndSlope);
    }
    internal static int OpacityAt(double t){
        return t<FeatherEnd?(int)Math.Round(FeatherAlpha(t)):BaseOpacity(t);
    }
    static ColorBlend MakeCurve(){
        var stops=Enumerable.Range(0,Steps+1).Select(i=>(float)i/Steps).Concat(pos).Distinct().OrderBy(x=>x).ToArray();
        return new ColorBlend{Positions=stops,Colors=stops.Select(u=>Color.FromArgb(BaseOpacity(u),8,11,16)).ToArray()};
    }
    static readonly ColorBlend Curve=MakeCurve();
    // Keep the original ink palette stable as the number of visible lines changes.
    static int RowTone(float t){int a=ReferenceOpacity(t);return 255-(int)Math.Round(243.0*a/255);}
    internal static bool DarkInk(int tone){return tone>=135;}
    static void DrawWords(Graphics g,string text,Font font,float x,float y,Color ink,float opacity,float blur){
        if(text.Length==0)return;
        var outline=DarkInk(ink.R)?Color.Black:Color.White;
        using(var pen=new SolidBrush(Color.FromArgb((int)(opacity*(blur>0?28:96)),outline)))
            g.DrawString(text,font,pen,x,y+1,StringFormat.GenericTypographic);
        if(blur==0) {
            using(var b=new SolidBrush(Color.FromArgb((int)(opacity*255),ink)))g.DrawString(text,font,b,x,y,StringFormat.GenericTypographic);
            return;
        }
        // Weighted neighbouring samples soften the glyph mask only, never the CAD model.
        for(int dy=-1;dy<=1;dy++)for(int dx=-1;dx<=1;dx++){
            float weight=(dx==0?2f:1f)*(dy==0?2f:1f)/16f;
            using(var b=new SolidBrush(Color.FromArgb((int)(Math.Min(1,opacity*1.18)*weight*255),ink)))
                g.DrawString(text,font,b,x+dx*blur,y+dy*blur,StringFormat.GenericTypographic);
        }
    }

    const int FadeMargin=20;
    // Find the first painted scanline, including the soft edge of a blurred
    // glyph. Line boxes alone would add the font's varying top bearing.
    static int FirstInk(Bitmap words) {
        var data=words.LockBits(new Rectangle(0,0,words.Width,words.Height),ImageLockMode.ReadOnly,PixelFormat.Format32bppPArgb);
        try {
            int[] row=new int[data.Width];
            for(int y=0;y<data.Height;y++){
                Marshal.Copy(IntPtr.Add(data.Scan0,y*data.Stride),row,0,row.Length);
                for(int x=0;x<row.Length;x++)if((row[x]>>24)!=0)return y;
            }
            return data.Height;
        } finally {words.UnlockBits(data);}
    }
    // Spatial rounding spreads fractional alpha across a row instead of
    // turning on a solid horizontal stripe. The pattern never changes in time.
    static void Feather(Graphics g,int width,int top,int depth,int rows){
        const int period=64;
        using(var tile=new Bitmap(period,rows,PixelFormat.Format32bppPArgb)){
            var data=tile.LockBits(new Rectangle(0,0,period,rows),ImageLockMode.WriteOnly,PixelFormat.Format32bppPArgb);
            try{
                var pixels=new int[period*rows];
                for(int y=0;y<rows;y++){
                    double a=FeatherAlpha((double)y/depth);
                    for(int x=0;x<period;x++){
                        double d=(((x*27+y*17)&(period-1))+.5)/period;
                        int opacity=(int)(a+d);
                        int r=(int)(a*8/255+d),green=(int)(a*11/255+d),b=(int)(a*16/255+d);
                        pixels[y*period+x]=(opacity<<24)|(r<<16)|(green<<8)|b;
                    }
                }
                Marshal.Copy(pixels,0,data.Scan0,pixels.Length);
            } finally {tile.UnlockBits(data);}
            using(var brush=new TextureBrush(tile,WrapMode.Tile)){
                brush.TranslateTransform(width,top);
                g.FillRectangle(brush,0,top,width,rows);
            }
        }
    }
    static void Background(Graphics g,Size size,int top){
        top=Math.Max(0,Math.Min(top,size.Height-1));
        int depth=size.Height-top,rows=(int)Math.Ceiling(depth*FeatherEnd);
        using(var brush=new LinearGradientBrush(new Point(0,top),new Point(0,size.Height),Color.Transparent,Color.Black)){
            brush.InterpolationColors=Curve;
            // Fill complete edge pixels, with no half-alpha seam at the tree.
            var smoothing=g.SmoothingMode;
            g.SmoothingMode=SmoothingMode.None;
            Feather(g,size.Width,top,depth,rows);
            if(depth>rows)g.FillRectangle(brush,0,top+rows,size.Width,depth-rows);
            g.SmoothingMode=smoothing;
        }
    }
    static void Transcript(Graphics g,Size size,int width,Rectangle bar,int baseline,int step,List<ChatMessage> log){
        float px=Math.Min(18f,step*.66f);
        using(var f=new Font("Segoe UI",px,FontStyle.Regular,GraphicsUnit.Pixel))
        using(var label=new Font("Segoe UI Semibold",px*.91f,FontStyle.Regular,GraphicsUnit.Pixel)){
            var rows=LinesStatic(g,f,Math.Max(80,width-155),log);
            if(rows.Count==0){Background(g,size,baseline+step-FadeMargin);return;}
            int start=Math.Max(0,baseline-(rows.Count-1)*step-2);
            using(var words=new Bitmap(size.Width,baseline+step-start+2,PixelFormat.Format32bppPArgb)){
                using(var ink=Graphics.FromImage(words)){
                    ink.TextRenderingHint=g.TextRenderingHint;
                    ink.SmoothingMode=g.SmoothingMode;
                    for(int i=rows.Count-1;i>=0;i--){
                        int y=baseline-i*step;
                        if(y<0||VisibilityByAge[i]<=0)continue;
                        var line=rows[i];
                        bool dark=DarkInk(RowTone((y+.42f*step)/size.Height));
                        var c=dark?Color.FromArgb(15,20,28):Color.FromArgb(239,243,250);
                        var tag=line.me?(dark?Color.FromArgb(30,37,47):Color.FromArgb(208,215,226)):(dark?Color.FromArgb(9,42,97):Color.FromArgb(172,205,255));
                        DrawWords(ink,line.who,label,bar.Left+14,y-start+1,tag,VisibilityByAge[i],BlurByAge[i]);
                        DrawWords(ink,line.line,f,bar.Left+94,y-start,c,VisibilityByAge[i],BlurByAge[i]);
                    }
                }
                Background(g,size,start+FirstInk(words)-FadeMargin);
                g.DrawImageUnscaled(words,0,start);
            }
        }
    }
    internal static Bitmap Draw(Size size, Rectangle bar, int baseline, int step, bool mini, bool reading, List<ChatMessage> log,int[] tone,int extraLeft=0) {
        int w=size.Width-extraLeft,h=size.Height;
        bar.Offset(extraLeft,0);
        var result=new Bitmap(size.Width,h,PixelFormat.Format32bppPArgb);
        using(var g=Graphics.FromImage(result)){
            g.TextRenderingHint=System.Drawing.Text.TextRenderingHint.AntiAliasGridFit;
            g.SmoothingMode=SmoothingMode.AntiAlias;
            if(!mini) {
                if(reading)Background(g,size,0);
                else if(step>=19)Transcript(g,size,w,bar,baseline,step,log);
                else Background(g,size,baseline+step-FadeMargin);
            }
            using(var outline=Rounded(bar.X,bar.Y,bar.Width-1,bar.Height-1,Math.Min(32,bar.Height/2f)))
            using(var fill=new SolidBrush(OutlineButton.Bar))
            using(var edge=new Pen(Color.FromArgb(66,224,228,234),1.1f)){
                g.FillPath(fill,outline);g.DrawPath(edge,outline);
            }
            if(!mini && w>=610){
                using(var rule=new Pen(Color.FromArgb(61,64,68)))g.DrawLine(rule,bar.Left+157,bar.Top+18,bar.Left+157,bar.Bottom-18);
            }
        }
        return result;
    }
    [DllImport("user32.dll",SetLastError=true)] static extern bool SetLayeredWindowAttributes(IntPtr hwnd,uint key,byte alpha,uint flags);
    [DllImport("user32.dll",EntryPoint="GetWindowLongW")] static extern int GetStyle(IntPtr h,int index);
    [DllImport("user32.dll",EntryPoint="SetWindowLongW")] static extern int PutStyle(IntPtr h,int index,int value);
    // The CAD selection pass can copy already composited pixels back to the
    // view. Keep the translucent HWND out of that copy. Never set an affinity
    // on the SOLIDWORKS frame, its viewport, or the interactive input form.
    [DllImport("user32.dll",SetLastError=true)] static extern bool SetWindowDisplayAffinity(IntPtr hwnd,uint value);
    [DllImport("user32.dll",SetLastError=true)] static extern bool GetWindowDisplayAffinity(IntPtr hwnd,out uint value);
    const uint ExcludeFromCapture=0x11;
    static bool SupportsExclusion(){
        try {
            // Older Windows treats 0x11 as MONITOR, which leaves a black box.
            int build;
            var value=Microsoft.Win32.Registry.GetValue(@"HKEY_LOCAL_MACHINE\SOFTWARE\Microsoft\Windows NT\CurrentVersion","CurrentBuildNumber",null);
            return int.TryParse(value as string,out build) && build>=19041;
        } catch {return false;}
    }
    internal static readonly bool CanExclude=SupportsExclusion();
    bool includeInCapture;
    internal bool Isolated {get;private set;}
    internal int AffinityError {get;private set;}
    internal bool SetCaptureMode(bool include){
        if(!CanExclude || !IsHandleCreated || IsDisposed)return false;
        uint requested=include?0:ExcludeFromCapture;
        uint actual;
        bool ok=SetWindowDisplayAffinity(Handle,requested);
        int error=ok?0:Marshal.GetLastWin32Error();
        if(GetWindowDisplayAffinity(Handle,out actual)){
            Isolated=actual==ExcludeFromCapture;
            ok=actual==requested;
        } else if(ok) Isolated=!include;
        AffinityError=ok?0:(error==0?-1:error);
        if(ok)includeInCapture=include;
        return ok;
    }
    protected override void OnHandleCreated(EventArgs e){
        base.OnHandleCreated(e);
        SetCaptureMode(includeInCapture);
    }
    GlassSurface surface;
    bool fallback;
    internal string Renderer {get{return surface!=null?"DirectComposition":fallback?"Layered":"None";}}
    internal string Failure {get;private set;}
    internal int Commits {get;private set;}
    protected override void OnPaintBackground(PaintEventArgs e){}
    protected override void OnPaint(PaintEventArgs e){}
    protected override void OnHandleDestroyed(EventArgs e) {
        if(surface!=null){surface.Dispose();surface=null;}
        Isolated=false;
        base.OnHandleDestroyed(e);
    }
    internal void Redraw(Rectangle area,Rectangle bar,int baseline,int step,bool mini,bool reading,List<ChatMessage> messages,int extraLeft=0) {
        if(area.Width<300||area.Height<120)return;
        if(Bounds!=area)Bounds=area;
        using(var b=Draw(area.Size,bar,baseline,step,mini,reading,messages,null,extraLeft)){
            if(!fallback) {
                try {
                    if(surface==null){
                        if(!SetLayeredWindowAttributes(Handle,0,255,2))throw new System.ComponentModel.Win32Exception(Marshal.GetLastWin32Error());
                        surface=new GlassSurface(Handle);
                        SetCaptureMode(includeInCapture);
                    }
                    surface.SetFrame(b);
                    Commits++;return;
                } catch(Exception e){
                    // Recover from unsupported devices / device removal without
                    // interrupting a chat. Reset WS_EX_LAYERED before using ULW.
                    Failure=e.GetType().Name+" "+e.HResult.ToString("X8")+" "+e.Message;
                    if(surface!=null){surface.Dispose();surface=null;}
                    fallback=true;
                    int style=GetStyle(Handle,-20)&~0x00200000;
                    PutStyle(Handle,-20,style&~0x00080000);PutStyle(Handle,-20,style|0x00080000);
                    SetCaptureMode(includeInCapture);
                }
            }
            PresentLegacy(area,b);Commits++;
        }
    }
    private void PresentLegacy(Rectangle area,Bitmap b) {
            var dc=CreateCompatibleDC(IntPtr.Zero);
            var hb=b.GetHbitmap(Color.FromArgb(0));var old=SelectObject(dc,hb);
            var xy=area.Location;var zero=Point.Empty;var sz=area.Size;var blend=new Blend{op=0,flags=0,alpha=255,format=1};
            try{
                if(!UpdateLayeredWindow(Handle,IntPtr.Zero,ref xy,ref sz,dc,ref zero,0,ref blend,2))
                    throw new System.ComponentModel.Win32Exception(Marshal.GetLastWin32Error());
            } finally {SelectObject(dc,old);DeleteObject(hb);DeleteDC(dc);}
    }
}


