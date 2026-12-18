using System;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Windows.Forms;

// The graphics window must not sample its own overlay on model selection.
// Restore normal capture before Windows freezes a frame, not after the snip.
internal sealed class SnipMode : IDisposable {
    [DllImport("user32.dll")]static extern IntPtr GetForegroundWindow();
    [DllImport("user32.dll")]static extern uint GetWindowThreadProcessId(IntPtr window,out uint pid);
    [DllImport("user32.dll")]static extern short GetAsyncKeyState(int key);
    [DllImport("kernel32.dll")]static extern uint GetCurrentProcessId();
    readonly GradientView glass;
    readonly Timer poll=new Timer{Interval=15};
    readonly uint cad,local;
    IntPtr previous;
    bool inPanel,inSnips,waiting,disposed;
    int lastSignal;
    int openMenus;
    internal void Menu(bool begin) {
        if(disposed)return;
        openMenus=Math.Max(0,openMenus+(begin?1:-1));Apply();
    }
    internal bool Always {get;private set;}
    internal bool Active {get;private set;}
    internal SnipMode(GradientView view,int swPid){
        glass=view;cad=(uint)swPid;local=GetCurrentProcessId();
        poll.Tick+=delegate{Refresh();};
        glass.VisibleChanged+=Visibility;
        Visibility(null,EventArgs.Empty);
    }
    void Visibility(object sender,EventArgs e){
        if(disposed)return;
        poll.Enabled=glass.Visible;
        if(poll.Enabled)Refresh();
        else{
            waiting=Active=false;previous=IntPtr.Zero;inPanel=inSnips=false;
            Apply();
        }
    }
    // Fn is handled by the keyboard. A short firmware tap may have been
    // released since the last tick, so also accept the recent-press bit.
    static bool SnapshotKey(int code){return (GetAsyncKeyState(code)&0x8001)!=0;}
    internal static bool Shortcut(bool print,bool f12,bool win,bool shift){
        return print || f12 || (win && shift);
    }
    internal static bool SnippingHost(string name){
        return String.Equals(name,"SnippingTool",StringComparison.OrdinalIgnoreCase)
            || String.Equals(name,"ScreenClippingHost",StringComparison.OrdinalIgnoreCase)
            || String.Equals(name,"ScreenSketch",StringComparison.OrdinalIgnoreCase);
    }
    internal void Refresh(){
        if(disposed || !glass.Visible)return;
        var front=GetForegroundWindow();
        if(front!=IntPtr.Zero && front!=previous){
            previous=front;
            uint pid;GetWindowThreadProcessId(front,out pid);
            inPanel=pid==cad || pid==local;inSnips=false;
            if(!inPanel && pid>0){
                try{using(var proc=Process.GetProcessById((int)pid))inSnips=SnippingHost(proc.ProcessName);}
                catch(ArgumentException){}catch(InvalidOperationException){}catch(System.ComponentModel.Win32Exception){}
            }
        }
        // Only F12, Print Screen and the snip modifiers are checked while CAD or
        // its panel has focus. No hook, keystroke stream or clipboard access.
        bool trigger=inPanel && Shortcut(SnapshotKey(0x2c),SnapshotKey(0x7b),
            SnapshotKey(0x5b)|SnapshotKey(0x5c),SnapshotKey(0x10));
        Step(Environment.TickCount,trigger,inSnips);
    }
    internal void Step(int now,bool trigger,bool snipping){
        if(snipping)waiting=false;
        else if(trigger){lastSignal=now;waiting=true;}
        else if(waiting && unchecked((uint)(now-lastSignal))>=2000)waiting=false;
        bool next=waiting||snipping;
        if(Active==next)return;
        Active=next;Apply();
    }
    bool Apply(){
        if(disposed || !glass.IsHandleCreated || !GradientView.CanExclude)return false;
        bool include=Always||Active||openMenus>0;
        return glass.Isolated!=include || glass.SetCaptureMode(include);
    }
    internal bool ToggleAlways(){
        Always=!Always;
        if(Apply())return true;
        Always=!Always;return false;
    }
    public void Dispose(){
        disposed=true;poll.Dispose();glass.VisibleChanged-=Visibility;
    }
}


