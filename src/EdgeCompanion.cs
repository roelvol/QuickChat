using System;
using System.IO;
using System.Drawing;
using System.Windows.Forms;
using System.Runtime.InteropServices;
using System.Diagnostics;

internal sealed class EdgeCompanion : IDisposable
{
    readonly Action<string> warning;
    readonly Action restored;
    readonly Action restoreFailed;

    internal EdgeCompanion(Action<string> warning, Action restored, Action restoreFailed)
    {
        this.warning = warning;
        this.restored = restored;
        this.restoreFailed = restoreFailed;
        poll.Tick += FindChat;
    }

    internal void Reveal()
    {
        if (!Tracked && !poll.Enabled) Recover(false);
        if (Tracked) RestoreEdge();
        else if (poll.Enabled) wantVisible = true;
        else Toggle();
    }

    internal void Hide()
    {
        wantVisible = false;
        if (Tracked && IsWindowVisible(chat)) ShowWindow(chat, 0);
    }

    internal void RestoreOnExit()
    {
        if (Tracked && !IsWindowVisible(chat)) ShowWindow(chat, 4);
    }

    public void Dispose() => poll.Dispose();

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
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern int GetWindowText(IntPtr w, [Out] char[] s, int n);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern int GetClassName(IntPtr w, [Out] char[] s, int n);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern bool SetProp(IntPtr w, string key, IntPtr value);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern IntPtr GetProp(IntPtr w, string key);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern IntPtr RemoveProp(IntPtr w, string key);
    const string marker = "FullBright.QuickChat.Window.v3";
    delegate int PropertyCallback(IntPtr hwnd, IntPtr key, IntPtr value, IntPtr data);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern int EnumPropsEx(IntPtr w, PropertyCallback cb, IntPtr data);
    static bool EdgeWindow(IntPtr w)
    {
        var cls = new char[128];
        int length = GetClassName(w, cls, cls.Length);
        if (length <= 0 || !cls.AsSpan(0, length).SequenceEqual("Chrome_WidgetWin_1")) return false;
        if (GetWindowThreadProcessId(w, out int pid) == 0) return false;
        try { using (var p = Process.GetProcessById(pid)) return p.ProcessName == "msedge"; }
        catch { return false; }
    }
    internal void Recover(bool migrate)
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
                int result = EnumPropsEx(w, delegate (IntPtr hwnd, IntPtr key, IntPtr value, IntPtr extra)
                {
                    if (key.ToInt64() <= 65535 || value != (IntPtr)1) return 1;
                    string name = Marshal.PtrToStringUni(key);
                    Guid id;
                    if (name != null && name.StartsWith("QuickChat-", StringComparison.Ordinal) && Guid.TryParseExact(name.Substring(10), "D", out id)) { old = name; return 0; }
                    return 1;
                }, IntPtr.Zero);
                if (result == -1 || old == null || !SetProp(w, marker, (IntPtr)1)) return true;
                chat = w; RemoveProp(w, old); return false;
            }, IntPtr.Zero);
        }
        Preferences.Log(Tracked ? "Recovered chat window" : "No existing chat window");
    }
    IntPtr chat;
    bool wantVisible;
    readonly Timer poll = new Timer { Interval = 150 };
    readonly Stopwatch elapsed = new Stopwatch();
    readonly System.Collections.Generic.HashSet<IntPtr> existing = new();
    bool Tracked { get { return chat != IntPtr.Zero && GetProp(chat, marker) == (IntPtr)1 && EdgeWindow(chat); } }
    void RestoreEdge()
    {
        if (!Tracked) return;
        // A launcher starting hidden can override the first ShowWindow request.
        for (int i = 0; i < 2 && (!IsWindowVisible(chat) || IsIconic(chat)); i++)
            ShowWindow(chat, IsIconic(chat) ? 9 : 5);
        if (!IsWindowVisible(chat) || IsIconic(chat))
        {
            Preferences.Log("Edge restore failed");
            warning("Edge did not respond. Try again or choose the native window.");
            restoreFailed();
            return;
        }
        restored();
        SetForegroundWindow(chat);
    }
    internal void Toggle()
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
            using var process = Process.Start(Edge(), String.Format(System.Globalization.CultureInfo.InvariantCulture, "--app=https://chatgpt.com/ --window-size={0},{1} --window-position={2},{3}", width, h, r.Left + (r.Width - width) / 2, r.Top + (r.Height - h) / 2));
            elapsed.Restart();
            poll.Start();
        }
        catch (Exception e) { Preferences.Log("Launch failed " + e.GetType().Name); warning("Microsoft Edge could not start."); }
    }
    void FindChat(object sender, EventArgs args)
    {
        EnumWindows(delegate (IntPtr w, IntPtr data)
        {
            if (existing.Contains(w) || !IsWindowVisible(w) || !EdgeWindow(w)) return true;
            var title = new char[512];
            int length = GetWindowText(w, title, title.Length);
            if (length <= 0 || !MatchesTitle(new string(title, 0, length))) return true;
            if (!SetProp(w, marker, (IntPtr)1)) return true;
            chat = w;
            return false;
        }, IntPtr.Zero);
        if (Tracked)
        {
            poll.Stop();
            if (!wantVisible) ShowWindow(chat, 0);
            else RestoreEdge();
        }
        else if (elapsed.Elapsed.TotalSeconds > 25)
        {
            poll.Stop();
            Preferences.Log("Window identification timeout");
            warning("Could not identify the new ChatGPT window. Check Edge and try again.");
        }
    }
    internal static bool MatchesTitle(string title)
    {
        string lower = title.Trim().ToLowerInvariant();
        return !lower.Contains("microsoft edge") && (lower == "chatgpt" || lower.StartsWith("chatgpt ", StringComparison.Ordinal) || lower.StartsWith("chatgpt:", StringComparison.Ordinal));
    }
}
