using System;
using System.ComponentModel;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

// The menus remain native ToolStrips for keyboard navigation, focus, and dismissal.
internal static class PilotInk {
    internal static readonly Color Base=OutlineButton.Bar, Edge=Color.FromArgb(73,78,85),
        Ink=Color.FromArgb(238,241,245), Dim=Color.FromArgb(180,188,199),
        Field=Color.FromArgb(23,26,30), Hover=Color.FromArgb(49,54,61),
        Pick=Color.FromArgb(40,45,52), Focus=Color.FromArgb(163,189,220);
    internal static readonly Font Body=new Font("Segoe UI",16,FontStyle.Regular,GraphicsUnit.Pixel),
        Small=new Font("Segoe UI",14,FontStyle.Regular,GraphicsUnit.Pixel),
        Strong=new Font("Segoe UI Semibold",16,FontStyle.Regular,GraphicsUnit.Pixel),
        Heading=new Font("Segoe UI Semibold",21,FontStyle.Regular,GraphicsUnit.Pixel),
        Mono=new Font("Consolas",16,FontStyle.Regular,GraphicsUnit.Pixel);
    internal const TextFormatFlags Line=TextFormatFlags.SingleLine|TextFormatFlags.NoPrefix|TextFormatFlags.EndEllipsis|TextFormatFlags.VerticalCenter|TextFormatFlags.NoPadding|TextFormatFlags.PreserveGraphicsClipping;
    internal static void Round(Control c,int r) {
        if(c.Width<2||c.Height<2)return;
        using(var p=GradientView.Rounded(0,0,c.Width,c.Height,r)) {
            var old=c.Region;c.Region=new Region(p);if(old!=null)old.Dispose();
        }
    }
    internal static void Box(Graphics g,Rectangle area,int r,Color fill,Color edge) {
        if(area.Width<3||area.Height<3)return;
        g.SmoothingMode=SmoothingMode.AntiAlias;
        using(var p=GradientView.Rounded(area.X+.5f,area.Y+.5f,area.Width-1.5f,area.Height-1.5f,r))
        using(var b=new SolidBrush(fill))using(var pen=new Pen(edge,1f)) {
            if(fill.A!=0)g.FillPath(b,p);if(edge.A!=0)g.DrawPath(pen,p);
        }
    }
    internal static void Glyph(Graphics g,string name,int x,int y,Color color) {
        if(String.IsNullOrEmpty(name))return;
        var state=g.Save();g.SmoothingMode=SmoothingMode.AntiAlias;g.TranslateTransform(x,y);
        using(var p=new Pen(color,1.65f)){
            p.StartCap=p.EndCap=LineCap.Round;p.LineJoin=LineJoin.Round;
            switch(name){
                case "tick":g.DrawLines(p,new[]{new Point(-6,0),new Point(-2,4),new Point(7,-5)});break;
                case "plus":g.DrawLine(p,-6,0,6,0);g.DrawLine(p,0,-6,0,6);break;
                case "close":g.DrawLine(p,-5,-5,5,5);g.DrawLine(p,5,-5,-5,5);break;
                case "permit":
                    g.DrawLines(p,new[]{new Point(0,-9),new Point(7,-6),new Point(7,0)});
                    g.DrawBezier(p,7,0,7,4,4,7,0,9);g.DrawBezier(p,0,9,-4,7,-7,4,-7,0);
                    g.DrawLines(p,new[]{new Point(-7,0),new Point(-7,-6),new Point(0,-9)});
                    g.DrawLines(p,new[]{new Point(-3,0),new Point(-1,2),new Point(3,-2)});break;
                case "new":
                    g.DrawLine(p,-1,-7,-6,-7);g.DrawArc(p,-8,-7,4,4,180,90);
                    g.DrawLine(p,-8,-5,-8,6);g.DrawArc(p,-8,4,4,4,90,90);g.DrawLine(p,-6,8,5,8);
                    g.DrawArc(p,3,4,4,4,0,90);g.DrawLine(p,7,6,7,1);
                    g.DrawPolygon(p,new[]{new Point(-3,3),new Point(-2,-1),new Point(6,-9),new Point(9,-6),new Point(1,2)});break;
                case "clip":
                    g.RotateTransform(39);g.DrawLine(p,6,-5,6,4);g.DrawArc(p,-6,-2,12,12,0,180);
                    g.DrawLine(p,-6,4,-6,-6);g.DrawArc(p,-6,-10,8,8,180,180);
                    g.DrawLine(p,2,-6,2,4);g.DrawArc(p,-2,2,4,4,0,180);g.DrawLine(p,-2,4,-2,-4);break;
                case "trail":
                    for(int i=-6;i<=6;i+=6){g.DrawLine(p,-3,i,7,i);g.DrawLine(p,-8,i,-7,i);}break;
                case "size":
                    g.RotateTransform(-45);
                    using(var rect=GradientView.Rounded(-10,-4,20,9,2))g.DrawPath(p,rect);
                    for(int i=-6;i<=6;i+=4)g.DrawLine(p,i,-4,i,-1);break;
                case "capture":
                    using(var rect=GradientView.Rounded(-9,-6,18,13,3))g.DrawPath(p,rect);
                    g.DrawEllipse(p,-4,-3,8,8);g.DrawLine(p,-3,-9,3,-9);break;
                case "settings":
                    for(int i=-6;i<=6;i+=6){int k=i==0?3:-3;g.DrawLine(p,-8,i,k-2,i);
                        g.DrawEllipse(p,k-2,i-2,4,4);g.DrawLine(p,k+2,i,8,i);}break;
            }
        }
        g.Restore(state);
    }
}

