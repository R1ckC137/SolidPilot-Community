using System;
using System.Drawing;
using System.Windows.Forms;

internal sealed class PilotButton:Button {
    readonly bool primary,close;
    bool hover,held;
    internal PilotButton(string text,DialogResult value,bool main=false,bool cross=false) {
        primary=main;close=cross;Text=text;DialogResult=value;BackColor=PilotInk.Base;
        Font=PilotInk.Strong;FlatStyle=FlatStyle.Flat;FlatAppearance.BorderSize=0;Cursor=Cursors.Hand;
        UseVisualStyleBackColor=false;AccessibleName=close?"Закрити":text;TabStop=!close;
        Size=close?new Size(34,34):new Size(Math.Max(104,TextRenderer.MeasureText(text,Font).Width+32),40);
    }
    protected override void OnMouseEnter(EventArgs e){base.OnMouseEnter(e);hover=true;Invalidate();}
    protected override void OnMouseLeave(EventArgs e){base.OnMouseLeave(e);hover=held=false;Invalidate();}
    protected override void OnMouseDown(MouseEventArgs e){base.OnMouseDown(e);held=true;Invalidate();}
    protected override void OnMouseUp(MouseEventArgs e){base.OnMouseUp(e);held=false;Invalidate();}
    protected override void OnPaint(PaintEventArgs e){
        var g=e.Graphics;g.Clear(PilotInk.Base);
        var fill=primary?(held?PilotInk.Focus:hover?Color.FromArgb(219,229,243):Color.White):
            held?PilotInk.Edge:hover?PilotInk.Hover:PilotInk.Base;
        PilotInk.Box(g,ClientRectangle,Height/2,fill,Focused?PilotInk.Focus:primary||close?Color.Transparent:PilotInk.Edge);
        if(close)PilotInk.Glyph(g,"close",Width/2,Height/2,PilotInk.Dim);
        else TextRenderer.DrawText(g,Text,Font,ClientRectangle,primary?PilotInk.Field:PilotInk.Ink,PilotInk.Line|TextFormatFlags.HorizontalCenter);
    }
}

internal class PilotDialog:Form {
    readonly PilotButton close,ok,cancel;
    readonly bool resize;
    protected const int Pad=24;
    internal PilotDialog(string title,Size size,string go,string back,bool safe=false,bool canSize=false){
        Text=title;ShowInTaskbar=false;FormBorderStyle=FormBorderStyle.None;
        MaximizeBox=MinimizeBox=false;AutoScaleMode=AutoScaleMode.None;StartPosition=FormStartPosition.Manual;
        DoubleBuffered=true;Font=PilotInk.Body;ForeColor=PilotInk.Ink;BackColor=PilotInk.Base;
        resize=canSize;ClientSize=size;
        if(resize)MinimumSize=new Size(506,340);
        close=new PilotButton("",DialogResult.Cancel,false,true){TabIndex=99};
        ok=new PilotButton(go,DialogResult.OK,true){TabIndex=91};
        cancel=new PilotButton(back??"",DialogResult.Cancel){TabIndex=90,Visible=back!=null};
        Controls.AddRange(new Control[]{close,cancel,ok});
        AcceptButton=safe?cancel:ok;CancelButton=cancel;
        Resize+=delegate{PlaceButtons();};PlaceButtons();
    }
    protected override void OnLoad(EventArgs e){
        base.OnLoad(e);
        var parent=Owner;var a=parent==null?Screen.FromControl(this).WorkingArea:Screen.FromControl(parent).WorkingArea;
        var panel=parent as ChatPanel;
        var area=panel==null?Rectangle.Empty:Rectangle.Intersect(panel.ViewBounds,a);
        if(area.Width<Width || area.Height<Height)area=a;
        Location=new Point(area.Left+Math.Max(0,(area.Width-Width)/2),area.Top+Math.Max(0,(area.Height-Height)/2));
    }
    void PlaceButtons(){
        int right=ClientSize.Width-Pad,y=ClientSize.Height-60;
        close.Location=new Point(ClientSize.Width-50,13);
        ok.Location=new Point(right-ok.Width,y);cancel.Location=new Point(ok.Left-10-cancel.Width,y);
        PilotInk.Round(this,22);Invalidate();
    }
    protected override void WndProc(ref Message m){
        base.WndProc(ref m);
        if(m.Msg==0x84 && m.Result==(IntPtr)1){
            var p=PointToClient(new Point(unchecked((int)m.LParam.ToInt64())));
            if(p.Y<56)m.Result=(IntPtr)2; // draggable title
            else if(resize && p.X>Width-24 && p.Y>Height-24)m.Result=(IntPtr)17;
        }
    }
    protected override void OnPaint(PaintEventArgs e){
        base.OnPaint(e);var g=e.Graphics;
        PilotInk.Box(g,ClientRectangle,22,Color.Transparent,PilotInk.Edge);
        TextRenderer.DrawText(g,Text,PilotInk.Heading,new Rectangle(Pad,10,Width-82,40),PilotInk.Ink,PilotInk.Line);
        using(var p=new Pen(Color.FromArgb(54,59,66))){
            g.DrawLine(p,Pad,Height-80,Width-Pad,Height-80);
            if(resize)g.DrawLine(p,Width-22,Height-9,Width-9,Height-22);
        }
    }
    protected Label Caption(string s,int y,int height){
        var c=new Label{UseMnemonic=false,Text=s,Font=PilotInk.Body,ForeColor=PilotInk.Dim,
            Bounds=new Rectangle(Pad,y,ClientSize.Width-2*Pad,height),Anchor=AnchorStyles.Top|AnchorStyles.Left|AnchorStyles.Right};
        Controls.Add(c);return c;
    }
    internal static bool Ask(Form owner,string title,string message,string action,bool choice){
        using(var win=new PilotDialog(title,new Size(508,215),action,choice?"Скасувати":null,choice)){
            win.Caption(message,67,62);return win.ShowDialog(owner)==DialogResult.OK;
        }
    }
}

