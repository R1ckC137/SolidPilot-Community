using System;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Windows.Forms;

// Leave selection, caret, IME and wrapping with the native edit control.
// The rail is only a view onto the actual wrapped lines, never a second buffer.
internal sealed class PilotText:TextBox {
    [DllImport("user32.dll",CharSet=CharSet.Auto)] static extern IntPtr SendMessage(IntPtr h,int msg,IntPtr w,IntPtr l);
    [StructLayout(LayoutKind.Sequential)]struct BoundsRect {public int left,top,right,bottom;}
    [DllImport("user32.dll",CharSet=CharSet.Auto)]static extern IntPtr SendMessage(IntPtr h,int msg,IntPtr w,ref BoundsRect r);
    internal event Action ViewChanged;
    int remainder;
    internal PilotText(bool multi,bool read){
        AutoSize=false;ReadOnly=read;Multiline=multi;WordWrap=multi;AcceptsReturn=multi && !read;
        BorderStyle=BorderStyle.None;Font=PilotInk.Body;BackColor=PilotInk.Field;ForeColor=PilotInk.Ink;
        ScrollBars=ScrollBars.None;ContextMenuStrip=PilotMenu.Editor(this);
    }
    protected override CreateParams CreateParams {
        get{var p=base.CreateParams;if(Multiline)p.Style|=0x40;return p;} // ES_AUTOVSCROLL
    }
    int Count(int msg){return IsHandleCreated && Multiline?(int)SendMessage(Handle,msg,IntPtr.Zero,IntPtr.Zero):0;}
    internal int First {get{return Count(0xce);}}
    internal int Total {get{return Math.Max(1,Count(0xba));}}
    int lineHeight;
    protected override void OnFontChanged(EventArgs e){lineHeight=0;base.OnFontChanged(e);}
    internal int LineHeight {
        get{
            if(lineHeight==0)lineHeight=Math.Max(1,TextRenderer.MeasureText("Mg",Font,Size.Empty,TextFormatFlags.NoPadding|TextFormatFlags.SingleLine).Height);
            return lineHeight;
        }
    }
    internal int Page {
        get{
            if(!IsHandleCreated || !Multiline)return 1;
            var r=new BoundsRect();SendMessage(Handle,0xb2,IntPtr.Zero,ref r);
            int h=r.bottom-r.top;
            return Math.Max(1,(h>0?h:ClientSize.Height)/LineHeight);
        }
    }
    internal int Limit {get{return Math.Max(0,Total-Page);}}
    internal void Jump(int wanted){
        if(!IsHandleCreated||!Multiline)return;
        int delta=Math.Max(0,Math.Min(Limit,wanted))-First;
        if(delta!=0)SendMessage(Handle,0xb6,IntPtr.Zero,new IntPtr(delta));
    }
    internal void Wheel(int delta){
        int lines=SystemInformation.MouseWheelScrollLines;
        if(lines==0)return;
        remainder+=delta;
        int clicks=remainder/SystemInformation.MouseWheelScrollDelta;
        remainder%=SystemInformation.MouseWheelScrollDelta;
        if(clicks!=0)Jump(First-clicks*(lines<0?Page:lines));
    }
    protected override void WndProc(ref Message m){
        if(m.Msg==0x20a && Multiline){
            Wheel(unchecked((short)(m.WParam.ToInt64()>>16)));m.Result=IntPtr.Zero;return;
        }
        base.WndProc(ref m);
        if(ViewChanged==null || !Multiline || !IsHandleCreated || IsDisposed)return;
        switch(m.Msg){
            case 0x05:case 0x0c:case 0x30:case 0x115:case 0x100:case 0x102:case 0x113:
            case 0xb1:case 0xb6:case 0xb7:case 0xc2:case 0x201:case 0x202:case 0x300:
            case 0x302:case 0x303:case 0x304:ViewChanged();break;
            case 0x200:if(Capture)ViewChanged();break;
        }
    }
}