internal sealed class PilotEntry:ToolStripMenuItem {
    readonly string symbol;
    internal PilotEntry(string text,string icon,EventHandler act,bool on):base(text,null,act){
        symbol=icon;Checked=on;AutoToolTip=false;AccessibleName=text;Margin=Padding.Empty;
    }
    protected override void OnPaint(PaintEventArgs e){
        var g=e.Graphics;var ink=Enabled?PilotInk.Ink:Color.FromArgb(130,137,148);
        var r=new Rectangle(1,1,Width-2,Height-2);
        if((Selected&&Enabled)||Checked)
            PilotInk.Box(g,r,10,Pressed?PilotInk.Edge:Selected?PilotInk.Hover:PilotInk.Pick,Color.Transparent);
        int start=String.IsNullOrEmpty(symbol)?14:43,cy=Height/2;
        PilotInk.Glyph(g,symbol,22,cy,Enabled?PilotInk.Dim:ink);
        TextRenderer.DrawText(g,Text,Checked?PilotInk.Strong:PilotInk.Body,
            new Rectangle(start,0,Math.Max(10,Width-start-34),Height),ink,PilotInk.Line);
        if(Checked)PilotInk.Glyph(g,"tick",Width-20,cy,PilotInk.Ink);
    }
}

internal sealed class PilotMenu:ContextMenuStrip {
    sealed class Surface:ToolStripRenderer {
        protected override void OnRenderToolStripBackground(ToolStripRenderEventArgs e){e.Graphics.Clear(PilotInk.Base);}
        protected override void OnRenderToolStripBorder(ToolStripRenderEventArgs e){
            PilotInk.Box(e.Graphics,e.ToolStrip.ClientRectangle,17,Color.Transparent,PilotInk.Edge);
        }
        protected override void OnRenderSeparator(ToolStripSeparatorRenderEventArgs e){
            using(var p=new Pen(Color.FromArgb(58,63,70)))
                e.Graphics.DrawLine(p,12,e.Item.Height/2,e.Item.Width-12,e.Item.Height/2);
        }
    }
    readonly int width;
    internal PilotMenu(int menuWidth) {
        width=menuWidth;AutoSize=false;AutoClose=true;DoubleBuffered=true;
        ShowCheckMargin=false;ShowImageMargin=false;ShowItemToolTips=false;
        Font=PilotInk.Body;BackColor=PilotInk.Base;ForeColor=PilotInk.Ink;
        Padding=new Padding(7);Renderer=new Surface();DropShadowEnabled=true;
    }
    internal PilotEntry Entry(string text,string icon,EventHandler handler,bool on=false){
        var item=new PilotEntry(text,icon,handler,on);Items.Add(item);return item;
    }
    internal void Rule(){Items.Add(new ToolStripSeparator());}
    internal void Prepare(int maxWidth){
        int w=Math.Min(width,Math.Max(155,maxWidth));int h=14;
        SuspendLayout();Padding=new Padding(7);
        foreach(ToolStripItem i in Items){
            i.AutoSize=false;i.Margin=i is ToolStripSeparator?Padding.Empty:new Padding(7,h==14?5:0,7,0);
            i.Size=new Size(w-14,i is ToolStripSeparator?11:39);
            if(i.Available)h+=i.Height;
        }
        Size=new Size(w,h);ResumeLayout(true);PerformLayout();PilotInk.Round(this,17);
    }
    protected override void OnOpening(CancelEventArgs e){
        base.OnOpening(e);
        if(!e.Cancel)Prepare(maximum);
    }
    SnipMode snaps;
    protected override void OnOpened(EventArgs e){
        var owner=SourceControl==null?null:SourceControl.FindForm();
        while(owner!=null && !(owner is ChatPanel))owner=owner.Owner;
        if(owner!=null)snaps=((ChatPanel)owner).CapturePolicy;
        if(snaps!=null)snaps.Menu(true);
        base.OnOpened(e);
    }
    internal static bool KeepForSnip(bool active,ToolStripDropDownCloseReason reason){
        return active && reason==ToolStripDropDownCloseReason.AppFocusChange;
    }
    protected override void OnClosing(ToolStripDropDownClosingEventArgs e){
        if(snaps!=null && e.CloseReason==ToolStripDropDownCloseReason.AppFocusChange){
            snaps.Refresh();
            if(KeepForSnip(snaps.Active,e.CloseReason))e.Cancel=true;
        }
        base.OnClosing(e);
    }
    void DetachMode(){
        if(snaps!=null){snaps.Menu(false);snaps=null;}
    }
    protected override void OnClosed(ToolStripDropDownClosedEventArgs e){DetachMode();base.OnClosed(e);}
    protected override void Dispose(bool disposing){if(disposing)DetachMode();base.Dispose(disposing);}
    int maximum=1000;
    internal void Popup(Control button,Rectangle viewport,Rectangle bar,bool right){
        maximum=viewport.Width-16;Prepare(maximum);
        var r=button.RectangleToScreen(button.ClientRectangle);
        int x=right?r.Right-Width+6:r.Left-6;
        x=Math.Max(viewport.Left+8,Math.Min(x,viewport.Right-Width-8));
        int y=viewport.Top+bar.Top-9-Height;
        var local=button.PointToClient(new Point(x,y));
        Closed+=delegate {if(!button.IsDisposed && button.IsHandleCreated)button.BeginInvoke(new Action(Dispose));else Dispose();};
        Show(button,local,ToolStripDropDownDirection.BelowRight);
    }
    internal static PilotMenu Editor(TextBox field){
        var menu=new PilotMenu(205);
        bool edit=!field.ReadOnly;
        var undo=edit?menu.Entry("Скасувати ввід","",delegate{field.Undo();}):null;
        if(edit)menu.Rule();
        var cut=edit?menu.Entry("Вирізати","",delegate{field.Cut();}):null;
        var copy=menu.Entry("Копіювати","",delegate{field.Copy();});
        var paste=edit?menu.Entry("Вставити","",delegate{field.Paste();}):null;
        var erase=edit?menu.Entry("Видалити","",delegate{field.SelectedText="";}):null;
        menu.Rule();
        var all=menu.Entry("Виділити все","",delegate{field.SelectAll();});
        menu.Opening+=delegate {
            bool selected=field.SelectionLength!=0;
            copy.Enabled=selected && !field.UseSystemPasswordChar;all.Enabled=field.TextLength>0;
            if(edit){cut.Enabled=copy.Enabled;erase.Enabled=selected;undo.Enabled=field.CanUndo;
                try{paste.Enabled=Clipboard.ContainsText();}catch(System.Runtime.InteropServices.ExternalException){paste.Enabled=false;}}
        };
        field.Disposed+=delegate {menu.Dispose();};
        return menu;
    }
}

internal sealed class PilotHint:ToolTip {
    internal PilotHint(){
        OwnerDraw=true;BackColor=PilotInk.Base;ForeColor=PilotInk.Ink;ShowAlways=false;
        Popup+=delegate(object sender,PopupEventArgs e){
            var size=TextRenderer.MeasureText(GetToolTip(e.AssociatedControl),PilotInk.Small,new Size(460,0),
                TextFormatFlags.WordBreak|TextFormatFlags.NoPrefix);
            e.ToolTipSize=new Size(size.Width+20,size.Height+12);
        };
        Draw+=delegate(object sender,DrawToolTipEventArgs e){
            e.Graphics.Clear(PilotInk.Base);PilotInk.Box(e.Graphics,e.Bounds,6,Color.Transparent,PilotInk.Edge);
            TextRenderer.DrawText(e.Graphics,e.ToolTipText,PilotInk.Small,Rectangle.Inflate(e.Bounds,-9,-5),
                PilotInk.Ink,TextFormatFlags.WordBreak|TextFormatFlags.NoPrefix|TextFormatFlags.VerticalCenter);
        };
    }
}


