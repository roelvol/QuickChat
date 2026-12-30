using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using FullBright;

partial class QuickChat
{
    string[] shortcuts;
    bool[] active = [];
    string[] registered = [];

    // Ignore stale messages queued before a rebind. This is not sender authentication.
    internal static bool MatchesChord(string chord, IntPtr data)
    {
        if (chord == "Off") return false;
        uint packed = unchecked((uint)data.ToInt64());
        return (packed >> 16) == Preferences.Key(chord) &&
            (packed & 0xBFFF) == (Preferences.Mods(chord) & 0xBFFF);
    }
    Workflows library;
    [DllImport("wtsapi32.dll")] static extern bool WTSRegisterSessionNotification(IntPtr hwnd, int flags);
    [DllImport("wtsapi32.dll")] static extern bool WTSUnRegisterSessionNotification(IntPtr hwnd);
    readonly Timer recovery = new();
    int retries;
    bool refreshKeys;

    internal static bool IsWake(int message, int reason) => message switch
    {
        0x007E => true, // WM_DISPLAYCHANGE
        0x0218 => reason is 7 or 18, // WM_POWERBROADCAST resume
        0x02B1 => reason == 8, // WTS_SESSION_UNLOCK
        _ => false
    };

    void ScheduleRecovery(bool refresh)
    {
        refreshKeys |= refresh;
        retries = 0;
        recovery.Stop();
        recovery.Interval = refresh ? 500 : 2000;
        recovery.Start();
    }

    void RecoverKeys(object sender, EventArgs args)
    {
        recovery.Stop();
        if (refreshKeys)
        {
            refreshKeys = false;
            panel?.DisplayChanged();
            ReleaseKeys();
        }
        if (RegisterMissing().Length == 0) return;
        if (++retries >= 4) { Preferences.Log("Some shortcuts still unavailable"); return; }
        recovery.Interval = 1000 << retries;
        recovery.Start();
    }

    void ReleaseKeys()
    {
        for (int i = 0; i < active.Length; i++)
        {
            if (active[i]) UnregisterHotKey(Handle, i + 1);
            active[i] = false;
        }
    }
    string[] Bind(string[] keys, Workflows workflows)
    {
        ReleaseKeys();
        shortcuts = keys;
        library = workflows;
        registered = library.AllKeys(keys);
        active = new bool[registered.Length];
        var failed = RegisterMissing();
        if (failed.Length > 0) ScheduleRecovery(false);
        return failed;
    }

    string[] RegisterMissing()
    {
        string[] requested = registered;
        var failed = new List<string>();
        for (int i = 0; i < active.Length; i++)
        {
            string key = requested[i];
            if (active[i] || key == "Off") continue;
            active[i] = RegisterHotKey(Handle, i + 1, Preferences.Mods(key), Preferences.Key(key));
            if (!active[i]) { failed.Add(key); Preferences.Log("Unavailable shortcut " + key); }
        }
        tray.Text = "Quick Chat " + Updates.Current.ToString(3) + (active[0] ? "  " + requested[0] : "");
        return failed.ToArray();
    }
    bool Available(string chord)
    {
        int index = Array.IndexOf(registered, chord);
        if (index >= 0 && active[index]) return true;
        // A temporary ID outside the command range cannot dispatch an action.
        const int probeId = 0x3000;
        if (!RegisterHotKey(Handle, probeId, Preferences.Mods(chord), Preferences.Key(chord))) return false;
        return UnregisterHotKey(Handle, probeId);
    }

    SettingsWindow editor;
    void EditSettings()
    {
        if (editor != null) { editor.Activate(); return; }
        editor = new SettingsWindow(shortcuts, state, library, Available);
        editor.Apply = SaveSettings;
        try { editor.ShowDialog(); if (editor.RestartRequested) { upgrading = true; BeginInvoke(new Action(Application.ExitThread)); } } finally { editor = null; }
    }
    string SaveSettings(SettingsBackup next, bool start)
    {
        bool resize = next.Preset != state.Preset;
        var previous = shortcuts;
        var oldLibrary = library;
        bool oldLogin = LoginShortcut.Enabled;
        string[] failed = Bind(next.Keys, next.Library);
        if (failed.Length > 0)
        {
            Bind(previous, oldLibrary);
            return "In use elsewhere: " + string.Join(", ", failed) + ". Choose Off or a different shortcut.";
        }
        bool savedLogin = false, savedKeys = false, savedLibrary = false;
        try
        {
            LoginShortcut.Set(start);
            savedLogin = oldLogin != start;
            Preferences.Save(next.Keys);
            savedKeys = true;
            next.Library.Save(next.Keys);
            savedLibrary = true;
            state.SaveSettings(next);
        }
        catch (Exception ex)
        {
            Bind(previous, oldLibrary);
            bool restored = true;
            void Rollback(Action action)
            {
                try { action(); }
                catch (Exception failure)
                {
                    restored = false;
                    Preferences.Log("Settings rollback " + failure.GetType().Name);
                }
            }
            if (savedLibrary) Rollback(() => oldLibrary.Save(previous));
            if (savedKeys) Rollback(() => Preferences.Save(previous));
            if (savedLogin) Rollback(() => LoginShortcut.Set(oldLogin));
            Preferences.Log("Save settings " + ex.GetType().Name);
            if (!restored) return "Some settings could not be restored. Check your shortcuts and startup preference.";
            return "Could not save your settings. Check the installed shortcut and try again.";
        }
        ScheduleChecks();
        panel?.SetLibrary(library);
        panel?.RefreshAppearance();
        if (resize) panel?.ApplyWindowSize();
        return null;
    }
}

internal static class LoginShortcut
{
    static string Link => System.IO.Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Startup), "FullBright Quick Chat.lnk");
    internal static bool Enabled => System.IO.File.Exists(Link);
    internal static void Set(bool enabled)
    {
        if (enabled == Enabled) return;
        dynamic shell = Activator.CreateInstance(Type.GetTypeFromProgID("WScript.Shell", true));
        dynamic shortcut = shell.CreateShortcut(Link);
        if (enabled)
        {
            shortcut.TargetPath = Environment.ProcessPath;
            shortcut.Arguments = "--tray";
            shortcut.WorkingDirectory = AppContext.BaseDirectory;
            shortcut.Save();
        }
        else if (string.Equals(shortcut.TargetPath, Environment.ProcessPath, StringComparison.OrdinalIgnoreCase))
        {
            System.IO.File.Delete(Link);
        }
        else throw new InvalidOperationException();
    }
}
