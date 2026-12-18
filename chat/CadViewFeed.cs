using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using SolidWorks.Interop.sldworks;
using Thread=System.Threading.Thread;
using Env=System.Environment;

internal sealed class CadFrame {
    // A token from the producer, never an apartment-specific COM wrapper.
    internal object Identity;
    internal string Key,Title;
    internal IntPtr Owner,View;
    internal int[] VisibleBox;
    internal int TreeWidth;
    internal bool Missed;
    internal string[] LiveKeys;
}

// One producer per SW session. COM stays on SW's STA for an installed
// add-in and on a dedicated STA for the out-of-process session.
// The editor samples the latest completed snapshot without ever waiting.
internal sealed class CadViewFeed:IDisposable {
    readonly ISldWorks sw;
    sealed class Tracked {
        internal readonly IModelDoc2 Doc;
        internal readonly object Token=new object();
        internal Tracked(IModelDoc2 doc){Doc=doc;}
    }
    readonly Dictionary<string,Tracked> known=new Dictionary<string,Tracked>();
    internal readonly int ProcessId;
    CadFrame latest;
    bool reading;
    int lastSweep;
    volatile bool stopped;
    Timer nativePulse;
    internal bool Stopped {get{return stopped;}}
    internal CadViewFeed(ISldWorks app){
        sw=app;ProcessId=sw.GetProcessID();
    }
    internal void StartNative(){
        nativePulse=new Timer{Interval=250};
        nativePulse.Tick+=delegate{Capture();};
        nativePulse.Start();
        Capture();
    }
    internal void StartWorker(){
        var worker=new Thread(delegate(){
            while(!stopped){
                var watch=Stopwatch.StartNew();
                Capture();
                Thread.Sleep(Math.Max(80,250-(int)watch.ElapsedMilliseconds));
            }
        }){IsBackground=true,Name="SolidPilot CAD view"};
        worker.SetApartmentState(System.Threading.ApartmentState.STA);
        worker.Start();
    }
    internal CadFrame Take(){return System.Threading.Interlocked.Exchange(ref latest,null);}
    internal void Capture(){
        if(stopped||reading)return;
        reading=true;
        CadFrame f=new CadFrame();
        try{
            var doc=sw.IActiveDoc2;
            if(doc!=null){
                f.Key=ChatPanel.ProjectKey(doc);
                f.Title=doc.GetTitle();
                var view=doc.IActiveView;
                f.Owner=new IntPtr(sw.IFrameObject().GetHWndx64());
                if(view!=null) {
                    f.View=new IntPtr(view.GetViewHWndx64());
                    f.VisibleBox=view.GetVisibleBox() as int[];
                    f.TreeWidth=Math.Max(0,doc.GetFeatureManagerWidth());
                }
                Tracked knownTab;
                if(!known.TryGetValue(f.Key,out knownTab)||!Object.ReferenceEquals(knownTab.Doc,doc))
                    known[f.Key]=knownTab=new Tracked(doc);
                f.Identity=knownTab.Token;
            }
            // Inactive tabs don't need to be queried on every frame.
            if(known.Count>(doc==null?0:1) && (lastSweep==0||unchecked((uint)(Env.TickCount-lastSweep))>=2000)){
                lastSweep=Env.TickCount;
                foreach(var p in known.ToArray()){
                    if(p.Key==f.Key)continue;
                    try{
                        if(String.IsNullOrEmpty(p.Value.Doc.GetTitle()) || ChatPanel.ProjectKey(p.Value.Doc)!=p.Key)known.Remove(p.Key);
                    }catch(COMException e){
                        if((uint)e.ErrorCode!=0x80010001 && (uint)e.ErrorCode!=0x8001010A)known.Remove(p.Key);
                    }catch(InvalidComObjectException){known.Remove(p.Key);}
                }
            }
            // Discard a read spanning a tab switch.
            if(stopped||!Object.ReferenceEquals(doc,sw.IActiveDoc2))return;
            f.LiveKeys=known.Keys.ToArray();
        }catch(COMException){f.Missed=true;}
        catch(InvalidComObjectException){f.Missed=true;}
        catch(Exception ex){Debug.WriteLine(ex.GetType().Name);f.Missed=true;}
        finally{reading=false;}
        if(!stopped)System.Threading.Interlocked.Exchange(ref latest,f);
    }
    public void Dispose(){
        stopped=true;
        if(nativePulse!=null)nativePulse.Dispose();
    }
}