internal sealed class Fields:PilotDialog {
    readonly PilotText[] inputs;
    internal Fields(string title,string action,string[] labels,string[] values,bool settings=false)
        :base(title,new Size(settings?590:500,settings?612:407),action,"Скасувати"){
        inputs=new PilotText[labels.Length];
        int y=67;
        for(int i=0;i<inputs.Length;i++){
            bool multi=settings && i>=2;
            Caption(labels[i],y,24);y+=27;
            var input=new PilotText(multi,false){AccessibleName=labels[i],UseSystemPasswordChar=settings && i==0,Text=values[i]??""};
            inputs[i]=input;
            var wrap=new TextWell(input){TabIndex=i,Bounds=new Rectangle(Pad,y,Width-2*Pad,multi?102:42)};
            Controls.Add(wrap);y+=wrap.Height+16;
        }
        Shown+=delegate{inputs[0].Focus();};
    }
    internal string Value(int index){return inputs[index].Text;}
}

internal sealed class QuestionWindow:PilotDialog {
    internal readonly PilotText Answer;
    internal QuestionWindow(string text)
        :base("Запитання Codex",new Size(720,476),"Надіслати","Скасувати",false,true){
        var caption=Caption("Введи відповідь для Codex",63,25);
        int y=caption.Bottom+8;
        var display=new PilotText(true,true){AccessibleName="Запитання",Font=PilotInk.Body,
            Text=text.Replace("\r\n","\n").Replace("\n","\r\n")};
        var body=new TextWell(display){TabIndex=0,Bounds=new Rectangle(Pad,y,Width-Pad*2,Height-y-155),
            Anchor=AnchorStyles.Left|AnchorStyles.Top|AnchorStyles.Right|AnchorStyles.Bottom};
        Controls.Add(body);
        Answer=new PilotText(false,false){AccessibleName="Відповідь"};
        var entry=new TextWell(Answer){Bounds=new Rectangle(Pad,Height-142,Width-Pad*2,42),TabIndex=1,
            Anchor=AnchorStyles.Left|AnchorStyles.Right|AnchorStyles.Bottom};
        Controls.Add(entry);
        Shown+=delegate{ display.Select(0,0);display.Jump(0);Answer.Focus(); };
    }
}