internal sealed class ScrollRail:Control {
    readonly PilotText box;
    int pos=-1,limit=-1,shown,length,dragOffset;
    bool hot,dragging;
    internal ScrollRail(PilotText field){
        box=field;TabStop=false;AccessibleName="Прокручування";AccessibleRole=AccessibleRole.ScrollBar;
        SetStyle(ControlStyles.Selectable,false);DoubleBuffered=true;
        box.ViewChanged+=Sync;box.TextChanged+=OnChange;box.HandleCreated+=OnChange;box.VisibleChanged+=OnChange;
    }
    void OnChange(object sender,EventArgs e){Sync();}
    internal void Sync(){
        if(IsDisposed || Disposing || !box.IsHandleCreated || box.IsDisposed)return;
        int first=box.First,page=box.Page,total=box.Total;
        if(pos==first && shown==page && length==total)return;
        pos=first;shown=page;length=total;limit=Math.Max(0,total-page);
        if(limit==0 && dragging)Capture=false;
        Cursor=limit>0?Cursors.Hand:Cursors.Default;Invalidate();
    }
    internal Rectangle Thumb {
        get{
            if(limit<=0||Height<9)return Rectangle.Empty;
            int track=Height-2;
            int h=Math.Min(track-3,Math.Max(Math.Min(32,track/2),(int)Math.Round(track*shown/(double)length)));
            int w=hot||dragging?7:5;
            int y=1+(int)Math.Round((track-h)*Math.Min(pos,limit)/(double)limit);
            return new Rectangle((Width-w)/2,y,w,h);
        }
    }
    protected override void OnPaint(PaintEventArgs e){
        e.Graphics.Clear(BackColor);
        var thumb=Thumb;if(thumb.IsEmpty)return;
        if(hot || dragging)PilotInk.Box(e.Graphics,new Rectangle((Width-9)/2,0,9,Height),4,PilotInk.Hover,Color.Transparent);
        PilotInk.Box(e.Graphics,thumb,4,dragging?PilotInk.Ink:hot?PilotInk.Dim:Color.FromArgb(111,118,128),Color.Transparent);
    }
    protected override void OnMouseEnter(EventArgs e){base.OnMouseEnter(e);hot=true;Invalidate();}
    protected override void OnMouseLeave(EventArgs e){base.OnMouseLeave(e);hot=false;Invalidate();}
    protected override void OnMouseWheel(MouseEventArgs e){box.Wheel(e.Delta);var h=e as HandledMouseEventArgs;if(h!=null)h.Handled=true;}
    protected override void OnMouseDown(MouseEventArgs e){
        base.OnMouseDown(e);if(e.Button!=MouseButtons.Left || Thumb.IsEmpty)return;
        var t=Thumb;
        if(e.Y<t.Top || e.Y>=t.Bottom){box.Jump(pos+Math.Sign(e.Y-t.Top)*Math.Max(1,shown-1));return;}
        dragOffset=e.Y-t.Top;dragging=true;Capture=true;Invalidate();
    }
    protected override void OnMouseMove(MouseEventArgs e){
        base.OnMouseMove(e);if(!dragging || limit<=0)return;
        int travel=Math.Max(1,Height-2-Thumb.Height);
        box.Jump((int)Math.Round(Math.Max(0,Math.Min(travel,e.Y-dragOffset-1))*(double)limit/travel));
    }
    protected override void OnMouseUp(MouseEventArgs e){base.OnMouseUp(e);Capture=false;dragging=false;Invalidate();}
    protected override void OnMouseCaptureChanged(EventArgs e){base.OnMouseCaptureChanged(e);if(!Capture){dragging=false;Invalidate();}}
}

internal sealed class TextWell:Panel {
    internal readonly PilotText Edit;
    internal readonly ScrollRail Rail;
    readonly bool inline,history;
    internal TextWell(PilotText edit,bool inline=false,bool history=false){
        this.inline=inline;this.history=history;
        DoubleBuffered=true;TabStop=false;Edit=edit;BackColor=history||inline?PilotInk.Base:PilotInk.Field;
        Edit.BackColor=BackColor;Edit.ForeColor=PilotInk.Ink;Edit.TabIndex=0;Controls.Add(Edit);
        Edit.GotFocus+=delegate{Invalidate();};Edit.LostFocus+=delegate{Invalidate();};
        if(Edit.Multiline){Rail=new ScrollRail(Edit){BackColor=BackColor};Controls.Add(Rail);}
        Resize+=delegate{Fit();};Edit.FontChanged+=delegate{Fit();};
        MouseDown+=delegate{Edit.Focus();};Fit();
    }
    void Fit(){
        int x=inline?0:history?18:13;
        int y=inline?0:history?13:9;
        int height=Edit.Multiline?Height-2*y:Edit.PreferredHeight;
        int right=Rail!=null?(inline?14:22):13;
        if(Edit.Multiline && height>=Edit.LineHeight)height-=height%Edit.LineHeight;
        Edit.SetBounds(x,Math.Max(0,(Height-height)/2),Math.Max(8,Width-x-right),Math.Max(5,height));
        if(Rail!=null){Rail.SetBounds(Width-right,inline?1:y,inline?14:15,Math.Max(4,Height-2*y-(inline?2:0)));Rail.Sync();}
        if(!inline)PilotInk.Round(this,history?16:11);Invalidate();
    }
    protected override void OnMouseWheel(MouseEventArgs e){Edit.Wheel(e.Delta);}
    protected override void OnPaint(PaintEventArgs e){
        base.OnPaint(e);
        if(!inline)PilotInk.Box(e.Graphics,ClientRectangle,history?16:11,Color.Transparent,
            Edit.Focused&&!Edit.ReadOnly?PilotInk.Focus:PilotInk.Edge);
    }
}


