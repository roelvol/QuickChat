using System;
using System.IO;
using System.Drawing;
using System.Windows.Forms;
using System.Runtime.InteropServices;
using System.Diagnostics;
partial class QuickChat : Form
{
    [DllImport("user32.dll")] static extern bool RegisterHotKey(IntPtr hwnd, int id, uint modifiers, uint key);
    [DllImport("user32.dll")] static extern bool UnregisterHotKey(IntPtr hwnd, int id);
    NotifyIcon tray;
    static string Edge()
    {
        foreach (string root in new[] { Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86), Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles), Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData) })
        {
            if (String.IsNullOrEmpty(root)) continue;
            string path = Path.Combine(root, @"Microsoft\Edge\Application\msedge.exe");
            if (File.Exists(path)) return path;
        }
        throw new FileNotFoundException("Microsoft Edge could not be found.");
    }
    delegate bool Callback(IntPtr w, IntPtr data);
    [DllImport("user32.dll")] static extern bool EnumWindows(Callback callback, IntPtr data);
    [DllImport("user32.dll")] static extern bool IsWindowVisible(IntPtr w);
    [DllImport("user32.dll")] static extern bool IsIconic(IntPtr w);
    [DllImport("user32.dll")] static extern bool ShowWindow(IntPtr w, int mode);
    [DllImport("user32.dll")] static extern bool SetForegroundWindow(IntPtr w);
    [DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(IntPtr w, out int pid);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern int GetWindowText(IntPtr w, System.Text.StringBuilder s, int n);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern int GetClassName(IntPtr w, System.Text.StringBuilder s, int n);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern bool SetProp(IntPtr w, string key, IntPtr value);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern IntPtr GetProp(IntPtr w, string key);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern IntPtr RemoveProp(IntPtr w, string key);
    const string marker = "FullBright.QuickChat.Window.v3";
    const string titleId = "FullBright.QuickChat.Tray.v3";
    const int ToggleMessage = 0x8001, UpgradeMessage = 0x8002, NativeMessage = 0x8003, EdgeMessage = 0x8004;
    bool upgrading;
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern IntPtr FindWindow(string cls, string title);
    [DllImport("user32.dll")] static extern bool PostMessage(IntPtr w, int msg, IntPtr wp, IntPtr lp);
    delegate int PropertyCallback(IntPtr hwnd, IntPtr key, IntPtr value, IntPtr data);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern int EnumPropsEx(IntPtr w, PropertyCallback cb, IntPtr data);
    static bool EdgeWindow(IntPtr w)
    {
        var cls = new System.Text.StringBuilder(128);
        GetClassName(w, cls, 128);
        if (cls.ToString() != "Chrome_WidgetWin_1") return false;
        int pid; GetWindowThreadProcessId(w, out pid);
        try { using (var p = Process.GetProcessById(pid)) return p.ProcessName == "msedge"; }
        catch { return false; }
    }
    void Recover(bool migrate)
    {
        EnumWindows(delegate (IntPtr w, IntPtr data)
        {
            if (GetProp(w, marker) == (IntPtr)1 && EdgeWindow(w)) { chat = w; return false; }
            return true;
        }, IntPtr.Zero);
        if (migrate && !Tracked)
        {
            // v0.2 used a different GUID on every launch. Adopt only its marked Edge app.
            EnumWindows(delegate (IntPtr w, IntPtr data)
            {
                if (!EdgeWindow(w)) return true;
                string old = null;
                EnumPropsEx(w, delegate (IntPtr hwnd, IntPtr key, IntPtr value, IntPtr extra)
                {
                    if (key.ToInt64() <= 65535 || value != (IntPtr)1) return 1;
                    string name = Marshal.PtrToStringUni(key);
                    Guid id;
                    if (name != null && name.StartsWith("QuickChat-", StringComparison.Ordinal) && Guid.TryParseExact(name.Substring(10), "D", out id)) { old = name; return 0; }
                    return 1;
                }, IntPtr.Zero);
                if (old == null || !SetProp(w, marker, (IntPtr)1)) return true;
                chat = w; RemoveProp(w, old); return false;
            }, IntPtr.Zero);
        }
        Preferences.Log(Tracked ? "Recovered chat window" : "No existing chat window");
    }
    IntPtr chat;
    bool wantVisible;
    readonly Timer updates = new();
    void ScheduleChecks()
    {
        updates.Stop();
        if (!state.CheckDaily || !FullBright.Updates.IsInstalled) return;
        updates.Interval = 30000;
        updates.Start();
    }
    async void CheckRelease(object sender, EventArgs args)
    {
        updates.Interval = 3600000;
        if (!FullBright.Updates.Due(state.LastCheckUtc, DateTime.UtcNow)) return;
        try
        {
            var release = await FullBright.Updates.Check();
            if (IsDisposed || !state.CheckDaily || upgrading) return;
            state.LastCheckUtc = DateTime.UtcNow;
            state.Write();
            if (release != null && release.Version > FullBright.Updates.Current)
                tray.ShowBalloonTip(5000, "Quick Chat " + release.Version, "Open Settings → Updates & backup to install.", ToolTipIcon.Info);
        }
        catch (Exception ex) { Preferences.Log("Update check " + ex.GetType().Name); }
    }

    Timer poll = new Timer { Interval = 150 };
    readonly Stopwatch elapsed = new Stopwatch();
    System.Collections.Generic.HashSet<IntPtr> existing = new System.Collections.Generic.HashSet<IntPtr>();
    bool Tracked { get { return chat != IntPtr.Zero && GetProp(chat, marker) == (IntPtr)1; } }
    FullBright.Companion panel;
    FullBright.Placement state = FullBright.Placement.Read();
    void Choose(bool edge)
    {
        state.Edge = edge; state.Write();
        if (edge)
        {
            if (!Tracked && !poll.Enabled) Recover(false);
            if (Tracked) RestoreEdge();
            else if (poll.Enabled) wantVisible = true;
            else ToggleEdge();
        }
        else
        {
            if (poll.Enabled) wantVisible = false;
            if (Tracked && IsWindowVisible(chat)) ShowWindow(chat, 0);
            ShowPanel();
        }
    }
    void EnsurePanel()
    {
        if (panel == null)
        {
            panel = new FullBright.Companion(state, () => Choose(true), EditSettings);
            panel.SetLibrary(library);
            panel.CommandRequested = command => DispatchCommand(command);
            System.Windows.Forms.Integration.ElementHost.EnableModelessKeyboardInterop(panel);
        }
    }
    void ShowPanel()
    {
        try
        {
            EnsurePanel();
            panel.Reveal();
        }
        catch (Exception ex) { Preferences.Log("Panel failed " + ex.GetType().Name); Choose(true); }
    }
    void Toggle()
    {
        if (state.Edge) { ToggleEdge(); return; }
        if (PanelShown) panel.HideAnimated();
        else ShowPanel();
    }
    void RestoreEdge()
    {
        if (!Tracked) return;
        // A launcher starting hidden can override the first ShowWindow request.
        for (int i = 0; i < 2 && (!IsWindowVisible(chat) || IsIconic(chat)); i++)
            ShowWindow(chat, IsIconic(chat) ? 9 : 5);
        if (!IsWindowVisible(chat) || IsIconic(chat))
        {
            Preferences.Log("Edge restore failed");
            tray.ShowBalloonTip(5000, "Quick Chat", "Edge did not respond. Try again or choose the native window.", ToolTipIcon.Warning);
            if (panel?.IsVisible == true) { state.Edge = false; state.Write(); }
            return;
        }
        panel?.Dismiss();
        SetForegroundWindow(chat);
    }
    void ToggleEdge()
    {
        if (poll.Enabled) { wantVisible = !wantVisible; return; }
        if (Tracked)
        {
            if (IsWindowVisible(chat) && !IsIconic(chat)) ShowWindow(chat, 0);
            else RestoreEdge();
            return;
        }
        try
        {
            chat = IntPtr.Zero;
            existing.Clear();
            EnumWindows(delegate (IntPtr w, IntPtr data) { existing.Add(w); return true; }, IntPtr.Zero);
            Rectangle r = Screen.FromPoint(Cursor.Position).WorkingArea;
            int width = Math.Min(540, r.Width), h = Math.Min(680, r.Height);
            wantVisible = true;
            Process.Start(Edge(), String.Format("--app=https://chatgpt.com/ --window-size={0},{1} --window-position={2},{3}", width, h, r.Left + (r.Width - width) / 2, r.Top + (r.Height - h) / 2));
            elapsed.Restart();
            poll.Start();
        }
        catch (Exception e) { Preferences.Log("Launch failed " + e.GetType().Name); tray.ShowBalloonTip(5000, "Quick Chat", e.Message, ToolTipIcon.Warning); }
    }
    void FindChat(object sender, EventArgs args)
    {
        EnumWindows(delegate (IntPtr w, IntPtr data)
        {
            if (existing.Contains(w) || !IsWindowVisible(w) || !EdgeWindow(w)) return true;
            var s = new System.Text.StringBuilder(512);
            GetWindowText(w, s, 512);
            if (!MatchesTitle(s.ToString())) return true;
            if (!SetProp(w, marker, (IntPtr)1)) return true;
            chat = w;
            return false;
        }, IntPtr.Zero);
        if (Tracked)
        {
            poll.Stop();
            if (!wantVisible) ShowWindow(chat, 0);
            else if (state.Edge) RestoreEdge();
        }
        else if (elapsed.Elapsed.TotalSeconds > 25)
        {
            poll.Stop();
            Preferences.Log("Window identification timeout");
            tray.ShowBalloonTip(5000, "Quick Chat", "Could not identify the new ChatGPT window. Check Edge and try again.", ToolTipIcon.Warning);
        }
    }
    internal static bool MatchesTitle(string title)
    {
        string lower = title.Trim().ToLowerInvariant();
        return !lower.Contains("microsoft edge") && (lower == "chatgpt" || lower.StartsWith("chatgpt ") || lower.StartsWith("chatgpt:"));
    }
    protected override void WndProc(ref Message m)
    {
        if (shortcuts != null && IsWake(m.Msg, unchecked((int)m.WParam.ToInt64()))) ScheduleRecovery(true);
        if (tray != null && (m.Msg == NativeMessage || m.Msg == EdgeMessage)) { Choose(m.Msg == EdgeMessage); return; }
        if (m.Msg == UpgradeMessage && tray != null) { upgrading = true; Application.ExitThread(); return; }
        if (tray != null && m.Msg == ToggleMessage) { Toggle(); return; }
        if (tray != null && m.Msg == 0x312)
        {
            int index = m.WParam.ToInt32() - 1;
            if (index >= 0 && index < active.Length && active[index])
            {
                if (index <= 1 && shortcuts[index] == "Alt+Enter") AltEnter();
                else if (index < shortcuts.Length) DispatchCommand((Command)index);
                else DispatchCommand(Command.Selection, library.Prompts[index - shortcuts.Length]);
            }
            return;
        }
        base.WndProc(ref m);
    }
    [STAThread]
    static int Main(string[] args)
    {
        Application.SetHighDpiMode(HighDpiMode.PerMonitorV2);
        if (args.Length == 1 && args[0] == "--self-test") return Diagnostics.Check();
        if (args.Length == 1 && args[0] == "--probe") return Diagnostics.Probe();
        int request = args.Length == 0 ? ToggleMessage : args[0] == "--native" ? NativeMessage : args[0] == "--edge" ? EdgeMessage : 0;
        if (args.Length == 2 && args[0] == "--finish-update") return FullBright.Updates.Finish(args[1]);
        bool created;
        using (var mutex = new System.Threading.Mutex(false, @"Local\FullBright.QuickChat.Tray", out created))
        {
            if (!created)
            {
                if (request != 0)
                {
                    IntPtr other = FindWindow(null, titleId);
                    if (other != IntPtr.Zero) PostMessage(other, request, IntPtr.Zero, IntPtr.Zero);
                }
                return 0;
            }
            Application.EnableVisualStyles();
            Application.ThreadException += delegate (object sender, System.Threading.ThreadExceptionEventArgs e)
            {
                Preferences.Log("UI exception " + e.Exception.GetType().Name);
            };
            using (QuickChat q = new QuickChat())
            using (var menu = new ContextMenuStrip())
            using (q.tray = new NotifyIcon())
            {
                q.Text = titleId;
                q.poll.Tick += q.FindChat;
                menu.Items.Add("Show or hide ChatGPT", null, delegate { q.Toggle(); });
                menu.Items.Add("Use native window", null, delegate { q.Choose(false); });
                menu.Items.Add("Use my Edge window", null, delegate { q.Choose(true); });
                menu.Items.Add("Settings...", null, delegate { q.EditSettings(); });
                menu.Items.Add("Open settings and logs folder", null, delegate { Process.Start("explorer.exe", "\"" + Preferences.Folder + "\""); });
                menu.Items.Add("Exit Quick Chat", null, delegate { Application.ExitThread(); });
                q.tray.Icon = Icon.ExtractAssociatedIcon(Environment.ProcessPath) ?? SystemIcons.Information;
                q.tray.ContextMenuStrip = menu;
                q.tray.DoubleClick += delegate { q.Toggle(); };
                q.tray.Visible = true;
                try
                {
                    Preferences.Log("Starting " + FullBright.Updates.Current.ToString(3));
                    q.recovery.Tick += q.RecoverKeys;
                    if (!WTSRegisterSessionNotification(q.Handle, 0)) Preferences.Log("Session notifications unavailable");
                    var keys = Preferences.Load();
                    if (q.Bind(keys, FullBright.Workflows.Load(keys)).Length > 0) q.tray.ShowBalloonTip(5000, "Quick Chat", "A shortcut is in use. Right-click this icon to change it.", ToolTipIcon.Warning);
                    bool migrate = Array.IndexOf(args, "--migrate") >= 0;
                    if (migrate || q.state.Edge || request == EdgeMessage) q.Recover(migrate);
                    if (request == ToggleMessage) q.Toggle();
                    else if (request != 0) q.Choose(request == EdgeMessage);
                    else q.BeginInvoke(new Action(q.WarmOnStart));
                    q.updates.Tick += q.CheckRelease;
                    q.ScheduleChecks();
                    Application.Run();
                }
                finally
                {
                    WTSUnRegisterSessionNotification(q.Handle);
                    q.recovery.Dispose();
                    q.panel?.Shutdown();
                    q.poll.Dispose();
                    q.updates.Dispose();
                    if (q.Tracked && !q.upgrading && !IsWindowVisible(q.chat)) ShowWindow(q.chat, 4);
                    q.ReleaseKeys();
                    q.tray.Visible = false;
                    Preferences.Log(q.upgrading ? "Upgrade" : "Exit");
                }
            }
        }
        return 0;
    }
}
