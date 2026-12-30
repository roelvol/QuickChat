using System;
using System.Drawing;
using System.Windows.Forms;
using System.Runtime.InteropServices;
using System.Diagnostics;
sealed partial class QuickChat : Form
{
    [DllImport("user32.dll")] static extern bool RegisterHotKey(IntPtr hwnd, int id, uint modifiers, uint key);
    [DllImport("user32.dll")] static extern bool UnregisterHotKey(IntPtr hwnd, int id);
    NotifyIcon tray;
    const string titleId = "FullBright.QuickChat.Tray.v3";
    const int ToggleMessage = 0x8001, UpgradeMessage = 0x8002, NativeMessage = 0x8003, EdgeMessage = 0x8004;
    bool upgrading;
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern IntPtr FindWindow(string cls, string title);
    [DllImport("user32.dll")] static extern bool PostMessage(IntPtr w, int msg, IntPtr wp, IntPtr lp);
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

    FullBright.Companion panel;
    FullBright.Placement state = FullBright.Placement.Read();
    readonly EdgeCompanion edgeWindow;
    QuickChat()
    {
        edgeWindow = new EdgeCompanion(
            message => tray.ShowBalloonTip(5000, "Quick Chat", message, ToolTipIcon.Warning),
            () => panel?.Dismiss(),
            () => { if (panel?.IsVisible == true) { state.Edge = false; state.Write(); } });
    }

    void Choose(bool edge)
    {
        state.Edge = edge;
        state.Write();
        if (edge) edgeWindow.Reveal();
        else { edgeWindow.Hide(); ShowPanel(); }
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
        if (state.Edge) { edgeWindow.Toggle(); return; }
        if (PanelShown) panel.HideAnimated();
        else ShowPanel();
    }
    protected override void WndProc(ref Message m)
    {
        if (shortcuts != null && IsWake(m.Msg, unchecked((int)m.WParam.ToInt64()))) ScheduleRecovery(true);
        if (tray != null && (m.Msg == NativeMessage || m.Msg == EdgeMessage)) { Choose(m.Msg == EdgeMessage); return; }
        if (m.Msg == UpgradeMessage && tray != null) { upgrading = true; Application.ExitThread(); return; }
        if (tray != null && m.Msg == ToggleMessage) { Toggle(); return; }
        if (tray != null && m.Msg == 0x312)
        {
            long id = m.WParam.ToInt64();
            if (id <= 0 || id > active.Length) return;
            int index = (int)id - 1;
            if (active[index] && MatchesChord(registered[index], m.LParam))
            {
                if (editor != null) { editor.RecordRegistered(registered[index]); return; }
                if (index == (int)Command.Primary && shortcuts[index] == "Alt+Space") AltSpace();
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
        if (args.Length != 0 && args[0] is not ("--native" or "--edge" or "--tray" or "--migrate" or "--finish-update")) return 2;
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
                menu.Items.Add("Show or hide ChatGPT", null, delegate { q.Toggle(); });
                menu.Items.Add("Use native window", null, delegate { q.Choose(false); });
                menu.Items.Add("Use my Edge window", null, delegate { q.Choose(true); });
                menu.Items.Add("Settings...", null, delegate { q.EditSettings(); });
                menu.Items.Add("Open settings and logs folder", null, delegate { Process.Start(new ProcessStartInfo(Preferences.Folder) { UseShellExecute = true }); });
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
                    if (migrate || q.state.Edge || request == EdgeMessage) q.edgeWindow.Recover(migrate);
                    if (request == ToggleMessage) q.Toggle();
                    else if (request != 0) q.Choose(request == EdgeMessage);
                    q.updates.Tick += q.CheckRelease;
                    q.ScheduleChecks();
                    if (args is ["--tray", "--ready", var token] && Guid.TryParseExact(token, "N", out var id))
                        q.BeginInvoke(new Action(() => FullBright.Updates.SignalReady(id)));
                    if (request == 0 && q.state.Preload && !q.state.Edge) q.BeginInvoke(new Action(q.WarmOnStart));
                    Application.Run();
                }
                finally
                {
                    WTSUnRegisterSessionNotification(q.Handle);
                    q.recovery.Dispose();
                    q.panel?.Dispose();
                    if (!q.upgrading) q.edgeWindow.RestoreOnExit();
                    q.edgeWindow.Dispose();
                    q.updates.Dispose();
                    q.ReleaseKeys();
                    q.tray.Visible = false;
                    Preferences.Log(q.upgrading ? "Upgrade" : "Exit");
                }
            }
        }
        return 0;
    }
}
