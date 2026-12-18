// One session only. The already running CLR in SOLIDWORKS can retain the old class factory.
using System;
using System.Diagnostics;
using System.Collections.Generic;
using System.Security.Cryptography;
using System.Web.Script.Serialization;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using SolidWorks.Interop.sldworks;
using Env=System.Environment;
class PilotSession {
    static string folder=Path.GetDirectoryName(typeof(PilotSession).Assembly.Location);
    static void Trace(string s) {
        File.AppendAllText(Path.Combine(folder,"session.log"),DateTime.Now.ToString("s")+" "+s+Env.NewLine);
    }
    [DllImport("user32.dll")] static extern bool SetProcessDPIAware();
    [STAThread] static void Main(string[] args) {
        try {
            SetProcessDPIAware();
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.ThreadException+=(s,e)=>Trace(e.Exception.ToString());
            var sw=(ISldWorks)Marshal.GetActiveObject("SldWorks.Application");
            using(var parent=Process.GetProcessById(sw.GetProcessID()))
            using(var panel=new ModelDesk(sw))
            using(var timer=new Timer()) {
                // A session upgrade can hand over unsent drafts keyed by document.
                // Nothing is submitted or written to the transcript.
                var key="SOLIDPILOT_COMMUNITY_DRAFTS_"+parent.Id;
                var transfer=Env.GetEnvironmentVariable(key);
                Env.SetEnvironmentVariable(key,null);
                if(!String.IsNullOrEmpty(transfer)){
                    try{
                        var bytes=ProtectedData.Unprotect(Convert.FromBase64String(transfer),null,DataProtectionScope.CurrentUser);
                        var drafts=new JavaScriptSerializer().Deserialize<Dictionary<string,string>>(System.Text.Encoding.UTF8.GetString(bytes));
                        foreach(var pair in drafts)panel.PendingDrafts[pair.Key]=pair.Value;
                        Trace("Drafts restored "+panel.PendingDrafts.Count);
                    }catch(Exception ex){Trace("Draft handoff failed "+ex.GetType().Name);}
                }
                var prior=System.Drawing.Rectangle.Empty;
                bool started=false;int commits=0;
                timer.Interval=1200;
                timer.Tick+=delegate {
                    if(parent.HasExited || panel.IsDisposed || (!panel.Running && File.Exists(Path.Combine(folder,"exit-"+Process.GetCurrentProcess().Id+".flag")))) {Application.ExitThread();return;}
                    if(panel.Visible && prior!=panel.Bounds) {
                        Trace("1.9.12, SW PID "+parent.Id+" "+panel.Bounds+" shade "+panel.Shade.Bounds);
                        prior=panel.Bounds;
                    }
                    if(panel.Shade.Commits!=commits && (commits==0 || panel.Shade.Failure!=null)){
                        commits=panel.Shade.Commits;Trace(panel.Shade.Renderer+" isolated="+panel.Shade.Isolated+" error="+panel.Shade.AffinityError+" "+panel.Shade.Failure);
                    }
                    if(!started){started=true;Trace("Loaded "+panel.Visible);}
                };
                panel.TrackView();
                timer.Start();
                Application.Run();
            }
        } catch(Exception e) { Trace(e.ToString()); }
    }
}



