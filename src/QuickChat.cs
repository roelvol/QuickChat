using System;
using System.IO;
using System.Drawing;
using System.Windows.Forms;
using System.Runtime.InteropServices;
using System.Diagnostics;
class QuickChat : Form {
    [DllImport("user32.dll")] static extern bool RegisterHotKey(IntPtr hwnd,int id,uint modifiers,uint key);
    [DllImport("user32.dll")] static extern bool UnregisterHotKey(IntPtr hwnd,int id);
    NotifyIcon tray;
    static string Edge() {
        foreach(string root in new[]{Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86),Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles),Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData)}) {
            if(String.IsNullOrEmpty(root)) continue;
            string path=Path.Combine(root,@"Microsoft\Edge\Application\msedge.exe");
            if(File.Exists(path)) return path;
        }
        throw new FileNotFoundException("Microsoft Edge could not be found.");
    }
    delegate bool Callback(IntPtr w,IntPtr data);
    [DllImport("user32.dll")] static extern bool EnumWindows(Callback callback,IntPtr data);
    [DllImport("user32.dll")] static extern bool IsWindowVisible(IntPtr w);
    [DllImport("user32.dll")] static extern bool IsIconic(IntPtr w);
    [DllImport("user32.dll")] static extern bool ShowWindow(IntPtr w,int mode);
    [DllImport("user32.dll")] static extern bool SetForegroundWindow(IntPtr w);
    [DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(IntPtr w,out int pid);
    [DllImport("user32.dll",CharSet=CharSet.Unicode)] static extern int GetWindowText(IntPtr w,System.Text.StringBuilder s,int n);
    [DllImport("user32.dll",CharSet=CharSet.Unicode)] static extern int GetClassName(IntPtr w,System.Text.StringBuilder s,int n);
    [DllImport("user32.dll",CharSet=CharSet.Unicode)] static extern bool SetProp(IntPtr w,string key,IntPtr value);
    [DllImport("user32.dll",CharSet=CharSet.Unicode)] static extern IntPtr GetProp(IntPtr w,string key);
    [DllImport("user32.dll",CharSet=CharSet.Unicode)] static extern IntPtr RemoveProp(IntPtr w,string key);
    readonly string marker="QuickChat-"+Guid.NewGuid().ToString();
    IntPtr chat;
    bool wantVisible;
    Timer poll=new Timer{Interval=150};
    DateTime deadline;
    System.Collections.Generic.HashSet<IntPtr> existing=new System.Collections.Generic.HashSet<IntPtr>();
    bool Tracked { get {return chat!=IntPtr.Zero && GetProp(chat,marker)==(IntPtr)1;} }
    void Toggle() {
        if(poll.Enabled) {wantVisible=!wantVisible; return;}
        if(Tracked) {
            if(IsWindowVisible(chat) && !IsIconic(chat)) ShowWindow(chat,0);
            else {ShowWindow(chat,IsIconic(chat)?9:5); SetForegroundWindow(chat);}
            return;
        }
        try {
            chat=IntPtr.Zero;
            existing.Clear();
            EnumWindows(delegate(IntPtr w,IntPtr data){existing.Add(w);return true;},IntPtr.Zero);
            Rectangle r=Screen.FromPoint(Cursor.Position).WorkingArea;
            int width=Math.Min(540,r.Width), h=Math.Min(680,r.Height);
            wantVisible=true;
            Process.Start(Edge(),String.Format("--app=https://chatgpt.com/ --window-size={0},{1} --window-position={2},{3}",width,h,r.Left+(r.Width-width)/2,r.Top+(r.Height-h)/2));
            deadline=DateTime.UtcNow.AddSeconds(25);
            poll.Start();
        } catch(Exception e) {tray.ShowBalloonTip(5000,"Quick Chat",e.Message,ToolTipIcon.Warning);}
    }
    void FindChat(object sender,EventArgs args) {
        EnumWindows(delegate(IntPtr w,IntPtr data){
            if(existing.Contains(w)||!IsWindowVisible(w)) return true;
            var s=new System.Text.StringBuilder(512);
            GetClassName(w,s,512);
            if(s.ToString()!="Chrome_WidgetWin_1") return true;
            GetWindowText(w,s,512);
            string title=s.ToString().ToLowerInvariant();
            if(!title.Contains("chatgpt") || title.Contains("microsoft edge")) return true;
            int pid;
            GetWindowThreadProcessId(w,out pid);
            try {using(var p=Process.GetProcessById(pid)) if(p.ProcessName!="msedge") return true;}
            catch {return true;}
            if(!SetProp(w,marker,(IntPtr)1)) return true;
            chat=w;
            return false;
        },IntPtr.Zero);
        if(Tracked) {
            poll.Stop();
            if(!wantVisible) ShowWindow(chat,0);
        } else if(DateTime.UtcNow>deadline) {
            poll.Stop();
            tray.ShowBalloonTip(5000,"Quick Chat","Could not identify the new ChatGPT window. Check Edge and try again.",ToolTipIcon.Warning);
        }
    }
    protected override void WndProc(ref Message m) {
        if(m.Msg==0x312 && (m.WParam.ToInt32()==1 || m.WParam.ToInt32()==2)) {Toggle();return;}
        base.WndProc(ref m);
    }
    [STAThread] static int Main(string[] args) {
        Application.EnableVisualStyles();
        using(QuickChat q=new QuickChat()) {
            bool space=RegisterHotKey(q.Handle,1,0x4001,0x20);
            bool enter=RegisterHotKey(q.Handle,2,0x4001,0x0D);
            if(!space && !enter) {MessageBox.Show("Both shortcuts are in use. Check the system tray for Quick Chat.","Quick Chat");return 1;}
            try {
                q.poll.Tick+=q.FindChat;
                ContextMenuStrip menu=new ContextMenuStrip();
                menu.Items.Add("Show or hide ChatGPT",null,delegate { q.Toggle(); });
                menu.Items.Add("Exit Quick Chat",null,delegate { Application.ExitThread(); });
                using(q.tray=new NotifyIcon()) {
                    q.tray.Icon=SystemIcons.Information;
                    q.tray.Text="Quick Chat"+(enter?"  Alt+Enter":"")+(space?"  Alt+Space":"");
                    q.tray.ContextMenuStrip=menu;
                    q.tray.DoubleClick+=delegate { q.Toggle(); };
                    q.tray.Visible=true;
                    if(!space||!enter) q.tray.ShowBalloonTip(5000,"Quick Chat",(space?"Alt+Enter":"Alt+Space")+" is already in use.",ToolTipIcon.Warning);
                    q.Text="QuickChat-"+(space?"S":"")+(enter?"E":"");
                    if(args.Length==0) q.Toggle();
                    Application.Run();
                    q.tray.Visible=false;
                }
            } finally {
                q.poll.Dispose();
                if(q.Tracked) {
                    if(!IsWindowVisible(q.chat)) ShowWindow(q.chat,4);
                    RemoveProp(q.chat,q.marker);
                }
                if(space) UnregisterHotKey(q.Handle,1);
                if(enter) UnregisterHotKey(q.Handle,2);
            }
        }
        return 0;
    }
}
